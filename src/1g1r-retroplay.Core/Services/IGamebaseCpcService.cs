using _1g1r_retroplay.Core.GamebaseCPC;
using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.Services;

/// <summary>
/// Reads a GameBase CPC install, resolves each database row to the files it needs and writes the result out.
/// </summary>
/// <remarks>
/// Unlike the Amiga and Atari ST pipelines there is no ranking step: the GameBase <c>Games</c> table names the
/// file each game runs from, and the job is to copy that file and the other parts of its set. Selection only
/// ever decides which row wins, never which files a row needs.
/// </remarks>
public interface IGamebaseCpcService
{
    /// <summary>Finds the <c>.mdb</c> in a GameBase CPC folder.</summary>
    string? FindDatabase(string root);

    /// <summary>Reads the database and indexes the files under <c>Games</c>.</summary>
    CpcCollection Scan(
        string root,
        IProgress<CpcScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    CpcSelectionResult Select(CpcCollection collection, CpcSelectionCriteria criteria);

    CpcTagStatistics BuildStatistics(IEnumerable<CpcGame> games);

    IReadOnlyList<CpcPlannedSet> BuildOutputPlan(IEnumerable<CpcGameSet> sets, CpcOutputOptions options);

    CpcOutputResult WriteOutput(
        IEnumerable<CpcGameSet> sets,
        CpcOutputOptions options,
        IReadOnlyList<CpcSkippedGame>? skipped = null,
        IProgress<CpcOutputProgress>? progress = null,
        CancellationToken cancellationToken = default);

    string BuildReportContent(CpcOutputResult result);

    void WriteReport(string path, CpcOutputResult result);

    string BuildManifestContent(CpcOutputResult result);
}
