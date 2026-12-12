using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;

using _1g1r_retroplay.Core.Services;
using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Selection;
using _1g1r_retroplay.Core.WHDLoad.Tags;
using _1g1r_retroplay.WPF.Services;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace _1g1r_retroplay.WPF.ViewModels;

public partial class AmigaViewModel : ViewModelBase
{
    private const string DatFilter = "Logiqx DAT files (*.dat)|*.dat|All files (*.*)|*.*";
    private const string ListFilter = "WHDLoad-Download-Tool lists (*.lst)|*.lst|All files (*.*)|*.*";

    private readonly IWelcomeService _welcomeService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IWhdLoadService _whdLoadService;
    private readonly IUserSettingsService _userSettingsService;

    private DatParseResult? _parseResult;
    private bool _isLoading;

    public AmigaViewModel(
        IWelcomeService welcomeService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        IWhdLoadService whdLoadService,
        IUserSettingsService userSettingsService)
    {
        _welcomeService = welcomeService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _whdLoadService = whdLoadService;
        _userSettingsService = userSettingsService;

        Priorities = [];
        foreach (TagCategory category in TagCategories.PriorityCategories)
        {
            Priorities.Add(new PriorityCategoryViewModel(category, OnPrioritiesChanged));
        }

        DatSummary = "No DAT loaded.";
        SelectionSummary = "Load a DAT to see how many archives would be selected.";
        PrioritiesSummary = "Load a DAT to configure priorities.";
        UnclassifiedTagsText = string.Empty;
        OutputComment = string.Empty;

        Title = "Amiga (Turran FTP Retroplay)";

        UserSettings settings = _userSettingsService.Current;

        // Restoring must not write the file back: the fields that are not assigned yet would clobber it.
        _isLoading = true;
        try
        {
            OnePerGroup = settings.OnePerGroup;
            ExcludeDemos = settings.ExcludeDemos;
            ExcludeNonEnglish = settings.ExcludeNonEnglish;
            PreferLatestVersion = settings.PreferLatestVersion;
            WriteReport = settings.WriteReport;
            DatPath = settings.DatPath;
        }
        finally
        {
            _isLoading = false;
        }

        if (!string.IsNullOrWhiteSpace(settings.DatPath) && File.Exists(settings.DatPath))
        {
            LoadDatFile(settings.DatPath);
        }
    }

    public ObservableCollection<PriorityCategoryViewModel> Priorities { get; }

    public string WelcomeMessage => _welcomeService.GetWelcomeMessage();

    [ObservableProperty]
    public partial string? DatPath { get; set; }

    [ObservableProperty]
    public partial string? DatSummary { get; set; }

    [ObservableProperty]
    public partial string? SelectionSummary { get; set; }

    [ObservableProperty]
    public partial string? PrioritiesSummary { get; set; }

    [ObservableProperty]
    public partial string? UnclassifiedTagsText { get; set; }

    [ObservableProperty]
    public partial string? OutputComment { get; set; }

    [ObservableProperty]
    public partial bool OnePerGroup { get; set; }

    [ObservableProperty]
    public partial bool ExcludeDemos { get; set; }

    [ObservableProperty]
    public partial bool ExcludeNonEnglish { get; set; }

    [ObservableProperty]
    public partial bool PreferLatestVersion { get; set; }

    [ObservableProperty]
    public partial bool WriteReport { get; set; }

    [ObservableProperty]
    public partial bool HasDat { get; set; }

    [ObservableProperty]
    public partial bool CanCreateList { get; set; }

    [RelayCommand]
    private void LoadDat()
    {
        string? path = _fileDialogService.ShowOpenFile(
            "Select a Retroplay WHDLoad DAT",
            DatFilter,
            DatPath is null ? null : Path.GetDirectoryName(DatPath));

        if (!string.IsNullOrWhiteSpace(path))
        {
            LoadDatFile(path);
        }
    }

    [RelayCommand]
    private void CreateList()
    {
        if (_parseResult is null || _parseResult.Archives.Count == 0)
        {
            _dialogService.ShowInformation("No DAT loaded", "Load a Retroplay WHDLoad DAT before creating a list.");
            return;
        }

        string? path = _fileDialogService.ShowSaveFile(
            "Save WHDLoad-Download-Tool list",
            ListFilter,
            "whdload-1g1r.lst",
            _userSettingsService.Current.LastListDirectory
                ?? (DatPath is null ? null : Path.GetDirectoryName(DatPath)));

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            SelectionCriteria criteria = BuildCriteria();
            SelectionResult result = _whdLoadService.Select(_parseResult.Archives, criteria);
            _whdLoadService.WriteList(path, result.Selected, BuildComment(result));

            string? reportPath = null;
            if (WriteReport)
            {
                reportPath = BuildReportPath(path);
                _whdLoadService.WriteReport(reportPath, result, criteria, DatPath);
            }

            string message = $"{result.Selected.Count:N0} archives written to:\n{path}";
            if (reportPath is not null)
            {
                message += $"\n\nReport written to:\n{reportPath}";
            }

            _userSettingsService.Current.LastListDirectory = Path.GetDirectoryName(path);
            PersistSettings();

            _dialogService.ShowInformation("List created", message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogService.ShowMessage(new MessageBoxRequest($"Could not write the list file.\n\n{exception.Message}")
            {
                Title = "Save failed",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Error,
            });
        }
    }

    partial void OnOnePerGroupChanged(bool value) => OnSelectionOptionChanged();

    partial void OnExcludeDemosChanged(bool value) => OnSelectionOptionChanged();

    partial void OnExcludeNonEnglishChanged(bool value) => OnSelectionOptionChanged();

    partial void OnPreferLatestVersionChanged(bool value) => OnSelectionOptionChanged();

    partial void OnWriteReportChanged(bool value)
    {
        if (!_isLoading)
        {
            PersistSettings();
        }
    }

    [RelayCommand]
    private void ExpandAll()
    {
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            priority.IsExpanded = true;
        }
    }

    [RelayCommand]
    private void CollapseAll()
    {
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            priority.IsExpanded = false;
        }
    }

    private void LoadDatFile(string path)
    {
        try
        {
            DatParseResult parseResult = _whdLoadService.LoadDat(path);
            DatStatistics statistics = _whdLoadService.BuildStatistics(parseResult);

            _parseResult = parseResult;
            DatPath = path;
            HasDat = true;
            CanCreateList = parseResult.Archives.Count > 0;
            DatSummary = BuildDatSummary(statistics);

            _isLoading = true;
            try
            {
                ApplyStatistics(statistics);
            }
            finally
            {
                _isLoading = false;
            }

            UpdateSelectionSummary();
            PersistSettings();
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _parseResult = null;
            HasDat = false;
            CanCreateList = false;
            DatSummary = "No DAT loaded.";
            SelectionSummary = "Load a DAT to see how many archives would be selected.";
            PrioritiesSummary = "Load a DAT to configure priorities.";

            _dialogService.ShowMessage(new MessageBoxRequest($"Could not load the DAT file.\n\n{exception.Message}")
            {
                Title = "Load failed",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Error,
            });
        }
    }

    private void ApplyStatistics(DatStatistics statistics)
    {
        Dictionary<string, Dictionary<string, TagStatistics>> byCategory = new(StringComparer.OrdinalIgnoreCase);
        foreach (TagStatistics tag in statistics.TagStatistics)
        {
            if (!byCategory.TryGetValue(tag.CategoryKey, out Dictionary<string, TagStatistics>? values))
            {
                values = new Dictionary<string, TagStatistics>(StringComparer.OrdinalIgnoreCase);
                byCategory[tag.CategoryKey] = values;
            }

            values[tag.Value] = tag;
        }

        // Deserialized dictionaries lose their comparer, so index the saved orders case-insensitively here.
        Dictionary<string, List<string>> savedOrders = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, List<string>> pair in _userSettingsService.Current.Priorities)
        {
            if (pair.Value is not null)
            {
                savedOrders[pair.Key] = pair.Value;
            }
        }

        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            Dictionary<string, TagStatistics> values = byCategory.TryGetValue(priority.Key, out Dictionary<string, TagStatistics>? categoryValues)
                ? categoryValues
                : new Dictionary<string, TagStatistics>(StringComparer.OrdinalIgnoreCase);

            priority.SetStatistics(values);

            if (savedOrders.TryGetValue(priority.Key, out List<string>? savedOrder))
            {
                priority.ApplyOrder(savedOrder);
            }
        }

        UnclassifiedTagsText = statistics.UnclassifiedTags.Count == 0
            ? "All tags were recognised."
            : "Unrecognised tags (kept as-is): " + string.Join(", ", statistics.UnclassifiedTags);
    }

    private void OnPrioritiesChanged()
    {
        if (!_isLoading)
        {
            UpdateSelectionSummary();
            PersistSettings();
        }
    }

    private void OnSelectionOptionChanged()
    {
        if (!_isLoading)
        {
            UpdateSelectionSummary();
            PersistSettings();
        }
    }

    private void PersistSettings()
    {
        if (_isLoading)
        {
            return;
        }

        UserSettings settings = _userSettingsService.Current;
        settings.DatPath = DatPath;
        settings.OnePerGroup = OnePerGroup;
        settings.ExcludeDemos = ExcludeDemos;
        settings.ExcludeNonEnglish = ExcludeNonEnglish;
        settings.PreferLatestVersion = PreferLatestVersion;
        settings.WriteReport = WriteReport;

        // Without a DAT the priority lists are empty, so saving them would erase the user's setup.
        if (_parseResult is not null)
        {
            settings.Priorities = Priorities.ToDictionary(
                priority => priority.Key,
                priority => priority.OrderedValues.ToList(),
                StringComparer.OrdinalIgnoreCase);
        }

        _userSettingsService.Save();
    }

    private void UpdateSelectionSummary()
    {
        if (_parseResult is null)
        {
            SelectionSummary = "Load a DAT to see how many archives would be selected.";
            return;
        }

        SelectionResult result = _whdLoadService.Select(_parseResult.Archives, BuildCriteria());
        SelectionSummary = $"{result.Selected.Count:N0} archives selected from {result.GroupCount:N0} games";
        PrioritiesSummary = BuildPrioritiesSummary();
    }

    private SelectionCriteria BuildCriteria()
    {
        Dictionary<string, IReadOnlyList<string>> priorities = new(StringComparer.OrdinalIgnoreCase);
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            priorities[priority.Key] = priority.OrderedValues;
        }

        return new SelectionCriteria
        {
            Priorities = priorities,
            OnePerGroup = OnePerGroup,
            ExcludeDemos = ExcludeDemos,
            ExcludeNonEnglish = ExcludeNonEnglish,
            PreferLatestVersion = PreferLatestVersion,
        };
    }

    private string BuildPrioritiesSummary()
    {
        List<string> parts = [];
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            if (priority.Priority.Count == 0)
            {
                continue;
            }

            parts.Add($"{priority.DisplayName}: {string.Join(" > ", priority.Priority.Select(option => option.Value))}");
        }

        return parts.Count == 0
            ? "No priorities set. Archives are chosen by latest version and filename."
            : string.Join(Environment.NewLine, parts);
    }

    private static string BuildReportPath(string listPath)
    {
        string directory = Path.GetDirectoryName(listPath) ?? string.Empty;
        string name = Path.GetFileNameWithoutExtension(listPath) + " report.txt";
        return Path.Combine(directory, name);
    }

    private static string BuildDatSummary(DatStatistics statistics)
    {
        string summary = $"{statistics.ArchiveCount:N0} archives in {statistics.GroupCount:N0} games";
        if (statistics.UnparsedFileNameCount > 0)
        {
            summary += $" ({statistics.UnparsedFileNameCount:N0} rom names were not WHDLoad filenames and were skipped)";
        }

        return summary;
    }

    private string BuildComment(SelectionResult result)
    {
        StringBuilder builder = new();
        builder.Append("1G1R list generated by 1g1r-retroplay on ")
            .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            .AppendLine();
        builder.Append("Source DAT: ").Append(DatPath ?? "(unknown)").AppendLine();
        builder.Append("Games: ").Append(result.GroupCount.ToString("N0", CultureInfo.InvariantCulture))
            .Append("; archives: ").Append(result.Selected.Count.ToString("N0", CultureInfo.InvariantCulture))
            .Append("; one per game: ").Append(OnePerGroup)
            .Append("; exclude demos/previews: ").Append(ExcludeDemos)
            .Append("; exclude non-English: ").Append(ExcludeNonEnglish)
            .Append("; prefer latest version: ").Append(PreferLatestVersion)
            .AppendLine();

        if (!string.IsNullOrWhiteSpace(OutputComment))
        {
            builder.Append(OutputComment).AppendLine();
        }

        return builder.ToString();
    }
}
