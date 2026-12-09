# 1g1r-retroplay

Builds a one-game-one-rom (1G1R) list for Retroplay WHDLoad packs. Point the app at the Retroplay
Logiqx DAT, order the filename tags you care about, and it writes a `.lst` file that
[WHDLoad-Download-Tool](https://github.com/MrV2K/WHDLoad-Download-Tool) can download from.

A two-project WPF solution that keeps business logic out of the UI:

```
_1g1r_retroplay.slnx
src/
  _1g1r_retroplay.Core/            Plain .NET class library - business logic, no WPF references
    DependencyInjection/      AddCoreServices() extension method
    Services/                 Example domain service (IWelcomeService), WHDLoad service (IWhdLoadService)
    WHDLoad/
      Models/                 Archive, parsed version, title normaliser, DAT statistics
      Parsing/                Logiqx DAT reader and WHDLoad filename parser
      Tags/                   Tag vocabulary, tag -> category classifier, priority categories
      Selection/              1G1R ranking, statistics harvesting, .lst writer
  _1g1r_retroplay.WPF/             Fluent WPF app (iNKORE.UI.WPF.Modern)
    Services/                 Navigation, dialog, file-dialog, theme and user-settings services
    ViewModels/               MainViewModel (shell), HomeViewModel, HelpViewModel
    Views/
      Windows/MainWindow.xaml Shell: top bar + NavigationView + status bar
      Pages/HomeView.xaml     1G1R list builder
      Pages/HelpView.xaml     Usage instructions and links
    Resources/DataTemplates.xaml   ViewModel -> View mappings
tests/
  _1g1r_retroplay.Core.Tests/      xUnit tests for the Core project
```

## Run it

```
dotnet run --project src/_1g1r_retroplay.WPF
```

## Building a 1G1R list

The DAT comes from the Retroplay WHDLoad Packs archive:
<https://ftp.grandis.nu/turran/FTP/Retroplay%20WHDLoad%20Packs/> (the `Commodore Amiga - WHDLoad - Games`
DAT). Every `<rom>` in it is an archive whose filename encodes the game, its version and a set of tags:

```
Title_v<version>[_<tag>...][_<id>...].lha
1869_v1.2_De_AGA_1653.lha   ->  title "1869", version "1.2", tags De + AGA, id 1653
JimPower_v3.0-B_0068.lha    ->  title "JimPower", version "3.0-B", id 0068
```

There is no published tag list, so the tags are harvested from the DAT at load time. The classifier in
`WHDLoad/Tags/TagClassifier.cs` maps each tag onto one or more category values, and
`WHDLoad/Selection/DatStatisticsBuilder.cs` counts how many archives and how many games carry each value.
Any tag it does not recognise is reported in the UI rather than silently dropped.

The functional categories (the orderable priority axes on the home page) are:

| Category | Tag values |
| -------- | ---------- |
| Language | `En` `De` `Fr` `It` `Es` `Pl` `Dk` `Se` `Fi` `Cz` `Gr` `Hr` `Nl`, plus joined forms such as `EnFrDe` |
| System | `AGA` `NONAGA` (ECS/OCS) `CD32` `CDTV` `Arcadia` `A1200Version` `A600Pack` `A1000`, plus an implied `ECS/OCS` whenever no chipset tag is present |
| Video | `NTSC` `HiRes` `LoRes`, plus an implied `PAL` whenever no `NTSC` tag is present |
| Edition | `NoIntro` `AltVersion` `AltLevels` `Crunched` `V1` `V2` `Version` `Unofficial` `Repacked` `Shareware` `Enhanced` `Censored` `Uncensored` `PreRelease`, plus `(no tag)` |
| Memory | `512k` `1MB` `1MbChip` `Chip` `Fast` `Slow` `LowMem` `2MB` `8MB` `12MB` `15MB`, plus `(no tag)` |
| Media | `Files` `Image` `CD` `HighDensity` `DOS` `1Disk` `2Disk` `3Disk` `4Disk`, plus `(no tag)` |
| Audio | `MT32` `AVI` `Audios` `NoSpeech` `NoVoice` `NoMusic` `NoMovie`, plus `(no tag)` |
| CPU | `68040` `68060` |
| Hardware | `Kernal` `1.1` |
| Version | `Release` / `PreRelease`, derived from the version suffix (`Beta`, `Alpha`, `RC`) |

Publisher, magazine, fix and compilation tags (`Psygnosis`, `Ocean`, `CUAmiga`, `CreatureFix`, ...) are
catalogued but are not ranking axes, because they describe provenance rather than release quality.

### `(no tag)` is a real, placeable entry

Retroplay tags are sparse: on the full DAT 3,591 of 4,006 archives carry no chipset tag at all, and 3,965
carry no edition tag. "No tag" is therefore the *normal* case, not the worst case - and a ranking rule that
quietly pushed it to the bottom would let every cut-down or stripped build win.

So `(no tag)` is an explicit entry in the Edition, Memory, Media and Audio lists, and it can be dragged
anywhere. An archive with no value for a category ranks exactly where `(no tag)` sits; an archive carrying
a value the list does not mention still ranks last. System, Video and Language do not need the entry
because the parser fills in the implied `ECS/OCS`, `PAL` and `En` instead.

### Defaults, and why they are what they are

LaunchBox does not emulate the Amiga itself - it launches an emulator, and for Amiga the usual choice is
RetroArch's **PUAE** core, which loads pre-installed WHDLoad `.lha` archives directly. PUAE picks the
machine from **tags in the file path**, so the Retroplay tags decide whether a game even boots:

| Tag in the filename | PUAE model |
| ------------------- | ---------- |
| `AGA`, `CD32`, `A1200Version` | A1200, 2 MB chip + 8 MB fast RAM |
| `A600Pack` | A600, 2 MB chip + 8 MB fast RAM |
| `NONAGA` (ECS/OCS), anything untagged | A1200 default for hard drives |
| `512k`, `512KB` | A500-class, 512 KB chip RAM |
| `NTSC` | NTSC 60 Hz |

Because a maxed-out A1200 is the safe target, the defaults prefer the most capable release of each game
and assume the emulator can supply the hardware:

| Axis | Default order | Reasoning |
| ---- | ------------- | --------- |
| System | `AGA` > `CD32` > `CDTV` > `A1200` > `A600` > `ECS/OCS` > `A1000` > `Arcadia` | AGA boots on the A1200 preset every time; CD32 releases often have CD audio but need the CD32 kickstart ROM, so they sit just below. An untagged install is an ECS/OCS one, so it sits above the arcade and A1000 ports rather than below them. |
| Video | `PAL` > `NTSC` | Only `NTSC` is ever tagged, so `PAL` is implied. PAL runs at the speed the music was written for; NTSC releases run 17% fast with pitched-up music. |
| Edition | `Enhanced` > `Uncensored` > `NoIntro` > `(no tag)` > `AltVersion` > `Repacked` > `Variant` > `Censored` > `Shareware` > `Preview` | `Enhanced` and `Uncensored` are improvements on the original, so they win outright. `NoIntro` (intro/trainer stripped) is the curated dump most sets prefer, so it beats the plain release - drag `(no tag)` above it if you would rather keep the original intro. Everything from `AltVersion` down is a step away from the standard release. |
| Memory | `15MB` > `12MB` > `8MB` > `2MB` > `1MB` > `1MbChip` > `(no tag)` > `Fast` > `Chip` > `Slow` > `512k` > `LowMem` | A bigger explicit requirement usually means the fuller version; `512k` and `LowMem` are cut down for a stock A500, so the normal install has to outrank them. `Fast`, `Chip` and `Slow` describe which RAM the install wants, not how good it is. PUAE's A1200 preset only gives 10 MB total, so raise Z3 RAM for the 12 MB and 15 MB builds. |
| Media | `Files` > `Image` > `CD` > `(no tag)` > `1Disk` > `2Disk` > `3Disk` > `4Disk` > `HighDensity` > `DOS` | PUAE mounts loose files, HDF images and CD installs alike; among floppy installs fewer disks means less swapping, but a plain install outranks an explicitly reduced one. |
| Audio | `MT32` > `AVI` > `AudioTracks` > `(no tag)` > `NoSpeech` > `NoVoice` > `NoMusic` > `NoMovie` | The tagged entries add a device or extra tracks; the `No...` entries are stripped builds, which must never beat the full soundtrack. If you are not configuring MT-32 MIDI in PUAE, drag `(no tag)` above `MT32`. |
| CPU | `68060` > `68040` | PUAE emulates both, so the faster build wins. An untagged build runs on any 68000, so it ranks below both. |

Every default value above was checked against the real DAT, so none of them show up as a phantom entry
with a count of zero.

### How a winner is chosen

`WHDLoad/Selection/ArchiveSelector.cs` mirrors retool:

1. Archives are grouped into games by a normalised title, so `Agony`, `AgonyDemo` and `AgonyEnhanced` are
   the same game. `IK+` stays separate from `IK`, and numbered demos (`BasketIslandDemo1` vs
   `BasketIslandDemo2`) stay separate.
2. Within a group, each category is compared in the user's order. An archive's rank for a category is the
   index of the first matching value in that category's priority list; an archive with no value for the
   category ranks at the `(no tag)` entry, and one whose values are all unlisted ranks after everything.
3. A filename with no language tag counts as `En`, because that is how WHDLoad-Download-Tool treats it.
   Likewise a filename with no `NTSC` tag counts as `PAL`, and one with no chipset tag counts as
   `ECS/OCS`.
4. Remaining ties fall back to the highest version (numeric components, then suffix, with pre-releases
   below releases) and finally the filename, so the result is deterministic.
5. Demos and previews are dropped first. A game that only exists as a demo therefore disappears from the
   list - untick the option to keep it. On the full Retroplay DAT, 2850 of the 2881 games still have a
   winner after this filter.
6. Non-English releases are dropped next, when "exclude non-English" is ticked (the default). A game that
   only exists in German, French, Spanish, ... disappears entirely - untick the option to keep it. On the
   full DAT that drops 247 games that would otherwise have had a winner, leaving 2603 of the 2881 games.

### The output files

`WHDLoad/Selection/LstWriter.cs` writes the format WHDLoad-Download-Tool expects: `;` comment lines
followed by one archive filename per line, CRLF, UTF-8 without a BOM. Untick "keep one archive per game"
to write every archive that survived the filters instead of one winner per game.

Tick "also write a report" (on by default) and `WHDLoad/Selection/SelectionReportWriter.cs` writes a
second file next to the list, named `<list name> report.txt`, in the same style as retool's report:

```
GAMES WITH MORE THAN ONE RELEASE
================================
+ Agony_v2.1_0960.lha
  - Agony_v2.1_NTSC_2701.lha [Video: PAL beats NTSC]
+ AirSupport_v1.2_1320.lha
  - AirSupport_v1.2_512k_1320.lha [Memory: (no tag) beats 512k]
  - AirSupport_v1.2_NTSC_1325.lha [Video: PAL beats NTSC]
```

A `+` is an archive that made it into the list; an indented `-` is another release of the same game and
the reason it lost, worked out by `ArchiveSelector.ExplainPreference` using the same comparisons that
picked the winner, so the wording can never drift from the actual decision. Further sections list the
demos and non-English releases that were filtered out, and the games that lost every release - those are
annotated with what removed them, e.g. `- ACSYSDemo (1 release: demo)` or
`- 20000MeilenUnterDemMeer (1 release: non-English)`. The active settings and priority orders are echoed
at the top, so a report is self-contained when it is passed on.

## Settings are remembered

`Services/UserSettingsService.cs` stores the working state in
`%LOCALAPPDATA%\1g1r-retroplay\user-settings.json` (indented UTF-8, no BOM) and reloads it on the next
start:

- the DAT path - the DAT is parsed again automatically on startup when the file is still there;
- the folder the last list was saved to, used as the starting folder of the save dialog;
- the selection rules (one archive per game, exclude demos, exclude non-English, prefer latest version,
  write report);
- the priority order of every category.

Writes go to a `.tmp` file and then replace the real file, so an interrupted save cannot leave a
half-written settings file behind. A missing or unreadable file just means "start from the defaults".

Priority orders are stored per category key (`language`, `system`, `video`, ...). A category that is
missing from the file keeps its built-in default order, an empty list means the user deliberately emptied
that category (so nothing in it ranks), and values that no longer exist in the DAT are dropped silently -
which is what you want after pointing the app at a newer DAT.

Delete the file to get the built-in defaults back.

## The rest of the shell

- **Help** (bottom of the navigation pane) explains the five-step workflow and links to the DAT archive and
  to WHDLoad-Download-Tool.
- The **status bar** along the bottom shows what the app is for, the version from
  `AssemblyInformationalVersion` (set by `<Version>` in `Directory.Build.props`), a download badge that only
  appears when a newer release has been published, and a drag grip that resizes the window - the grip is a
  `Thumb` in `MainWindow.xaml`, not a WPF `ResizeGrip`, because the custom chrome has no native sizing
  border to hit.
- The priority categories start **collapsed** so the page opens compact; each one expands to full height
  from its header toggle.

## Releases and updates

**Cutting a release.** Select `Release` and build. That is the whole process:

1. Before compiling, `build/publish-release.ps1 -Phase Bump` bumps the **feature (minor)** part of the
   version in `Directory.Build.props` and resets the patch - `1.0.0` becomes `1.1.0`, `1.1.0` becomes
   `1.2.0`. The new version is fed back into the build, so the assembly you just produced reports it.
2. After the compile succeeds, `-Phase Publish` commits `Directory.Build.props` as `Release v<version>`,
   tags it and pushes both the commit and the tag.
3. The tag starts `.github/workflows/release.yml`, which runs the tests, publishes `win-x64` and attaches
   `1g1r-retroplay-v<version>-win-x64.zip` to a GitHub release with generated notes.

Tagging only after a successful compile is deliberate: a build that does not compile never publishes.
If the compile fails after the bump, the next successful build notices the half-finished bump and resumes
it at the same version rather than bumping again.

The targets live in `Directory.Build.props` and only apply to the app project in `Release`, never in CI
(`GITHUB_ACTIONS` / `ContinuousIntegrationBuild`) and never during a design-time build.

**It will skip instead of releasing** when the branch is not `master`, when the working tree has
uncommitted changes, or when the tag already exists. A skip prints `[release] Skipped: <reason>`, exits 0
and leaves the build green - building `Release` while you are mid-change is safe. A genuine failure (git
missing, push rejected) fails the build, because that is the point of building `Release`, and it rolls the
release commit and tag back out so the checkout is left exactly as it was and the next build retries the same
version.

**Build `Release` without releasing** with `-p:ReleasePublish=false`.

**Re-running a release.** Actions -> *Build and Release* -> *Run workflow* with an existing tag, e.g.
`v1.1.0`, to rebuild and republish it - for instance after a transient CI failure. The workflow refuses to
build when the tag disagrees with the committed `<Version>`.

**Requirements.** Pushing needs working git credentials for an account that can write to the repository. The
release commit goes straight to `master`, so branch protection that blocks direct pushes needs that account
allowed. Pushes made with your own credentials do start the workflow; pushes made with the built-in
`GITHUB_TOKEN` would not.

The zip is **framework-dependent**: the target machine needs the .NET 10 Desktop Runtime installed.

**The update check.** `GitHubUpdateChecker` (`src/1g1r-retroplay.Core/Updates/`) asks GitHub for
`releases/latest` once per session, compares the tag with the running build's version and reports back
through `UpdateInfo`. Every failure - offline, timeout, rate limit, no releases published yet, a tag that is
not a version - returns `null` and the app stays quiet. When a newer release exists, `MainViewModel`
shows an orange download button in the status bar; clicking it opens the release page. Point it at a
different repository through `GitHubUpdateChecker.DefaultOwner` / `DefaultRepository`.

## How it is wired

- `App.xaml.cs` builds the DI container, configuration (`appsettings.json`) and logging, then resolves
  `MainWindow` from the container. There is no `StartupUri`.
- `MainViewModel` is the shell. `CurrentPage` is bound to a `ContentControl` inside the `NavigationView`;
  `Resources/DataTemplates.xaml` decides which View renders which ViewModel.
- Navigation uses iNKORE's `NavigationView`. Each `NavigationViewItem` carries the page ViewModel type in
  `Tag` (`Tag="{x:Type vm:HomeViewModel}"`); `MainWindow.OnNavigationSelectionChanged` forwards it to
  `MainViewModel.NavigateCommand`, which calls `INavigationService.NavigateTo(Type)`. The service resolves
  the ViewModel from DI and raises `CurrentChanged`. `MainWindow` also mirrors `CurrentPage` back into
  `NavigationView.SelectedItem`, so pages opened from code keep the pane selection in sync.
- `IThemeService` drives iNKORE's `ThemeManager`. Set the startup mode in `appsettings.json`
  (`"Theme": { "Mode": "System" }`); `System` follows the Windows setting live. The top bar's
  `ui:ToggleSwitch` is two-way bound to `MainViewModel.IsDarkTheme`.
- The window sets `ui:WindowHelper.UseModernWindowStyle="True"`. That attribute is what makes the window
  chrome (background, foreground, title bar) follow the theme: WPF only applies an implicit style to the
  *exact* element type, so the library's implicit `Style TargetType="Window"` never reaches a `Window`
  subclass such as `MainWindow` and the window would stay light in dark mode.

## Adding a page

1. Add `Views/Pages/MyPageView.xaml` and `ViewModels/MyPageViewModel.cs` (derive from `ViewModelBase`).
2. Map them in `Resources/DataTemplates.xaml`.
3. Register the ViewModel in `App.xaml.cs` (`services.AddTransient<MyPageViewModel>()`).
4. Add a `ui:NavigationViewItem` to `MainWindow.xaml` (`MenuItems` or `FooterMenuItems`) with
   `Tag="{x:Type vm:MyPageViewModel}"` and a `ui:FontIcon` from `ui:SegoeFluentIcons`.
5. Navigate from code with `INavigationService.NavigateTo<MyPageViewModel>()`.

## Adding business logic

Put it in `src/_1g1r_retroplay.Core` and register it in `CoreServiceCollectionExtensions.AddCoreServices`.
Keep WPF types (`Window`, `Dispatcher`, `MessageBox`, ...) out of Core so it stays testable and reusable.

## Changing the application icon

Replace `src/1g1r-retroplay.WPF/Resources/1g1r-ball.png` and build. The `GenerateApplicationIcon` target
runs `build/make-icon.ps1` whenever the PNG is newer than the `.ico`, producing the multi-resolution
`1g1r-ball.ico` that the compiler needs for the executable icon and that `Window.Icon` embeds. Do not set
the icon through the Visual Studio project properties: `PackageIcon` only affects a NuGet package, and the
Resources tab stores the image in a `.resx` that the app never reads.

## Project names must be valid C# identifiers

`dotnet new` replaces characters that are illegal in a namespace with `_` **in file content only** -
file and folder names keep the original characters. So a solution named `retroplay-1g1r` gets folders
named `retroplay-1g1r.Core` but `<RootNamespace>retroplay_1g1r.Core</RootNamespace>` and a broken
`<ProjectReference Include="..\retroplay_1g1r.Core\retroplay_1g1r.Core.csproj" />` (NU1104 / MSB9008).

Use letters, digits, `.` and `_` only:

| Name     | Result                                                |
| -------- | ----------------------------------------------------- |
| `MyApp`  | fine                                                  |
| `My.App` | fine - namespace `My.App`, folders `My.App.Core`      |
| `my_app` | fine                                                  |
| `my-app` | **broken references** - namespace becomes `my_app`    |
| `My App` | **broken references** - namespace becomes `My_App`    |

Already generated one with a hyphen? Either rename the two project folders and `.csproj` files to the
underscore form, or edit the two `<ProjectReference Include="...">` lines to point at the real
hyphenated file names.
