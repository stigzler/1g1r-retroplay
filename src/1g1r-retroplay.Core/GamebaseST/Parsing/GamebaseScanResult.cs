using _1g1r_retroplay.Core.GamebaseST.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Parsing;

public sealed record GamebaseScanProgress(int Processed, int Total, string CurrentFile);

public sealed record GamebaseSkippedFile(string FileName, string Reason);

public sealed class GamebaseScanResult
{
    public required IReadOnlyList<GamebaseEntry> Entries { get; init; }

    public required IReadOnlyList<GamebaseSkippedFile> Skipped { get; init; }

    /// <summary>Tier folders that were not present under the chosen root.</summary>
    public required IReadOnlyList<string> MissingTiers { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
