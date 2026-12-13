namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>Everything the writer needs to know.</summary>
public sealed record CpcOutputOptions
{
    public required string OutputFolder { get; init; }

    public CpcOutputLayout Layout { get; init; } = CpcOutputLayout.RomM;

    public CpcCopyMode Mode { get; init; } = CpcCopyMode.Copy;

    /// <summary>
    /// Write an <c>.m3u</c> beside a multi-file game so the emulator can change disks. Only meaningful in the
    /// RomM layout, which is the only one that puts the parts in a folder of their own.
    /// </summary>
    public bool WritePlaylist { get; init; } = true;

    public bool WriteManifest { get; init; }

    public bool WriteReport { get; init; }
}
