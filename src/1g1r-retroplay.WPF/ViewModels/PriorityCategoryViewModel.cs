using System.Collections.ObjectModel;

using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>
/// One priority axis on the home page: available values on the left, ordered priorities on the right.
/// </summary>
public sealed partial class PriorityCategoryViewModel : ObservableObject
{
    private readonly Action _changed;

    public PriorityCategoryViewModel(TagCategory category, Action changed)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(changed);

        Category = category;
        _changed = changed;
        Available = [];
        Priority = [];
        IsExpanded = false;

        Priority.CollectionChanged += (_, _) => OnPropertyChanged(nameof(OrderSummary));
    }

    public TagCategory Category { get; }

    public string Key => Category.Key;

    public string DisplayName => Category.DisplayName;

    public string Description => Category.Description;

    public bool IsVersion => Category.IsVersion;

    /// <summary>
    /// "Remove all" only makes sense for the language axis, where a long list of values is common.
    /// </summary>
    public bool CanRemoveAll => Key.Equals(TagCategories.Language, StringComparison.OrdinalIgnoreCase);

    public ObservableCollection<TagOption> Available { get; }

    public ObservableCollection<TagOption> Priority { get; }

    [ObservableProperty]
    public partial TagOption? SelectedAvailable { get; set; }

    [ObservableProperty]
    public partial TagOption? SelectedPriority { get; set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    public string ChevronGlyph => IsExpanded ? "\u25BE" : "\u25B8";

    public string OrderSummary => Priority.Count == 0
        ? "No priorities: archives are chosen by version, then filename."
        : string.Join(" > ", Priority.Select(option => option.Value));

    public IReadOnlyList<string> OrderedValues => Priority.Select(option => option.Value).ToList();

    /// <summary>
    /// Re-applies a saved order on top of the defaults built by <see cref="SetStatistics"/>. Values the
    /// DAT does not offer are ignored; everything not named in <paramref name="values"/> goes back to
    /// Available, so an empty list clears the axis.
    /// </summary>
    public void ApplyOrder(IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        List<TagOption> ordered = [];
        foreach (string value in values)
        {
            TagOption? option = Priority.FirstOrDefault(candidate => Matches(candidate, value))
                ?? Available.FirstOrDefault(candidate => Matches(candidate, value));

            if (option is not null && !ordered.Contains(option))
            {
                ordered.Add(option);
            }
        }

        if (values.Count > 0)
        {
            InsertMissingNoTag(ordered);
        }

        foreach (TagOption option in Priority.ToList())
        {
            if (!ordered.Contains(option))
            {
                Priority.Remove(option);
                Available.Add(option);
            }
        }

        foreach (TagOption option in ordered)
        {
            Available.Remove(option);
        }

        Priority.Clear();
        foreach (TagOption option in ordered)
        {
            Priority.Add(option);
        }

        SortAvailable();
        SelectedPriority = Priority.Count > 0 ? Priority[0] : null;
        SelectedAvailable = Available.Count > 0 ? Available[0] : null;
        NotifyChanged();
    }

    /// <summary>
    /// A settings file written before "(no tag)" existed cannot mention it, so put it back at its default
    /// position instead of silently dropping it to the end of the list on the next start.
    /// </summary>
    private void InsertMissingNoTag(List<TagOption> ordered)
    {
        if (ordered.Any(option => Matches(option, TagCategories.NoTag)))
        {
            return;
        }

        int defaultIndex = Category.DefaultValues
            .ToList()
            .FindIndex(value => string.Equals(value, TagCategories.NoTag, StringComparison.OrdinalIgnoreCase));

        if (defaultIndex < 0)
        {
            return;
        }

        TagOption? noTag = Priority.FirstOrDefault(option => Matches(option, TagCategories.NoTag))
            ?? Available.FirstOrDefault(option => Matches(option, TagCategories.NoTag));

        if (noTag is null)
        {
            return;
        }

        HashSet<string> laterValues = Category.DefaultValues
            .Skip(defaultIndex + 1)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int insertAt = ordered.FindIndex(option => laterValues.Contains(option.Value));
        ordered.Insert(insertAt < 0 ? ordered.Count : insertAt, noTag);
    }

    private static bool Matches(TagOption option, string value) =>
        string.Equals(option.Value, value, StringComparison.OrdinalIgnoreCase);

    partial void OnIsExpandedChanged(bool value) => OnPropertyChanged(nameof(ChevronGlyph));

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    public void SetStatistics(IReadOnlyDictionary<string, TagStatistics> statistics)
    {
        ArgumentNullException.ThrowIfNull(statistics);

        Available.Clear();
        Priority.Clear();
        SelectedAvailable = null;
        SelectedPriority = null;

        List<TagOption> options = [];
        if (IsVersion)
        {
            options.Add(new TagOption("Release", GetCount(statistics, "Release")));
            options.Add(new TagOption("PreRelease", GetCount(statistics, "PreRelease")));
        }
        else
        {
            foreach (TagStatistics statistic in statistics.Values
                .OrderByDescending(value => value.ArchiveCount)
                .ThenBy(value => value.Value, StringComparer.OrdinalIgnoreCase))
            {
                options.Add(new TagOption(statistic.Value, statistic.ArchiveCount));
            }

            // Defaults such as "En" are implicit in the DAT, so add them even when no tag carries them.
            foreach (string defaultValue in Category.DefaultValues)
            {
                if (!options.Any(option => string.Equals(option.Value, defaultValue, StringComparison.OrdinalIgnoreCase)))
                {
                    options.Add(new TagOption(defaultValue, 0));
                }
            }
        }

        List<TagOption> priority = [];
        foreach (string defaultValue in Category.DefaultValues)
        {
            TagOption? option = options.FirstOrDefault(candidate =>
                string.Equals(candidate.Value, defaultValue, StringComparison.OrdinalIgnoreCase));
            if (option is not null)
            {
                priority.Add(option);
            }
        }

        foreach (TagOption option in options)
        {
            if (!priority.Contains(option))
            {
                Available.Add(option);
            }
        }

        foreach (TagOption option in priority)
        {
            Priority.Add(option);
        }

        SelectedAvailable = Available.Count > 0 ? Available[0] : null;
        SelectedPriority = Priority.Count > 0 ? Priority[0] : null;
        NotifyChanged();
    }

    [RelayCommand]
    private void Add()
    {
        if (SelectedAvailable is null)
        {
            return;
        }

        TagOption option = SelectedAvailable;
        Available.Remove(option);
        Priority.Add(option);
        SelectedPriority = option;
        SelectedAvailable = Available.Count > 0 ? Available[0] : null;
        NotifyChanged();
    }

    [RelayCommand]
    private void Remove()
    {
        if (SelectedPriority is null)
        {
            return;
        }

        TagOption option = SelectedPriority;
        Priority.Remove(option);
        Available.Add(option);
        SelectedAvailable = option;
        SelectedPriority = Priority.Count > 0 ? Priority[0] : null;
        NotifyChanged();
    }

    [RelayCommand]
    private void AddAll()
    {
        foreach (TagOption option in Available.ToList())
        {
            Available.Remove(option);
            Priority.Add(option);
        }

        SelectedAvailable = null;
        SelectedPriority = Priority.Count > 0 ? Priority[0] : null;
        NotifyChanged();
    }

    [RelayCommand]
    private void RemoveAll()
    {
        if (Priority.Count == 0)
        {
            return;
        }

        foreach (TagOption option in Priority)
        {
            Available.Add(option);
        }

        Priority.Clear();
        SortAvailable();
        SelectedPriority = null;
        SelectedAvailable = Available.Count > 0 ? Available[0] : null;
        NotifyChanged();
    }

    private void SortAvailable()
    {
        List<TagOption> sorted = Available
            .OrderByDescending(option => option.ArchiveCount)
            .ThenBy(option => option.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Available.Clear();
        foreach (TagOption option in sorted)
        {
            Available.Add(option);
        }
    }

    [RelayCommand]
    private void MoveUp()
    {
        if (SelectedPriority is null)
        {
            return;
        }

        int index = Priority.IndexOf(SelectedPriority);
        if (index > 0)
        {
            Priority.Move(index, index - 1);
            NotifyChanged();
        }
    }

    [RelayCommand]
    private void MoveDown()
    {
        if (SelectedPriority is null)
        {
            return;
        }

        int index = Priority.IndexOf(SelectedPriority);
        if (index >= 0 && index < Priority.Count - 1)
        {
            Priority.Move(index, index + 1);
            NotifyChanged();
        }
    }

    private static int GetCount(IReadOnlyDictionary<string, TagStatistics> statistics, string value) =>
        statistics.TryGetValue(value, out TagStatistics? statistic) ? statistic.ArchiveCount : 0;

    private void NotifyChanged() => _changed();
}
