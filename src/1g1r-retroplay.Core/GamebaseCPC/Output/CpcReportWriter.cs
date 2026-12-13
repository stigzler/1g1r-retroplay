using System.Globalization;
using System.Text;

using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>
/// Writes the readable report of a run: what was copied, which games needed more than one file, and every row
/// that produced nothing with the reason.
/// </summary>
public static class CpcReportWriter
{
    private const string Separator = "\r\n";

    public static string BuildContent(CpcOutputResult result, DateTimeOffset? generatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        DateTimeOffset stamp = generatedAt ?? DateTimeOffset.Now;
        StringBuilder builder = new();

        builder.Append("# Amstrad CPC (GameBase CPC) — build report").Append(Separator).Append(Separator);
        builder.Append("Generated ").Append(stamp.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            .Append(" by 1g1r-retroplay.").Append(Separator).Append(Separator);

        builder.Append("| | |").Append(Separator);
        builder.Append("|---|---|").Append(Separator);
        Row(builder, "Output folder", result.OutputFolder);
        Row(builder, "Layout", Describe(result.Layout));
        Row(builder, "Copy mode", result.Mode.ToString());
        Row(builder, "Games written", result.Sets.Count.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Files copied", result.Files.Count.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Single-file games", (result.Sets.Count - result.MultiFileGameCount).ToString(CultureInfo.InvariantCulture));
        Row(builder, "Multi-file games", result.MultiFileGameCount.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Playlists written", result.PlaylistCount.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Newly written", result.WrittenCount.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Already present", result.AlreadyPresentCount.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Failed", result.FailedCount.ToString(CultureInfo.InvariantCulture));
        Row(builder, "Rows that produced nothing", result.Skipped.Count.ToString(CultureInfo.InvariantCulture));
        builder.Append(Separator);

        AppendFailures(builder, result);
        AppendMultiFile(builder, result);
        AppendSkipped(builder, result);
        AppendNotes(builder, result);

        return builder.ToString();
    }

    public static void Write(string path, CpcOutputResult result, DateTimeOffset? generatedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        File.WriteAllText(
            path,
            BuildContent(result, generatedAt),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void AppendFailures(StringBuilder builder, CpcOutputResult result)
    {
        List<CpcOutputFile> failed = [.. result.Files
            .Where(file => file.Outcome == CpcWriteOutcome.Failed)
            .OrderBy(file => file.Set.Game.Name, StringComparer.OrdinalIgnoreCase)];

        if (failed.Count == 0)
        {
            return;
        }

        builder.Append("## Failed").Append(Separator).Append(Separator);
        foreach (CpcOutputFile file in failed)
        {
            builder.Append("- **").Append(file.Set.Game.Name).Append("** — ")
                .Append(file.Source.Parts.FileName).Append(": ")
                .Append(file.Error ?? "unknown error")
                .Append(Separator);
        }

        builder.Append(Separator);
    }

    private static void AppendMultiFile(StringBuilder builder, CpcOutputResult result)
    {
        List<CpcOutputSet> multi = [.. result.Sets
            .Where(set => set.Set.IsMultiFile)
            .OrderBy(set => set.Set.Game.Name, StringComparer.OrdinalIgnoreCase)];

        if (multi.Count == 0)
        {
            return;
        }

        builder.Append("## Multi-media games").Append(Separator).Append(Separator);
        builder.Append("Each of these needed more than one file. The parts are the same game, extension and media ")
            .Append("family, so a disk release and the cassette release beside it stay separate sets.")
            .Append(Separator).Append(Separator);

        foreach (CpcOutputSet set in multi)
        {
            builder.Append("- **").Append(set.Set.Game.Name).Append("** (")
                .Append(set.Set.Files.Count.ToString(CultureInfo.InvariantCulture)).Append(" files, ")
                .Append(set.Set.MediaKind).Append(')');

            if (set.PlaylistPath is not null)
            {
                builder.Append(" + `").Append(Path.GetFileName(set.PlaylistPath)).Append('`');
            }

            builder.Append(Separator);

            foreach (CpcLibraryFile file in set.Set.Files)
            {
                builder.Append("  - `").Append(file.Parts.FileName).Append('`').Append(Separator);
            }
        }

        builder.Append(Separator);
    }

    private static void AppendSkipped(StringBuilder builder, CpcOutputResult result)
    {
        if (result.Skipped.Count == 0)
        {
            return;
        }

        builder.Append("## Rows that produced nothing").Append(Separator).Append(Separator);

        foreach (IGrouping<string, CpcSkippedGame> group in result.Skipped
            .GroupBy(skipped => Simplify(skipped.Reason), StringComparer.Ordinal)
            .OrderByDescending(group => group.Count()))
        {
            builder.Append("### ").Append(group.Key).Append(" (")
                .Append(group.Count().ToString(CultureInfo.InvariantCulture)).Append(')')
                .Append(Separator).Append(Separator);

            foreach (CpcSkippedGame skipped in group.OrderBy(item => item.Game.Name, StringComparer.OrdinalIgnoreCase))
            {
                builder.Append("- ").Append(skipped.Game.Name).Append(Separator);
            }

            builder.Append(Separator);
        }
    }

    private static void AppendNotes(StringBuilder builder, CpcOutputResult result)
    {
        builder.Append("## Notes").Append(Separator).Append(Separator);

        if (result.Layout == CpcOutputLayout.RomM)
        {
            builder.Append("- RomM layout: a one-file game sits at the root, a multi-file game gets a folder of ")
                .Append("its own, and a sibling release sits beside its twin so RomM files them as versions of ")
                .Append("one game.").Append(Separator);

            if (result.PlaylistCount > 0)
            {
                builder.Append("- `").Append(".m3u").Append("` playlists let RetroArch's Caprice32 core change ")
                    .Append("disks. CrocoDS does not read them, and it cannot run `.cdt` either.").Append(Separator);
            }
        }
        else if (result.Layout == CpcOutputLayout.GameBase)
        {
            builder.Append("- GameBase layout: the original `#`, `A`-`Z` letter folders and file names, so the ")
                .Append("result can be dropped back into a GameBase install.").Append(Separator);
        }
        else
        {
            builder.Append("- Flattened layout: every file at the root, with no folders.").Append(Separator);
        }

        if (result.Sets.Any(set => set.RenamedForCollision))
        {
            builder.Append("- Some destinations already existed, so those files carry a `(2)`, `(3)`… suffix.")
                .Append(Separator);
        }

        builder.Append(Separator);
    }

    private static string Describe(CpcOutputLayout layout) => layout switch
    {
        CpcOutputLayout.RomM => "RomM (root / folder per multi-file game)",
        CpcOutputLayout.GameBase => "GameBase (letter folders)",
        _ => "Flatten (all files at the root)",
    };

    /// <summary>Keeps the report readable when the reason carries a file name that differs every time.</summary>
    private static string Simplify(string reason) =>
        reason.StartsWith("Not on disk:", StringComparison.OrdinalIgnoreCase)
            ? "The database names a file that is not in the collection"
            : reason;

    private static void Row(StringBuilder builder, string label, string value) =>
        builder.Append("| ").Append(label).Append(" | ").Append(value).Append(" |").Append(Separator);
}
