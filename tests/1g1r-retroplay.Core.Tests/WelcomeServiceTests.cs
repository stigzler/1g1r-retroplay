using _1g1r_retroplay.Core.Services;

namespace _1g1r_retroplay.Core.Tests;

public class WelcomeServiceTests
{
    [Fact]
    public void GetWelcomeMessage_ReturnsNonEmptyMessage()
    {
        var service = new WelcomeService();

        var message = service.GetWelcomeMessage();

        Assert.False(string.IsNullOrWhiteSpace(message));
    }
}
