using System.Globalization;
using System.Net;

namespace Jack.Stats;

/// <summary>The HTML for the sign-in page and the statistics.</summary>
public static class Pages
{
    private const string Style = """
        :root{color-scheme:light dark;--bg:#f4f6f4;--card:#fff;--ink:#23280f;--soft:#535a35;--red:#c8102e;--line:#23280f33}
        @media(prefers-color-scheme:dark){:root{--bg:#13170d;--card:#1d2314;--ink:#ece8d6;--soft:#b9b896;--red:#ff6272;--line:#ece8d640}}
        *{box-sizing:border-box}
        body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.5 system-ui,sans-serif}
        main{max-width:960px;margin:auto;padding:32px 20px 64px}
        main.narrow{max-width:400px;padding-top:12vh}
        header{display:flex;justify-content:space-between;align-items:center;gap:16px;border-bottom:3px solid var(--red);padding-bottom:16px}
        h1{font:700 32px/1.1 Georgia,serif;margin:0}
        h2{font:700 23px/1.2 Georgia,serif;margin:44px 0 12px}
        p{color:var(--soft)}
        button,input{font:inherit;min-height:44px;border-radius:4px;padding:8px 16px}
        button{background:var(--ink);color:var(--bg);border:0;cursor:pointer;font-weight:700;white-space:nowrap}
        form.sign-in{margin-top:24px}
        input{display:block;width:100%;margin:4px 0 18px;background:var(--card);color:var(--ink);border:2px solid var(--soft)}
        :focus-visible{outline:3px solid var(--red);outline-offset:3px}
        .error{color:var(--red);font-weight:700}
        .cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,400px),1fr));gap:16px;margin-top:24px}
        .card{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:18px 20px}
        .card h2{font-size:20px;margin:0}
        .card p{font-size:15px;margin:12px 0 0}
        dl{display:grid;grid-template-columns:1fr 1fr;gap:12px;margin:12px 0 0}
        dt{font-size:15px;color:var(--soft)}
        dd{margin:0;font-size:30px;font-weight:700;line-height:1.2}
        .scroll{overflow-x:auto}
        table{width:100%;border-collapse:collapse;font-variant-numeric:tabular-nums}
        th,td{text-align:right;padding:10px 12px;border-bottom:1px solid var(--line);white-space:nowrap}
        th:first-child,td:first-child{text-align:left;padding-left:0}
        """;

    public static string SignIn(string home, string? error = null) => Page("Sign in", $"""
        <main class="narrow">
        <h1>Sign in</h1>
        {(error is null ? "" : $"""<p class="error" role="alert">{WebUtility.HtmlEncode(error)}</p>""")}
        <form class="sign-in" method="post" action="{home}login">
        <label>Name<input name="name" autocomplete="username" autocapitalize="none" required></label>
        <label>Password<input name="password" type="password" autocomplete="current-password" required></label>
        <button>Sign in</button>
        </form>
        </main>
        """);

    public static string Dashboard(string name, Summary data, string home) => Page("Jack: reading statistics", $"""
        <main>
        <header><h1>Jack: reading statistics</h1><form method="post" action="{home}logout"><button>Sign out</button></form></header>
        <p>Signed in as {WebUtility.HtmlEncode(name)}. This month is {MonthName(data.Month)}.</p>
        <div class="cards">
        {Card("Unique readers", data, t => Number(t.Readers),
            "Everyone who opened the site. Someone who uses two devices or browsers counts twice.")}
        {Card("Active time", data, t => Duration(t.Seconds),
            "Time with the page in view. It pauses after two minutes without scrolling, typing, or touching.")}
        {Card("Reached the end of the book", data, t => Number(t.Finished),
            "Readers who got to the end of the last chapter. Each counts once.")}
        {Card("Chapters completed", data, t => Number(t.Chapters),
            "Each time a reader got to the end of a chapter. Rereading doesn’t count again.")}
        </div>
        <h2>Month by month</h2>
        {(data.Months.Count == 0 ? "<p>No visits yet.</p>" : Table(
            ["Month", "Readers", "Active time", "Chapters completed", "Reached the end"],
            data.Months.Select(m => new[]
            {
                MonthName(m.Month), Number(m.Totals.Readers), Duration(m.Totals.Seconds),
                Number(m.Totals.Chapters), Number(m.Totals.Finished),
            })))}
        <h2>Completions by chapter</h2>
        {(data.Chapters.Count == 0 ? "<p>No chapters completed yet. The sample chapter isn’t counted.</p>" : Table(
            ["Chapter", "Total", "This month"],
            data.Chapters.Select(c => new[] { $"Chapter {c.Chapter}", Number(c.Total), Number(c.Month) })))}
        </main>
        """);

    private static string Page(string title, string body) => $"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <meta name="robots" content="noindex">
        <title>{title}</title>
        <style>{Style}</style>
        </head>
        <body>
        {body}
        </body>
        </html>
        """;

    private static string Card(string title, Summary data, Func<Totals, string> show, string note) => $"""
        <section class="card"><h2>{title}</h2>
        <dl><div><dt>Total</dt><dd>{show(data.Total)}</dd></div><div><dt>This month</dt><dd>{show(data.ThisMonth)}</dd></div></dl>
        <p>{note}</p></section>
        """;

    private static string Table(string[] heads, IEnumerable<string[]> rows)
    {
        var head = string.Concat(heads.Select(h => $"""<th scope="col">{h}</th>"""));
        var body = string.Concat(rows.Select(row => $"<tr>{string.Concat(row.Select(c => $"<td>{c}</td>"))}</tr>"));
        return $"""<div class="scroll"><table><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table></div>""";
    }

    private static string Number(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

    private static string Duration(long seconds) =>
        seconds < 3600 ? $"{seconds / 60} min" : $"{Number(seconds / 3600)} h {seconds / 60 % 60} min";

    private static string MonthName(string month) =>
        DateTime.ParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
