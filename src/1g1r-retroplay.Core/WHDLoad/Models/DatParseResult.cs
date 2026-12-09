namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// The archives read from a DAT plus any rom names that were not WHDLoad filenames.
/// </summary>
public sealed class DatParseResult
{
    public DatParseResult(IReadOnlyList<WHDLoadArchive> archives, IReadOnlyList<string> unparsedFileNames)
    {
        ArgumentNullException.ThrowIfNull(archives);
        ArgumentNullException.ThrowIfNull(unparsedFileNames);

        Archives = archives;
        UnparsedFileNames = unparsedFileNames;
    }

    public IReadOnlyList<WHDLoadArchive> Archives { get; }

    public IReadOnlyList<string> UnparsedFileNames { get; }
}
