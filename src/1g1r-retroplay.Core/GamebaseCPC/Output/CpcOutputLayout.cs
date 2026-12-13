namespace _1g1r_retroplay.Core.GamebaseCPC.Output;

/// <summary>
/// How the copied files are laid out. Independent of the selection mode: the same selection can be written in
/// any of these shapes.
/// </summary>
public enum CpcOutputLayout
{
    /// <summary>
    /// The shape RomM expects. A game that is one file sits at the root; a game that is several files gets a
    /// folder of its own; a sibling release sits beside its twin, so RomM files the two as versions of one game.
    /// </summary>
    RomM = 0,

    /// <summary>The shape GameBase uses: the original <c>#</c>, <c>A</c>-<c>Z</c> letter folders and file names.</summary>
    GameBase,

    /// <summary>Every file at the root, with no folders at all.</summary>
    Flatten,
}
