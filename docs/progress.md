# Progress

Working checklist for the Atari ST / GamebaseST pipeline. Tick a box only when the
item is implemented **and** covered by a test or a validated run against the real
collection.

Legend: `[x]` done, `[~]` done but needs review, `[ ]` outstanding.

## Core - parsing and classification

- [x] `GamebaseTier` (`HD`, `STX`, `ST`) plus `All` and `FromFolderName`
- [x] `GamebaseFileNameParser` tokenises a filename into title + ordered tags
- [x] Never regex-strips brackets; `+` survives normalisation as `plus`
- [x] `GamebaseTagClassifier` classifies every tag into an axis
- [x] Unrecognised tag defaults to identity and raises NEEDS REVIEW
- [x] `(M3)` / `(M5)` / `(Mu)` map to the language axis
- [x] `(19xx)` occupies the year slot but is treated as "no year"
- [x] `(SW)` / `(PD)` are identity tags, not release noise
- [x] `GamebaseFolderScanner` walks `HD` / `STX` / `ST` and counts disk images
- [x] Scanner promotes a hard-disk install that sits in the floppy tier
- [x] `GamebaseTagStatistics` feeds the priority editor and the review list

## Core - selection

- [x] Grouping key = normalised title + identity tags
- [x] Year partitions only when both sides carry a year
- [x] Publisher excluded from identity unless the user opts in
- [x] Release axis ordered Cracked > Plain > Verified > Original > Alt > Bad
- [x] Crack-group ranking, compared only crack-against-crack
- [x] Tier order ST > STX > HD
- [x] Language axis with `En > Multi > De > Fr > Sp > It`
- [x] Version, disk-count and publisher tie-breaks
- [x] Demo and non-English exclusion
- [x] `GamebaseSelectionReportWriter` with NEEDS REVIEW first
- [x] Report section for hard-disk installs that need manual setup

## Core - output

- [x] `GamebaseOutputWriter` with `(2)` collision suffixes
- [x] Flat output by default, so a Romm library sees one file per game
- [x] Opt-in tier folders (`HD` / `STX` / `ST`) for when two tiers collide
- [x] Archives are copied as-is by default, so the output is a faithful 1G1R set
- [x] Multi-disk modes: embed an `.m3u` in the zip (default), unpack into a folder, or leave as-is
- [x] The embedded playlist is the zip's **last** member, so a direct load still boots
- [x] Steem `.steembpb` sidecars are never counted or listed as disks
- [x] Hard-disk installs are never expanded
- [x] Copy / Copy and verify / Move / Hard link modes
- [x] Idempotent re-run (size match means already present)
- [x] CSV manifest alongside the set, off by default
- [x] Decision report, off by default
- [x] `GamebaseManifestWriter`

## WPF

- [x] `AmigaViewModel` / `AmigaView` renamed to name the Turran FTP Retroplay set
- [x] `AtariStViewModel` / `AtariStView` for GamebaseST
- [x] Two-page left navigation
- [x] Shared priority editor drives both standards
- [x] Output mode picker with per-mode explanations
- [x] Progress panel showing stage, current file and percentage
- [x] The page is locked while a scan or copy is running
- [x] The left navigation is locked too, so the progress panel cannot be navigated away from
- [x] Amiga boing ball and Atari ST bee as nav icons and page headings
- [x] Settings persisted per standard in `settings.json`
- [x] Help page documents both standards

## Validation

- [x] Full test suite green
- [x] Real collection scan: 3,334 archives (HD 62, STX 605, ST 2,667)
- [x] Real collection selection: 2,500 groups, 2,274 kept, 0 review groups
- [x] Real collection output: 2,274 files, 0 failures
- [x] Real collection output with unpacking enabled: 306 playlists, 784 disk images
- [x] Real collection output with the default embed mode: 2,274 flat zips, 306 with an `.m3u` as the last member, 784 images listed, 0 problems
- [x] Re-running the output writer on its own output is a no-op
- [x] Scanning before an output folder has been chosen no longer throws

## Fixed

- [x] Choosing the Games folder before the output folder threw `ArgumentException` from
      `BuildPlan`. The preview now classifies every archive with `GamebaseOutputWriter.ClassifyKind`
      and never builds a plan without a destination.
- [x] The view model restored settings *after* assigning `SelectedOutputMode`, so the change handler
      saved the all-false defaults over the user's saved options on every page load. Construction is
      now guarded from its first line.
- [x] Unhandled exceptions are appended to `%LOCALAPPDATA%\1g1r-retroplay\error.log`, because the
      dialog only ever showed the message text.
- [x] `Time Bandit (v.96 variant 1)` and `(v.96 variant 2)` were the only two entries in the whole
      collection that landed in NEEDS REVIEW. The version pattern rejected the `variant` suffix, so
      both fell through to an identity tag and each became its own game. `v.NN variant N` is now a
      version tag, and a version written as `v.96` is normalised to `v0.96` so it cannot outrank
      `v2.1`. All five Time Bandit archives are one group and `Time Bandit (v2.1)` wins.

## Outstanding

- [ ] Manual play-test of an `.m3u` in RetroArch with the Hatari core
- [ ] Manual play-test of an embedded-playlist zip in LaunchBox with "unzip ROMs before launching"
- [ ] Manual play-test of an STX image
- [ ] Manual play-test of a hard-disk install in standalone Hatari (`--harddisk`)
- [ ] Add a screenshot walkthrough to the README

## Decided against

- ~~"Exclude hard-disk installs" tickbox~~ - the output is the master set that
  everything pulls from, so it has to be complete. The four HD archives are copied
  unmodified and listed in the report instead. See ADR-012.
