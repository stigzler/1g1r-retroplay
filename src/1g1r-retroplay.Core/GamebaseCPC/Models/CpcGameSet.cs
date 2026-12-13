namespace _1g1r_retroplay.Core.GamebaseCPC.Models;

/// <summary>
/// One database row resolved to the files it needs: the file the row names, plus every other part of the same
/// game, extension and media family.
/// </summary>
public sealed record CpcGameSet(
    CpcGame Game,
    CpcLibraryFile Primary,
    IReadOnlyList<CpcLibraryFile> Files)
{
    public bool IsMultiFile => Files.Count > 1;

    public string MediaKind => Primary.Parts.Family.ToString();

    public long TotalSize => Files.Sum(file => file.Size);

    /// <summary>
    /// Puts the parts in the order an emulator should load them: everything carrying the qualifier of the file the
    /// database names first, then any other qualifier alphabetically, each family by role, disk number and side.
    /// </summary>
    /// <remarks>
    /// The qualifier has to lead the ordering. <c>ADI Francais 5eme (F)</c> numbers both of its families 1A and 1B,
    /// so ordering by number alone would interleave them into
    /// <c>Application 1A, Environnement 1A, Application 1B, Environnement 1B</c> - a playlist that asks for the
    /// wrong disk. Leading with the qualifier of the disk the database names keeps that disk first and the rest of
    /// its family behind it.
    /// </remarks>
    public static IReadOnlyList<CpcLibraryFile> OrderParts(
        CpcLibraryFile primary,
        IReadOnlyList<CpcLibraryFile> files)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count <= 1)
        {
            return files;
        }

        return
        [
            .. files
                .OrderBy(file => SameFamily(file, primary) ? 0 : 1)
                .ThenBy(file => file.Parts.Qualifier ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(file => file.Parts, Comparer<CpcFileNameParts>.Default),
        ];
    }

    private static bool SameFamily(CpcLibraryFile file, CpcLibraryFile primary) =>
        string.Equals(file.Parts.Qualifier ?? string.Empty, primary.Parts.Qualifier ?? string.Empty, StringComparison.OrdinalIgnoreCase);
}
