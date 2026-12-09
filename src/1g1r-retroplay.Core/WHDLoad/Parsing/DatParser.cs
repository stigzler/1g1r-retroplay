using System.Globalization;
using System.Xml;
using System.Xml.Linq;

using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.WHDLoad.Parsing;

/// <summary>
/// Reads Logiqx XML DAT files as published for Retroplay WHDLoad packs.
/// </summary>
public static class DatParser
{
    public static DatParseResult Parse(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using FileStream stream = File.OpenRead(path);
        return Parse(stream);
    }

    public static DatParseResult Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        XDocument document;
        try
        {
            XmlReaderSettings settings = new()
            {
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                IgnoreWhitespace = true,
            };

            using XmlReader reader = XmlReader.Create(stream, settings);
            document = XDocument.Load(reader, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException("The selected file is not a valid XML DAT file.", exception);
        }

        XElement? dataFile = document.Root;
        if (dataFile is null || !string.Equals(dataFile.Name.LocalName, "datafile", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("The selected file is not a Logiqx DAT file: the root element is not <datafile>.");
        }

        List<WHDLoadArchive> archives = [];
        List<string> unparsedFileNames = [];
        IEnumerable<XElement> machines = dataFile.Elements().Where(element =>
            string.Equals(element.Name.LocalName, "game", StringComparison.OrdinalIgnoreCase)
            || string.Equals(element.Name.LocalName, "machine", StringComparison.OrdinalIgnoreCase));

        foreach (XElement machine in machines)
        {
            string machineName = (string?)machine.Attribute("name") ?? string.Empty;
            IEnumerable<XElement> roms = machine.Elements().Where(element =>
                string.Equals(element.Name.LocalName, "rom", StringComparison.OrdinalIgnoreCase));

            foreach (XElement rom in roms)
            {
                string? fileName = (string?)rom.Attribute("name");
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    continue;
                }

                WHDLoadArchive? archive = WhdLoadFileNameParser.TryCreateArchive(
                    fileName,
                    ParseSize((string?)rom.Attribute("size")),
                    (string?)rom.Attribute("crc"),
                    (string?)rom.Attribute("md5"),
                    (string?)rom.Attribute("sha1"),
                    machineName);

                if (archive is null)
                {
                    unparsedFileNames.Add(fileName);
                }
                else
                {
                    archives.Add(archive);
                }
            }
        }

        return new DatParseResult(archives, unparsedFileNames);
    }

    private static long? ParseSize(string? value) =>
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long size) ? size : null;
}
