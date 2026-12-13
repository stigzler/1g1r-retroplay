using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>What happened to one file.</summary>
public enum CpcWriteOutcome
{
    Written = 0,

    /// <summary>Already in the output folder with the same size, so the run left it alone.</summary>
    AlreadyPresent,

    Failed,
}

/// <summary>One source file and the path it will be written to.</summary>
public sealed record CpcPlannedFile(CpcGameSet Set, CpcLibraryFile Source, string DestinationPath);

/// <summary>A whole game and every path it produces.</summary>
public sealed record CpcPlannedSet(
    CpcGameSet Set,
    string FolderPath,
    string? PlaylistPath,
    IReadOnlyList<CpcPlannedFile> Files);

/// <summary>The outcome of writing one file.</summary>
public sealed record CpcOutputFile(
    CpcGameSet Set,
    CpcLibraryFile Source,
    string DestinationPath,
    CpcWriteOutcome Outcome,
    string? Error = null);

/// <summary>The outcome of writing one game.</summary>
public sealed record CpcOutputSet(
    CpcGameSet Set,
    string FolderPath,
    string? PlaylistPath,
    IReadOnlyList<string> DestinationPaths,
    bool RenamedForCollision = false);

/// <summary>Progress for the busy panel.</summary>
public sealed record CpcOutputProgress(int Done, int Total, string CurrentFileName);

/// <summary>Everything one run produced.</summary>
public sealed record CpcOutputResult
{
    public required string OutputFolder { get; init; }

    public required CpcOutputLayout Layout { get; init; }

    public required CpcCopyMode Mode { get; init; }

    public IReadOnlyList<CpcOutputFile> Files { get; init; } = [];

    public IReadOnlyList<CpcOutputSet> Sets { get; init; } = [];

    /// <summary>Rows that produced nothing, carried through so the report can name them.</summary>
    public IReadOnlyList<CpcSkippedGame> Skipped { get; init; } = [];

    public string? ManifestPath { get; init; }

    public string? ReportPath { get; init; }

    public int WrittenCount => Files.Count(file => file.Outcome == CpcWriteOutcome.Written);

    public int AlreadyPresentCount => Files.Count(file => file.Outcome == CpcWriteOutcome.AlreadyPresent);

    public int FailedCount => Files.Count(file => file.Outcome == CpcWriteOutcome.Failed);

    public int PlaylistCount => Sets.Count(set => set.PlaylistPath is not null);

    public int MultiFileGameCount => Sets.Count(set => set.Set.IsMultiFile);
}
