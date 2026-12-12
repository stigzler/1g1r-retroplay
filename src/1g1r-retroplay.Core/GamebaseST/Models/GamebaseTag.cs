namespace _1g1r_retroplay.Core.GamebaseST.Models;

/// <summary>
/// One bracketed group from a GamebaseST filename.
/// </summary>
/// <remarks>
/// The bracket shape carries no meaning in this collection. Real names contain <c>(2 Disks][!]</c>,
/// <c>[Pasti Original]</c> and <c>(2 Disks)[!]</c>, so only the content is classified and the shape is
/// recorded purely for diagnostics.
/// </remarks>
public sealed record GamebaseTag(string Text, bool IsSquareBracket);
