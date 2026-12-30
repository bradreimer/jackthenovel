using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using static Jack.Stats.Database;

namespace Jack.Stats;

public enum SignInResult { Succeeded, Failed, LockedOut }

/// <summary>The people who can see the statistics, and their sessions.</summary>
public sealed class Accounts(Database database, TimeProvider time)
{
    public const int MinPassword = 12;
    public const int MaxFailures = 10;
    public static readonly TimeSpan SessionLength = TimeSpan.FromDays(14);
    public static readonly TimeSpan LockLength = TimeSpan.FromMinutes(15);

    private static readonly PasswordHasher<string> Hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    // Checked when the name is unknown, so that the answer takes as long as for a known one.
    private static readonly string Nobody = Hasher.HashPassword("", RandomNumberGenerator.GetHexString(32));

    private readonly SemaphoreSlim _oneAtATime = new(1);
    private readonly Dictionary<string, List<DateTimeOffset>> _failures = [];

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();

    public async Task<(SignInResult Result, string Name, string Session)> SignInAsync(string name, string password)
    {
        name = Normalize(name);
        if (name.Length > 64) return (SignInResult.Failed, "", "");
        await _oneAtATime.WaitAsync();
        try
        {
            var now = time.GetUtcNow();
            foreach (var (key, times) in _failures)
            {
                times.RemoveAll(t => t <= now - LockLength);
                if (times.Count == 0) _failures.Remove(key);
            }
            if (_failures.TryGetValue(name, out var recent) && recent.Count >= MaxFailures)
                return (SignInResult.LockedOut, "", "");

            using var db = database.Open();
            var stored = Query(db, "SELECT password FROM account WHERE name = $0", r => r.GetString(0), name).FirstOrDefault();
            var correct = Hasher.VerifyHashedPassword(name, stored ?? Nobody, password) != PasswordVerificationResult.Failed;
            if (stored is null || !correct)
            {
                if (!_failures.TryAdd(name, [now])) _failures[name].Add(now);
                return (SignInResult.Failed, "", "");
            }

            _failures.Remove(name);
            var session = RandomNumberGenerator.GetHexString(32);
            Execute(db, "DELETE FROM session WHERE expires <= $0", now.ToUnixTimeSeconds());
            Execute(db, "INSERT INTO session VALUES ($0, $1, $2)", session, name, (now + SessionLength).ToUnixTimeSeconds());
            return (SignInResult.Succeeded, name, session);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public bool IsOpen(string? session)
    {
        if (session is null) return false;
        using var db = database.Open();
        return Query(db, "SELECT 1 FROM session WHERE id = $0 AND expires > $1", r => true,
            session, time.GetUtcNow().ToUnixTimeSeconds()).Count > 0;
    }

    public void Close(string? session)
    {
        if (session is null) return;
        using var db = database.Open();
        Execute(db, "DELETE FROM session WHERE id = $0", session);
    }

    /// <summary>Adds a person or changes their password, and ends their sessions.</summary>
    public void Save(string name, string password)
    {
        var hash = Hasher.HashPassword(name, password);
        using var db = database.Open();
        using var transaction = db.BeginTransaction();
        Execute(db, "INSERT OR REPLACE INTO account VALUES ($0, $1)", name, hash);
        Execute(db, "DELETE FROM session WHERE name = $0", name);
        transaction.Commit();
    }

    public bool Remove(string name)
    {
        using var db = database.Open();
        using var transaction = db.BeginTransaction();
        var found = Execute(db, "DELETE FROM account WHERE name = $0", name) > 0;
        Execute(db, "DELETE FROM session WHERE name = $0", name);
        transaction.Commit();
        return found;
    }

    public IReadOnlyList<string> Names()
    {
        using var db = database.Open();
        return Query(db, "SELECT name FROM account ORDER BY name", r => r.GetString(0));
    }
}
