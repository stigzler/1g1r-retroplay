using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

using _1g1r_retroplay.Core.GamebaseCPC;
using _1g1r_retroplay.Core.GamebaseCPC.Output;
using _1g1r_retroplay.Core.GamebaseCPC.Parsing;
using _1g1r_retroplay.Core.GamebaseCPC.Selection;
using _1g1r_retroplay.Core.Services;
using _1g1r_retroplay.Core.WHDLoad.Tags;
using _1g1r_retroplay.WPF.Services;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>
/// The Amstrad CPC page: read a GameBase CPC install, resolve every database row to the files it needs and
/// write the set out in a RomM-friendly shape.
/// </summary>
/// <remarks>
/// This page has no ranking step, which is why it carries two exclusive modes instead of a priority list alone.
/// In <see cref="CpcSelectionMode.Mdb"/> the database decides everything and the tag panel is hidden; in
/// <see cref="CpcSelectionMode.User"/> the user's filters decide which row wins. Either way the files copied for
/// a row are the ones that row names, plus the other parts of the same set.
/// </remarks>
public partial class CpcViewModel : ViewModelBase, IBusyPage
{
    private const string ReportFileName = "gamebasecpc report.txt";
    private const string ManifestFileName = "gamebasecpc-manifest.csv";

    private readonly IGamebaseCpcService _cpcService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IUserSettingsService _userSettingsService;
    private readonly ILogger<CpcViewModel> _logger;

    private CpcCollection? _collection;
    private CpcSelectionResult? _selection;

    /// <summary>
    /// True until the constructor has finished restoring. Starts true because the assignments before the
    /// restore block (the option pickers) would otherwise persist the defaults over the saved settings.
    /// </summary>
    private bool _isLoading = true;

    public CpcViewModel(
        IGamebaseCpcService cpcService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        IUserSettingsService userSettingsService,
        ILogger<CpcViewModel> logger)
    {
        _cpcService = cpcService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _userSettingsService = userSettingsService;
        _logger = logger;

        Priorities = [];
        foreach (TagCategory category in CpcTagCategories.PriorityCategories)
        {
            Priorities.Add(new PriorityCategoryViewModel(category, OnPrioritiesChanged));
        }

        SelectionModes =
        [
            new CpcSelectionModeOption(
                CpcSelectionMode.Mdb,
                "Follow the database (recommended)",
                "Every row in the Games table is written, exactly as GameBase CPC lists it, and the file copied "
                + "for each row is the one the database names. Nothing is ranked or dropped. This is the set the "
                + "GameBase authors curated, so it is the one to pick unless you want to trim it."),
            new CpcSelectionModeOption(
                CpcSelectionMode.User,
                "Use my selections",
                "The tag priorities and the filters below decide which row wins for each title, and only the "
                + "winners are written. The files copied for a winner are still the ones its row names in the "
                + "database, so a multi-disk game is never cut short."),
        ];

        Layouts =
        [
            new CpcLayoutOption(
                CpcOutputLayout.RomM,
                "RomM / RetroArch (recommended)",
                "A single-file game sits at the root of the output folder. A multi-disk or multi-tape game gets "
                + "a folder of its own holding every part, plus an .m3u so the core's disk menu can swap them. "
                + "Two releases of the same game sit side by side, which is what RomM calls sibling roms."),
            new CpcLayoutOption(
                CpcOutputLayout.GameBase,
                "GameBase layout",
                "Keeps the collection's own shape: the # and A-Z letter folders and the original filenames. Use "
                + "this when you want the output to stay a drop-in replacement for the source."),
            new CpcLayoutOption(
                CpcOutputLayout.Flatten,
                "Everything in one folder",
                "Every file of every game lands in the root of the output folder with no subfolders. Only safe "
                + "when the filenames do not collide, which for this collection they mostly do not; any clash "
                + "gets a (2) suffix."),
        ];

        CopyModes =
        [
            new CpcCopyModeOption(
                CpcCopyMode.Copy,
                "Copy",
                "Copies each file to the output folder. Works when the source and the output are on different "
                + "drives, which is the usual server layout."),
            new CpcCopyModeOption(
                CpcCopyMode.CopyAndVerify,
                "Copy and verify",
                "Copies, then re-reads both files and compares SHA-256 hashes. Slower, but catches a bad disk."),
            new CpcCopyModeOption(
                CpcCopyMode.Move,
                "Move",
                "Copies, verifies, then deletes the source. Use when the collection is disposable and you need "
                + "the disk space back. The source is only deleted after the copy verifies."),
            new CpcCopyModeOption(
                CpcCopyMode.HardLink,
                "Hard link",
                "Creates a second name for the same file. Instant and uses no extra space, but only works when "
                + "source and output are on the same volume."),
        ];

        Title = "Amstrad CPC (GameBase CPC)";
        ScanSummary = "Choose the folder that holds Amstrad CPC.mdb and its Games folder.";
        SelectionSummary = "Scan a collection to see how many games would be selected.";
        PrioritiesSummary = "Scan a collection to configure priorities.";
        PreviewSummary = string.Empty;
        ProgressText = string.Empty;
        SelectedSelectionMode = SelectionModes[0];
        SelectedLayout = Layouts[0];
        SelectedCopyMode = CopyModes[0];

        UserSettings settings = _userSettingsService.Current;

        // Restoring must not write the file back: the fields that are not assigned yet would clobber it.
        try
        {
            CollectionRoot = settings.CpcCollectionRoot;
            OutputFolder = settings.CpcOutputFolder;
            SelectedSelectionMode = SelectionModes.FirstOrDefault(option => option.Mode == settings.CpcSelectionMode)
                ?? SelectionModes[0];
            SelectedLayout = Layouts.FirstOrDefault(option => option.Layout == settings.CpcOutputLayout)
                ?? Layouts[0];
            SelectedCopyMode = CopyModes.FirstOrDefault(option => option.Mode == settings.CpcCopyMode)
                ?? CopyModes[0];
            IncludeCpcPlus = settings.CpcIncludeCpcPlus;
            MinimumRating = Math.Clamp(settings.CpcMinimumRating, 1, 5);
            ClassicOnly = settings.CpcClassicOnly;
            FavouritesOnly = settings.CpcFavouritesOnly;
            ExcludeAdult = settings.CpcExcludeAdult;
            EnglishOnly = settings.CpcEnglishOnly;
            PlayableOnly = settings.CpcPlayableOnly;
            OriginalOnly = settings.CpcOriginalOnly;
            OnePerTitle = settings.CpcOnePerTitle;
            WritePlaylist = settings.CpcWritePlaylist;
            WriteReport = settings.CpcWriteReport;
            WriteManifest = settings.CpcWriteManifest;
        }
        finally
        {
            _isLoading = false;
        }
    }

    public ObservableCollection<PriorityCategoryViewModel> Priorities { get; }

    public IReadOnlyList<CpcSelectionModeOption> SelectionModes { get; }

    public IReadOnlyList<CpcLayoutOption> Layouts { get; }

    public IReadOnlyList<CpcCopyModeOption> CopyModes { get; }

    [ObservableProperty]
    public partial string? CollectionRoot { get; set; }

    [ObservableProperty]
    public partial string? OutputFolder { get; set; }

    [ObservableProperty]
    public partial string? ScanSummary { get; set; }

    [ObservableProperty]
    public partial string? SelectionSummary { get; set; }

    [ObservableProperty]
    public partial string? PrioritiesSummary { get; set; }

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
    [NotifyPropertyChangedFor(nameof(IsUserMode))]
    [NotifyPropertyChangedFor(nameof(IsMdbMode))]
    public partial CpcSelectionModeOption? SelectedSelectionMode { get; set; }

    /// <summary>True when the user's own priorities and filters decide, which is when the tag panel applies.</summary>
    public bool IsUserMode => SelectedSelectionMode?.Mode == CpcSelectionMode.User;

    public bool IsMdbMode => !IsUserMode;

    [ObservableProperty]
    public partial CpcLayoutOption? SelectedLayout { get; set; }

    [ObservableProperty]
    public partial CpcCopyModeOption? SelectedCopyMode { get; set; }

    [ObservableProperty]
    public partial bool IncludeCpcPlus { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinimumRatingIndex))]
    public partial int MinimumRating { get; set; }

    /// <summary>The rating combo is zero based; the ratings themselves run 1 to 5.</summary>
    public int MinimumRatingIndex
    {
        get => MinimumRating - 1;
        set => MinimumRating = Math.Clamp(value, 0, 4) + 1;
    }

    [ObservableProperty]
    public partial bool ClassicOnly { get; set; }

    [ObservableProperty]
    public partial bool FavouritesOnly { get; set; }

    [ObservableProperty]
    public partial bool ExcludeAdult { get; set; }

    [ObservableProperty]
    public partial bool EnglishOnly { get; set; }

    [ObservableProperty]
    public partial bool PlayableOnly { get; set; }

    [ObservableProperty]
    public partial bool OriginalOnly { get; set; }

    [ObservableProperty]
    public partial bool OnePerTitle { get; set; }

    [ObservableProperty]
    public partial bool WritePlaylist { get; set; }

    [ObservableProperty]
    public partial bool WriteReport { get; set; }

    [ObservableProperty]
    public partial bool WriteManifest { get; set; }

    [RelayCommand]
    private async Task BrowseCollectionRootAsync()
    {
        string? path = _fileDialogService.ShowFolder(
            "Select the GameBase CPC folder (the one holding Amstrad CPC.mdb)",
            CollectionRoot);

        if (!string.IsNullOrWhiteSpace(path))
        {
            await ScanAsync(path).ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task RescanAsync()
    {
        if (!string.IsNullOrWhiteSpace(CollectionRoot))
        {
            await ScanAsync(CollectionRoot).ConfigureAwait(true);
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
    /// Writes the report without touching any files. This is the dry run: every game, every file it needs and
    /// every row that produced nothing is listed, and nothing is copied.
    /// </summary>
    [RelayCommand]
    private void PreviewReport()
    {
        if (_selection is null || _collection is null)
        {
            _dialogService.ShowInformation("Nothing scanned", "Choose a GameBase CPC folder first.");
            return;
        }

        string? path = _fileDialogService.ShowSaveFile(
            "Save the report",
            "Markdown files (*.md)|*.md|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            ReportFileName,
            OutputFolder ?? CollectionRoot);

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            // A plan is only needed for its paths, so build one against a folder that is never written to.
            CpcOutputResult result = BuildPreviewResult(_selection);
            _cpcService.WriteReport(path, result);

            string message =
                $"{_selection.Selected.Count:N0} games selected, {_selection.FileCount:N0} files, "
                + $"{_selection.Skipped.Count:N0} rows produced nothing.\n\n"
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
        if (_collection is null)
        {
            _dialogService.ShowInformation("Nothing scanned", "Choose a GameBase CPC folder first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            _dialogService.ShowInformation("No output folder", "Choose where the set should be written.");
            return;
        }

        if (IsSameFolder(CollectionRoot, OutputFolder))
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

        CpcSelectionResult selection = Select();
        if (selection.Selected.Count == 0)
        {
            _dialogService.ShowInformation(
                "Nothing to write",
                "No game survived the current selections. Loosen a filter and try again.");
            return;
        }

        if (!_dialogService.AskForConfirmation(
            "Write the set?",
            $"{selection.Selected.Count:N0} games ({selection.FileCount:N0} files, "
            + $"{FormatSize(selection.TotalBytes)}) will be written to:\n{OutputFolder}\n\n"
            + $"Layout: {SelectedLayout?.DisplayName ?? "RomM"}\n"
            + $"Mode: {SelectedCopyMode?.DisplayName ?? "Copy"}"))
        {
            return;
        }

        try
        {
            CpcOutputOptions options = BuildOutputOptions();

            IsBusy = true;
            CanCreateSet = false;
            IsBusyIndeterminate = true;
            BusyPercent = 0;
            BusyTitle = "Writing the set";

            Progress<CpcOutputProgress> progress = new(item =>
                ReportProgress("Writing the set", item.Done, item.Total, item.CurrentFileName));

            CpcOutputResult result = await Task
                .Run(() => _cpcService.WriteOutput(selection.Selected, options, selection.Skipped, progress))
                .ConfigureAwait(true);

            _selection = selection;
            _userSettingsService.Current.CpcOutputFolder = OutputFolder;
            PersistSettings();

            string message =
                $"{result.WrittenCount:N0} files written, {result.AlreadyPresentCount:N0} already present, "
                + $"{result.FailedCount:N0} failed\n"
                + $"{result.Sets.Count:N0} games, {result.PlaylistCount:N0} with an .m3u\n\n"
                + $"Output:\n{OutputFolder}";

            if (result.ManifestPath is not null)
            {
                message += $"\n\nManifest:\n{result.ManifestPath}";
            }

            if (result.ReportPath is not null)
            {
                message += $"\n\nReport:\n{result.ReportPath}";
            }

            if (result.FailedCount > 0)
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

    partial void OnSelectedSelectionModeChanged(CpcSelectionModeOption? value) => OnSelectionOptionChanged();

    partial void OnSelectedLayoutChanged(CpcLayoutOption? value) => OnOutputOptionChanged();

    partial void OnSelectedCopyModeChanged(CpcCopyModeOption? value) => OnOutputOptionChanged();

    partial void OnIncludeCpcPlusChanged(bool value) => OnSelectionOptionChanged();

    partial void OnMinimumRatingChanged(int value) => OnSelectionOptionChanged();

    partial void OnClassicOnlyChanged(bool value) => OnSelectionOptionChanged();

    partial void OnFavouritesOnlyChanged(bool value) => OnSelectionOptionChanged();

    partial void OnExcludeAdultChanged(bool value) => OnSelectionOptionChanged();

    partial void OnEnglishOnlyChanged(bool value) => OnSelectionOptionChanged();

    partial void OnPlayableOnlyChanged(bool value) => OnSelectionOptionChanged();

    partial void OnOriginalOnlyChanged(bool value) => OnSelectionOptionChanged();

    partial void OnOnePerTitleChanged(bool value) => OnSelectionOptionChanged();

    partial void OnWritePlaylistChanged(bool value) => OnOutputOptionChanged();

    partial void OnWriteReportChanged(bool value) => PersistIfLoaded();

    partial void OnWriteManifestChanged(bool value) => PersistIfLoaded();

    private async Task ScanAsync(string path)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        CanCreateSet = false;
        HasCollection = false;
        ScanSummary = "Reading the database...";
        SelectionSummary = string.Empty;
        PreviewSummary = string.Empty;
        IsBusyIndeterminate = true;
        BusyPercent = 0;
        BusyTitle = "Reading the collection";

        try
        {
            Progress<CpcScanProgress> progress = new(item =>
                ReportProgress("Reading the collection", item.Scanned, 0, null));

            CpcCollection collection = await Task
                .Run(() => _cpcService.Scan(path, progress))
                .ConfigureAwait(true);

            _collection = collection;
            CollectionRoot = path;
            HasCollection = collection.Games.Count > 0;
            ScanSummary = BuildScanSummary(collection);

            _isLoading = true;
            try
            {
                ApplyStatistics(collection.Statistics);
            }
            finally
            {
                _isLoading = false;
            }

            UpdateSelectionSummary();
            UpdatePreview();
            PersistSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "Could not scan {Path}", path);

            _collection = null;
            _selection = null;
            HasCollection = false;
            ScanSummary = "Choose the folder that holds Amstrad CPC.mdb and its Games folder.";
            SelectionSummary = "Scan a collection to see how many games would be selected.";

            _dialogService.ShowMessage(new MessageBoxRequest($"Could not read the collection.\n\n{exception.Message}")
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
            ? $"{processed:N0} files read"
            : $"{processed:N0} / {total:N0}  {currentFile}";
    }

    private void ApplyStatistics(CpcTagStatistics statistics)
    {
        // Deserialized dictionaries lose their comparer, so index the saved orders case-insensitively here.
        Dictionary<string, List<string>> savedOrders = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, List<string>> pair in _userSettingsService.Current.CpcPriorities)
        {
            if (pair.Value is not null)
            {
                savedOrders[pair.Key] = pair.Value;
            }
        }

        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            priority.SetStatistics(statistics.ForCategory(priority.Key));

            if (savedOrders.TryGetValue(priority.Key, out List<string>? savedOrder))
            {
                priority.ApplyOrder(savedOrder);
            }
        }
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
            UpdatePreview();
            PersistSettings();
        }
    }

    private void PersistIfLoaded()
    {
        if (!_isLoading)
        {
            PersistSettings();
        }
    }

    private void UpdateSelectionSummary()
    {
        if (_collection is null)
        {
            SelectionSummary = "Scan a collection to see how many games would be selected.";
            PrioritiesSummary = "Scan a collection to configure priorities.";
            _selection = null;
            return;
        }

        CpcSelectionResult selection = Select();
        _selection = selection;

        string multiNote = selection.MultiFileCount == 0
            ? string.Empty
            : $"; {selection.MultiFileCount:N0} are multi-disk and get a folder with an .m3u";

        SelectionSummary = SelectedSelectionMode?.Mode == CpcSelectionMode.Mdb
            ? $"{selection.Selected.Count:N0} games, {selection.FileCount:N0} files{multiNote}; "
                + $"{selection.Skipped.Count:N0} rows produced nothing"
            : $"{selection.Selected.Count:N0} games from {_collection.Games.Count:N0} rows, "
                + $"{selection.FileCount:N0} files{multiNote}; "
                + $"{selection.DeduplicatedCount:N0} duplicates dropped, "
                + $"{selection.Skipped.Count:N0} rows produced nothing";

        PrioritiesSummary = BuildPrioritiesSummary();
    }

    private void UpdatePreview()
    {
        if (_collection is null)
        {
            PreviewSummary = string.Empty;
            CanCreateSet = false;
            return;
        }

        try
        {
            CpcSelectionResult selection = Select();
            _selection = selection;

            // Deliberately no plan here: building one needs a destination, and the user usually picks the
            // collection folder long before the output folder.
            string playlists = selection.MultiFileCount == 0
                ? string.Empty
                : WritePlaylist && SelectedLayout?.Layout == CpcOutputLayout.RomM
                    ? $", {selection.MultiFileCount:N0} playlists"
                    : string.Empty;

            PreviewSummary =
                $"{selection.Selected.Count:N0} games, {selection.FileCount:N0} files, "
                + $"{FormatSize(selection.TotalBytes)}{playlists}";

            if (string.IsNullOrWhiteSpace(OutputFolder))
            {
                PreviewSummary += " - choose an output folder to enable writing";
            }

            CanCreateSet = selection.Selected.Count > 0 && !string.IsNullOrWhiteSpace(OutputFolder);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "Could not build the output plan");
            PreviewSummary = "Could not build the output plan.";
            CanCreateSet = false;
        }
    }

    private CpcSelectionResult Select() =>
        _collection is null
            ? new CpcSelectionResult([], [])
            : _cpcService.Select(_collection, BuildCriteria());

    /// <summary>
    /// The report is built from a real result, and a result needs destination paths, so the plan is built
    /// against the chosen output folder when there is one and a placeholder otherwise. Nothing is written.
    /// </summary>
    private CpcOutputResult BuildPreviewResult(CpcSelectionResult selection)
    {
        string folder = string.IsNullOrWhiteSpace(OutputFolder)
            ? Path.Combine(Path.GetTempPath(), "gamebasecpc-preview")
            : OutputFolder;

        IReadOnlyList<CpcPlannedSet> plan = _cpcService.BuildOutputPlan(selection.Selected, BuildOutputOptions() with
        {
            OutputFolder = folder,
            Mode = CpcCopyMode.Copy,
        });

        List<CpcOutputFile> files = [];
        List<CpcOutputSet> sets = [];
        foreach (CpcPlannedSet planned in plan)
        {
            sets.Add(new CpcOutputSet(
                planned.Set,
                planned.FolderPath,
                planned.PlaylistPath,
                [.. planned.Files.Select(file => file.DestinationPath)]));

            foreach (CpcPlannedFile file in planned.Files)
            {
                files.Add(new CpcOutputFile(planned.Set, file.Source, file.DestinationPath, CpcWriteOutcome.Written));
            }
        }

        return new CpcOutputResult
        {
            OutputFolder = folder,
            Layout = SelectedLayout?.Layout ?? CpcOutputLayout.RomM,
            Mode = CpcCopyMode.Copy,
            Files = files,
            Sets = sets,
            Skipped = selection.Skipped,
        };
    }

    private void PersistSettings()
    {
        if (_isLoading)
        {
            return;
        }

        UserSettings settings = _userSettingsService.Current;
        settings.CpcCollectionRoot = CollectionRoot;
        settings.CpcOutputFolder = OutputFolder;
        settings.CpcSelectionMode = SelectedSelectionMode?.Mode ?? CpcSelectionMode.Mdb;
        settings.CpcOutputLayout = SelectedLayout?.Layout ?? CpcOutputLayout.RomM;
        settings.CpcCopyMode = SelectedCopyMode?.Mode ?? CpcCopyMode.Copy;
        settings.CpcIncludeCpcPlus = IncludeCpcPlus;
        settings.CpcMinimumRating = MinimumRating;
        settings.CpcClassicOnly = ClassicOnly;
        settings.CpcFavouritesOnly = FavouritesOnly;
        settings.CpcExcludeAdult = ExcludeAdult;
        settings.CpcEnglishOnly = EnglishOnly;
        settings.CpcPlayableOnly = PlayableOnly;
        settings.CpcOriginalOnly = OriginalOnly;
        settings.CpcOnePerTitle = OnePerTitle;
        settings.CpcWritePlaylist = WritePlaylist;
        settings.CpcWriteReport = WriteReport;
        settings.CpcWriteManifest = WriteManifest;

        // Without a scan the priority lists are empty, so saving them would erase the user's setup.
        if (_collection is not null)
        {
            settings.CpcPriorities = Priorities.ToDictionary(
                priority => priority.Key,
                priority => priority.OrderedValues.ToList(),
                StringComparer.OrdinalIgnoreCase);
        }

        _userSettingsService.Save();
    }

    private CpcSelectionCriteria BuildCriteria() => new()
    {
        Mode = SelectedSelectionMode?.Mode ?? CpcSelectionMode.Mdb,
        LanguagePriority = Priorities
            .FirstOrDefault(priority => priority.Key.Equals(CpcTagCategories.Language, StringComparison.OrdinalIgnoreCase))
            ?.OrderedValues ?? CpcSelectionCriteria.DefaultLanguagePriority,
        MediaPriority = Priorities
            .FirstOrDefault(priority => priority.Key.Equals(CpcTagCategories.Media, StringComparison.OrdinalIgnoreCase))
            ?.OrderedValues ?? CpcSelectionCriteria.DefaultMediaPriority,
        IncludeCpcPlus = IncludeCpcPlus,
        MinimumRating = MinimumRating,
        ClassicOnly = ClassicOnly,
        FavouritesOnly = FavouritesOnly,
        ExcludeAdult = ExcludeAdult,
        EnglishOnly = EnglishOnly,
        PlayableOnly = PlayableOnly,
        OriginalOnly = OriginalOnly,
        OnePerTitle = OnePerTitle,
    };

    private CpcOutputOptions BuildOutputOptions() => new()
    {
        OutputFolder = OutputFolder ?? string.Empty,
        Layout = SelectedLayout?.Layout ?? CpcOutputLayout.RomM,
        Mode = SelectedCopyMode?.Mode ?? CpcCopyMode.Copy,
        WritePlaylist = WritePlaylist,
        WriteManifest = WriteManifest,
        WriteReport = WriteReport,
    };

    private static string BuildScanSummary(CpcCollection collection) =>
        $"{collection.Games.Count:N0} games in {Path.GetFileName(collection.DatabasePath)}; "
        + $"{collection.Index.Files.Count:N0} files on disk in {collection.Index.GroupCount:N0} multi-part sets";

    private string BuildPrioritiesSummary()
    {
        List<string> parts = [];
        foreach (PriorityCategoryViewModel priority in Priorities)
        {
            if (priority.Priority.Count > 0)
            {
                parts.Add($"{priority.DisplayName}: {string.Join(" > ", priority.Priority.Select(option => option.Value))}");
            }
        }

        return parts.Count == 0
            ? "No priorities set. Rows are chosen by rating, then filename."
            : string.Join(Environment.NewLine, parts);
    }
}
