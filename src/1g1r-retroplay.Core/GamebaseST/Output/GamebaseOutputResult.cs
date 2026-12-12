using _1g1r_retroplay.Core.GamebaseST.Models;

namespace _1g1r_retroplay.Core.GamebaseST.Output;

/// <summary>What happened to one kept archive.</summary>
public enum GamebaseWriteOutcome
{
    /// <summary>The archive was written to the output folder.</summary>
    Written,

    /// <summary>The archive was already in the output folder with the same size, so it was left alone.</summary>
    AlreadyPresent,

    /// <summary>The archive could not be written. See <see cref="GamebaseOutputFile.Error"/>.</summary>
    Failed,
}

/// <summary>What was written for one kept archive.</summary>
public enum GamebaseOutputKind
{
    /// <summary>The archive itself was copied, moved or linked.</summary>
    Archive,

    /// <summary>A flat copy of the archive with an <c>.m3u</c> added as its last member.</summary>
    EmbeddedPlaylist,

    /// <summary>A folder of extracted disk images plus the <c>.m3u</c> that lists them.</summary>
    Playlist,
}

public sealed record GamebaseOutputFile(
    GamebaseEntry Entry,
    string DestinationPath,
    GamebaseWriteOutcome Outcome,
    GamebaseOutputKind Kind = GamebaseOutputKind.Archive,
    string? Error = null);

public sealed record GamebaseOutputProgress(int Processed, int Total, string CurrentFile);

public sealed class GamebaseOutputResult
{
    public required string OutputFolder { get; init; }

    public required GamebaseOutputMode Mode { get; init; }

    public required IReadOnlyList<GamebaseOutputFile> Files { get; init; }

    /// <summary>The manifest that was written, or null when the manifest was turned off.</summary>
    public string? ManifestPath { get; init; }

    public int WrittenCount => Files.Count(file => file.Outcome == GamebaseWriteOutcome.Written);

    public int AlreadyPresentCount => Files.Count(file => file.Outcome == GamebaseWriteOutcome.AlreadyPresent);

    public int FailedCount => Files.Count(file => file.Outcome == GamebaseWriteOutcome.Failed);

    public long BytesWritten { get; init; }
}
