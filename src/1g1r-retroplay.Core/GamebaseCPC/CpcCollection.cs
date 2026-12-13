using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.GamebaseCPC;

/// <summary>
/// One GameBase CPC install, read once: the database rows, the files under <c>Games</c>, and the counts the
/// selection panel needs.
/// </summary>
public sealed class CpcCollection
{
    public CpcCollection(
        string root,
        string databasePath,
        IReadOnlyList<CpcGame> games,
        CpcLibraryIndex index,
        CpcTagStatistics statistics)
    {
        Root = root;
        DatabasePath = databasePath;
        Games = games;
        Index = index;
        Statistics = statistics;
    }

    public string Root { get; }

    public string DatabasePath { get; }

    public IReadOnlyList<CpcGame> Games { get; }

    public CpcLibraryIndex Index { get; }

    public CpcTagStatistics Statistics { get; }

    public int GamesWithFile => Games.Count(game => game.HasFile);

    /// <summary>Files in the collection that no database row reaches, directly or as part of a set.</summary>
    public int UnreferencedFileCount { get; init; }

    public static CpcCollection Empty(string root = "", string databasePath = "") =>
        new(root, databasePath, [], CpcLibraryIndex.Build(string.Empty), CpcTagStatistics.Build([]));
}
