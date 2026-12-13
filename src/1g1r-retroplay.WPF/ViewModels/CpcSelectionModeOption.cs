using _1g1r_retroplay.Core.GamebaseCPC.Selection;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>One entry of the selection mode picker on the Amstrad CPC page.</summary>
public sealed record CpcSelectionModeOption(
    CpcSelectionMode Mode,
    string DisplayName,
    string Description)
{
    public override string ToString() => DisplayName;
}
