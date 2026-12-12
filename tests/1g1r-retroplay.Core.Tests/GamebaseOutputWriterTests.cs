using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Output;
using _1g1r_retroplay.Core.GamebaseST.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class GamebaseOutputWriterTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "gbst-output-" + Guid.NewGuid().ToString("N"));

    public GamebaseOutputWriterTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void BuildPlan_keeps_the_tier_folder_when_the_user_opts_in()
    {
        string output = Path.Combine(root, "out");

        IReadOnlyList<GamebasePlannedFile> plan = GamebaseOutputWriter.BuildPlan(
            [
                GamebaseSelectorTests.Entry("Goldrunner (Pasti Original).zip", GamebaseTier.Stx),
                GamebaseSelectorTests.Entry("Goldrunner.zip", GamebaseTier.Standard),
            ],
            new GamebaseOutputOptions { OutputFolder = output, PreserveTierFolders = true });

        Assert.Equal(2, plan.Count);
        Assert.All(plan, file => Assert.False(file.RenamedForCollision));
        Assert.Contains(plan, file => file.DestinationPath == Path.Combine(output, "ST", "Goldrunner.zip"));
        Assert.Contains(plan, file => file.DestinationPath == Path.Combine(output, "STX", "Goldrunner (Pasti Original).zip"));
    }

    [Fact]
    public void BuildPlan_is_flat_by_default()
    {
        string output = Path.Combine(root, "out");

        IReadOnlyList<GamebasePlannedFile> plan = GamebaseOutputWriter.BuildPlan(
            [
                GamebaseSelectorTests.Entry("Goldrunner (Pasti Original).zip", GamebaseTier.Stx),
                GamebaseSelectorTests.Entry("Goldrunner.zip", GamebaseTier.Standard),
            ],
            new GamebaseOutputOptions { OutputFolder = output });

        Assert.Equal(2, plan.Count);
        Assert.All(
            plan,
            file => Assert.Equal(output, Path.GetDirectoryName(file.DestinationPath)));
    }

    [Fact]
    public void BuildPlan_flattens_when_tier_folders_are_turned_off()
    {
        string output = Path.Combine(root, "out");

        IReadOnlyList<GamebasePlannedFile> plan = GamebaseOutputWriter.BuildPlan(
            [GamebaseSelectorTests.Entry("Goldrunner.zip", GamebaseTier.Standard)],
            new GamebaseOutputOptions { OutputFolder = output, PreserveTierFolders = false });

        Assert.Equal(Path.Combine(output, "Goldrunner.zip"), Assert.Single(plan).DestinationPath);
    }

    [Fact]
    public void BuildPlan_numbers_a_filename_collision_inside_one_tier()
    {
        string output = Path.Combine(root, "out");

        // The same archive name can live in two different source sub-folders of one tier.
        IReadOnlyList<GamebasePlannedFile> plan = GamebaseOutputWriter.BuildPlan(
            [
                GamebaseSelectorTests.Entry("Legend.zip"),
                GamebaseSelectorTests.Entry("Legend.zip"),
            ],
            new GamebaseOutputOptions { OutputFolder = output });

        Assert.Equal(2, plan.Count);
        Assert.Equal(2, plan.Select(file => file.DestinationPath).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(plan, file => file.RenamedForCollision);
        Assert.Contains(plan, file => file.DestinationPath.EndsWith("Legend (2).zip", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Write_copies_every_kept_archive_and_leaves_the_source_alone()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output });

        Assert.Equal(1, result.WrittenCount);
        Assert.Equal(0, result.FailedCount);
        Assert.True(File.Exists(entry.FullPath));
        Assert.Equal(
            "goldrunner",
            File.ReadAllText(Path.Combine(output, "Goldrunner.zip")));
    }

    [Fact]
    public void Write_is_a_no_op_the_second_time_round()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");
        GamebaseOutputOptions options = new() { OutputFolder = output };

        GamebaseOutputWriter.Write([entry], options);
        GamebaseOutputResult second = GamebaseOutputWriter.Write([entry], options);

        Assert.Equal(0, second.WrittenCount);
        Assert.Equal(1, second.AlreadyPresentCount);
        Assert.Equal(0, second.FailedCount);
    }

    [Fact]
    public void Write_rewrites_when_the_existing_file_is_a_different_size()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");
        GamebaseOutputOptions options = new() { OutputFolder = output };

        GamebaseOutputWriter.Write([entry], options);
        File.WriteAllText(Path.Combine(output, "Goldrunner.zip"), "stale");

        GamebaseOutputResult second = GamebaseOutputWriter.Write([entry], options);

        Assert.Equal(1, second.WrittenCount);
        Assert.Equal("goldrunner", File.ReadAllText(Path.Combine(output, "Goldrunner.zip")));
    }

    [Fact]
    public void Write_move_deletes_the_source_only_after_the_copy_is_verified()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, Mode = GamebaseOutputMode.Move });

        Assert.Equal(1, result.WrittenCount);
        Assert.False(File.Exists(entry.FullPath));
        Assert.Equal("goldrunner", File.ReadAllText(Path.Combine(output, "Goldrunner.zip")));
    }

    [Fact]
    public void Write_copy_and_verify_produces_the_same_bytes()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, Mode = GamebaseOutputMode.CopyAndVerify });

        Assert.Equal(1, result.WrittenCount);
        Assert.True(File.Exists(entry.FullPath));
        Assert.Equal("goldrunner", File.ReadAllText(Path.Combine(output, "Goldrunner.zip")));
    }

    [Fact]
    public void Write_reports_a_missing_source_as_failed_without_stopping_the_run()
    {
        GamebaseEntry missing = GamebaseSelectorTests.Entry("Missing.zip");
        GamebaseEntry present = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [missing, present],
            new GamebaseOutputOptions { OutputFolder = output });

        Assert.Equal(1, result.WrittenCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Contains(result.Files, file => file.Outcome == GamebaseWriteOutcome.Failed && file.Error!.Contains("missing", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Write_emits_a_manifest_when_asked()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, WriteManifest = true });

        Assert.NotNull(result.ManifestPath);
        Assert.True(File.Exists(result.ManifestPath));

        string manifest = File.ReadAllText(result.ManifestPath);
        Assert.Contains("Tier,FileName,OutputPath,Disks,Size,Kind,Outcome", manifest, StringComparison.Ordinal);
        Assert.Contains("ST,Goldrunner.zip,", manifest, StringComparison.Ordinal);
        Assert.Contains("Archive,Written", manifest, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_writes_no_manifest_by_default()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output });

        Assert.Null(result.ManifestPath);
        Assert.False(File.Exists(Path.Combine(output, GamebaseOutputWriter.ManifestFileName)));
    }

    [Fact]
    public void Write_can_skip_the_manifest()
    {
        GamebaseEntry entry = CreateSource("ST", "Goldrunner.zip", "goldrunner");
        string output = Path.Combine(root, "out");

        GamebaseOutputResult result = GamebaseOutputWriter.Write(
            [entry],
            new GamebaseOutputOptions { OutputFolder = output, WriteManifest = false });

        Assert.Null(result.ManifestPath);
        Assert.False(File.Exists(Path.Combine(output, GamebaseOutputWriter.ManifestFileName)));
    }

    [Fact]
    public void Manifest_quotes_a_path_that_contains_a_comma()
    {
        GamebaseEntry entry = GamebaseSelectorTests.Entry("Hunt for Red October, The (1987)(Argus Press)[cr Automation].zip");

        GamebaseOutputResult result = new()
        {
            OutputFolder = root,
            Mode = GamebaseOutputMode.Copy,
            Files = [new GamebaseOutputFile(entry, Path.Combine(root, entry.FileName), GamebaseWriteOutcome.Written)],
        };

        string manifest = GamebaseManifestWriter.BuildContent(result);

        Assert.Contains("\"Hunt for Red October, The (1987)(Argus Press)[cr Automation].zip\"", manifest, StringComparison.Ordinal);
    }

    private GamebaseEntry CreateSource(string tier, string fileName, string content)
    {
        string folder = Path.Combine(root, "src", tier);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        File.WriteAllText(path, content);

        Assert.True(GamebaseFileNameParser.TryParse(fileName, out GamebaseFileNameParts? parts));
        Assert.NotNull(parts);

        return new GamebaseEntry(parts, path, tier, 1, new FileInfo(path).Length);
    }
}
