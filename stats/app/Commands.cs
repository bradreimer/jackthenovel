using System.Text;
using System.Text.RegularExpressions;

namespace Jack.Stats;

/// <summary>Commands to run on the server, such as adding someone who can sign in.</summary>
public static class Commands
{
    public static int Run(string folder, string[] args)
    {
        var database = new Database(folder);
        var accounts = new Accounts(database, TimeProvider.System);
        switch (args)
        {
            case ["add-user", var given]:
                var name = Accounts.Normalize(given);
                if (!Regex.IsMatch(name, @"\A[a-z0-9._@+-]{1,64}\z"))
                    return Fail("Use 1 to 64 letters, numbers, or . _ @ + - for the name, with no spaces.");
                var password = Ask($"Password for {name} (at least {Accounts.MinPassword} characters): ");
                if (password.Length < Accounts.MinPassword)
                    return Fail($"The password needs at least {Accounts.MinPassword} characters. Nothing changed.");
                if (Ask("Type it again: ") != password) return Fail("The passwords don't match. Nothing changed.");
                accounts.Save(name, password);
                Console.WriteLine($"{name} can now sign in.");
                return 0;

            case ["remove-user", var given]:
                if (!accounts.Remove(Accounts.Normalize(given))) return Fail($"There is no user named {given}.");
                Console.WriteLine($"Removed {given}.");
                return 0;

            case ["list-users"]:
                foreach (var user in accounts.Names()) Console.WriteLine(user);
                return 0;

            case ["backup"]:
                var copy = Path.Combine(folder, "backup.db");
                File.Delete(copy);
                using (var db = database.Open()) Database.Execute(db, "VACUUM INTO $0", copy);
                Console.WriteLine($"Saved a copy to {copy}.");
                return 0;

            default:
                return Fail("Commands: add-user NAME, remove-user NAME, list-users, backup");
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    // Reads a line without showing it on the screen.
    private static string Ask(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var text = new StringBuilder();
        while (Console.ReadKey(intercept: true) is { Key: not ConsoleKey.Enter } key)
        {
            if (key.Key == ConsoleKey.Backspace) text.Length = Math.Max(0, text.Length - 1);
            else if (!char.IsControl(key.KeyChar)) text.Append(key.KeyChar);
        }
        Console.WriteLine();
        return text.ToString();
    }
}
