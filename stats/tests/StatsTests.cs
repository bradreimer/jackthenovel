using System.Net;
using System.Text;
using Jack.Stats;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

public sealed class StatsTests : IDisposable
{
    private const string Password = "correct horse battery";
    private static readonly string A = new('a', 32), B = new('b', 32);

    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public StatsTests()
    {
        Environment.SetEnvironmentVariable("STATS_DATA", _folder);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .ConfigureTestServices(s => s.AddSingleton<TimeProvider>(_time)));
        _client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), HandleCookies = false, AllowAutoRedirect = false });
        Get<Accounts>().Save("len", Password);
    }

    public void Dispose()
    {
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, true);
    }

    private T Get<T>() where T : notnull => _factory.Services.GetRequiredService<T>();

    private async Task<(HttpResponseMessage Response, string Text)> Send(
        HttpMethod method, string path, HttpContent? body = null, string? cookie = null, string? site = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = body };
        if (cookie is not null) request.Headers.Add("Cookie", cookie);
        if (site is not null) request.Headers.Add("Sec-Fetch-Site", site);
        var response = await _client.SendAsync(request);
        return (response, await response.Content.ReadAsStringAsync());
    }

    private async Task<HttpResponseMessage> SignIn(string name = "len", string password = Password, string? site = null) =>
        (await Send(HttpMethod.Post, "/backstage/login",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["name"] = name, ["password"] = password }), site: site)).Response;

    private static string Cookie(HttpResponseMessage r) => r.Headers.GetValues("Set-Cookie").Single();

    private async Task<bool> SeesStatistics(string? cookie) =>
        (await Send(HttpMethod.Get, "/backstage/", cookie: cookie)).Text.Contains("Unique readers");

    [Fact]
    public void Counts_total_and_this_month()
    {
        var readings = Get<Readings>();
        Assert.True(readings.Record(new(A, 60, [1], false)));
        _time.SetUtcNow(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero));
        Assert.True(readings.Record(new(A, 30, [1, 2], true)));
        Assert.True(readings.Record(new(B, 10, [], false)));
        Assert.True(readings.Record(new(A, 0, [], true)));

        var data = readings.Summarize();
        Assert.Equal(new Totals(Readers: 2, Seconds: 100, Chapters: 2, Finished: 1), data.Total);
        Assert.Equal(new Totals(Readers: 2, Seconds: 40, Chapters: 1, Finished: 1), data.ThisMonth);
        Assert.Equal([new ChapterCount(1, 1, 0), new ChapterCount(2, 1, 1)], data.Chapters);
        Assert.Equal(["2026-02", "2026-01"], data.Months.Select(m => m.Month));
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{"seconds":1,"chapters":[],"finished":false}""")]
    [InlineData("""{"reader":"<b>","seconds":1,"chapters":[],"finished":false}""")]
    [InlineData("""{"reader":"ID","seconds":-1,"chapters":[],"finished":false}""")]
    [InlineData("""{"reader":"ID","seconds":9999,"chapters":[],"finished":false}""")]
    [InlineData("""{"reader":"ID","seconds":1,"chapters":[0],"finished":false}""")]
    [InlineData("""{"reader":"ID","seconds":1,"chapters":null,"finished":false}""")]
    public async Task Rejects_bad_reports(string json)
    {
        var (response, _) = await Send(HttpMethod.Post, "/api/reading",
            new StringContent(json.Replace("ID", A), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, Get<Readings>().Summarize().Total.Readers);
    }

    [Fact]
    public async Task Accepts_a_good_report()
    {
        var json = $$"""{"reader":"{{A}}","seconds":5,"chapters":[1],"finished":true}""";
        var (response, _) = await Send(HttpMethod.Post, "/api/reading", new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(new Totals(1, 5, 1, 1), Get<Readings>().Summarize().Total);
    }

    [Fact]
    public async Task Statistics_need_a_session()
    {
        Assert.False(await SeesStatistics(null));
        Assert.False(await SeesStatistics("jack_session=made-up"));
    }

    [Fact]
    public async Task Signs_in_and_out()
    {
        var header = Cookie(await SignIn());
        foreach (var flag in new[] { "httponly", "secure", "samesite=lax", "path=/backstage/" }) Assert.Contains(flag, header);
        var cookie = header.Split(';')[0];
        Assert.True(await SeesStatistics(cookie));
        await Send(HttpMethod.Post, "/backstage/logout", cookie: cookie);
        Assert.False(await SeesStatistics(cookie));  // even if someone kept the cookie
    }

    [Fact]
    public async Task Sessions_end_when_they_expire_or_access_changes()
    {
        var cookie = Cookie(await SignIn()).Split(';')[0];
        Get<Accounts>().Save("len", Password + "!");
        Assert.False(await SeesStatistics(cookie));

        cookie = Cookie(await SignIn(password: Password + "!")).Split(';')[0];
        Assert.True(await SeesStatistics(cookie));
        _time.Advance(Accounts.SessionLength + TimeSpan.FromMinutes(1));
        Assert.False(await SeesStatistics(cookie));
    }

    [Fact]
    public async Task Wrong_passwords_lock_the_name_for_a_while()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignIn(name: "nobody")).StatusCode);
        for (var i = 0; i < Accounts.MaxFailures; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignIn(password: "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignIn()).StatusCode);
        _time.Advance(Accounts.LockLength + TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.SeeOther, (await SignIn()).StatusCode);
    }

    [Fact]
    public async Task Other_sites_cannot_post() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await SignIn(site: "cross-site")).StatusCode);
}
