namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>
/// A page that can be running a long operation. The main window blocks navigation while it is busy: leaving
/// the page would hide the progress panel while the scan or the copy carried on invisibly in the background.
/// </summary>
public interface IBusyPage
{
    bool IsBusy { get; }
}
