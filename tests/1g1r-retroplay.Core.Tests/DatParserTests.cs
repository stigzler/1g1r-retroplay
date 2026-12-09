using System.Text;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class DatParserTests
{
    private const string SampleDat = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE datafile PUBLIC "-//Logiqx//DTD ROM Management Datafile//EN" "http://www.logiqx.com/Dats/datafile.dtd">
        <datafile>
            <header>
                <name>Commodore Amiga - WHDLoad - Games</name>
            </header>
            <machine name="0">
                <description>0</description>
                <rom name="Agony_v2.1_0960.lha" size="207532" crc="33067126" md5="b4a7572ec0c1b43a2d1960f6332c9cfa" sha1="6997ff430c6381d7fe46b78ea37a6a2c0bdcdb71"/>
                <rom name="Agony_v2.1_De_0417.lha" size="207532"/>
                <rom name="SomeGame_v1.0_1360&amp;0980.lha" size="100"/>
            </machine>
            <game name="1">
                <rom name="Banshee_v3.3_AGA_0633.lha" size="50"/>
            </game>
        </datafile>
        """;

    [Fact]
    public void Parse_reads_machine_and_game_elements()
    {
        DatParseResult result = Parse(SampleDat);

        Assert.Equal(4, result.Archives.Count);
        Assert.Empty(result.UnparsedFileNames);
        Assert.Equal(
            ["Agony_v2.1_0960.lha", "Agony_v2.1_De_0417.lha", "SomeGame_v1.0_1360&0980.lha", "Banshee_v3.3_AGA_0633.lha"],
            result.Archives.Select(archive => archive.FileName));
    }

    [Fact]
    public void Parse_reads_rom_metadata_and_machine_name()
    {
        DatParseResult result = Parse(SampleDat);

        WHDLoadArchive agony = result.Archives[0];
        Assert.Equal(207532, agony.Size);
        Assert.Equal("33067126", agony.Crc);
        Assert.Equal("b4a7572ec0c1b43a2d1960f6332c9cfa", agony.Md5);
        Assert.Equal("6997ff430c6381d7fe46b78ea37a6a2c0bdcdb71", agony.Sha1);
        Assert.Equal("0", agony.MachineName);
        Assert.Equal("1", result.Archives[3].MachineName);
    }

    [Fact]
    public void Parse_decodes_xml_entities_in_file_names()
    {
        DatParseResult result = Parse(SampleDat);

        WHDLoadArchive archive = result.Archives[2];
        Assert.Equal("SomeGame_v1.0_1360&0980.lha", archive.FileName);
        Assert.Equal(["1360", "0980"], archive.Ids);
    }

    [Fact]
    public void Parse_collects_file_names_that_are_not_whdload_archives()
    {
        DatParseResult result = Parse("""
            <datafile>
                <machine name="0">
                    <rom name="Agony_v2.1.lha"/>
                    <rom name="notes.txt"/>
                </machine>
            </datafile>
            """);

        Assert.Single(result.Archives);
        Assert.Equal(["notes.txt"], result.UnparsedFileNames);
    }

    [Fact]
    public void Parse_skips_roms_without_a_name()
    {
        DatParseResult result = Parse("""
            <datafile>
                <machine name="0">
                    <rom size="10"/>
                    <rom name="   "/>
                    <rom name="Agony_v2.1.lha"/>
                </machine>
            </datafile>
            """);

        Assert.Single(result.Archives);
        Assert.Empty(result.UnparsedFileNames);
    }

    [Fact]
    public void Parse_tolerates_a_missing_header()
    {
        DatParseResult result = Parse("""<datafile><machine name="0"><rom name="Agony_v2.1.lha"/></machine></datafile>""");

        Assert.Single(result.Archives);
    }

    [Fact]
    public void Parse_throws_for_malformed_xml()
    {
        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => Parse("<datafile><machine>"));
        Assert.Contains("not a valid XML DAT", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_throws_when_the_root_element_is_not_a_datafile()
    {
        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => Parse("<mame><machine/></mame>"));
        Assert.Contains("datafile", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_rejects_a_blank_path()
    {
        Assert.Throws<ArgumentException>(() => DatParser.Parse(" "));
    }

    [Fact]
    public void Parse_reads_a_file_from_disk()
    {
        string path = Path.Combine(Path.GetTempPath(), $"1g1r-{Guid.NewGuid():N}.dat");
        try
        {
            File.WriteAllText(path, SampleDat, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            DatParseResult result = DatParser.Parse(path);

            Assert.Equal(4, result.Archives.Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static DatParseResult Parse(string dat)
    {
        using MemoryStream stream = new(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(dat));
        return DatParser.Parse(stream);
    }
}
