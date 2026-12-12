using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;

using _1g1r_retroplay.Core.GamebaseST.Models;
using _1g1r_retroplay.Core.GamebaseST.Output;
using _1g1r_retroplay.Core.GamebaseST.Parsing;
using _1g1r_retroplay.Core.GamebaseST.Selection;
using _1g1r_retroplay.Core.GamebaseST.Tags;
using _1g1r_retroplay.Core.Services;
using _1g1r_retroplay.Core.WHDLoad.Models;
using _1g1r_retroplay.Core.WHDLoad.Tags;
using _1g1r_retroplay.WPF.Services;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>
/// The Atari ST page: scan a GamebaseST collection, pick one playable archive per game and write the set out.
/// </summary>
public partial class AtariStViewModel : ViewModelBase, IBusyPage
{
    private const string ReportFileName = "gamebasest report.txt";

    private readonly IGamebaseStService _gamebaseService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IUserSettingsService _userSettingsService;
    private readonly ILogger<AtariStViewModel> _logger;

    private GamebaseScanResult? _scanResult;

    /// <summary>
    /// True until the constructor has finished restoring. Starts true because the assignments before the
    /// restore block (the option pickers) would otherwise persist the defaults over the saved settings.
    /// </summary>
    private bool _isLoading = true;

    public AtariStViewModel(
        IGamebaseStService gamebaseService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        IUserSettingsService userSettingsService,
        ILogger<AtariStViewModel> logger)
    {
        _gamebaseService = gamebaseService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _userSettingsService = userSettingsService;
        _logger = logger;

        Priorities = [];
        foreach (TagCategory category in GamebaseTagCategories.PriorityCategories)
        {
            Priorities.Add(new PriorityCategoryViewModel(category, OnPrioritiesChanged));
        }

        OutputModes =
        [
            new OutputModeOption(
                GamebaseOutputMode.Copy,
                "Copy",
                "Copies each winning archive to the output folder. Works when the source and the output are on "
                + "different drives, which is the usual server layout."),
            new OutputModeOption(
                GamebaseOutputMode.CopyAndVerify,
                "Copy and verify",
                "Copies, then re-reads both files and compares SHA-256 hashes. Slower, but catches a bad disk."),
            new OutputModeOption(
                GamebaseOutputMode.Move,
                "Move",
                "Copies, verifies, then deletes the source. Use when the collection is disposable and you need "
                + "the disk space back. The source is only deleted after the copy verifies."),
            new OutputModeOption(
                GamebaseOutputMode.HardLink,
                "Hard link",
                "Creates a second name for the same file. Instant and uses no extra space, but only works when "
                + "source and output are on the same volume."),
        ];
        MultiDiskModes =
        [
            new MultiDiskOption(
                GamebaseMultiDiskMode.EmbedPlaylist,
                "Add an .m3u inside the zip (recommended)",
                "One flat zip per game, exactly as Romm and LaunchBox expect, with an .m3u playlist added as "
                + "the last file inside it. Tick LaunchBox's 'unzip ROMs before launching' and the playlist "
                + "lands beside the disks, so RetroArch gets a working Disk Control menu. The playlist is last "
                + "on purpose: a front end that does not unzip still picks a disk image first and boots as it "
                + "does today."),
            new MultiDiskOption(
                GamebaseMultiDiskMode.Unpack,
                "Unpack into a folder of disks plus an .m3u",
                "Replaces the zip with a folder holding the disk images and an .m3u beside them. Works with no "
                + "front end configuration at all, but the output is no longer a straight copy of the collection "
                + "and each game becomes a folder."),
            new MultiDiskOption(
                GamebaseMultiDiskMode.AsIs,
                "Leave the zip untouched",
                "A pure copy of the collection. Multi-disk games stop at disk one under RetroArch, because the "
                + "content loader takes only the first image out of a zip."),
        ];

        Title = "Atari ST (GamebaseST)";
        ScanSummary = "Choose the Games folder of a GamebaseST collection.";
        SelectionSummary = "Scan a collection to see how many games would be selected.";
        PrioritiesSummary = "Scan a collection to configure priorities.";
        UnrecognisedTagsText = string.Empty;
        PreviewSummary = string.Empty;
        ProgressText = string.Empty;
        SelectedOutputMode = OutputModes[0];

        UserSettings settings = _userSettingsService.Current;

        // Restoring must not write the file back: the fields that are not assigned yet would clobber it.
        try
        {
            GamesRoot = settings.GamesRoot;
            OutputFolder = settings.LastOutputDirectory;
            OnePerGroup = settings.GamebaseOnePerGroup;
            ExcludeDemos = settings.GamebaseExcludeDemos;
            ExcludeNonEnglish = settings.GamebaseExcludeNonEnglish;
            PreferLatestVersion = settings.GamebasePreferLatestVersion;
            PreferFewerDisks = settings.GamebasePreferFewerDisks;
            TreatPublisherAsIdentity = settings.GamebaseTreatPublisherAsIdentity;
            SelectedMultiDiskMode = MultiDiskModes.FirstOrDefault(option => option.Mode == settings.GamebaseMultiDiskMode)
                ?? MultiDiskModes[0];
            PreserveTierFolders = settings.GamebasePreserveTierFolders;
            WriteReport = settings.GamebaseWriteReport;
            WriteManifest = settings.GamebaseWriteManifest;
            SelectedOutputMode = OutputModes.FirstOrDefault(option => option.Mode == settings.GamebaseOutputMode)
                ?? OutputModes[0];
        }
        finally
        {
            _isLoading = false;
        }
    }

    public ObservableCollection<PriorityCategoryViewModel> Priorities { get; }

    public IReadOnlyList<OutputModeOption> OutputModes { get; }

    public IReadOnlyList<MultiDiskOption> MultiDiskModes { get; }


    [ObservableProperty]
    public partial string? GamesRoot { get; set; }

    [ObservableProperty]
    public partial string? OutputFolder { get; set; }

    [ObservableProperty]
    public partial string? ScanSummary { get; set; }

    [ObservableProperty]
    public partial string? SelectionSummary { get; set; }

    [ObservableProperty]
    public partial string? PrioritiesSummary { get; set; }

    [ObservableProperty]
    public partial string? UnrecognisedTagsText { get; set; }

    [ObservableProperty]
    public partial string? PreviewSummary { get; set; }

    [ObservableProperty]
    public partial string? ProgressText { get; set; }

    [ObservableProperty]
    public partial string? BusyTitle { get; set; }

    [ObservableProperty]
    public partial double BusyPercent { get; set; }

    [ObservableProperty]
    public partial bool IsBusyIndeterminate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Every control on the page binds to this, so a scan or a write cannot be started twice and the options
    /// cannot be changed while a copy is running.
    /// </summary>
    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    public partial bool HasCollection { get; set; }

    [ObservableProperty]
    public partial bool CanCreateSet { get; set; }

    [ObservableProperty]
    public partial bool OnePerGroup { get; set; }

    [ObservableProperty]
    public partial bool ExcludeDemos { get; set; }

    [ObservableProperty]
    public partial bool ExcludeNonEnglish { get; set; }

    [ObservableProperty]
    public partial bool PreferLatestVersion { get; set; }

    [ObservableProperty]
    public partial bool PreferFewerDisks { get; set; }

    [ObservableProperty]
    public partial bool TreatPublisherAsIdentity { get; set; }

    [ObservableProperty]
    public partial MultiDiskOption? SelectedMultiDiskMode { get; set; }

    [ObservableProperty]
    public partial bool PreserveTierFolders { get; set; }

    [ObservableProperty]
    public partial bool WriteReport { get; set; }

    [ObservableProperty]
    public partial bool WriteManifest { get; set; }

    [ObservableProperty]
    public partial OutputModeOption? SelectedOutputMode { get; set; }

    [RelayCommand]
    private async Task BrowseGamesRootAsync()
    {
        string? path = _fileDialogService.ShowFolder(
            "Select the GamebaseST Games folder",
            GamesRoot is null ? null : Path.GetDirectoryName(GamesRoot) ?? GamesRoot);

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await ScanAsync(path).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task RescanAsync()
    {
        if (!string.IsNullOrWhiteSpace(GamesRoot))
        {
            await ScanAsync(GamesRoot).ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private void BrowseOutputFolder()
    {
        string? path = _fileDialogService.ShowFolder("Select where to write the set", OutputFolder);

        if (!string.IsNullOrWhiteSpace(path))
        {
            OutputFolder = path;
            PersistSettings();
            UpdatePreview();
        }
    }

    /// <summary>
    /// Writes the decision report without touching any archives. This is the dry run: every choice and every
    /// rejection is listed, and nothing is copied.
    /// </summary>
    [RelayCommand]
    private void PreviewReport()
    {
        if (_scanResult is null)
        {
            _dialogService.ShowInformation("Nothing scanned", "Choose a GamebaseST Games folder first.");
            return;
        }

        string defaultName = ReportFileName;
        string? path = _fileDialogService.ShowSaveFile(
            "Save the decision report",
            "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            defaultName,
            OutputFolder ?? (GamesRoot is null ? null : Path.GetDirectoryName(GamesRoot)));

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            GamebaseSelectionCriteria criteria = BuildCriteria();
            GamebaseSelectionResult result = _gamebaseService.Select(_scanResult.Entries, criteria);
            _gamebaseService.WriteReport(path, result, criteria, GamesRoot);

            string message =
                $"{result.Selected.Count:N0} games selected, {result.Excluded.Count:N0} archives excluded.\n\n"
                + $"Report written to:\n{path}\n\nOpen it now?";

            if (_dialogService.AskForConfirmation("Preview written", message))
            {
                OpenInShell(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogService.ShowMessage(new MessageBoxRequest($"Could not write the report.\n\n{exception.Message}")
            {
                Title = "Preview failed",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Error,
            });
        }
    }

    [RelayCommand]
    private async Task CreateSetAsync()
    {
        if (_scanResult is null || _scanResult.Entries.Count == 0)
        {
            _dialogService.ShowInformation("Nothing scanned", "Choose a GamebaseST Games folder first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            _dialogService.ShowInformation("No output folder", "Choose where the set should be written.");
            return;
        }

        if (IsSameFolder(GamesRoot, OutputFolder))
        {
            _dialogService.ShowMessage(new MessageBoxRequest(
                "The output folder is inside the collection you are reading from. Choose a different folder so "
                + "the source cannot be overwritten.")
            {
                Title = "Choose another folder",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Warning,
            });
            return;
        }

        if (!_dialogService.AskForConfirmation(
            "Write the set?",
            $"{_scanResult.Entries.Count:N0} archives will be considered and the winners written to:\n"
            + $"{OutputFolder}\n\nMode: {SelectedOutputMode?.DisplayName ?? "Copy"}"))
        {
            return;
        }

        try
        {
            GamebaseSelectionCriteria criteria = BuildCriteria();
            GamebaseSelectionResult result = _gamebaseService.Select(_scanResult.Entries, criteria);
            GamebaseOutputOptions options = BuildOutputOptions();

            IsBusy = true;
            CanCreateSet = false;
            IsBusyIndeterminate = true;
            BusyPercent = 0;
            BusyTitle = "Writing the set";

            Progress<GamebaseOutputProgress> progress = new(item =>
                ReportProgress("Writing the set", item.Processed, item.Total, Path.GetFileName(item.CurrentFile)));

            GamebaseOutputResult outputResult = await Task
                .Run(() => _gamebaseService.WriteOutput(result.Selected, options, progress))
                .ConfigureAwait(true);

            string? reportPath = null;
            if (WriteReport)
            {
                reportPath = Path.Combine(OutputFolder!, ReportFileName);
                _gamebaseService.WriteReport(reportPath, result, criteria, GamesRoot);
            }

            _userSettingsService.Current.LastOutputDirectory = OutputFolder;
            PersistSettings();

            string message =
                $"{outputResult.WrittenCount:N0} files written ({FormatSize(outputResult.BytesWritten)})\n"
                + $"{outputResult.AlreadyPresentCount:N0} already present\n"
                + $"{outputResult.FailedCount:N0} failed\n\n"
                + $"Output:\n{OutputFolder}";

            if (outputResult.ManifestPath is not null)
            {
                message += $"\n\nManifest:\n{outputResult.ManifestPath}";
            }

            if (reportPath is not null)
            {
                message += $"\n\nReport:\n{reportPath}";
            }

            if (outputResult.FailedCount > 0)
            {
                _dialogService.ShowMessage(new MessageBoxRequest(message)
                {
                    Title = "Set created with errors",
                    Buttons = MessageBoxButton.OK,
                    Image = MessageBoxImage.Warning,
                });
            }
            else
            {
                _dialogService.ShowInformation("Set created", message);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogService.ShowMessage(new MessageBoxRequest($"Could not write the set.\n\n{exception.Message}")
            {
                Title = "Write failed",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Error,
            });
        }
        finally
        {
            IsBusy = false;
            IsBusyIndeterminate = false;
            BusyPercent = 0;
            BusyTitle = null;
            ProgressText = string.Empty;
            UpdatePreview();
        }
    }

    partial void OnOnePerGroupChanged(bool value) => OnSelectionOptionChanged();

    partial void OnExcludeDemosChanged(bool value) => OnSelectionOptionChanged();

    partial void OnExcludeNonEnglishChanged(bool value) => OnSelectionOptionChanged();

    partial void OnPreferLatestVersionChanged(bool value) => OnSelectionOptionChanged();

    partial void OnPreferFewerDisksChanged(bool value) => OnSelectionOptionChanged();

    partial void OnTreatPublisherAsIdentityChanged(bool value) => OnSelectionOptionChanged();

    partial void OnSelectedMultiDiskModeChanged(MultiDiskOption? value) => OnOutputOptionChanged();

    partial void OnPreserveTierFoldersChanged(bool value) => OnOutputOptionChanged();

    partial void OnSelectedOutputModeChanged(OutputModeOption? value) => OnOutputOptionChanged();

    partial void OnWriteReportChanged(bool value)
    {
        if (!_isLoading)
        {
            PersistSettings();
        }
    }

    partial void OnWriteManifestChanged(bool value)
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

    private async Task ScanAsync(string path)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        CanCreateSet = false;
        HasCollection = false;
        ScanSummary = "Scanning...";
        SelectionSummary = string.Empty;
        PreviewSummary = string.Empty;
        IsBusyIndeterminate = true;
        BusyPercent = 0;
        BusyTitle = "Scanning the collection";

        try
        {
            Progress<GamebaseScanProgress> progress = new(item =>
                ReportProgress("Scanning the collection", item.Processed, item.Total, item.CurrentFile));

            GamebaseScanResult result = await Task
                .Run(() => _gamebaseService.Scan(path, progress))
                .ConfigureAwait(true);

            _scanResult = result;
            GamesRoot = path;
            HasCollection = result.Entries.Count > 0;
            ScanSummary = BuildScanSummary(result);

            _isLoading = true;
            try
            {
                ApplyStatistics(_gamebaseService.BuildStatistics(result.Entries));
            }
            finally
            {
                _isLoading = false;
            }

            UpdateSelectionSummary();
            UpdatePreview();
            PersistSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not scan {Path}", path);

            _scanResult = null;
            HasCollection = false;
            ScanSummary = "Choose the Games folder of a GamebaseST collection.";
            SelectionSummary = "Scan a collection to see how many games would be selected.";

            _dialogService.ShowMessage(new MessageBoxRequest($"Could not scan the collection.\n\n{exception.Message}")
            {
                Title = "Scan failed",
                Buttons = MessageBoxButton.OK,
                Image = MessageBoxImage.Error,
            });
        }
        finally
        {
            IsBusy = false;
            IsBusyIndeterminate = false;
            BusyPercent = 0;
            BusyTitle = null;
            ProgressText = string.Empty;
        }
    }

    /// <summary>
    /// Keeps the busy panel in step with the worker. A total of zero means the count is not known yet, which
    /// shows the bar as a spinner instead of a false 0%.
    /// </summary>
    private void ReportProgress(string title, int processed, int total, string? currentFile)
    {
        BusyTitle = title;
        IsBusyIndeterminate = total <= 0;
        BusyPercent = total <= 0 ? 0 : Math.Clamp(processed * 100d / total, 0, 100);
        ProgressText = total <= 0
            ? currentFile ?? string.Empty
            : $"{processed:N0} / {total:N0}  {currentFile}";
    }

    private void ApplyStatistics(GamebaseTagStatistics statistics)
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
        foreach (KeyValuePair<string, List<string>> pair in _userSettingsService.Current.GamebasePriorities)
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

        UnrecognisedTagsText = statistics.UnrecognisedTags.Count == 0
            ? "All tags were recognised."
            : $"{statistics.UnrecognisedTags.Count:N0} unrecognised tags (kept as part of the game identity): "
                + string.Join(", ", statistics.UnrecognisedTags);
    }

    private void OnPrioritiesChanged()
    {
        if (!_isLoading)
        {
            UpdateSelectionSummary();
            UpdatePreview();
            PersistSettings();
        }
    }

    private void OnSelectionOptionChanged()
    {
        if (!_isLoading)
        {
            UpdateSelectionSummary();
            UpdatePreview();
            PersistSettings();
        }
    }

    private void OnOutputOptionChanged()
    {
        if (!_isLoading)
        {
            UpdateSelectionSummary();
            UpdatePreview();
            PersistSettings();
        }
    }

    private void UpdateSelectionSummary()
    {
        if (_scanResult is null)
        {
            SelectionSummary = "Scan a collection to see how many games would be selected.";
            return;
        }

        GamebaseSelectionResult result = _gamebaseService.Select(_scanResult.Entries, BuildCriteria());
        int multiDisk = result.Selected.Count(entry => entry.DiskCount > 1);

        string multiDiskNote = multiDisk == 0
            ? string.Empty
            : SelectedMultiDiskMode?.Mode switch
            {
                GamebaseMultiDiskMode.Unpack => $"; {multiDisk:N0} are multi-disk and become folders with an .m3u",
                GamebaseMultiDiskMode.EmbedPlaylist => $"; {multiDisk:N0} are multi-disk and get an .m3u inside the zip",
                _ => $"; {multiDisk:N0} are multi-disk and stay untouched",
            };

        SelectionSummary =
            $"{result.Selected.Count:N0} games selected from {result.Groups.Count:N0} groups; "
            + $"{result.Excluded.Count:N0} archives excluded"
            + multiDiskNote;

        PrioritiesSummary = BuildPrioritiesSummary();
    }

    private void UpdatePreview()
    {
        if (_scanResult is null)
        {
            PreviewSummary = string.Empty;
            CanCreateSet = false;
            return;
        }

        try
        {
            GamebaseSelectionResult result = _gamebaseService.Select(_scanResult.Entries, BuildCriteria());

            // Deliberately no plan here: building one needs a destination, and the user usually picks the
            // games folder long before the output folder. The kind of every file is a property of the archive
            // and the mode, so the counts below are the same ones the plan would produce.
            GamebaseMultiDiskMode mode = SelectedMultiDiskMode?.Mode ?? GamebaseMultiDiskMode.EmbedPlaylist;
            int playlists = result.Selected.Count(entry =>
                GamebaseOutputWriter.ClassifyKind(entry, mode) == GamebaseOutputKind.Playlist);
            int embedded = result.Selected.Count(entry =>
                GamebaseOutputWriter.ClassifyKind(entry, mode) == GamebaseOutputKind.EmbeddedPlaylist);
            long bytes = result.Selected.Sum(entry => entry.Size);

            PreviewSummary = (playlists, embedded) switch
            {
                ( > 0, _) => $"{result.Selected.Count:N0} files ({playlists:N0} unpacked with an .m3u), {FormatSize(bytes)} before extraction",
                (_, > 0) => $"{result.Selected.Count:N0} archives ({embedded:N0} with an .m3u inside), {FormatSize(bytes)}, copied as-is",
                _ => $"{result.Selected.Count:N0} archives, {FormatSize(bytes)}, copied as-is",
            };

            if (string.IsNullOrWhiteSpace(OutputFolder))
            {
                PreviewSummary += " - choose an output folder to enable writing";
            }

            CanCreateSet = result.Selected.Count > 0 && !string.IsNullOrWhiteSpace(OutputFolder);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "Could not build the output plan");
            PreviewSummary = "Could not build the output plan.";
            CanCreateSet = false;
        }
    }

    private void PersistSettings()
    {
        if (_isLoading)
        {
            return;
        }

        UserSettings settings = _userSettingsService.Current;
        settings.GamesRoot = GamesRoot;
        settings.LastOutputDirectory = OutputFolder;
        settings.GamebaseOnePerGroup = OnePerGroup;
        settings.GamebaseExcludeDemos = ExcludeDemos;
        settings.GamebaseExcludeNonEnglish = ExcludeNonEnglish;
        settings.GamebasePreferLatestVersion = PreferLatestVersion;
        settings.GamebasePreferFewerDisks = PreferFewerDisks;
        settings.GamebaseTreatPublisherAsIdentity = TreatPublisherAsIdentity;
        settings.GamebaseMultiDiskMode = SelectedMultiDiskMode?.Mode ?? GamebaseMultiDiskMode.EmbedPlaylist;
        settings.GamebasePreserveTierFolders = PreserveTierFolders;
        settings.GamebaseWriteReport = WriteReport;
        settings.GamebaseWriteManifest = WriteManifest;
        settings.GamebaseOutputMode = SelectedOutputMode?.Mode ?? GamebaseOutputMode.Copy;

        // Without a scan the priority lists are empty, so saving them would erase the user's setup.
        if (_scanResult is not null)
        {
            settings.GamebasePriorities = Priorities.ToDictionary(
                priority => priority.Key,
                priority => priority.OrderedValues.ToList(),
                StringComparer.OrdinalIgnoreCase);
        }

        _userSettingsService.Save();
    }

    private GamebaseSelectionCriteria BuildCriteria()
    {
        Dictionary<string, IReadOnlyList<string>> priorities = new(StringComparer.OrdinalIgnoreCase);
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            priorities[priority.Key] = priority.OrderedValues;
        }

        return new GamebaseSelectionCriteria
        {
            Priorities = priorities,
            OnePerGroup = OnePerGroup,
            ExcludeDemos = ExcludeDemos,
            ExcludeNonEnglish = ExcludeNonEnglish,
            PreferLatestVersion = PreferLatestVersion,
            PreferFewerDisks = PreferFewerDisks,
            TreatPublisherAsIdentity = TreatPublisherAsIdentity,
        };
    }

    private GamebaseOutputOptions BuildOutputOptions() => new()
    {
        OutputFolder = OutputFolder ?? string.Empty,
        Mode = SelectedOutputMode?.Mode ?? GamebaseOutputMode.Copy,
        PreserveTierFolders = PreserveTierFolders,
        MultiDiskMode = SelectedMultiDiskMode?.Mode ?? GamebaseMultiDiskMode.EmbedPlaylist,
        WriteManifest = WriteManifest,
    };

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
            ? "No priorities set. Archives are chosen by tier, version and filename."
            : string.Join(Environment.NewLine, parts);
    }

    private static string BuildScanSummary(GamebaseScanResult result)
    {
        int diskImages = result.Entries.Sum(entry => entry.DiskCount);
        int multiDisk = result.Entries.Count(entry => entry.DiskCount > 1);

        List<string> parts = [];
        foreach (string tier in result.Entries
            .GroupBy(entry => entry.Tier, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => $"{group.Key} {group.Count():N0}"))
        {
            parts.Add(tier);
        }

        string summary =
            $"{result.Entries.Count:N0} archives ({string.Join(", ", parts)}); {diskImages:N0} disk images, "
            + $"{multiDisk:N0} archives hold more than one";

        if (result.MissingTiers.Count > 0)
        {
            summary += $"\nTier folders not found: {string.Join(", ", result.MissingTiers)}";
        }

        if (result.Skipped.Count > 0)
        {
            summary += $"\n{result.Skipped.Count:N0} files skipped (not game archives)";
        }

        return summary;
    }

    private static bool IsSameFolder(string? source, string? output)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(output))
        {
            return false;
        }

        static string Normalize(string path) =>
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)) + Path.DirectorySeparatorChar;

        try
        {
            return Normalize(output).StartsWith(Normalize(source), StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static void OpenInShell(string path)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The report is already written; failing to open it is not worth an error dialog.
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        int unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{value:0.#} {units[unit]}");
    }
}
