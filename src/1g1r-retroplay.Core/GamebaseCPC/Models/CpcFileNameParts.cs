namespace _1g1r_retroplay.Core.GamebaseCPC.Models;

/// <summary>
/// A GameBase CPC file name taken apart: the game it belongs to, the part of that game it holds, and the
/// qualifier and note GameBase sometimes puts around the part token.
/// </summary>
/// <remarks>
/// <c>A\ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk</c> gives
/// <see cref="BaseName"/> <c>ADI Anglais 3eme (E,F)</c>, <see cref="Qualifier"/> <c>Environnement</c> and a
/// <c>Disk</c> part numbered 1 on side A.
/// </remarks>
public sealed record CpcFileNameParts(
    string Folder,
    string FileName,
    string Extension,
    string BaseName,
    string? Qualifier,
    string? PartKeyword,
    int? PartNumber,
    char? PartSide,
    string PartTail,
    string? Note,
    CpcMediaFamily Family,
    int RoleRank) : IComparable<CpcFileNameParts>
{
    /// <summary>Path relative to the <c>Games</c> folder, as the database stores it.</summary>
    public string RelativePath => Folder.Length == 0 ? FileName : Folder + "\\" + FileName;

    public string Stem => Path.GetFileNameWithoutExtension(FileName);

    public bool IsMultiPart => Family != CpcMediaFamily.None;

    /// <summary>
    /// Files that share this key are the parts of one game. Case is ignored because the collection is not
    /// consistent about it (<c>Amstrad BASIC</c> and <c>Amstrad Basic</c> both appear).
    /// </summary>
    public string GroupKey => string.Concat(
        Family.ToString(),
        "|",
        Extension,
        "|",
        BaseName.ToUpperInvariant());

    /// <summary>The human-readable part, used by the report and the playlist.</summary>
    public string PartLabel => IsMultiPart
        ? Qualifier is null ? PartTokenText() : Qualifier + " - " + PartTokenText()
        : string.Empty;

    /// <summary>
    /// Play order. Role-named parts come first in role order, then numbered parts by number and side, so a
    /// playlist reads <c>Boot Disk</c>, <c>Game Disk 1A</c>, <c>Game Disk 1B</c>.
    /// </summary>
    public int CompareTo(CpcFileNameParts? other)
    {
        if (other is null)
        {
            return 1;
        }

        int result = RoleRank.CompareTo(other.RoleRank);
        if (result != 0)
        {
            return result;
        }

        result = (PartNumber ?? 0).CompareTo(other.PartNumber ?? 0);
        if (result != 0)
        {
            return result;
        }

        result = (PartSide ?? '\0').CompareTo(other.PartSide ?? '\0');
        if (result != 0)
        {
            return result;
        }

        result = string.Compare(PartTail, other.PartTail, StringComparison.OrdinalIgnoreCase);
        if (result != 0)
        {
            return result;
        }

        return string.Compare(FileName, other.FileName, StringComparison.OrdinalIgnoreCase);
    }

    private string PartTokenText()
    {
        string text = PartKeyword ?? string.Empty;
        if (PartNumber.HasValue)
        {
            text += " " + PartNumber.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (PartSide.HasValue)
        {
            text += PartNumber.HasValue ? PartSide.Value.ToString() : " " + PartSide.Value;
        }

        if (PartTail.Length > 0)
        {
            text += PartTail;
        }

        return text;
    }
}
