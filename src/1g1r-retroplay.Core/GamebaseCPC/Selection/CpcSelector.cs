using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;

namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>
/// Turns database rows into the sets of files to copy.
/// </summary>
/// <remarks>
/// In <see cref="CpcSelectionMode.Mdb"/> every row is taken as it stands. In <see cref="CpcSelectionMode.User"/>
/// the filters decide which rows survive and, optionally, which single row represents each title. Neither mode
/// invents a file list: the file copied is always the one the winning row names plus the other parts of the same
/// game, extension and media family.
/// </remarks>
public static class CpcSelector
{
    public static CpcSelectionResult Select(
        IReadOnlyList<CpcGame> games,
        CpcLibraryIndex index,
        CpcSelectionCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(games);
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(criteria);

        return criteria.Mode == CpcSelectionMode.Mdb
            ? SelectFromDatabase(games, index)
            : SelectFromCriteria(games, index, criteria);
    }

    private static CpcSelectionResult SelectFromDatabase(IReadOnlyList<CpcGame> games, CpcLibraryIndex index)
    {
        List<CpcGameSet> selected = [];
        List<CpcSkippedGame> skipped = [];
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        foreach (CpcGame game in games.OrderBy(game => game.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!game.HasFile)
            {
                skipped.Add(new CpcSkippedGame(game, "The database names no file for this game."));
                continue;
            }

            CpcGameSet? set = index.Resolve(game);
            if (set is null)
            {
                skipped.Add(new CpcSkippedGame(game, $"Not on disk: {game.Filename}"));
                continue;
            }

            // Two rows can point at one file - the collection has a few - and copying it twice would only
            // produce a (2) suffix.
            if (!claimed.Add(set.Primary.Parts.RelativePath))
            {
                skipped.Add(new CpcSkippedGame(game, SharedFileReason(set.Primary.Parts.RelativePath)));
                continue;
            }

            selected.Add(set);
        }

        return new CpcSelectionResult(selected, skipped);
    }

    private static CpcSelectionResult SelectFromCriteria(
        IReadOnlyList<CpcGame> games,
        CpcLibraryIndex index,
        CpcSelectionCriteria criteria)
    {
        List<CpcGameSet> selected = [];
        List<CpcSkippedGame> skipped = [];
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);
        int deduplicated = 0;

        foreach (CpcGame game in games.OrderBy(game => game.Name, StringComparer.OrdinalIgnoreCase))
        {
            string? reason = Reject(game, criteria);
            if (reason is not null)
            {
                skipped.Add(new CpcSkippedGame(game, reason));
                continue;
            }

            CpcGameSet? set = index.Resolve(game);
            if (set is null)
            {
                skipped.Add(new CpcSkippedGame(game, $"Not on disk: {game.Filename}"));
                continue;
            }

            if (!claimed.Add(set.Primary.Parts.RelativePath))
            {
                skipped.Add(new CpcSkippedGame(game, SharedFileReason(set.Primary.Parts.RelativePath)));
                continue;
            }

            selected.Add(set);
        }

        if (!criteria.OnePerTitle)
        {
            return new CpcSelectionResult(selected, skipped);
        }

        List<CpcGameSet> winners = [];
        foreach (IGrouping<string, CpcGameSet> group in selected.GroupBy(set => set.Game.NormalizedTitle, StringComparer.Ordinal))
        {
            List<CpcGameSet> ranked = [.. group.OrderBy(set => set, CpcGameSetComparer.For(criteria))];
            winners.Add(ranked[0]);
            deduplicated += ranked.Count - 1;
        }

        winners.Sort((left, right) => string.Compare(left.Game.Name, right.Game.Name, StringComparison.OrdinalIgnoreCase));

        return new CpcSelectionResult(winners, skipped) { DeduplicatedCount = deduplicated };
    }

    /// <summary>
    /// Expansion packs are often stored as the base game's own file, so the database can name one file twice.
    /// The first row keeps it and the rest are reported rather than dropped, so the row count still adds up.
    /// </summary>
    private static string SharedFileReason(string relativePath) =>
        $"The database points this game at {relativePath}, which another row already provides.";

    private static string? Reject(CpcGame game, CpcSelectionCriteria criteria)
    {
        if (!game.HasFile)
        {
            return "The database names no file for this game.";
        }

        if (criteria.ExcludeAdult && game.Adult)
        {
            return "Adult title.";
        }

        if (criteria.ClassicOnly && !game.Classic)
        {
            return "Not marked Classic.";
        }

        if (criteria.FavouritesOnly && !game.Favourite)
        {
            return "Not marked Favourite.";
        }

        if (criteria.PlayableOnly && !game.Playable)
        {
            return "Not marked playable.";
        }

        if (criteria.OriginalOnly && !game.Original)
        {
            return "Not marked original.";
        }

        if (game.Rating < criteria.MinimumRating)
        {
            return $"Rated {game.Rating}, below the minimum of {criteria.MinimumRating}.";
        }

        if (!criteria.IncludeCpcPlus && game.IsCpcPlus)
        {
            return "CPC+ release, which needs a 6128 Plus.";
        }

        if (criteria.EnglishOnly && !HasLanguage(game, "E"))
        {
            return $"Released in {string.Join('/', game.Languages)} only.";
        }

        return null;
    }

    private static bool HasLanguage(CpcGame game, string language) =>
        game.Languages.Count == 0 || game.Languages.Contains(language, StringComparer.OrdinalIgnoreCase);

    private sealed class CpcGameSetComparer : IComparer<CpcGameSet>
    {
        private readonly CpcSelectionCriteria criteria;

        private CpcGameSetComparer(CpcSelectionCriteria criteria) => this.criteria = criteria;

        public static CpcGameSetComparer For(CpcSelectionCriteria criteria) => new(criteria);

        public int Compare(CpcGameSet? left, CpcGameSet? right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left is null)
            {
                return -1;
            }

            if (right is null)
            {
                return 1;
            }

            int result = Rank(left.Game, criteria).CompareTo(Rank(right.Game, criteria));
            if (result != 0)
            {
                return result;
            }

            result = Rank(left.Game.Extension, criteria.MediaPriority)
                .CompareTo(Rank(right.Game.Extension, criteria.MediaPriority));
            if (result != 0)
            {
                return result;
            }

            result = right.Game.Rating.CompareTo(left.Game.Rating);
            return result != 0
                ? result
                : string.Compare(left.Game.Name, right.Game.Name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Lower is better: the position in the user's list, with anything unlisted ranked last.</summary>
        private static int Rank(CpcGame game, CpcSelectionCriteria criteria)
        {
            if (criteria.LanguagePriority.Count == 0)
            {
                return 0;
            }

            int best = int.MaxValue;
            foreach (string language in game.Languages)
            {
                int position = IndexOf(criteria.LanguagePriority, language);
                if (position >= 0 && position < best)
                {
                    best = position;
                }
            }

            return best;
        }

        private static int Rank(string extension, IReadOnlyList<string> priority)
        {
            int position = IndexOf(priority, extension.TrimStart('.'));
            return position < 0 ? int.MaxValue : position;
        }

        private static int IndexOf(IReadOnlyList<string> values, string value)
        {
            for (int index = 0; index < values.Count; index++)
            {
                if (string.Equals(values[index], value, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
