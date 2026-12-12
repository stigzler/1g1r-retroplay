# Atari ST (GamebaseST) support — design

This document describes how `1g1r-retroplay` turns a GamebaseST collection into a
1G1R set. The default output is a faithful copy of the collection - one archive
per game, byte-identical to the source - which is what a master set that other
front ends pull from has to be. Optional extras target LaunchBox + RetroArch
(Hatari core) specifically. It is the design of record; implementation notes live
in the source.

## Why a separate processor

The Amiga path reads a Logiqx DAT and writes a `.lst` for WHDLoad-Download-Tool.
GamebaseST has no DAT — it is a folder tree of `.zip` files — and the deliverable
is a folder of archives, optionally with `.m3u` playlists, not a text list. The two
paths share the tag-category editor but not the parsing, selection or output
stages, so they are separate pipelines behind separate services.

## Input shape

Root is `Gamebase ST v3.1d\Games\`, which contains three tiers:

| Tier  | Count | Contents |
|-------|-------|----------|
| `HD\` | 61    | Hard-disk adapted installs |
| `STX\`| 605   | Pasti/STX protected-original images (incl. `STX\Compilations\`) |
| `ST\` | 2 668 | Plain `.st` / `.msa` floppy images |

Each tier has `0-Z` subfolders. Every game is one `.zip`. 632 of the 3,334
archives hold more than one disk image, because the collection keeps a
multi-disk game's disks together in one archive rather than as separate files:
`Air Support.zip` is `Air Support1.st` + `Air Support2.st`,
`Elvira II - The Jaws of Cerberus.zip` holds 7 disks,
`Mean 18 - The Ultimate Edition.zip` holds 20 course disks. A few hold both a
`.st` and a `.stx`, and `Amberstar.zip` adds blank save disks with `.steembpb`
Steem sidecars next to them.

## Filename grammar

A GamebaseST filename is `Title (tag)(tag)...[tag][tag]...`. The parser tokenises
the name rather than stripping brackets with a regex:

```
"Goldrunner (Hit Disks Volume 1)(Pasti Original).zip"
  title  = "Goldrunner"
  tokens = [ "(Hit Disks Volume 1)", "(Pasti Original)" ]
```

Each token is classified into exactly one category (`GamebaseTagClassifier`).
The category, not the token text, decides what happens to it:

* **Identity** — the token is part of what makes this game unique and goes into
  the grouping key.
* **Priority axes** (release, tier, crack group, language, …) — the token does not
  change identity but influences which copy of a game is kept.
* **Catalog only** — the token is recorded for the report but ignored.

An unrecognised token falls through to identity. Over-merging destroys data;
under-merging only leaves a duplicate to review, so the failure mode is
deliberate.

### Known traps

These were real bugs in earlier script attempts and are covered by unit tests:

1. **Do not strip all bracketed text.** Parenthesised content carries age ranges,
   languages, publishers and edition names that distinguish real products.
2. **Do not normalise punctuation away.** `International Karate` and
   `International Karate +` are different games, as are `Battletris` and
   `Battletris+`.
3. **Demos/betas/protos must not collapse into retail.** `(demo)`, `(beta)`,
   `(proto)` and `(preview)` are identity.
4. **Same title, different games.** `Hunt for Red October, The (1987)(Argus
   Press)` and `(1990)(Grandslam)` are unrelated. Year partitions the key.
   `Fun School 2 (6 to 8s)`, `(Over 8s)` and `(Under 6s)` are three products.
5. **`v.96` means 0.96, not 96.** GamebaseST writes early builds as
   `Time Bandit (v.96 variant 1)`, and the missing leading digit has to be put
   back or that build would outrank `v2.1` when the newest version wins. The
   `variant N` suffix is version noise, not identity, so the five Time Bandit
   archives form one group and `(v2.1)` wins.

## Grouping key

```
key = normalise(title without trailing article) + identity tokens (sorted, normalised)
```

Year is appended only when the group has one: a file with `(1990)` and a file with
no year still group together, but two files with *different* years never do. This
keeps `Some Game (19xx)(Ocean)` with `Some Game (1990)(Ocean)` while splitting the
two `Hunt for Red October` games.

Publisher is **not** identity by default (GamebaseST re-releases the same game
under budget labels). A `Treat publisher as identity` option exists for users who
want `Legend (CRL)` and `Legend` kept apart.

## Selection axes

Ordered highest-first, all reorderable in the UI.

### Release quality

| Rank | Value | Why |
|------|-------|-----|
| 1 | Cracked (`[cr …]`) | Copy protection removed — the whole point of the set |
| 2 | Plain | Un-flagged GamebaseST images are usually already patched |
| 3 | Verified (`[!]`) | Known-good dump, but still protected |
| 4 | Original / `(Pasti Original)` | Byte-exact, still protected |
| 5 | Alternate (`[a]`) | Known-bad dump |
| 6 | Bad (`[b]`) | Known-bad |

This inverts the usual preservation ordering on purpose: the target is
pick-up-and-play, not archival fidelity.

### Tier

`ST > STX > HD` by default.

* **ST** and **STX** both work directly in RetroArch's Hatari core. STX is needed
  only where the protection is in the on-disk layout (Pasti); plain `.st` is
  simpler and more widely compatible, so it wins ties.
* **HD** is ranked last because it *silently fails* in RetroArch. GamebaseST's HD
  mechanism is a GEMUS/Steem construct: `Steem31.txt` unzips `harddisk.zip` and
  points `Drive_0_Path` at the result, with `BootDrive=2`. Hatari's libretro
  content loader picks the first archive member matching the core's valid
  extensions, so it extracts `BOOT.ST` and never mounts the hard disk. All 62 HD
  zips in v3.1d share essentially one `BOOT.ST` (2 distinct hashes, 60 identical),
  which confirms it is a loader stub rather than game data.

  Ranked last is not the same as excluded. The archive is copied **unmodified**,
  because the output is the master set everything else pulls from, and standalone
  Hatari runs it: its manual documents a "GEMDOS interface driver to mount host
  directories as hard drives", accepts a directory on the command line, and
  exposes it as `--harddisk`. Steem SSE has the same setting. The limitation is
  RetroArch-specific - the core is handed a file, not a folder - so the report
  lists every kept HD archive under `HARD-DISK INSTALLS` with those instructions.

### Crack group

An ordered list of group names; unlisted groups rank last. Only compared between
two cracked releases. No community ranking of Atari ST crack groups exists, so
the default order is assembled from scene interviews and observed output quality:

`Replicants > Automation > Vapour > The Medway Boys > Pompey Pirates > Superior >
Elite > The Empire > Delight > Klapauzius`

The final tie-break is the filename, which is arbitrary but stable and
deterministic.

### Language

`En > Multi > De > Fr > Sp > It`. `(M3)`/`(M5)`/`(Mu)` assign both `Multi` and
`En`. No language tag means English.

## Selection rules (toggles)

| Option | Default | Effect |
|--------|---------|--------|
| One archive per game | on | Emit only the winner of each group |
| Exclude demos and previews | on | Drop `(demo)`/`(preview)`/`(beta)`/`(proto)` groups |
| Exclude non-English releases | on | Drop games that exist only in another language |
| Prefer latest version | on | Break remaining ties on the highest `(vX.Y)`; `(v.96)` counts as 0.96 |
| Prefer fewer disks | on | Fewer disks means less swapping |
| Treat publisher as identity | **off** | Splits budget re-releases into separate games |
| Multi-disk games | **Add an .m3u inside the zip** | Also: unpack into a folder, or leave the zip alone |

## Output

By default the output is a straight copy: one flat `.zip` per game, exactly as
it sits in the collection, with no subfolders and no side files.

```
output\
  <name>.zip
  <name>.zip
  ...
```

This is the shape a Romm-style library wants: one file per game at the root, so
nothing is mistaken for an extra game. Three extras are opt-in and all default
off for the same reason:

| Option | Adds | Why it is off |
|--------|------|---------------|
| Keep the HD / STX / ST folders | `output\HD\`, `output\STX\`, `output\ST\` | A tier folder is not needed to play the set, and it doubles the tree depth |
| Write the decision report | `<output>\gamebasest report.txt` | Romm would register the text file as a game |
| Write the CSV manifest | `<output>\gamebasest-manifest.csv` | Same |

Turning the tier folders on is still the safer choice when two tiers hold an
archive with the same name, because the flat layout has to rename one of them.

**Multi-disk handling.** 632 of the 3,334 archives hold more than one disk
image, so the set genuinely does contain multi-disk games: `Air Support.zip` is
`Air Support1.st` + `Air Support2.st`, `Elvira II - The Jaws of Cerberus.zip`
holds 7 disks, `Dragons Lair II.zip` holds 7, and
`Mean 18 - The Ultimate Edition.zip` holds 20 course disks.

RetroArch's content loader takes the first matching member of a zip and there is
no swap UI, so a plain copy stops a multi-disk game at disk one. The "multi-disk
games" option has three settings:

| Setting | Output shape | Works out of the box |
|---------|--------------|----------------------|
| **Add an .m3u inside the zip** (default) | still one flat `.zip`, playlist as its last member | LaunchBox with "unzip ROMs before launching" |
| Unpack into a folder | `<name>\<name>.m3u` beside its disks | any front end |
| Leave the zip alone | the untouched `.zip` | single-disk only |

The default keeps the promise that the output is one flat zip per game, which
is what Romm-style libraries expect, and it is harmless when nobody unzips: the
playlist is the **last** member, so a front end that loads the zip directly still
matches a disk image first and behaves exactly as it does today. The playlist is
written last precisely because Hatari lists `m3u` in `valid_extensions` - were it
first, a front end that does not unzip would hand the playlist to the core and
the disks would never be extracted.

With LaunchBox's "unzip ROMs before launching" ticked, the archive is expanded
to a temp folder with the playlist beside its disks and RetroArch resolves the
entries against that folder, which is the shape it documents. The playlist has
to share the zip's name, and it does. The trade-off is that saves made from the
temp folder do not come back.

```
output\Air Support.zip
  Air Support1.st
  Air Support2.st
  Air Support.m3u        <- last member, one bare filename per line, disk order
```

Choosing "unpack" instead trades the copy for swapping that works everywhere.
Each such game gets a folder of its own, so the output root never collects 784
loose `.st` files:

```
output\Air Support\
  Air Support.m3u        Air Support1.st
  Air Support2.st
```

Unnumbered images sort first as a boot disk, then numbered disks in numeric
order, and Steem `.steembpb` sidecars are never listed. The HD tier is never
touched in any mode, and neither is a single-disk archive. On the full
collection the default adds 306 playlists covering 784 disk images, and
a re-run is still a no-op.

**Copy modes.** Copy (default, works across volumes), Copy + verify (SHA-256),
Move (copy, verify, delete source), Hard link (same volume only, zero extra
space). Copy is the default because a server typically stages on a scratch SSD
and lands on a different pool.

**Idempotency.** Re-running against the same output folder is a no-op: a
destination that already exists with the same size is reported `AlreadyPresent`.
A size mismatch is rewritten.

**Manifest.** When enabled, `gamebasest-manifest.csv` lists `Tier, FileName,
OutputPath, Disks, Size, Kind, Outcome` for every decision, so the result can be
audited without re-reading the report. It is off by default.

**Progress and lockout.** Building or moving a set takes minutes on a network
share, so the page shows a progress panel with the current stage, the file being
worked on and a percentage, and disables the rest of the page until it finishes.
The panel is opaque and bordered: a translucent card let the page text show
through and made the progress readout hard to follow. The left navigation is
disabled too: leaving the page would hide the panel while the copy carried on
invisibly. That also keeps a second run from touching the same output folder
mid-copy.

## Report

When enabled, `<output>\gamebasest report.txt` mirrors the Amiga report's style.
It is off by default. Sections, in order:

1. **NEEDS REVIEW** — groups containing an unrecognised tag.
2. GAMES WITH MORE THAN ONE RELEASE — chosen file, rejected files, reason each.
3. GAMES WITH A SINGLE RELEASE.
4. EXCLUDED DEMOS AND PREVIEWS.
5. EXCLUDED NON-ENGLISH RELEASES.
6. GAMES WITH NO ELIGIBLE RELEASE.
7. OUTPUT BY TIER.

Every `+`/`-` line carries `(tier, release, N disks)` so a decision can be
verified without opening the archive.

## Known corpus problems

`GBStFix_20.zip` ships fixes for three corrupt archives:

* `Games\ST\M\Mean 18 - The Ultimate Edition.zip`
* `Games\STX\A\Advantage Tennis (M3)(Pasti Original).zip`
* `Games\STX\G\Great Napoleonic Battles (Pasti Original).zip`

Other observed oddities: `Death Trap (Pasti Original)` and `Lotus Turbo Challenge
2 (Pasti Original)` sit in `ST\` but hold `.stx`; `BattleZone
(1986)(Atari)[!]` sits in `STX\` but holds `.st`; malformed bracket shapes exist
(`[2 Disks)[!]`). None of these break grouping.

### A hard-disk install filed under `ST`

`ST\A\Adventures of Maddog Williams, The.zip` holds `BOOT.st` and a nested
`Harddisk.zip`, i.e. it is a hard-disk install that ended up in the floppy tier.
Counting its members made it look like a two-disk game, and the output writer
turned it into a playlist of `BOOT.st` + `Harddisk.zip`, which RetroArch cannot
run. Only 62 of the 3,334 archives contain a nested `Harddisk.zip` (the 61 in
`HD\` plus this one), so the scanner checks for that member and promotes the
archive to the `HD` tier with a disk count of one. A hard-disk install is one
game however many files it holds.
