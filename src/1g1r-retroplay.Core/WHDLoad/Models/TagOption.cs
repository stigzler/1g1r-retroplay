namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// A selectable tag value with the number of archives that carry it.
/// </summary>
public sealed record TagOption(string Value, int ArchiveCount)
{
    public string DisplayText => ArchiveCount > 0 ? $"{Value} ({ArchiveCount:N0})" : Value;
}
