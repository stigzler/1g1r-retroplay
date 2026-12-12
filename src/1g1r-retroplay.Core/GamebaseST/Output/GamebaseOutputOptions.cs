namespace _1g1r_retroplay.Core.GamebaseST.Output;

/// <summary>
/// How the kept archives get from the source collection into the output folder.
/// </summary>
public enum GamebaseOutputMode
{
    /// <summary>Write a new copy. The source is left alone. Works across volumes.</summary>
    Copy,

    /// <summary>Copy, then re-read both files and compare hashes. Safest, and the slowest.</summary>
    CopyAndVerify,

    /// <summary>Copy, verify, then delete the source. Only use when the source is disposable.</summary>
    Move,

    /// <summary>
    /// Create a hard link instead of copying. Instant and uses no extra space, but both paths must be on the
    /// same volume and deleting one keeps the data alive through the other.
    /// </summary>
    HardLink,
}

/// <summary>
/// What happens to a game whose archive holds more than one disk image.
/// </summary>
public enum GamebaseMultiDiskMode
{
    /// <summary>
    /// Copy the archive untouched. The output is a pure copy of the collection, but RetroArch takes only the
    /// first image out of a zip, so a multi-disk game stops at disk one.
    /// </summary>
    AsIs,

    /// <summary>
    /// Keep one flat zip per game and add an <c>.m3u</c> to it, so LaunchBox's "unzip ROMs before launching"
    /// extracts the playlist beside its disks. The playlist is added last so a front end that does not unzip
    /// still picks a disk image first and behaves exactly as it does today.
    /// </summary>
    EmbedPlaylist,

    /// <summary>
    /// Replace the archive with a folder of disk images plus an <c>.m3u</c> beside them. The only shape that
    /// works with no front end configuration at all, at the cost of the output no longer being a copy.
    /// </summary>
    Unpack,
}

/// <summary>
/// Where the 1G1R set goes and how it gets there.
/// </summary>
public sealed record GamebaseOutputOptions
{
    public required string OutputFolder { get; init; }

    /// <summary>
    /// Copy is the default because it is the only mode that works for everyone: a scratch SSD writing to a
    /// separate pool of hard drives is two volumes, so hard links are not an option there.
    /// </summary>
    public GamebaseOutputMode Mode { get; init; } = GamebaseOutputMode.Copy;

    /// <summary>
    /// Recreate the HD/ST/STX folder structure under the output folder. Off by default: a rom library manager
    /// such as Romm expects one flat folder of archives, and a tier folder only says where a file came from.
    /// </summary>
    public bool PreserveTierFolders { get; init; }

    /// <summary>
    /// Write a CSV manifest of what was produced, so a later run can be diffed against it. Off by default
    /// because the manifest lands inside the rom folder, where a library manager would try to import it.
    /// </summary>
    public bool WriteManifest { get; init; }

    /// <summary>
    /// How a multi-disk archive is written. 632 of the 3,334 archives in v3.1d hold more than one disk image.
    /// </summary>
    /// <remarks>
    /// <see cref="GamebaseMultiDiskMode.EmbedPlaylist"/> is the default because it keeps one flat zip per game,
    /// which is what a rom library manager such as Romm expects, and it is harmless when nobody unzips: the
    /// playlist is the last member, so a direct load still finds a disk image first.
    /// </remarks>
    public GamebaseMultiDiskMode MultiDiskMode { get; init; } = GamebaseMultiDiskMode.EmbedPlaylist;

    /// <summary>Overwrite files that are already there instead of treating them as done.</summary>
    public bool Overwrite { get; init; }
}
