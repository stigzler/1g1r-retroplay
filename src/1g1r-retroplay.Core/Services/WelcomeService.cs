namespace _1g1r_retroplay.Core.Services;

public sealed class WelcomeService : IWelcomeService
{
    public string GetWelcomeMessage() =>
        "Load a Retroplay WHDLoad DAT, order the filename tags you want to keep, then create a list for WHDLoad-Download-Tool. One game, one rom.";
}
