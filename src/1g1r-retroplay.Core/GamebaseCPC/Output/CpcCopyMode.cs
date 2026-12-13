namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>How a file reaches the output folder.</summary>
public enum CpcCopyMode
{
    Copy = 0,

    /// <summary>Copy, then compare SHA-256 hashes before the file counts as done.</summary>
    CopyAndVerify,

    /// <summary>Copy, verify, then delete the source, so a failed copy can never destroy the collection.</summary>
    Move,

    /// <summary>An NTFS hard link: instant and space-free, but only within one volume.</summary>
    HardLink,
}
