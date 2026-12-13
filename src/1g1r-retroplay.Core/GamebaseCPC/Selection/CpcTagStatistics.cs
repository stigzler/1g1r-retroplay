using _1g1r_retroplay.Core.GamebaseCPC.Models;
using _1g1r_retroplay.Core.WHDLoad.Models;

namespace _1g1r_retroplay.Core.GamebaseCPC.Selection;

/// <summary>
/// What the database holds, in the shape the priority editor needs: how often each language and medium appears,
/// plus the flag counts so the user can see what a filter would cost before ticking it.
/// </summary>
public sealed class CpcTagStatistics
{
    private CpcTagStatistics(
        IReadOnlyList<TagOption> languages,
        IReadOnlyList<TagOption> media,
        IReadOnlyDictionary<int, int> ratings,
        int classicCount,
        int favouriteCount,
        int adultCount,
        int playableCount,
        int originalCount,
        int cpcPlusCount,
        int gamesWithoutFile)
    {
        Languages = languages;
        Media = media;
        Ratings = ratings;
        ClassicCount = classicCount;
        FavouriteCount = favouriteCount;
        AdultCount = adultCount;
        PlayableCount = playableCount;
        OriginalCount = originalCount;
        CpcPlusCount = cpcPlusCount;
        GamesWithoutFile = gamesWithoutFile;
    }

    public IReadOnlyList<TagOption> Languages { get; }

    public IReadOnlyList<TagOption> Media { get; }

    public IReadOnlyDictionary<int, int> Ratings { get; }

    public int ClassicCount { get; }

    public int FavouriteCount { get; }

    public int AdultCount { get; }

    public int PlayableCount { get; }

    public int OriginalCount { get; }

    public int CpcPlusCount { get; }

    /// <summary>Rows the database lists without a file, which no mode can copy.</summary>
    public int GamesWithoutFile { get; }

    /// <summary>
    /// The values of one axis in the shape the shared priority editor consumes. An unknown key yields an empty
    /// set, which leaves that editor with nothing to offer.
    /// </summary>
    public IReadOnlyDictionary<string, TagStatistics> ForCategory(string categoryKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryKey);

        IReadOnlyList<TagOption>? options =
            categoryKey.Equals(CpcTagCategories.Language, StringComparison.OrdinalIgnoreCase) ? Languages
            : categoryKey.Equals(CpcTagCategories.Media, StringComparison.OrdinalIgnoreCase) ? Media
            : null;

        return options is null
            ? new Dictionary<string, TagStatistics>(StringComparer.OrdinalIgnoreCase)
            : options.ToDictionary(
                option => option.Value,
                option => new TagStatistics(categoryKey, option.Value, option.ArchiveCount, option.ArchiveCount),
                StringComparer.OrdinalIgnoreCase);
    }

    public static CpcTagStatistics Build(IEnumerable<CpcGame> games)
    {
        ArgumentNullException.ThrowIfNull(games);

        Dictionary<string, int> languages = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> media = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<int, int> ratings = [];
        int classic = 0;
        int favourite = 0;
        int adult = 0;
        int playable = 0;
        int original = 0;
        int cpcPlus = 0;
        int withoutFile = 0;

        foreach (CpcGame game in games)
        {
            if (!game.HasFile)
            {
                withoutFile++;
            }

            string extension = game.Extension.TrimStart('.');
            if (extension.Length > 0)
            {
                media[extension] = media.TryGetValue(extension, out int count) ? count + 1 : 1;
            }

            foreach (string language in game.Languages)
            {
                languages[language] = languages.TryGetValue(language, out int count) ? count + 1 : 1;
            }

            ratings[game.Rating] = ratings.TryGetValue(game.Rating, out int rated) ? rated + 1 : 1;

            classic += game.Classic ? 1 : 0;
            favourite += game.Favourite ? 1 : 0;
            adult += game.Adult ? 1 : 0;
            playable += game.Playable ? 1 : 0;
            original += game.Original ? 1 : 0;
            cpcPlus += game.IsCpcPlus ? 1 : 0;
        }

        return new CpcTagStatistics(
            ToOptions(languages, CpcSelectionCriteria.DefaultLanguagePriority),
            ToOptions(media, CpcSelectionCriteria.DefaultMediaPriority),
            ratings,
            classic,
            favourite,
            adult,
            playable,
            original,
            cpcPlus,
            withoutFile);
    }

    /// <summary>Known values first in their default order, then everything else by count.</summary>
    private static IReadOnlyList<TagOption> ToOptions(
        Dictionary<string, int> counts,
        IReadOnlyList<string> priority)
    {
        List<TagOption> options = [];

        foreach (string value in priority)
        {
            if (counts.TryGetValue(value, out int count))
            {
                options.Add(new TagOption(value.ToUpperInvariant(), count));
            }
        }

        IEnumerable<KeyValuePair<string, int>> remaining = counts
            .Where(pair => !priority.Contains(pair.Key, StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, int> pair in remaining)
        {
            options.Add(new TagOption(pair.Key.ToUpperInvariant(), pair.Value));
        }

        return options;
    }
}
