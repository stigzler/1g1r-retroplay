using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.GamebaseCPC.Models;

/// <summary>
/// One row of the GameBase CPC <c>Games</c> table, reduced to the columns this pipeline uses.
/// </summary>
/// <remarks>
/// The table has no priority column and no usable duplicate marker - <c>CloneOf</c> is zero for 3 247 of the
/// 3 300 rows and points at an unrelated game for most of the rest - so a row is only ever a claim about which
/// file to run, never a ranking.
/// </remarks>
public sealed record CpcGame
{
    public required int Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Path relative to the <c>Games</c> folder, e.g. <c>A\Airborne Ranger (E) - Disk 1A.dsk</c>.</summary>
    public required string Filename { get; init; }

    /// <summary>Only set for the two zipped rows, where it names the member to run.</summary>
    public string FileToRun { get; init; } = string.Empty;

    public int Rating { get; init; }

    public bool Classic { get; init; }

    public bool Favourite { get; init; }

    public bool Adult { get; init; }

    public bool Playable { get; init; }

    public bool Original { get; init; }

    public string Gemus { get; init; } = string.Empty;

    public string Comment { get; init; } = string.Empty;

    public IReadOnlyList<string> Languages { get; init; } = [];

    public bool IsCpcPlus { get; init; }

    /// <summary>The title two releases of the same game share. See <see cref="CpcTitleNormalizer"/>.</summary>
    public string NormalizedTitle => CpcTitleNormalizer.NormalizeTitle(Name);

    public string Extension => Path.GetExtension(Filename).ToLowerInvariant();

    public bool HasFile => Filename.Length > 0;
}
