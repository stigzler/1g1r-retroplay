namespace _1g1r_retroplay.Core.WHDLoad.Models;

/// <summary>
/// How often a tag value occurs in a DAT and in how many distinct groups.
/// </summary>
public sealed record TagStatistics(string CategoryKey, string Value, int ArchiveCount, int GroupCount);
