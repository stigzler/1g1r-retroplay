// System.Data.OleDb is Windows-only and the Core project targets plain net10.0, so the platform analyser has to
// be silenced here rather than for the whole project. The app that consumes this is a Windows desktop app.
#pragma warning disable CA1416

using System.Data.OleDb;
using System.Globalization;

using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.GamebaseCPC.Database;

/// <summary>Raised when the GameBase database cannot be opened, with a message meant for the user.</summary>
public sealed class CpcDatabaseException : Exception
{
    public CpcDatabaseException(string message)
        : base(message)
    {
    }

    public CpcDatabaseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Reads the <c>Games</c> table of a GameBase CPC <c>.mdb</c>. That table is the authoritative list of games and
/// of the one file each of them runs from, so it replaces the DAT ranking the other two pipelines need.
/// </summary>
public static class CpcDatabaseReader
{
    /// <summary>
    /// ACE has to be tried newest first. Only the x64 build of a provider can be loaded by a 64-bit process, and
    /// the 16.0 engine shipped with 32-bit Office is registered in the 32-bit hive only, so 12.0 - which the
    /// Access Database Engine redistributable installs for both - is the realistic fallback.
    /// </summary>
    private static readonly string[] Providers =
    [
        "Microsoft.ACE.OLEDB.16.0",
        "Microsoft.ACE.OLEDB.12.0",
    ];

    /// <summary>Finds the <c>.mdb</c> in a GameBase CPC folder, or <see langword="null"/> when there is none.</summary>
    public static string? FindDatabase(string root)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            return null;
        }

        string[] candidates = Directory.GetFiles(root, "*.mdb", SearchOption.TopDirectoryOnly);
        if (candidates.Length == 0)
        {
            return null;
        }

        return candidates
            .OrderByDescending(path => Path.GetFileName(path).Contains("CPC", StringComparison.OrdinalIgnoreCase))
            .ThenBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .First();
    }

    public static IReadOnlyList<CpcGame> Read(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        if (!File.Exists(databasePath))
        {
            throw new CpcDatabaseException($"The GameBase database was not found at {databasePath}.");
        }

        Exception? lastError = null;

        foreach (string provider in Providers)
        {
            try
            {
                return ReadWith(provider, databasePath);
            }
            catch (InvalidOperationException error)
            {
                lastError = error;
            }
            catch (OleDbException error)
            {
                lastError = error;
            }
        }

        throw new CpcDatabaseException(
            "No 64-bit Access database engine could open the GameBase database. Install the Microsoft Access "
            + "Database Engine 2016 Redistributable (64-bit) from "
            + "https://www.microsoft.com/download/details.aspx?id=54920 and try again."
            + (lastError is null ? string.Empty : " The last error was: " + lastError.Message),
            lastError ?? new InvalidOperationException("No OLEDB provider responded."));
    }

    private static IReadOnlyList<CpcGame> ReadWith(string provider, string databasePath)
    {
        OleDbConnectionStringBuilder builder = new()
        {
            Provider = provider,
            DataSource = databasePath,
        };

        using OleDbConnection connection = new(builder.ConnectionString);
        connection.Open();

        using OleDbCommand command = new("SELECT * FROM [Games]", connection);
        using OleDbDataReader reader = command.ExecuteReader();

        List<CpcGame> games = [];

        while (reader.Read())
        {
            string name = ReadString(reader, "Name");
            string filename = ReadString(reader, "Filename");

            (IReadOnlyList<string> languages, bool cpcPlus) = CpcTitleNormalizer.ReadTags(name);

            games.Add(new CpcGame
            {
                Id = ReadInt(reader, "GA_Id"),
                Name = name,
                Filename = filename,
                FileToRun = ReadString(reader, "FileToRun"),
                Rating = ReadInt(reader, "Rating"),
                Classic = ReadBool(reader, "Classic"),
                Favourite = ReadBool(reader, "Fav"),
                Adult = ReadBool(reader, "Adult"),
                Playable = ReadBool(reader, "V_Playable"),
                Original = ReadBool(reader, "V_Original"),
                Gemus = ReadString(reader, "Gemus"),
                Comment = ReadString(reader, "Comment"),
                Languages = languages,
                IsCpcPlus = cpcPlus,
            });
        }

        return games;
    }

    private static object? ReadValue(OleDbDataReader reader, string column)
    {
        int ordinal;
        try
        {
            ordinal = reader.GetOrdinal(column);
        }
        catch (IndexOutOfRangeException)
        {
            return null;
        }

        object? value = reader.GetValue(ordinal);
        return value is DBNull ? null : value;
    }

    private static string ReadString(OleDbDataReader reader, string column) =>
        Convert.ToString(ReadValue(reader, column), CultureInfo.InvariantCulture)?.Trim() ?? string.Empty;

    private static int ReadInt(OleDbDataReader reader, string column)
    {
        object? value = ReadValue(reader, column);
        return value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static bool ReadBool(OleDbDataReader reader, string column)
    {
        object? value = ReadValue(reader, column);
        return value switch
        {
            null => false,
            bool flag => flag,
            _ => Convert.ToInt32(value, CultureInfo.InvariantCulture) != 0,
        };
    }
}
