using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.Tests;

/// <summary>Builds the CPC shapes the writer tests need without touching the disk.</summary>
internal static class CpcFixtures
{
    public const string SourceRoot = @"C:\GameBase\Games";

    public static CpcLibraryFile File(string relativePath, long size = 100)
    {
        Assert.True(CpcFileNameParser.TryParse(relativePath, out CpcFileNameParts parts));
        return new CpcLibraryFile(parts, Path.Combine(SourceRoot, parts.RelativePath), size);
    }

    public static CpcGame Game(string name, string relativePath) => new()
    {
        Id = 1,
        Name = name,
        Filename = relativePath,
        Rating = 3,
    };

    /// <summary>A resolved game whose parts are the named files, ordered the way the index orders them.</summary>
    public static CpcGameSet Set(string name, params string[] relativePaths)
    {
        List<CpcLibraryFile> files = [.. relativePaths.Select(path => File(path))];

        CpcLibraryFile primary = files.First(file =>
            string.Equals(file.Parts.FileName, Path.GetFileName(relativePaths[0]), StringComparison.OrdinalIgnoreCase));

        return new CpcGameSet(Game(name, relativePaths[0]), primary, CpcGameSet.OrderParts(primary, files));
    }

    public static CpcOutputFile OutputFile(
        CpcGameSet set,
        CpcLibraryFile file,
        string destinationPath,
        CpcWriteOutcome outcome,
        string? error = null) =>
        new(set, file, destinationPath, outcome, error);

    public static CpcOutputFile OutputFile(
        CpcGameSet set,
        string destinationPath,
        CpcWriteOutcome outcome,
        string? error = null) =>
        new(set, set.Primary, destinationPath, outcome, error);

    public static CpcOutputResult Result(
        CpcOutputLayout layout,
        IReadOnlyList<CpcOutputSet> sets,
        IReadOnlyList<CpcOutputFile> files,
        IReadOnlyList<CpcSkippedGame>? skipped = null) => new()
        {
            OutputFolder = @"C:\Output",
            Layout = layout,
            Mode = CpcCopyMode.Copy,
            Sets = sets,
            Files = files,
            Skipped = skipped ?? [],
        };

    public static CpcOutputSet OutputSet(CpcGameSet set, string folderPath, string? playlistPath = null, bool renamed = false) =>
        new(set, folderPath, playlistPath, [folderPath], renamed);
}
