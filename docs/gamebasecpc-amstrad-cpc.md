# Amstrad CPC (GameBase CPC) support — design

This document describes how `1g1r-retroplay` turns a GameBase CPC collection into a
playable set. Unlike the Amiga and Atari ST pipelines there is nothing to rank
here: the GameBase database already names the one file each game runs from. The
job is to copy that file, complete it with the other disks or tape sides that
belong to the same game, and lay the result out so RomM and RetroArch understand
it. It is the design of record; implementation notes live in the source.

## Why a separate processor

The Amiga path reads a Logiqx DAT and writes a `.lst`. The Atari ST path ranks
candidates parsed out of GamebaseST filenames. GameBase CPC ships an Access
database whose `Games` table holds one row per game with an explicit `Filename`,
so there are no competing candidates to weigh. The three pipelines share the
tag-category editor and the page furniture, and nothing else.

## Input shape

Root is the GameBase CPC folder:

```
Amstrad CPC\
  Amstrad CPC.mdb      the database; the Games table is the whole catalogue
  Games\               #, A-Z letter folders holding the game files
  Extras\              artwork and manuals, ignored
```

`Games\` also holds a `RAW\` folder of Amstrad disk images the database never
names, plus two loose files at the root. All of it is skipped.

Measured on the 2019 GameBase CPC release:

| | |
|---|---|
| Rows in `Games` | 3 300 |
| Files under `Games\` | 6 328 |
| Multi-part sets on disk | 1 213 |
| Rows naming no file at all | 25 |
| Rows naming a file that is not in the collection | 21 |
| Rows that produce a game | 3 250 |
| Files copied for those rows | 4 240 |
| Of which multi-disk or multi-tape | 740 |
| Total size | 589.5 MB |

Media in the collection: `DSK` 1 996, `CDT` 1 247, `CPR` 27, `ROM` 3, `ZIP` 2.
Languages in the database: `E` 2 297, `F` 820, `S` 253, `G` 103, `I` 12, `D` 1.

### What the database does not carry

`CloneOf` is 0 on every row, `Version` is always 1, `ReviewRating` is always -1,
`CRC` is empty and `Filesize` is 0. There is no region tag, no publisher priority
and no release-quality flag beyond the handful of booleans the page exposes. This
is why the pipeline ranks nothing by default.

## The problem: one row, many files

A row names the boot file only. `10 Jeux Spectaculaires (E)` names
`10 Jeux Spectaculaires (E) - Disk 1A.dsk`; disks `1B`, `2A` and `2B` sit beside
it and are needed to play. The parts are not always recoverable from the `Name`
column either:

| Case | Files |
|---|---|
| Two media families | `All-Stars (E) - Disk 1A…2B.dsk` and `All-Stars (E) - Side 1A…2B.cdt` |
| Two named families | `ADI Anglais 3eme (E,F) - Environnement - Disk 1A/1B` and `- Application - Disk 2A/2B` |
| Named roles | `Zork I (E) - Boot Disk.dsk` and `Zork I (E) - Game Disk.dsk` |
| Re-release beside the original | `3D Grand Prix (E).cdt` and `3D Grand Prix (E) - Ubi Soft.cdt` |
| Two media beside each other | `1942 (E).cdt` and `1942 (E).dsk` |
| Note after the part token | `Academy - Tau Ceti II (E) - Side A - EACH SIDE A IS DUPLICATED ON SIDE B.cdt` |

## Filename grammar

A CPC filename is `Title (langs) - [qualifier -] part [- note].ext`. The parser
splits on `" - "` and scans the segments after the first for a part token.

```
"ADI Anglais 3eme (E,F) - Environnement - Disk 1A.dsk"
  base      = "ADI Anglais 3eme (E,F)"
  qualifier = "Environnement"
  keyword   = "Disk"
  number    = 1
  side      = A

"Zork I (E) - Boot Disk.dsk"
  base    = "Zork I (E)"
  keyword = "Boot Disk"      (role, no number)

"Academy - Tau Ceti II (E) - Side A - EACH SIDE A IS DUPLICATED ON SIDE B.cdt"
  base    = "Academy - Tau Ceti II (E)"
  keyword = "Side"
  side    = A
  note    = "EACH SIDE A IS DUPLICATED ON SIDE B"
```

Part keywords, longest match first, so `Boot Disk` never parses as `Disk`:

* **Roles** — `CPM Boot Disk`, `Boot & Game`, `Boot Disk`, `Game Disk`,
  `Program Disk`, `Program Disc`, `Program`, `Part`. A bare `Game` is
  deliberately absent: `Game Over II` would otherwise lose its title.
* **Numbered** — `Disk`, `Disc`, `Side`, `Tape`, `Face`, `SSD`.

The token is only a part token when its suffix is at most three ASCII
alphanumerics, which keeps `Diskology` in a title. The **qualifier** is the
segment immediately before the token, and only when that segment carries no
parentheses — a bracketed tag is a release tag, not a family name.

## Sibling grouping

```
GroupKey = Family | Extension | BaseName.ToUpperInvariant()
```

`Family` is the part keyword's media family (`Disk`, `Side`, `Tape`, `Face`,
`Role`) and `Extension` is the file extension. So:

* `All-Stars (E) - Disk *` and `All-Stars (E) - Side *` are two sets, not one.
* `3D Grand Prix (E).cdt` and `3D Grand Prix (E).dsk` are two sets.
* `3D Grand Prix (E) - Ubi Soft.cdt` is a different base name, so a different set.
* `C64.tap` and `Spectrum.tzx` sitting in the same folder are excluded by
  extension.

`BaseName` is upper-cased because the collection is inconsistent about case
(`Teach Yourself Amstrad BASIC - … Part 1` against `… Basic - … Part 2`).

### Part order

The order matters, because it is the order the `.m3u` lists disks in. Sorting on
part number alone interleaves two families — `ADI Francais 5eme (F)` would list
`Application 1A, Environnement 1A, Application 1B, Environnement 1B`, which asks
the core for the wrong disk second. Parts are ordered:

1. the family the database's own file belongs to, first;
2. then the qualifier, alphabetically;
3. then the role, part number, side and remaining suffix.

Every `ADI *` game now lists its primary family before the other one.

## Selection

Two **exclusive** modes. A user can never end up with "the database said this but
the priorities said that".

| | **Follow the database** (default) | **Use my selections** |
|---|---|---|
| Authority | The `Games` table | The user's filters and priorities |
| Rows written | Every row | Rows passing the filters |
| File chosen | The row's `Filename` + linked parts | The winning row's `Filename` + linked parts |
| Ranking / dedupe | None | Optional "one game per title" (off by default) |

Neither mode invents a file list. The files copied are always the ones the
winning row names, plus the other parts of the same game, extension and family.

### Filters

Everything is off by default, so "use my selections" starts from the whole
database and each tick narrows it.

| Option | Default | Effect |
|---|---|---|
| Include the `[CPC+]` variants | on | They need a 6128 Plus and will not run on a plain CPC |
| Only games flagged Classic | off | 153 rows |
| Only games flagged as a favourite | off | 751 rows |
| Exclude adult games | off | 7 rows |
| Only games the database marks playable | off | 3 273 rows |
| Only games the database marks as an original release | off | 3 278 rows |
| Only releases that include English | off | Rows tagged in no language are kept |
| Keep one game per title (1G1R) | **off** | The collection ships regional and budget re-releases as siblings, and RomM files siblings as versions of one game |
| Minimum rating | 1 (any) | `Rating` runs 1 to 5 |

### Priority axes

Both are reorderable in the shared priority editor and both only order rows that
compete for one title.

* **Language** — `E > F > S > G`. Taken from the name, so `(E,F)` counts as both.
  This ranks and never drops; the English filter above is what excludes.
* **Media** — `DSK > CDT > CPR > ROM > ZIP`. A `.dsk` is what Caprice32 and every
  other CPC core mount as a disk. A `.cdt` tape image cannot be loaded by
  RetroArch's Caprice32 core at all and CrocoDS does not support it either, so it
  ranks below the disk. `.cpr` is a cartridge and needs a 6128 Plus.

## Output

Three layouts, chosen independently of the selection mode.

### RomM / RetroArch (default)

```
output\
  <single-file game>.dsk
  <single-file game>.cdt
  <multi-disk game>\
    <multi-disk game> - Disk 1A.dsk
    <multi-disk game> - Disk 1B.dsk
    <multi-disk game>.m3u
  <sibling release of a game above>.cdt
```

A one-file game sits at the root. A multi-file game gets a folder of its own
holding every part plus an `.m3u`. A sibling release sits at the root beside its
twin, which is what RomM calls sibling roms: RomM files them as versions of one
game rather than as two games.

The `.m3u` is what lets RetroArch's Caprice32 core swap disks from the Disk
Control menu. CrocoDS reads neither `.m3u` nor `.cdt`. The playlist is opt-out.

### GameBase

```
output\
  #\  A\  B\  ...  Z\
    <original filename>.dsk
```

The original letter folders and the original filenames, so the result is a
drop-in replacement for the source collection. No `.m3u`, because the source has
none and a GameBase tree is not what RetroArch is pointed at.

### Flatten

Every file at the root. Useful when a front end does its own grouping; a
multi-disk game loses its folder and the `.m3u` has to point at bare filenames.

### Copy modes

| Mode | Effect |
|---|---|
| Copy | Copies the file. Works across drives, which is the usual server layout |
| Copy and verify | Copies, then re-reads both files and compares SHA-256 |
| Move | Copies, verifies, then deletes the source |
| Hard link | A second name for the same file. Instant, same volume only |

A re-run is a no-op: a file of the same name and size already at the destination
counts as present.

### Side artefacts

The report (`gamebasecpc report.txt`) and the manifest
(`gamebasecpc-manifest.csv`) are opt-in and off by default, because they are not
game files and a RomM library would import them as games. The report is the audit
trail for a run: it lists **every** game that was written, single-file games one
line each and multi-media games with their parts and playlist, then groups the
rows that produced nothing by reason.

Every database row ends up in exactly one of those two places, so `Games written`
plus `Rows that produced nothing` always equals the row count of the database.
There are four reasons a row can produce nothing: the database names no file for
it, the file it names is not in the collection, a filter rejected it (user mode
only), or it points at a file another row already provides. The last case is real
data: GameBase stores an expansion pack as the base game's own disk, so
`Lords of Chaos` and `Lords of Chaos - Expansion Kit One` name one file. The first
row keeps it and the rest are reported rather than silently dropped, because a row
that disappears between the database and the output is a row the user cannot
account for.

Both side artefacts follow the same conventions as the Amiga and Atari ST pages,
so the three pipelines stay interchangeable for the user:

| Artefact | Name | Format |
|---|---|---|
| Report | `<dat name> report.txt` (Amiga), `gamebasest report.txt` (Atari ST), `gamebasecpc report.txt` (CPC) | Plain text, `.txt`, UTF-8 without a BOM, CRLF |
| Manifest | `gamebasecpc-manifest.csv` | CSV, `.csv` |

The report is **plain text, never Markdown**, even though a `.txt` file can carry
Markdown. It uses the shared house style: a header block of `Label: value` lines,
an upper-case `SECTIONS` index whose headings are underlined with `=`, and
hyphen-prefixed list items. Anything that reads a report by hand, or a support
request that quotes one, therefore looks the same whichever page produced it.
A unit test (`BuildContent_is_plain_text_and_never_markdown`) fails the build if
Markdown syntax creeps back in.

## Known traps

Covered by unit tests:

1. **A part token inside a title.** `Game Over II (E) - Game Over II - Side 1A.cdt`
   has to find `Side`, not the second `Game`. `Game` is not a keyword.
2. **Two families numbered the same way.** `ADI *` games number `Environnement`
   1A/1B and `Application` 2A/2B; ordering on the number alone produces a
   playlist that asks for the wrong disk second.
3. **Case in the base name.** `Teach Yourself Amstrad BASIC … Part 1` and
   `… Basic … Part 2` are one set.
4. **Spelling drift in qualifiers.** `ADI Maths CE1 (F)` mixes `Environment` and
   `Environnement`; both are qualifiers, so all four parts still group.
5. **A note after the part token.** `- Side A - EACH SIDE A IS DUPLICATED ON SIDE B`
   must not parse the second `SIDE` as the part.
6. **Illegal characters.** The database filename is a real filename, so it is
   already legal. Where a name has to be rebuilt it follows the GameBase
   substitution: `?` is dropped, `/` becomes a space, `: " < > | \ *` become `-`,
   and trailing dots are trimmed.

## Dependencies

The database is read with `System.Data.OleDb` through `Microsoft.ACE.OLEDB.12.0`,
falling back to `16.0`. The Access Database Engine is not redistributable with
this app, so a machine without it gets a message naming the download instead of a
crash. On the reference machine `12.0` is the 64-bit provider and `16.0` is
32-bit only.
