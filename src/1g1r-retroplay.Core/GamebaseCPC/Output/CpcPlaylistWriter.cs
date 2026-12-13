using System.Text;

namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>
/// Writes the <c>.m3u</c> that lets an emulator change disks.
/// </summary>
/// <remarks>
/// The playlist sits in the same folder as the images and lists bare file names, which is the shape RetroArch
/// documents and the one its Caprice32 core resolves against the playlist's own folder. Entries are in the order
/// the files were planned, which is <c>Boot Disk</c> first and then by disk number and side. CrocoDS does not
/// read playlists, and nothing reads them for a single-file game, so the caller only asks for one when the game
/// really has several parts.
/// </remarks>
public static class CpcPlaylistWriter
{
    private const string Separator = "\r\n";

    public static string BuildContent(IEnumerable<string> destinationPaths)
    {
        ArgumentNullException.ThrowIfNull(destinationPaths);

        StringBuilder builder = new();
        foreach (string path in destinationPaths)
        {
            builder.Append(Path.GetFileName(path)).Append(Separator);
        }

        return builder.ToString();
    }

    public static void Write(string playlistPath, IEnumerable<string> destinationPaths)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playlistPath);

        string? folder = Path.GetDirectoryName(playlistPath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(
            playlistPath,
            BuildContent(destinationPaths),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
