using _1g1r_retroplay.Core.GamebaseST.Output;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>
/// One entry in the output-mode combo box. Carries the explanation so the page can show what the choice does
/// instead of leaving the user to guess from the name.
/// </summary>
public sealed record OutputModeOption(GamebaseOutputMode Mode, string DisplayName, string Description)
{
    public override string ToString() => DisplayName;
}
