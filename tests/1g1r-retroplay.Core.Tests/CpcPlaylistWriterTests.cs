using _1g1r_retroplay.Core.GamebaseCPC.Output;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcPlaylistWriterTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "cpc-m3u-" + Guid.NewGuid().ToString("N"));

    public CpcPlaylistWriterTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void BuildContent_lists_bare_file_names_so_the_playlist_survives_being_moved()
    {
        string content = CpcPlaylistWriter.BuildContent(
            [
                Path.Combine(root, "All-Stars (E)", "All-Stars (E) - Disk 1A.dsk"),
                Path.Combine(root, "All-Stars (E)", "All-Stars (E) - Disk 1B.dsk"),
            ]);

        Assert.Equal("All-Stars (E) - Disk 1A.dsk\r\nAll-Stars (E) - Disk 1B.dsk\r\n", content);
    }

    [Fact]
    public void BuildContent_is_empty_for_no_files()
    {
        Assert.Empty(CpcPlaylistWriter.BuildContent([]));
    }

    [Fact]
    public void Write_creates_the_folder_and_omits_a_byte_order_mark()
    {
        string path = Path.Combine(root, "All-Stars (E)", "All-Stars (E).m3u");

        CpcPlaylistWriter.Write(path, ["All-Stars (E) - Disk 1A.dsk"]);

        byte[] bytes = File.ReadAllBytes(path);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal("All-Stars (E) - Disk 1A.dsk\r\n", File.ReadAllText(path));
    }
}
