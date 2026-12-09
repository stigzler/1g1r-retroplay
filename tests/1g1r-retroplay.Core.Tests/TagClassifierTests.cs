using _1g1r_retroplay.Core.WHDLoad.Tags;

namespace _1g1r_retroplay.Core.Tests;

public sealed class TagClassifierTests
{
    [Theory]
    [InlineData("En", TagCategories.Language, "En")]
    [InlineData("de", TagCategories.Language, "De")]
    [InlineData("AGA", TagCategories.System, "AGA")]
    [InlineData("NONAGA", TagCategories.System, "ECS/OCS")]
    [InlineData("CD32", TagCategories.System, "CD32")]
    [InlineData("A1200Version", TagCategories.System, "A1200")]
    [InlineData("NTSC", TagCategories.Video, "NTSC")]
    [InlineData("LoRes", TagCategories.Video, "LoRes")]
    [InlineData("NoIntro", TagCategories.Edition, "NoIntro")]
    [InlineData("AltVersion", TagCategories.Edition, "AltVersion")]
    [InlineData("PreRelease", TagCategories.Edition, "Preview")]
    [InlineData("Uncut", TagCategories.Edition, "Uncensored")]
    [InlineData("512KB", TagCategories.Memory, "512k")]
    [InlineData("LowMem", TagCategories.Memory, "LowMem")]
    [InlineData("Files", TagCategories.Media, "Files")]
    [InlineData("3Disk", TagCategories.Media, "3Disk")]
    [InlineData("MT32", TagCategories.Audio, "MT32")]
    [InlineData("NoMovie", TagCategories.Audio, "NoMovie")]
    [InlineData("68060", TagCategories.Cpu, "68060")]
    [InlineData("Kernal", TagCategories.Hardware, "Kernal")]
    [InlineData("Psygnosis", TagCategories.Publisher, "Psygnosis")]
    [InlineData("CUAmiga", TagCategories.Magazine, "CUAmiga")]
    public void Classify_maps_a_single_tag_to_one_category(string tag, string categoryKey, string value)
    {
        TagClassification classification = TagClassifier.Classify(tag);

        TagAssignment assignment = Assert.Single(classification.Assignments);
        Assert.Equal(categoryKey, assignment.CategoryKey);
        Assert.Equal(value, assignment.Value);
        Assert.Equal(tag, classification.Tag);
    }

    [Theory]
    [InlineData("EnFrDe", new[] { "En", "Fr", "De" })]
    [InlineData("DeEsFrIt", new[] { "De", "Es", "Fr", "It" })]
    [InlineData("Nl", new[] { "Nl" })]
    public void Classify_splits_joined_language_tags(string tag, string[] expected)
    {
        TagClassification classification = TagClassifier.Classify(tag);

        Assert.Equal(expected.Length, classification.Assignments.Count);
        Assert.All(classification.Assignments, assignment => Assert.Equal(TagCategories.Language, assignment.CategoryKey));
        Assert.Equal(expected, classification.Assignments.Select(assignment => assignment.Value));
    }

    [Fact]
    public void Classify_assigns_a_tag_to_several_categories()
    {
        TagClassification classification = TagClassifier.Classify("A600Pack");

        Assert.Contains(classification.Assignments, a => a is { CategoryKey: TagCategories.System, Value: "A600" });
        Assert.Contains(classification.Assignments, a => a is { CategoryKey: TagCategories.Edition, Value: "Variant" });
    }

    [Theory]
    [InlineData("UnknownTag")]
    [InlineData("")]
    [InlineData("   ")]
    public void Classify_reports_unknown_tags_without_assignments(string tag)
    {
        TagClassification classification = TagClassifier.Classify(tag);

        Assert.Empty(classification.Assignments);
    }

    [Fact]
    public void Classify_does_not_treat_a_partial_language_match_as_languages()
    {
        Assert.Empty(TagClassifier.Classify("Enigma").Assignments);
    }

    [Fact]
    public void PriorityCategories_have_unique_keys_and_defaults_within_their_catalogue()
    {
        Assert.Equal(
            TagCategories.PriorityCategories.Count,
            TagCategories.PriorityCategories.Select(category => category.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        Assert.All(TagCategories.PriorityCategories, category => Assert.NotEmpty(category.DefaultValues));
    }

    [Fact]
    public void Get_throws_for_an_unknown_category()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TagCategories.Get("nope"));
    }
}
