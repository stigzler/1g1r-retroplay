using _1g1r_retroplay.Core.GamebaseCPC;
using _1g1r_retroplay.Core.GamebaseCPC.Database;
using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.Services;

/// <inheritdoc />
public sealed class GamebaseCpcService : IGamebaseCpcService
{
    private const string GamesFolderName = "Games";

    public string? FindDatabase(string root) => CpcDatabaseReader.FindDatabase(root);

    public CpcCollection Scan(
        string root,
        IProgress<CpcScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);

        string? databasePath = CpcDatabaseReader.FindDatabase(root)
            ?? throw new CpcDatabaseException(
                $"No GameBase CPC database was found in {root}. Point at the folder that holds "
                + "'Amstrad CPC.mdb' and the Games folder.");

        IReadOnlyList<CpcGame> games = CpcDatabaseReader.Read(databasePath);

        string gamesRoot = Path.Combine(root, GamesFolderName);
        if (!Directory.Exists(gamesRoot))
        {
            gamesRoot = root;
        }

        CpcLibraryIndex index = CpcLibraryIndex.Build(gamesRoot, progress, cancellationToken);

        CpcCollection collection = new(root, databasePath, games, index, CpcTagStatistics.Build(games))
        {
            UnreferencedFileCount = CountUnreferenced(games, index),
        };

        return collection;
    }

    public CpcSelectionResult Select(CpcCollection collection, CpcSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(collection);

        return CpcSelector.Select(collection.Games, collection.Index, criteria);
    }

    public CpcTagStatistics BuildStatistics(IEnumerable<CpcGame> games) => CpcTagStatistics.Build(games);

    public IReadOnlyList<CpcPlannedSet> BuildOutputPlan(IEnumerable<CpcGameSet> sets, CpcOutputOptions options) =>
        CpcOutputWriter.BuildPlan(sets, options);

    public CpcOutputResult WriteOutput(
        IEnumerable<CpcGameSet> sets,
        CpcOutputOptions options,
        IReadOnlyList<CpcSkippedGame>? skipped = null,
        IProgress<CpcOutputProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        CpcOutputWriter.Write(sets, options, skipped, progress, cancellationToken);

    public string BuildReportContent(CpcOutputResult result) => CpcReportWriter.BuildContent(result);

    public void WriteReport(string path, CpcOutputResult result) => CpcReportWriter.Write(path, result);

    public string BuildManifestContent(CpcOutputResult result) => CpcManifestWriter.BuildContent(result);

    private static int CountUnreferenced(IReadOnlyList<CpcGame> games, CpcLibraryIndex index)
    {
        HashSet<string> reached = new(StringComparer.OrdinalIgnoreCase);

        foreach (CpcGame game in games)
        {
            CpcGameSet? set = index.Resolve(game);
            if (set is null)
            {
                continue;
            }

            foreach (CpcLibraryFile file in set.Files)
            {
                reached.Add(file.FullPath);
            }
        }

        return index.Files.Count(file => !reached.Contains(file.FullPath));
    }
}
