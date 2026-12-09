using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.Tests;

public sealed class ParsedVersionTests
{
    [Theory]
    [InlineData("1.0", "1.1")]
    [InlineData("1.9", "1.10")]
    [InlineData("1.0", "1.0.1")]
    [InlineData("2.9", "3.0")]
    public void CompareTo_orders_numeric_components(string older, string newer)
    {
        Assert.True(ParsedVersion.Parse(older).CompareTo(ParsedVersion.Parse(newer)) < 0);
        Assert.True(ParsedVersion.Parse(newer).CompareTo(ParsedVersion.Parse(older)) > 0);
    }

    [Fact]
    public void CompareTo_treats_equal_versions_as_equal()
    {
        Assert.Equal(0, ParsedVersion.Parse("1.2").CompareTo(ParsedVersion.Parse("1.2")));
    }

    [Fact]
    public void CompareTo_orders_a_lettered_revision_after_the_plain_one()
    {
        Assert.True(ParsedVersion.Parse("3.0").CompareTo(ParsedVersion.Parse("3.0-B")) < 0);
    }

    [Theory]
    [InlineData("1.0Beta")]
    [InlineData("1.0Alpha")]
    [InlineData("1.0RC")]
    public void CompareTo_orders_a_pre_release_before_the_release(string preRelease)
    {
        ParsedVersion version = ParsedVersion.Parse(preRelease);

        Assert.True(version.IsPreRelease);
        Assert.True(version.CompareTo(ParsedVersion.Parse("1.0")) < 0);
        Assert.True(ParsedVersion.Parse("1.0").CompareTo(version) > 0);
    }

    [Fact]
    public void Parse_treats_a_lettered_revision_as_a_release()
    {
        ParsedVersion version = ParsedVersion.Parse("1.0b");

        Assert.False(version.IsPreRelease);
        Assert.Equal("b", version.Suffix);
    }

    [Fact]
    public void CompareTo_places_a_null_other_last()
    {
        Assert.Equal(1, ParsedVersion.Parse("1.0").CompareTo(null));
    }

    [Fact]
    public void Parse_handles_an_empty_version()
    {
        ParsedVersion version = ParsedVersion.Parse(null);

        Assert.Equal(string.Empty, version.Raw);
        Assert.Empty(version.Numbers);
        Assert.False(version.IsPreRelease);
        Assert.Equal(0, version.CompareTo(ParsedVersion.Parse("")));
    }

    [Fact]
    public void Parse_extracts_the_numbers_and_the_suffix()
    {
        ParsedVersion version = ParsedVersion.Parse("3.0-B");

        Assert.Equal("3.0-B", version.Raw);
        Assert.Equal([3, 0], version.Numbers);
        Assert.Equal("B", version.Suffix);
        Assert.Equal("3.0-B", version.ToString());
    }
}
