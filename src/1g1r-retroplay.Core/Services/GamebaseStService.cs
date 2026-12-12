using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Output;
using _1g1r_retroplay.Core.GamebaseST.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Selection;
using _1g1r_retroplay.Core.GamebaseST.Tags;

namespace _1g1r_retroplay.Core.Services;

/// <inheritdoc />
public sealed class GamebaseStService : IGamebaseStService
{
    public GamebaseScanResult Scan(
        string gamesRoot,
        IProgress<GamebaseScanProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        GamebaseFolderScanner.Scan(gamesRoot, progress, cancellationToken);

    public GamebaseSelectionResult Select(
        IReadOnlyCollection<GamebaseEntry> entries,
        GamebaseSelectionCriteria criteria) =>
        GamebaseSelector.Select(entries, criteria);

    public GamebaseTagStatistics BuildStatistics(IEnumerable<GamebaseEntry> entries) =>
        GamebaseTagStatistics.Build(entries);

    public string BuildReportContent(
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null) =>
        GamebaseSelectionReportWriter.BuildContent(result, criteria, sourceRoot);

    public void WriteReport(
        string path,
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null) =>
        GamebaseSelectionReportWriter.Write(path, result, criteria, sourceRoot);

    public IReadOnlyList<GamebasePlannedFile> BuildOutputPlan(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options) =>
        GamebaseOutputWriter.BuildPlan(entries, options);

    public GamebaseOutputResult WriteOutput(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options,
        IProgress<GamebaseOutputProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        GamebaseOutputWriter.Write(entries, options, progress, cancellationToken);

    public string BuildManifestContent(GamebaseOutputResult result) =>
        GamebaseManifestWriter.BuildContent(result);
}
