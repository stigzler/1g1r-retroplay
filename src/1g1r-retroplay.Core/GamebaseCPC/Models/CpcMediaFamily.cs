namespace _1g1r_retroplay.Core.GamebaseCPC.Models;

/// <summary>
/// Which family of part a file holds. GameBase names the parts of one game
/// <c>&lt;Game&gt; - Disk 1A</c>, <c>&lt;Game&gt; - Side B</c>, <c>&lt;Game&gt; - Boot Disk</c>. Only files of the
/// same game, the same extension and the same family are one set, so a disk release never swallows the cassette
/// release sitting beside it and <c>All-Stars (E) - Disk 1A</c> never swallows <c>All-Stars (E) - Side 1A</c>.
/// </summary>
public enum CpcMediaFamily
{
    /// <summary>The name holds no part token, so the file stands alone.</summary>
    None = 0,

    /// <summary><c>Disk 1A</c>, <c>Disc 1</c>, <c>SSD 2</c>.</summary>
    Disk,

    /// <summary><c>Side A</c>, <c>Side 2B</c>.</summary>
    Side,

    /// <summary><c>Tape 1A</c>.</summary>
    Tape,

    /// <summary><c>Face 0</c>.</summary>
    Face,

    /// <summary>A role-named part: <c>Boot Disk</c>, <c>Game Disk</c>, <c>Program Disk</c>, <c>Part 1</c>.</summary>
    Role,
}
