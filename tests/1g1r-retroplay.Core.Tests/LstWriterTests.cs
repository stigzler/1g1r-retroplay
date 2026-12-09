using System.Text;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;
using _1g1r_retroplay.Core.WHDLoad.Selection;

namespace _1g1r_retroplay.Core.Tests;

public sealed class LstWriterTests
{
    [Fact]
    public void BuildContent_writes_one_file_name_per_line_after_the_comment_header()
    {
        string content = LstWriter.BuildContent([Archive("Agony_v2.1_0960.lha"), Archive("Banshee_v3.3_AGA_0633.lha")]);

        string[] lines = content.Split("\r\n", StringSplitOptions.None);
        Assert.All(lines[..2], line => Assert.StartsWith(";", line, StringComparison.Ordinal));
        Assert.Equal("Agony_v2.1_0960.lha", lines[2]);
        Assert.Equal("Banshee_v3.3_AGA_0633.lha", lines[3]);
        Assert.Equal(string.Empty, lines[4]);
    }

    [Fact]
    public void BuildContent_prefixes_every_comment_line_and_keeps_it_above_the_file_names()
    {
        string content = LstWriter.BuildContent(
            [Archive("Agony_v2.1_0960.lha")],
            "My list\r\nsecond line");

        string[] lines = content.Split("\r\n", StringSplitOptions.None);
        Assert.Contains("; My list", lines);
        Assert.Contains("; second line", lines);

        int firstFileIndex = Array.IndexOf(lines, "Agony_v2.1_0960.lha");
        Assert.True(Array.IndexOf(lines, "; My list") < firstFileIndex, "Comments must appear before the file names.");
        Assert.DoesNotContain(lines[..firstFileIndex], line => line.Length == 0);
    }

    [Fact]
    public void BuildContent_produces_only_comments_and_file_names()
    {
        string content = LstWriter.BuildContent(
            [Archive("Agony_v2.1_0960.lha"), Archive("Banshee_v3.3_AGA_0633.lha")],
            "comment");

        string[] lines = content.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.All(lines, line => Assert.True(
            line.StartsWith(';') || line.EndsWith(".lha", StringComparison.OrdinalIgnoreCase),
            $"Unexpected line: '{line}'."));
    }

    [Fact]
    public void BuildContent_uses_windows_line_endings()
    {
        string content = LstWriter.BuildContent([Archive("Agony_v2.1_0960.lha")]);

        Assert.Contains("\r\n", content, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", content.Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildContent_writes_only_the_header_when_nothing_is_selected()
    {
        string content = LstWriter.BuildContent([]);

        Assert.All(content.Split("\r\n", StringSplitOptions.RemoveEmptyEntries), line => Assert.StartsWith(";", line, StringComparison.Ordinal));
    }

    [Fact]
    public void Write_saves_utf8_without_a_byte_order_mark()
    {
        string path = Path.Combine(Path.GetTempPath(), $"1g1r-{Guid.NewGuid():N}.lst");
        try
        {
            LstWriter.Write(path, [Archive("Agony_v2.1_0960.lha")], "written");

            byte[] bytes = File.ReadAllBytes(path);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "The file must not start with a UTF-8 BOM.");

            string content = Encoding.UTF8.GetString(bytes);
            Assert.Contains("; written", content, StringComparison.Ordinal);
            Assert.EndsWith("Agony_v2.1_0960.lha\r\n", content, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Write_rejects_a_blank_path()
    {
        Assert.Throws<ArgumentException>(() => LstWriter.Write(" ", [], null));
    }

    private static WHDLoadArchive Archive(string fileName) =>
        WhdLoadFileNameParser.TryCreateArchive(fileName)
        ?? throw new InvalidOperationException($"Could not parse '{fileName}'.");
}
