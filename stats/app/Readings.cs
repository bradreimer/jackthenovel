using System.Globalization;
using System.Text.RegularExpressions;
using static Jack.Stats.Database;

namespace Jack.Stats;

/// <summary>What the reader page sends: new active time, and any chapters just completed.</summary>
public sealed record Report(string Reader, int Seconds, int[] Chapters, bool Finished);

public sealed record Totals(long Readers = 0, long Seconds = 0, long Chapters = 0, long Finished = 0);

public sealed record ChapterCount(int Chapter, long Total, long Month);

public sealed record Summary(
    string Month, Totals Total, Totals ThisMonth, IReadOnlyList<(string Month, Totals Totals)> Months,
    IReadOnlyList<ChapterCount> Chapters);

/// <summary>Collects and adds up the anonymous reading counts.</summary>
public sealed partial class Readings(Database database, TimeProvider time)
{
    private const int MaxSeconds = 300;  // the most reading time that one report can add
    private const int MaxChapter = 200;

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex ReaderId();

    // In the time zone that TZ names.
    private string Month => time.GetLocalNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);

    /// <summary>Stores a report. Returns false if it isn't valid.</summary>
    public bool Record(Report report)
    {
        if (!ReaderId().IsMatch(report.Reader) || report.Seconds is < 0 or > MaxSeconds
            || report.Chapters.Any(c => c is < 1 or > MaxChapter)) return false;

        var month = Month;
        using var db = database.Open();
        using var transaction = db.BeginTransaction();
        Execute(db, """
            INSERT INTO activity VALUES ($0, $1, $2)
            ON CONFLICT (month, reader) DO UPDATE SET seconds = seconds + excluded.seconds
            """, month, report.Reader, report.Seconds);
        // Only the first time counts.
        foreach (var chapter in report.Chapters)
            Execute(db, "INSERT OR IGNORE INTO completed VALUES ($0, $1, $2)", report.Reader, chapter, month);
        if (report.Finished)
            Execute(db, "INSERT OR IGNORE INTO finished VALUES ($0, $1)", report.Reader, month);
        transaction.Commit();
        return true;
    }

    public Summary Summarize()
    {
        var now = Month;
        using var db = database.Open();
        using var transaction = db.BeginTransaction(deferred: true);  // one consistent view

        var months = Query(db, """
            SELECT month, sum(readers), sum(seconds), sum(chapters), sum(finished) FROM (
              SELECT month, count(*) AS readers, sum(seconds) AS seconds, 0 AS chapters, 0 AS finished
                FROM activity GROUP BY month
              UNION ALL SELECT month, 0, 0, count(*), 0 FROM completed GROUP BY month
              UNION ALL SELECT month, 0, 0, 0, count(*) FROM finished GROUP BY month)
            GROUP BY month ORDER BY month DESC
            """, r => (Month: r.GetString(0),
                Totals: new Totals(r.GetInt64(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4))));
        // Someone who reads in two months is still one reader, so the months can't be added up.
        var readers = Query(db, "SELECT count(DISTINCT reader) FROM activity", r => r.GetInt64(0))[0];
        var total = new Totals(readers, months.Sum(m => m.Totals.Seconds),
            months.Sum(m => m.Totals.Chapters), months.Sum(m => m.Totals.Finished));
        var chapters = Query(db,
            "SELECT chapter, count(*), sum(month = $0) FROM completed GROUP BY chapter ORDER BY chapter",
            r => new ChapterCount(r.GetInt32(0), r.GetInt64(1), r.GetInt64(2)), now);

        return new(now, total, months.FirstOrDefault(m => m.Month == now).Totals ?? new(), months, chapters);
    }
}
