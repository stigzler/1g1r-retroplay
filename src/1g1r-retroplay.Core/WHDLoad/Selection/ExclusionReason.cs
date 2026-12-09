namespace _1g1r_retroplay.Core.WHDLoad.Selection;

/// <summary>
/// Why an archive never reached the comparison stage.
/// </summary>
public enum ExclusionReason
{
    /// <summary>The archive is eligible for selection.</summary>
    None,

    /// <summary>The archive is a demo or preview and demos are excluded.</summary>
    DemoOrPreview,

    /// <summary>The archive has no English text and non-English releases are excluded.</summary>
    NonEnglish,
}
