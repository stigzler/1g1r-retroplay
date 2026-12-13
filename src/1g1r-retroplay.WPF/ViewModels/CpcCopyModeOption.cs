using _1g1r_retroplay.Core.GamebaseCPC.Output;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>One entry of the copy mode picker on the Amstrad CPC page.</summary>
public sealed record CpcCopyModeOption(
    CpcCopyMode Mode,
    string DisplayName,
    string Description)
{
    public override string ToString() => DisplayName;
}
