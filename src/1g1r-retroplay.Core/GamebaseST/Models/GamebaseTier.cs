namespace _1g1r_retroplay.Core.GamebaseST.Models;

/// <summary>
/// The three folders a GamebaseST collection is split into.
/// </summary>
/// <remarks>
/// The folder is authoritative, not the filename: a handful of archives sit in a folder other than the
/// one their name suggests, and <c>(HD)</c> is only a hint that the archive came from the hard-disk tier.
/// </remarks>
public static class GamebaseTier
{
    /// <summary>Plain <c>.st</c>/<c>.msa</c> floppy images, the bulk of the collection.</summary>
    public const string Standard = "ST";

    /// <summary>Pasti/STX images that keep the original copy protection.</summary>
    public const string Stx = "STX";

    /// <summary>Hard-disk adapted installs shipped as a boot floppy plus a nested hard-disk archive.</summary>
    public const string HardDisk = "HD";

    public static IReadOnlyList<string> All { get; } = [Standard, Stx, HardDisk];

    public static string? FromFolderName(string? folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName))
        {
            return null;
        }

        string trimmed = folderName.Trim();
        foreach (string tier in All)
        {
            if (string.Equals(tier, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return tier;
            }
        }

        return null;
    }
}
