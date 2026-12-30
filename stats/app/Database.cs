using Microsoft.Data.Sqlite;

namespace Jack.Stats;

/// <summary>Opens the SQLite file that holds the statistics and accounts.</summary>
public sealed class Database
{
    private readonly string _connection;

    public Database(string folder)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "stats.db") }.ToString();
        using var db = Open();
        Execute(db, """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS activity (
              month TEXT, reader TEXT, seconds INTEGER NOT NULL, PRIMARY KEY (month, reader)) WITHOUT ROWID;
            CREATE INDEX IF NOT EXISTS activity_reader ON activity (reader);
            CREATE TABLE IF NOT EXISTS completed (
              reader TEXT, chapter INTEGER, month TEXT NOT NULL, PRIMARY KEY (reader, chapter)) WITHOUT ROWID;
            CREATE TABLE IF NOT EXISTS finished (reader TEXT PRIMARY KEY, month TEXT NOT NULL) WITHOUT ROWID;
            CREATE TABLE IF NOT EXISTS account (name TEXT PRIMARY KEY, password TEXT NOT NULL) WITHOUT ROWID;
            CREATE TABLE IF NOT EXISTS session (
              id TEXT PRIMARY KEY, name TEXT NOT NULL, expires INTEGER NOT NULL) WITHOUT ROWID;
            """);
    }

    public SqliteConnection Open()
    {
        var db = new SqliteConnection(_connection);
        db.Open();
        return db;
    }

    /// <summary>Runs a statement. Its parameters are $0, $1, and so on.</summary>
    public static int Execute(SqliteConnection db, string sql, params object[] values)
    {
        using var command = Command(db, sql, values);
        return command.ExecuteNonQuery();
    }

    public static List<T> Query<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> read, params object[] values)
    {
        using var command = Command(db, sql, values);
        using var rows = command.ExecuteReader();
        var list = new List<T>();
        while (rows.Read()) list.Add(read(rows));
        return list;
    }

    private static SqliteCommand Command(SqliteConnection db, string sql, object[] values)
    {
        var command = db.CreateCommand();  // joins the connection's open transaction, if any
        command.CommandText = sql;
        for (var i = 0; i < values.Length; i++) command.Parameters.AddWithValue("$" + i, values[i]);
        return command;
    }
}
