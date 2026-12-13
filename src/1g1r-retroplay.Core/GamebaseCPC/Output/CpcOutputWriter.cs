using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Output;

namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>
/// Copies a selected CPC set into an output folder in one of the three layouts.
/// </summary>
/// <remarks>
/// The plan is built separately from the write so the UI can show exactly what will happen first. A destination
/// that already holds a file of the same size is treated as done, which makes a second run a no-op. Two rows that
/// want the same destination get a <c>(2)</c> suffix rather than one of them being lost.
/// </remarks>
public static class CpcOutputWriter
{
    public const string ManifestFileName = "gamebasecpc-manifest.csv";

    public const string ReportFileName = "gamebasecpc report.txt";

    public static IReadOnlyList<CpcPlannedSet> BuildPlan(
        IEnumerable<CpcGameSet> sets,
        CpcOutputOptions options)
    {
        ArgumentNullException.ThrowIfNull(sets);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.OutputFolder);

        string output = Path.GetFullPath(options.OutputFolder);
        HashSet<string> usedPaths = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> usedFolders = new(StringComparer.OrdinalIgnoreCase);
        List<CpcPlannedSet> plan = [];

        foreach (CpcGameSet set in sets.OrderBy(set => set.Game.Name, StringComparer.OrdinalIgnoreCase))
        {
            string? fixedFolder = null;
            if (options.Layout == CpcOutputLayout.RomM && set.IsMultiFile)
            {
                fixedFolder = UniqueFolder(output, CpcFileNameSanitizer.Sanitize(set.Game.Name), usedFolders);
            }
            else if (options.Layout != CpcOutputLayout.GameBase)
            {
                fixedFolder = output;
            }

            List<CpcPlannedFile> files = [];
            bool renamed = false;

            foreach (CpcLibraryFile file in set.Files)
            {
                string folder = fixedFolder
                    ?? Path.Combine(output, CpcFileNameSanitizer.Sanitize(file.Parts.Folder));

                string destination = UniquePath(folder, file.Parts.FileName, usedPaths);
                renamed |= !string.Equals(
                    Path.GetFileName(destination),
                    file.Parts.FileName,
                    StringComparison.OrdinalIgnoreCase);

                files.Add(new CpcPlannedFile(set, file, destination));
            }

            string folderPath = files.Count > 0
                ? Path.GetDirectoryName(files[0].DestinationPath) ?? output
                : fixedFolder ?? output;

            string? playlist = options.Layout == CpcOutputLayout.RomM && options.WritePlaylist && set.IsMultiFile
                ? Path.Combine(folderPath, Path.GetFileName(folderPath) + ".m3u")
                : null;

            plan.Add(new CpcPlannedSet(set, folderPath, playlist, files));
        }

        return plan;
    }

    public static CpcOutputResult Write(
        IEnumerable<CpcGameSet> sets,
        CpcOutputOptions options,
        IReadOnlyList<Selection.CpcSkippedGame>? skipped = null,
        IProgress<CpcOutputProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CpcPlannedSet> plan = BuildPlan(sets, options);

        List<CpcOutputFile> files = [];
        List<CpcOutputSet> writtenSets = [];
        int total = plan.Sum(planned => planned.Files.Count);
        int done = 0;

        foreach (CpcPlannedSet planned in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();

            List<string> destinations = [];
            bool renamed = false;

            foreach (CpcPlannedFile file in planned.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                CpcOutputFile outcome = Transfer(file, options);
                files.Add(outcome);
                destinations.Add(outcome.DestinationPath);
                renamed |= !string.Equals(
                    Path.GetFileName(outcome.DestinationPath),
                    file.Source.Parts.FileName,
                    StringComparison.OrdinalIgnoreCase);

                done++;
                progress?.Report(new CpcOutputProgress(done, total, file.Source.Parts.FileName));
            }

            string? playlistPath = null;
            if (planned.PlaylistPath is not null && destinations.Count > 1)
            {
                try
                {
                    CpcPlaylistWriter.Write(planned.PlaylistPath, destinations);
                    playlistPath = planned.PlaylistPath;
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    // A missing playlist is worth reporting but must not fail the copy that produced it.
                }
            }

            writtenSets.Add(new CpcOutputSet(planned.Set, planned.FolderPath, playlistPath, destinations, renamed));
        }

        CpcOutputResult result = new()
        {
            OutputFolder = Path.GetFullPath(options.OutputFolder),
            Layout = options.Layout,
            Mode = options.Mode,
            Files = files,
            Sets = writtenSets,
            Skipped = skipped ?? [],
        };

        if (options.WriteManifest)
        {
            string path = Path.Combine(result.OutputFolder, ManifestFileName);
            CpcManifestWriter.Write(path, result);
            result = result with { ManifestPath = path };
        }

        if (options.WriteReport)
        {
            string path = Path.Combine(result.OutputFolder, ReportFileName);
            CpcReportWriter.Write(path, result);
            result = result with { ReportPath = path };
        }

        return result;
    }

    private static CpcOutputFile Transfer(CpcPlannedFile file, CpcOutputOptions options)
    {
        string source = file.Source.FullPath;
        string destination = file.DestinationPath;

        try
        {
            if (!File.Exists(source))
            {
                return new CpcOutputFile(file.Set, file.Source, destination, CpcWriteOutcome.Failed, "The source file is missing.");
            }

            EnsureDirectory(Path.GetDirectoryName(destination));

            if (IsAlreadyPresent(source, destination))
            {
                return new CpcOutputFile(file.Set, file.Source, destination, CpcWriteOutcome.AlreadyPresent);
            }

            DeleteIfPresent(destination);

            switch (options.Mode)
            {
                case CpcCopyMode.HardLink:
                    if (!OperatingSystem.IsWindows())
                    {
                        return new CpcOutputFile(
                            file.Set,
                            file.Source,
                            destination,
                            CpcWriteOutcome.Failed,
                            "Hard links are only supported on Windows.");
                    }

                    HardLink.Create(destination, source);
                    break;

                case CpcCopyMode.Move:
                    File.Copy(source, destination, overwrite: true);
                    EnsureMatches(source, destination);
                    File.Delete(source);
                    break;

                case CpcCopyMode.CopyAndVerify:
                    File.Copy(source, destination, overwrite: true);
                    EnsureMatches(source, destination);
                    break;

                default:
                    File.Copy(source, destination, overwrite: true);
                    break;
            }

            return new CpcOutputFile(file.Set, file.Source, destination, CpcWriteOutcome.Written);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new CpcOutputFile(file.Set, file.Source, destination, CpcWriteOutcome.Failed, error.Message);
        }
    }

    private static void EnsureMatches(string source, string destination)
    {
        if (!HashesMatch(source, destination))
        {
            throw new IOException($"The copy of '{source}' does not match the source; the source was left in place.");
        }
    }

    private static bool IsAlreadyPresent(string source, string destination)
    {
        if (!File.Exists(destination))
        {
            return false;
        }

        try
        {
            return new FileInfo(source).Length == new FileInfo(destination).Length;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static bool HashesMatch(string left, string right) =>
        string.Equals(Hash(left), Hash(right), StringComparison.Ordinal);

    private static string Hash(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void EnsureDirectory(string? folder)
    {
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }
    }

    private static void DeleteIfPresent(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Leaving the stale file in place lets File.Copy report the real problem.
        }
    }

    private static string UniquePath(string folder, string fileName, HashSet<string> used)
    {
        string candidate = Path.Combine(folder, fileName);
        if (used.Add(candidate))
        {
            return candidate;
        }

        string stem = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);
        int suffix = 2;

        do
        {
            candidate = Path.Combine(
                folder,
                string.Concat(stem, " (", suffix.ToString(CultureInfo.InvariantCulture), ")", extension));
            suffix++;
        }
        while (!used.Add(candidate));

        return candidate;
    }

    private static string UniqueFolder(string output, string name, HashSet<string> used)
    {
        string candidate = Path.Combine(output, name);
        int suffix = 2;

        while (!used.Add(candidate))
        {
            candidate = Path.Combine(
                output,
                string.Concat(name, " (", suffix.ToString(CultureInfo.InvariantCulture), ")"));
            suffix++;
        }

        return candidate;
    }
}
