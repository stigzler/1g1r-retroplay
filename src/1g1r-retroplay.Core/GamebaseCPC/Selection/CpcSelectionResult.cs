using _1g1r_retroplay.Core.GamebaseCPC.Models;

namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>A database row that produced no files, with the reason, so the report can name it.</summary>
public sealed record CpcSkippedGame(CpcGame Game, string Reason);

/// <summary>What one selection pass decided.</summary>
public sealed class CpcSelectionResult
{
    public CpcSelectionResult(IReadOnlyList<CpcGameSet> selected, IReadOnlyList<CpcSkippedGame> skipped)
    {
        Selected = selected;
        Skipped = skipped;
    }

    public IReadOnlyList<CpcGameSet> Selected { get; }

    public IReadOnlyList<CpcSkippedGame> Skipped { get; }

    public int MultiFileCount => Selected.Count(set => set.IsMultiFile);

    public int SingleFileCount => Selected.Count(set => !set.IsMultiFile);

    public int FileCount => Selected.Sum(set => set.Files.Count);

    public long TotalBytes => Selected.Sum(set => set.TotalSize);

    /// <summary>Rows dropped because a better row of the same title had already won.</summary>
    public int DeduplicatedCount { get; init; }
}
