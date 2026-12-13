using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.Tests;

public sealed class CpcFileNameSanitizerTests
{
    [Theory]
    [InlineData("Livingstone... I Presume? (E)", "Livingstone... I Presume (E)")]
    [InlineData("Er*Bert (E)", "Er-Bert (E)")]
    [InlineData("Tintin: Prisoners of the Sun (E)", "Tintin- Prisoners of the Sun (E)")]
    [InlineData("B.A.T.", "B.A.T")]
    [InlineData("R-Type", "R-Type")]
    [InlineData("Sokoban", "Sokoban")]
    public void Sanitize_produces_a_name_windows_accepts(string name, string expected)
    {
        Assert.Equal(expected, CpcFileNameSanitizer.Sanitize(name));
    }

    [Theory]
    [InlineData("a/b", "a b")]
    [InlineData("a\\b", "a-b")]
    [InlineData("a<b>c", "a-b-c")]
    [InlineData("a|b", "a-b")]
    [InlineData("a\"b", "a-b")]
    public void Sanitize_replaces_the_characters_a_path_cannot_hold(string name, string expected)
    {
        Assert.Equal(expected, CpcFileNameSanitizer.Sanitize(name));
    }

    [Fact]
    public void Sanitize_collapses_whitespace()
    {
        Assert.Equal("Double Dragon (E)", CpcFileNameSanitizer.Sanitize("  Double\t\tDragon   (E) "));
    }

    [Theory]
    [InlineData("CON", "_CON")]
    [InlineData("nul", "_nul")]
    [InlineData("COM4", "_COM4")]
    public void Sanitize_prefixes_a_reserved_device_name(string name, string expected)
    {
        Assert.Equal(expected, CpcFileNameSanitizer.Sanitize(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("???")]
    [InlineData("...")]
    public void Sanitize_falls_back_to_a_placeholder_rather_than_an_empty_name(string? name)
    {
        Assert.Equal("_", CpcFileNameSanitizer.Sanitize(name));
    }
}
