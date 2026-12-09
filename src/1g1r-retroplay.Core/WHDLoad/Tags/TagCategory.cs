namespace _1g1r_retroplay.Core.WHDLoad.Tags;

/// <summary>
/// Describes one way the tags in a filename can be grouped.
/// </summary>
public sealed record TagCategory(
    string Key,
    string DisplayName,
    string Description,
    IReadOnlyList<string> DefaultValues,
    bool IsVersion = false)
{
    public bool HasValueList => !IsVersion;

    public string? DefaultValue => DefaultValues.Count > 0 ? DefaultValues[0] : null;
}
