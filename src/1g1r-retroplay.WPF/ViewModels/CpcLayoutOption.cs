using _1g1r_retroplay.Core.GamebaseCPC.Output;

namespace _1g1r_retroplay.WPF.ViewModels;

/// <summary>One entry of the output layout picker on the Amstrad CPC page.</summary>
public sealed record CpcLayoutOption(
    CpcOutputLayout Layout,
    string DisplayName,
    string Description)
{
    public override string ToString() => DisplayName;
}
