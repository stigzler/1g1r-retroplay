using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Output;
using _1g1r_retroplay.Core.GamebaseST.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Selection;
using _1g1r_retroplay.Core.GamebaseST.Tags;

namespace _1g1r_retroplay.Core.Services;

/// <summary>
/// Scans a GamebaseST collection, picks one playable archive per Atari ST game and writes the result out.
/// </summary>
public interface IGamebaseStService
{
    GamebaseScanResult Scan(
        string gamesRoot,
        IProgress<GamebaseScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    GamebaseSelectionResult Select(
        IReadOnlyCollection<GamebaseEntry> entries,
        GamebaseSelectionCriteria criteria);

    /// <summary>Per-axis value counts for the priority editor, plus the tags nothing recognised.</summary>
    GamebaseTagStatistics BuildStatistics(IEnumerable<GamebaseEntry> entries);

    string BuildReportContent(
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null);

    void WriteReport(
        string path,
        GamebaseSelectionResult result,
        GamebaseSelectionCriteria criteria,
        string? sourceRoot = null);

    IReadOnlyList<GamebasePlannedFile> BuildOutputPlan(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options);

    GamebaseOutputResult WriteOutput(
        IEnumerable<GamebaseEntry> entries,
        GamebaseOutputOptions options,
        IProgress<GamebaseOutputProgress>? progress = null,
        CancellationToken cancellationToken = default);

    string BuildManifestContent(GamebaseOutputResult result);
}
