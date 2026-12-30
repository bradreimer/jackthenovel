using System.Security.Claims;
using Jack.Stats;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

const string Home = "/backstage/";

var folder = Environment.GetEnvironmentVariable("STATS_DATA") ?? "/data";
if (args.Length > 0 && !args[0].StartsWith('-')) return Commands.Run(folder, args);

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 4096;
});
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new Database(folder));
builder.Services.AddSingleton<Readings>();
builder.Services.AddSingleton<Accounts>();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.RespectNullableAnnotations = true;
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
});

// Keep the keys with the data, so that people stay signed in after an update.
builder.Services.AddDataProtection()
    .SetApplicationName("jack-stats")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(folder, "keys")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "jack_session";
    o.Cookie.Path = Home;
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;  // Strict would ask people to sign in again when they follow the link
    o.ExpireTimeSpan = Accounts.SessionLength;
    o.SlidingExpiration = false;
    // The cookie alone isn't enough: its session must still exist.
    o.Events.OnValidatePrincipal = context =>
    {
        var accounts = context.HttpContext.RequestServices.GetRequiredService<Accounts>();
        if (!accounts.IsOpen(context.Principal?.FindFirstValue(ClaimTypes.Sid))) context.RejectPrincipal();
        return Task.CompletedTask;
    };
});

var app = builder.Build();

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.CacheControl = "no-store";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers.ContentSecurityPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";

    // Other websites can't sign anyone in or out, or send counts from their pages.
    if (HttpMethods.IsPost(context.Request.Method)
        && context.Request.Headers["Sec-Fetch-Site"].ToString() is not ("" or "same-origin" or "none"))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
    return next(context);
});
app.UseAuthentication();

app.MapGet("/healthz", () => "ok");

app.MapPost("/api/reading", (Report report, Readings readings) =>
    readings.Record(report) ? Results.NoContent() : Results.BadRequest());

app.MapGet(Home, (ClaimsPrincipal user, Readings readings) =>
    Html(user.Identity is { IsAuthenticated: true, Name: { } name }
        ? Pages.Dashboard(name, readings.Summarize(), Home)
        : Pages.SignIn(Home)));

app.MapPost(Home + "login", async (HttpContext context, Accounts accounts) =>
{
    if (!context.Request.HasFormContentType) return Results.BadRequest();
    var form = await context.Request.ReadFormAsync();
    var (result, name, session) = await accounts.SignInAsync(form["name"].ToString(), form["password"].ToString());
    if (result == SignInResult.LockedOut)
        return Html(Pages.SignIn(Home, "Too many attempts. Wait 15 minutes, and then try again."), 429);
    if (result == SignInResult.Failed)
        return Html(Pages.SignIn(Home, "That name and password don’t match. Try again."), 401);

    var identity = new ClaimsIdentity(
        [new(ClaimTypes.Name, name), new(ClaimTypes.Sid, session)], CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    return SeeOther();
});

app.MapPost(Home + "logout", async (HttpContext context, Accounts accounts) =>
{
    accounts.Close(context.User.FindFirstValue(ClaimTypes.Sid));
    await context.SignOutAsync();
    return SeeOther();
});

app.Run();
return 0;

static IResult Html(string page, int status = 200) => Results.Content(page, "text/html; charset=utf-8", statusCode: status);

// Sends the browser back to the main page with a GET request.
static IResult SeeOther() => new SeeOtherResult(Home);

sealed class SeeOtherResult(string location) : IResult
{
    public Task ExecuteAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status303SeeOther;
        context.Response.Headers.Location = location;
        return Task.CompletedTask;
    }
}

public partial class Program;
