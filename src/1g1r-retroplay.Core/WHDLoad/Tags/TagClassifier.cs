namespace _1g1r_retroplay.Core.WHDLoad.Tags;

/// <summary>
/// Classifies the tag tokens found after the version in a WHDLoad filename.
/// </summary>
public static class TagClassifier
{
    private static readonly Dictionary<string, string> LanguageCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["En"] = "En",
        ["Hr"] = "Hr",
        ["Cz"] = "Cz",
        ["De"] = "De",
        ["Dk"] = "Dk",
        ["Es"] = "Es",
        ["Fi"] = "Fi",
        ["Fr"] = "Fr",
        ["Gr"] = "Gr",
        ["It"] = "It",
        ["Nl"] = "Nl",
        ["Pl"] = "Pl",
        ["Se"] = "Se",
    };

    private static readonly HashSet<string> PublisherTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "Psygnosis",
        "Ocean",
        "Team17",
        "Cinemaware",
        "Mindscape",
        "System3",
        "Kingsoft",
        "Impressions",
        "Palace",
        "Rowan",
        "Anco",
        "CoreDesign",
        "Empire",
        "Infogrames",
        "Konami",
        "Krisalis",
        "MagneticScrolls",
        "Mirrorsoft",
        "MicroValue",
        "MicroIllusions",
        "Paradox",
        "Prestige",
        "Spotlight",
        "Ratsoft",
        "ElectronicZoo",
        "Defcom",
        "Crysys",
        "Bignonia",
        "Infacto",
        "Kaiko",
        "LanderSoftware",
        "Nomad",
        "Oracle",
        "ReLINE",
        "UNO",
        "Acid",
        "Arcane",
        "ComicRelief",
        "DesktopDynamite",
        "EasyPlay",
        "F1Licenceware",
    };

    private static readonly HashSet<string> MagazineTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "CUAmiga",
        "AmigaFormat",
        "AmigaPower",
        "AmigaAction",
        "AmigaStar",
        "TheOne",
        "CU",
        "DetNyeCOMputer",
        "dlfrsilver",
        "CreatureFix",
        "Aminet",
    };

    public static TagClassification Classify(string tag)
    {
        string trimmed = tag.Trim();
        if (trimmed.Length == 0)
        {
            return new TagClassification(string.Empty, []);
        }

        if (PublisherTags.Contains(trimmed))
        {
            return One(trimmed, TagCategories.Publisher, trimmed);
        }

        if (MagazineTags.Contains(trimmed))
        {
            return One(trimmed, TagCategories.Magazine, trimmed);
        }

        switch (trimmed.ToLowerInvariant())
        {
            case "aga":
                return One(trimmed, TagCategories.System, "AGA");
            case "nonaga":
                return One(trimmed, TagCategories.System, "ECS/OCS");
            case "cd32":
                return One(trimmed, TagCategories.System, "CD32");
            case "cdtv":
                return One(trimmed, TagCategories.System, "CDTV");
            case "arcadia":
                return One(trimmed, TagCategories.System, "Arcadia");
            case "a1200version":
                return One(trimmed, TagCategories.System, "A1200");
            case "a600pack":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.System, "A600"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "a1000":
                return One(trimmed, TagCategories.System, "A1000");
            case "ntsc":
                return One(trimmed, TagCategories.Video, "NTSC");
            case "hires":
                return One(trimmed, TagCategories.Video, "HiRes");
            case "lores":
                return One(trimmed, TagCategories.Video, "LoRes");
            case "chip":
                return One(trimmed, TagCategories.Memory, "Chip");
            case "fast":
                return One(trimmed, TagCategories.Memory, "Fast");
            case "slow":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Memory, "Slow"),
                    new TagAssignment(TagCategories.Memory, "Chip"));
            case "lowmem":
                return One(trimmed, TagCategories.Memory, "LowMem");
            case "512k":
            case "512kb":
                return One(trimmed, TagCategories.Memory, "512k");
            case "1mb":
                return One(trimmed, TagCategories.Memory, "1MB");
            case "1mbchip":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Memory, "1MbChip"),
                    new TagAssignment(TagCategories.Memory, "1MB"),
                    new TagAssignment(TagCategories.Memory, "Chip"));
            case "2mb":
                return One(trimmed, TagCategories.Memory, "2MB");
            case "8mb":
                return One(trimmed, TagCategories.Memory, "8MB");
            case "12mb":
                return One(trimmed, TagCategories.Memory, "12MB");
            case "15mb":
                return One(trimmed, TagCategories.Memory, "15MB");
            case "files":
                return One(trimmed, TagCategories.Media, "Files");
            case "image":
                return One(trimmed, TagCategories.Media, "Image");
            case "cd":
                return One(trimmed, TagCategories.Media, "CD");
            case "highdensity":
                return One(trimmed, TagCategories.Media, "HighDensity");
            case "dos":
                return One(trimmed, TagCategories.Media, "DOS");
            case "1disk":
                return One(trimmed, TagCategories.Media, "1Disk");
            case "2disk":
                return One(trimmed, TagCategories.Media, "2Disk");
            case "3disk":
                return One(trimmed, TagCategories.Media, "3Disk");
            case "4disk":
                return One(trimmed, TagCategories.Media, "4Disk");
            case "early2disk":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Media, "2Disk"),
                    new TagAssignment(TagCategories.Edition, "Variant"),
                    new TagAssignment(TagCategories.Edition, "Preview"));
            case "nointro":
                return One(trimmed, TagCategories.Edition, "NoIntro");
            case "alt":
            case "altversion":
                return One(trimmed, TagCategories.Edition, "AltVersion");
            case "altlevels":
                return One(trimmed, TagCategories.Edition, "Variant");
            case "unofficial":
                return One(trimmed, TagCategories.Edition, "Variant");
            case "v1":
            case "v2":
            case "version":
            case "crunched":
                return One(trimmed, TagCategories.Edition, "Variant");
            case "oldtileset":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Magazine, "OldTileSet"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "thebackgroundsedition":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Magazine, "TheBackgroundsEdition"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "compilationarcadeaction":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Magazine, "CompilationArcadeAction"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "dizzycollection":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Magazine, "DizzyCollection"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "earlybuild":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Edition, "Variant"),
                    new TagAssignment(TagCategories.Edition, "Preview"));
            case "megapak":
                return Many(
                    trimmed,
                    new TagAssignment(TagCategories.Publisher, "MegaPak"),
                    new TagAssignment(TagCategories.Edition, "Variant"));
            case "repacked":
                return One(trimmed, TagCategories.Edition, "Repacked");
            case "shareware":
                return One(trimmed, TagCategories.Edition, "Shareware");
            case "demo":
            case "preview":
            case "prerelease":
                return One(trimmed, TagCategories.Edition, "Preview");
            case "censored":
                return One(trimmed, TagCategories.Edition, "Censored");
            case "uncensored":
            case "uncut":
                return One(trimmed, TagCategories.Edition, "Uncensored");
            case "enhanced":
                return One(trimmed, TagCategories.Edition, "Enhanced");
            case "mt32":
                return One(trimmed, TagCategories.Audio, "MT32");
            case "avi":
                return One(trimmed, TagCategories.Audio, "AVI");
            case "audios":
                return One(trimmed, TagCategories.Audio, "AudioTracks");
            case "nospeech":
                return One(trimmed, TagCategories.Audio, "NoSpeech");
            case "novoice":
                return One(trimmed, TagCategories.Audio, "NoVoice");
            case "nomusic":
                return One(trimmed, TagCategories.Audio, "NoMusic");
            case "nomovie":
                return One(trimmed, TagCategories.Audio, "NoMovie");
            case "68040":
                return One(trimmed, TagCategories.Cpu, "68040");
            case "68060":
                return One(trimmed, TagCategories.Cpu, "68060");
            case "kernal":
                return One(trimmed, TagCategories.Hardware, "Kernal");
            case "1.1":
                return One(trimmed, TagCategories.Hardware, "Kernal1.1");
        }

        if (TrySplitLanguages(trimmed, out IReadOnlyList<string> languages))
        {
            List<TagAssignment> assignments = new(languages.Count);
            foreach (string language in languages)
            {
                assignments.Add(new TagAssignment(TagCategories.Language, language));
            }

            return new TagClassification(trimmed, assignments);
        }

        return new TagClassification(trimmed, []);
    }

    private static TagClassification One(string tag, string categoryKey, string value) =>
        new(tag, [new TagAssignment(categoryKey, value)]);

    private static TagClassification Many(string tag, params TagAssignment[] assignments) =>
        new(tag, assignments);

    private static bool TrySplitLanguages(string tag, out IReadOnlyList<string> languages)
    {
        List<string> found = [];
        string remaining = tag;
        while (remaining.Length >= 2)
        {
            string code = remaining[..2];
            if (!LanguageCodes.TryGetValue(code, out string? canonical))
            {
                languages = [];
                return false;
            }

            found.Add(canonical);
            remaining = remaining[2..];
        }

        if (remaining.Length != 0 || found.Count == 0)
        {
            languages = [];
            return false;
        }

        languages = found;
        return true;
    }
}
