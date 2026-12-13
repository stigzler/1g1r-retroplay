# 1g1r-retroplay

Builds one-game-one-rom (1G1R) "retroplay" sets for the emulator front ends people actually use
(LaunchBox + RetroArch). Each romset standard gets its own page in the app, because the input shape and the
things worth preferring are different for each one.

| Page | Input | Output |
| ---- | ----- | ------ |
| **Amiga (Turran FTP Retroplay)** | the Retroplay WHDLoad Logiqx DAT | a `.lst` that [WHDLoad-Download-Tool](https://github.com/MrV2K/WHDLoad-Download-Tool) downloads from |
| **Atari ST (GamebaseST)** | a GamebaseST `Games` folder of `.zip` archives | a folder of archives copied as-is, a CSV manifest and a decision report |
| **Amstrad CPC (GameBase CPC)** | a GameBase CPC folder with its `Amstrad CPC.mdb` | a folder of loose `.dsk`/`.cdt` files, a folder plus `.m3u` per multi-disk game |

The first two pages share the same priority editor: you order the tags you care about and the app picks one
archive per game using retool's comparison rules. The CPC page has nothing to rank - the GameBase database
already names the one file each game runs from - so it copies that file and completes it with the rest of
the game's disks instead.

## Images

<img width="800" alt="Screenshot 2026-12-12 163807" src="https://github.com/user-attachments/assets/f8b5a9f0-7fef-4342-b1cc-f4f8a33dcaba" />

<img width="800" alt="Screenshot 2026-12-12 173434" src="https://github.com/user-attachments/assets/afe33b0b-3b6c-4dc1-9cc4-3f35fcc06cec" />

## Amiga (Turran FTP Retroplay WHDLoad set)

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

## Atari ST (GamebaseST)

The Atari ST page works on a folder tree rather than a DAT. A GamebaseST collection has three tiers under
`Games`, and each `.zip` holds one game:

| Folder | Contents |
| ------ | -------- |
| `HD`  | hard-disk adapted installs - a boot floppy plus a nested `Harddisk.zip` |
| `STX` | Pasti/STX images of protected originals, which plain floppy images cannot represent |
| `ST`  | plain `.st` / `.msa` floppy images, the bulk of the library |

The full v3.1d collection is 3,334 archives (HD 62, STX 605, ST 2,667).

### Filenames are tokenised, never regex-stripped

`GamebaseST/Parsing/GamebaseFileNameParser.cs` splits a name into a title plus an ordered list of tags, and
`GamebaseST/Tags/GamebaseTagClassifier.cs` puts every tag into exactly one axis. Nothing is thrown away
silently, because the parentheses are not all disposable - they carry age ranges, version numbers,
languages, publishers and edition names, and punctuation is part of the title:

```
Fun School 2 (Under 6s).zip            three different products, not one
Fun School 2 (6 to 8s).zip
International Karate +.zip             not International Karate
Hunt for Red October, The (1987)(Argus Press)[cr Automation].zip
Hunt for Red October, The (1990)(Grandslam)[cr Replicants][t].zip   a different game
Archipelagos (demo)(1989)(Logotron).zip                            not the retail release
```

Any tag the profile does not recognise is treated as **part of the game's identity** and the group is listed
under NEEDS REVIEW in the report. Over-merging destroys games; under-merging only leaves a duplicate to look
at. On the full collection that is 2 unrecognised tags in 2 groups.

### What gets preferred

The Atari ST defaults are ordered by *pick-up-and-play*, not by authenticity:

| Axis | Default order | Reasoning |
| ---- | ------------- | --------- |
| Release quality | `Cracked` > `Plain` > `Verified` > `Original` > `Alt` > `Bad` | A cracked release has had its copy protection removed, so it runs in an emulator without a manual. An `(Original)` / `[!]` / `(Pasti Original)` dump still has the protection on and will refuse to boot or demand a code sheet. |
| Tier | `ST` > `STX` > `HD` | Plain floppies and STX images both load in RetroArch's Hatari core. A GamebaseST hard-disk install does not: its boot floppy is a GEMUS launch script that looks for a global `BOOT.ST` in the core's system folder, so it silently fails. HD therefore ranks last, and only wins a game that exists no other way. |
| Crack group | `Replicants` > `Automation` > `Vapour` > `The Medway Boys` > `Pompey Pirates` > `Superior` > `Elite` > `The Empire` > `Delight` > `Klapauzius` > everything else | No community ranking of ST crack groups exists (Atari Legend's crew history is empty, pouet has per-production votes only), so this is a starting point you can reorder. It is only ever compared crack-against-crack. |
| Language | `En` > `Multi` > `De` > `Fr` > `Sp` > `It` | An untagged name is English. `(M3)` and `(M5)` assign `Multi` and `En`. |

Ties break on the highest version, then the fewest disks, then the publisher if you have asked for
publishers to count as identity.

`(SW)` shareware and `(PD)` public domain are **identity** tags, not release noise: a shareware episode is a
different product from the retail game. `(19xx)` occupies the year slot but counts as "no year".

### Output

`GamebaseST/Output/GamebaseOutputWriter.cs` writes one flat `.zip` per game and can copy, copy-and-verify,
move or hard-link. Copy is the default because it is the only mode that is safe when the source and
destination are on different volumes, which is the usual server layout. Re-running on its own output is a
no-op.

Three extras are opt-in and all default off, because the output is normally imported straight into a
Romm-style library that registers every file it finds as a game: keep the `HD` / `STX` / `ST` folders, write
`gamebasest report.txt`, and write `gamebasest-manifest.csv`. Turning the tier folders on is the safer
choice when two tiers hold an archive of the same name, because the flat layout has to rename one.

By default the output is a **straight copy**: one `.zip` per game, byte-identical to the source, because
the result is the master set that other front ends pull from. 632 of the 3,334 archives in v3.1d hold more
than one disk image - `Air Support.zip` is `Air Support1.st` + `Air Support2.st`, `Elvira II - The Jaws of
Cerberus.zip` holds 7 disks, `Mean 18 - The Ultimate Edition.zip` holds 20 - and they stay one zip.

The one thing a plain copy cannot do is swap disks under RetroArch: the Hatari core extracts only the first
image and offers no disk change unless an `.m3u` is involved. "Multi-disk games" therefore has three settings:

| Setting | Output shape | Works out of the box |
| --- | --- | --- |
| **Add an .m3u inside the zip** (default) | still one flat `.zip`, playlist as its **last** member | LaunchBox with "unzip ROMs before launching" |
| Unpack into a folder | `Air Support\Air Support.m3u` beside its disks | any front end |
| Leave the zip alone | the untouched `.zip` | single-disk only |

The default keeps Romm-style libraries happy - one zip per game, no subfolders - and is harmless when
nobody unzips: because the playlist is the **last** member, a front end that loads the zip directly still
finds a disk image first, exactly as it does today. With "unzip ROMs before launching" ticked, LaunchBox
extracts the playlist beside its disks and RetroArch resolves the entries against that same folder. The name
has to match the zip, which it does. On the full collection the default adds 306 playlists over 784 disk
images, and re-running is still a no-op. Hard-disk installs are never touched, because a playlist of
`BOOT.st` and `Harddisk.zip` would be nonsense.

`GamebaseST/Selection/GamebaseSelectionReportWriter.cs` writes the same retool-style report as the Amiga
page, with NEEDS REVIEW first and a HARD-DISK INSTALLS section listing the few games that will need manual
setup outside RetroArch. It is written only when the user asks for it.

Hard-disk installs are copied **unmodified**. The output is the master set that everything else pulls from,
so it has to be faithful, and standalone Hatari runs them as-is - its manual documents a GEMDOS interface
that mounts a host directory as a hard drive, exposed on the command line as `--harddisk`; Steem SSE has the
same setting. Only RetroArch cannot, because the core is handed a file rather than a folder. Four games in
the full collection are affected, and the report names them.

## Amstrad CPC (GameBase CPC)

The third page takes a GameBase CPC folder - the one holding `Amstrad CPC.mdb` - and writes a playable set.
The full design is in [`docs/gamebasecpc-amstrad-cpc.md`](docs/gamebasecpc-amstrad-cpc.md).

### There is nothing to rank

The Amiga and Atari ST pages rank candidates because their inputs carry competing releases of one title.
GameBase CPC does not: its `Games` table has one row per game and each row names the single file the
GameBase authors decided is the one to run. `CloneOf` is 0 on every row, `Version` is always 1, `CRC` is
empty and there is no region tag. The page therefore offers two **exclusive** modes rather than a rank order:

| | **Follow the database** (default) | **Use my selections** |
| --- | --- | --- |
| Authority | the `Games` table | your filters and priorities |
| Rows written | every row, exactly as listed | rows passing the filters |
| File chosen | the row's `Filename` plus its linked parts | the winning row's `Filename` plus its linked parts |
| Ranking / dedupe | none | optional "one game per title", off by default |

Either way the files copied are the ones the winning row names, plus the other parts of the same game, so a
multi-disk game is never cut short. That keeps the two modes from ever disagreeing about which file to copy.

### One row, many files

A row names the boot file only. `10 Jeux Spectaculaires (E)` names `… - Disk 1A.dsk`, and `1B`, `2A` and `2B`
have to be found beside it. `GamebaseCPC/Parsing/CpcFileNameParser.cs` splits a name on `" - "` and looks
for a part token - `Disk`, `Side`, `Tape`, `Face`, `Boot Disk`, `Game Disk`, `Program Disk`, … - so it can
tell a part from a title that merely contains the word. A part joins the set when the game, the extension
and the media family all match:

```
GroupKey = Family | Extension | BaseName.ToUpperInvariant()
```

That is what keeps `All-Stars (E) - Disk 1A…2B.dsk` apart from `All-Stars (E) - Side 1A…2B.cdt`, and the
`.dsk` release of `3D Grand Prix (E)` apart from its `.cdt` twin, which is what RomM calls a sibling rom.

The part order matters too, because it is the order the `.m3u` lists disks in. `ADI Francais 5eme (F)` numbers
two named families `Environnement 1A/1B` and `Application 2A/2B`; sorting on the number alone would produce a
playlist that asks the core for the wrong disk second. Parts are ordered by the family the database names
first, then by qualifier, then by number and side.

### Output

Three layouts, chosen independently of the selection mode:

| Layout | Shape |
| --- | --- |
| **RomM / RetroArch** (default) | one file per game at the root; a multi-file game in a folder of its own with an `.m3u`; siblings side by side |
| GameBase | the original `#`, `A`-`Z` letter folders and the original filenames |
| Flatten | every file at the root |

The `.m3u` is what lets RetroArch's Caprice32 core swap disks from the Disk Control menu, so it is on by
default; CrocoDS reads neither `.m3u` nor `.cdt`. The report and the CSV manifest are opt-in and off by
default for the same reason as on the Atari ST page - a RomM library would import them as games. The report
is `gamebasecpc report.txt`, plain text in the same style as the Amiga and Atari ST reports, and the manifest
is `gamebasecpc-manifest.csv`.

On the 2019 collection the defaults produce 3,250 games from 4,240 files, 740 of which are multi-disk or
multi-tape, and re-running is a no-op.

### The database needs the Access Database Engine

`GamebaseCPC/Database/CpcDatabaseReader.cs` reads the `.mdb` through `Microsoft.ACE.OLEDB.12.0`, falling
back to `16.0`. The provider is not redistributable with this app, so a machine without it gets a message
naming the download rather than a crash.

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

- **Help** (bottom of the navigation pane) explains the workflow for all three standards and links to the DAT
  archive, WHDLoad-Download-Tool, the GamebaseST forum and GameBase CPC. It is split into one tab per standard
  plus a **Common** tab, using the library's `TabControlPivotStyle` (the Fluent pivot strip) so the page stays
  short instead of being one long scroll; each tab scrolls on its own, so the strip never leaves the screen.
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
  `Tag` (`Tag="{x:Type vm:AmigaViewModel}"`); `MainWindow.OnNavigationSelectionChanged` forwards it to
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

Replace `src/1g1r-retroplay.WPF/Resources/1g1r-icon-512.png` and build. The `GenerateApplicationIcon` target
runs `build/make-icon.ps1` whenever the PNG is newer than the `.ico`, producing the multi-resolution
`1g1r-icon.ico` that the compiler needs for the executable icon and that `Window.Icon` embeds. Do not set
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
