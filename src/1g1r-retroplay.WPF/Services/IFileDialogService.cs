namespace _1g1r_retroplay.WPF.Services;

/// <summary>
/// Shows the platform file dialogs used to open DAT files, pick folders and save list files.
/// </summary>
public interface IFileDialogService
{
    string? ShowOpenFile(string title, string filter, string? initialDirectory = null);

    string? ShowSaveFile(string title, string filter, string defaultFileName, string? initialDirectory = null);

    /// <summary>Shows a folder picker. Returns <see langword="null"/> when the user cancels.</summary>
    string? ShowFolder(string title, string? initialDirectory = null);
}
