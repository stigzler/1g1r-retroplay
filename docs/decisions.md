# Decision log

Short records of the choices that were not obvious, so a later session does not
silently reverse them. Newest last.

---

## ADR-001 — Atari ST is a separate pipeline, not a DAT path

**Context.** The Amiga path is DAT-driven and writes a `.lst`. GamebaseST is a
folder tree and the deliverable is playable files.

**Decision.** Add `GamebaseST` as a peer of `WHDLoad` in `Core`, behind its own
service (`IGamebaseStService`), sharing only `TagCategory`/priority-editor
concepts with the Amiga path.

**Consequences.** No Amiga code was refactored. Two pages in the UI. Duplication
is limited to the tag-category editor, which is intentionally shared.

---

## ADR-002 — Tokenise filenames; never regex-strip brackets

**Context.** An earlier scripted attempt collapsed 2 668 files to 155 by removing
all bracketed text, and a second produced 159 false duplicate groups by also
removing punctuation.

**Decision.** Parse into title + ordered token list and classify each token into a
category. Normalisation keeps `+` (as `plus`) and keeps identity tokens.

**Consequences.** More code, but `International Karate` / `International Karate +`
and `Battletris` / `Battletris+` stay separate. Covered by unit tests.

---

## ADR-003 — Unrecognised tags default to identity

**Decision.** Any token the classifier does not recognise is treated as identity
and listed under NEEDS REVIEW.

**Rationale.** Over-merging destroys data irreversibly; under-merging leaves a
visible duplicate the user can fix. The safe direction is to under-merge.

---

## ADR-004 — Cracks rank highest, above verified and original

**Context.** A first draft used the preservation ordering (`[!]` > plain >
`(Original)` > `[cr …]`). The user pointed out that `[cr …]` releases are the ones
with copy protection removed, which is the entire point of the set.

**Decision.** Release order is Cracked > Plain > Verified > Original > Alternate >
Bad.

**Consequences.** The set is pick-up-and-play rather than archival. Plain outranks
verified because un-flagged GamebaseST images are usually already patched.

---

## ADR-005 — Tier order `ST > STX > HD`

**Context.** The first draft ranked HD first ("complete game, no disk swapping").
Research into the shipped Hatari libretro core showed HD cannot work there: the
content loader extracts only the first archive member matching a valid extension
(`BOOT.ST`), and `harddisk.c` looks for that boot floppy in a *global*
`<RetroArch>/system/hatari/` folder. GamebaseST's HD mechanism is GEMUS-only
(`Steem31.txt` → `pkunzip` + `Drive_0_Path` + `BootDrive=2`), and Hatari does not
appear in `Gemus.dat` at all. All 62 HD zips share essentially one `BOOT.ST`,
confirming it is a loader stub.

**Decision.** Default tier order is ST > STX > HD, with an explanation in the UI.
All three remain reorderable.

**Consequences.** HD games are only selected when nothing else exists, and the
report says why. A user running Steem can promote HD.

---

## ADR-006 — Multi-disk games get an `.m3u` embedded in the zip, as its last member

**Context.** 632 of the 3,334 archives in v3.1d hold more than one disk image, and
306 of the selections do, so the collection genuinely contains multi-disk games.
RetroArch's content loader takes only the first matching member of a zip, so a
plain copy stops at disk one. The Hatari core does implement the disk control
interface and parses an `.m3u` itself (`DiskControl_ParseM3U` in
`src/retro/disk_control.c`), resolving each line against the playlist's own
folder; swapping still needs the tray ejected. But the output is also the master
set other front ends pull from, and unpacking an archive makes it no longer a
copy.

**Decision.** Three modes, defaulting to **EmbedPlaylist**: a flat zip per game
with an `.m3u` added as its **last** member. `Unpack` gives each multi-disk game
a folder of its own holding `<name>.m3u` plus the extracted images in disk order,
so the entries can be bare filenames and the images sit beside the playlist - the
shape RetroArch documents. `AsIs` copies the archive untouched. Single-disk
archives stay zips in every mode, and HD is never touched.

The playlist goes last for a specific reason: Hatari's `valid_extensions` lists
`m3u`, so a front end that does not unzip would hand a playlist listed first
straight to the core, which would then find no disks. Last means such a front end
still matches a disk image and behaves exactly as it did before.

**Consequences.** The default output is a faithful 1G1R set - one flat `.zip` per
game, no subfolders, which is what Romm-style library managers expect - and the
zip's payload is byte-identical to the source apart from the appended playlist.
Disk swapping needs LaunchBox's "unzip ROMs before launching", which expands the
archive to a temp folder with the playlist beside its disks; the playlist shares
the zip's name, so the match holds. The costs are that saves made from the temp
folder do not come back, and that a front end which neither unzips nor respects
archive order sees the playlist. `Unpack` removes those caveats at the price of
the output no longer being a copy. The manifest's `Kind` column records which
shape each file took.

---

## ADR-007 — Publisher is not identity by default

**Context.** GamebaseST re-releases the same game under budget labels
(`Legend (CRL)` vs `Legend`). Treating publisher as identity splits those; not
treating it as identity merges genuinely different games that share a title.

**Decision.** Publisher is not identity by default; a `Treat publisher as
identity` toggle is exposed.

**Rationale.** The corpus contains far more budget re-releases than title
collisions, and the cost of a wrong merge is higher than the cost of a stray
duplicate.

---

## ADR-008 — Copy is the default output mode

**Context.** The user's server stages downloads on a scratch SSD and lands the
result on a separate pool of hard drives.

**Decision.** Default to Copy. Offer Copy + verify, Move, and Hard link.

**Consequences.** Copy works across volumes, which hard links cannot. Move exists
because the source set is large and disposable; it is implemented as
copy + verify + delete so a failed copy never destroys the source.

---

## ADR-009 — No community ranking of ST crack groups exists

**Context.** Web research found no authoritative ordering. Wikipedia has no entry
for the Medway Boys; pouet only has per-production votes; Atari Legend's
`crews.history` is null for every candidate group; Atari-Forum, AtariAge and
Demozoo blocked automated access. The only usable evidence was a Codetapper
interview with Zippy (Medway Boys had a better reputation than Scottish Cracking
Crew; Automation set trends; Replicants specialised in Rob Northen/COP
protection).

**Decision.** Ship a default order seeded from that evidence plus observed output
quality, document it as non-authoritative, and make the list fully editable with
unlisted groups ranking last.

**Consequences.** No claim of correctness. Users can reorder or empty the list.

---

## ADR-010 — Pages are named after the set, not the format

**Context.** "WHDLoad" is a generic format name; the Amiga page targets one
specific curated collection.

**Decision.** Nav labels are `Amiga (Turran FTP Retroplay)` and
`Atari ST (GamebaseST)`. Internal namespaces keep `WHDLoad` and `GamebaseST`
because they describe the parsing rules, not the source.

---

## ADR-011 — Hard-disk installs are detected from the payload, not the folder

**Context.** `ST\A\Adventures of Maddog Williams, The.zip` holds `BOOT.st` plus a
nested `Harddisk.zip`: a hard-disk install filed under the floppy tier. Counting
its members made it a two-disk game, and the output writer turned it into a
playlist of `BOOT.st` and `Harddisk.zip`, which is not something RetroArch can
run. Relying on the folder alone is therefore wrong for at least one archive.

**Decision.** The scanner opens each archive once, counts its disk images and
looks for a nested `Harddisk.zip`. Finding one reclassifies the archive to the
`HD` tier with a disk count of one, whatever folder it sits in. The check is
cheap: only 62 of 3,334 archives contain that member.

**Consequences.** One archive changes tier, so one multi-disk game leaves the
floppy tiers and one playlist disappears from the output. The rule is a payload
test, so a second misfiled archive needs no code change.

---

## ADR-012 — Hard-disk installs are kept as-is and named in the report

**Context.** After ADR-005 and ADR-011, four games in the full collection are only
available as hard-disk installs. The output is the master set that everything
else pulls from, so it has to be complete and faithful: the archives must stay
byte-identical to the source. But a user who expects pick-up-and-play should not
have to discover the limitation by trying each game.

Standalone Hatari supports them. Its manual lists a "GEMDOS interface driver to
mount host directories as hard drives", accepts a directory as a command-line
argument, and documents `--harddisk` as the option behind it. Steem SSE has the
equivalent GEMDOS hard-drive setting. The failure is specific to RetroArch,
where the core is handed a file, not a folder.

**Decision.** Copy the four archives unmodified and list every one of them under
`HARD-DISK INSTALLS` in the report, with the Hatari and Steem instructions. Do
not offer an "exclude hard-disk installs" option.

**Consequences.** The set is complete and stays a valid master copy. The one
failure mode is visible in the artefact the user already reads, and the fix is
three words long. If a future user wants a RetroArch-only subset, the report
section already enumerates exactly what to delete.
---

## ADR-013 — The output is a flat folder, and every side artefact is opt-in

**Context.** The first Atari ST implementation grouped the output into `HD\`,
`STX\` and `ST\` folders and always wrote a decision report and a CSV manifest
next to the set. That is comfortable to read, but the output is a master set that
a Romm-style library imports directly, and Romm registers every file it finds as
a game. A report and a manifest at the root become two bogus library entries, and
the tier folders double the tree depth for no playback benefit.

**Decision.** Default to one flat `.zip` per game at the output root. Tier folders,
the report and the manifest each become a separate opt-in checkbox, all off by
default. The flat layout keeps a `(2)` suffix for the rare case where two tiers
hold an archive of the same name.

**Consequences.** The output can be pointed at a library folder with no cleanup.
A user who wants the audit trail or the tier separation ticks a box. Because the
defaults changed, settings saved by an earlier build still carry the old `true`
values and must be re-ticked to match the new default.

---

## ADR-014 — Amstrad CPC has no ranking, so the database is the selection

**Context.** The Amiga and Atari ST pipelines rank candidates because a DAT or a
filename carries competing releases of one title. GameBase CPC does not: its
`Games` table has one row per game, and each row names the single file the
GameBase authors decided is the one to run. There is no `CloneOf`, no working
`Version`, no `CRC` and no region tag to rank on.

**Decision.** Offer two exclusive modes rather than a rank order. *Follow the
database* (the default) writes every row exactly as listed and copies the file
that row names. *Use my selections* applies the filters and the language and
media priority lists, and only the winning row per title is written. Neither mode
invents a file list: the files copied are always the ones the winning row names,
plus the other parts of the same game.

**Consequences.** The page has nothing to rank in its default mode, which is
correct rather than a gap. The language and media lists only order rows that
compete for one title, which is rare in this database; the page says so. Because
the two modes are exclusive, a user can never end up with "the database said this
but the priorities said that".

---

## ADR-015 — Sibling parts are grouped by game, extension and media family

**Context.** GameBase CPC names one file per game, so a multi-disk release has to
be completed from the folder. The parts are not always distinguishable by the
`Name` column: `All-Stars (E)` ships both a `Disk 1A-2B` set and a `Side 1A-2B`
set, `3D Grand Prix (E)` ships `.cdt` and `.dsk` releases and a `- Ubi Soft`
re-release of each, and `ADI Anglais 3eme (E,F)` numbers two named families
`1A`/`1B` and `2A`/`2B`.

**Decision.** A sibling belongs to the same set when the game, the extension and
the media family all match. The family is the part keyword - `Disk`, `Side`,
`Tape`, `Face`, `Boot Disk`, `Game Disk`, `Program Disk` - and the qualifier is
the segment immediately before it, taken only when it carries no parentheses. A
qualifier is a *name* (`Environnement`, `Application`) and is kept; a bracketed
tag is not. Parts are ordered so the family the database names comes first, then
by qualifier, then by part number and side.

**Consequences.** A disk release and its cassette twin stay two sets, which is
what RomM wants from siblings. Re-releases whose filename differs beyond the
part suffix stay separate games. The `.m3u` for a two-family game lists the
primary family first, so the core boots the disk the database intended.

---

## ADR-016 — The output layout is a per-system choice, not a global one

**Context.** ADR-013 fixed the Atari ST output as one flat `.zip` per game,
because a RomM library imports every file it finds and a folder tree adds depth
with no playback benefit. Amstrad CPC cannot follow that: a multi-disk game has
to be a folder of loose files plus an `.m3u`, because the core mounts disks from
the filesystem and cannot read them out of a zip.

**Decision.** Supersede the flat-only rule for CPC specifically. The page offers
*RomM / RetroArch* (default), *GameBase* and *Flatten*, independently of the
selection mode. RomM puts a one-file game at the root, a multi-file game in a
folder of its own with an `.m3u`, and sibling releases side by side. GameBase
reproduces the original `#`/`A`-`Z` letter folders and the original filenames.
Flatten puts every file at the root.

**Consequences.** ADR-013 still governs the Atari ST page. The report and the
manifest stay opt-in everywhere, because they are not game files and a library
will import them as games.
