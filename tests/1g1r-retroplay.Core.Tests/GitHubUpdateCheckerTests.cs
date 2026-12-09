using System.Net;
using System.Text;

using _1g1r_retroplay.Core.Updates;

namespace _1g1r_retroplay.Core.Tests;

public class GitHubUpdateCheckerTests
{
    private const string LatestReleaseJson = """
        {
          "tag_name": "v1.1.0",
          "html_url": "https://github.com/stigzler/1g1r-retroplay/releases/tag/v1.1.0",
          "body": "Adds the update checker."
        }
        """;

    [Fact]
    public async Task CheckForUpdatesAsync_reports_an_update_when_the_release_tag_is_newer()
    {
        GitHubUpdateChecker checker = CreateChecker(LatestReleaseJson);

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.NotNull(info);
        Assert.True(info!.IsUpdateAvailable);
        Assert.Equal(new Version(1, 0, 0, 0), info.CurrentVersion);
        Assert.Equal(new Version(1, 1, 0, 0), info.LatestVersion);
        Assert.Equal("https://github.com/stigzler/1g1r-retroplay/releases/tag/v1.1.0", info.ReleasePageUrl);
        Assert.Equal("Adds the update checker.", info.ReleaseNotes);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_reports_no_update_when_the_release_tag_matches_the_running_build()
    {
        GitHubUpdateChecker checker = CreateChecker(LatestReleaseJson);

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 1, 0));

        Assert.NotNull(info);
        Assert.False(info!.IsUpdateAvailable);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_reports_no_update_when_the_running_build_is_newer()
    {
        GitHubUpdateChecker checker = CreateChecker(LatestReleaseJson);

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(2, 0, 0));

        Assert.NotNull(info);
        Assert.False(info!.IsUpdateAvailable);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_treats_a_two_part_release_tag_as_equal_to_its_three_part_form()
    {
        GitHubUpdateChecker checker = CreateChecker("""{ "tag_name": "v1.1", "html_url": "https://example.test" }""");

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 1, 0));

        Assert.NotNull(info);
        Assert.False(info!.IsUpdateAvailable);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_accepts_a_release_tag_without_the_v_prefix()
    {
        GitHubUpdateChecker checker = CreateChecker("""{ "tag_name": "1.2.3", "html_url": "https://example.test" }""");

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 1, 0));

        Assert.NotNull(info);
        Assert.True(info!.IsUpdateAvailable);
        Assert.Equal(new Version(1, 2, 3, 0), info.LatestVersion);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_falls_back_to_the_releases_page_when_the_payload_has_no_url()
    {
        GitHubUpdateChecker checker = CreateChecker("""{ "tag_name": "v9.9.9" }""", repository: "my-app");

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.NotNull(info);
        Assert.Equal("https://github.com/stigzler/my-app/releases", info!.ReleasePageUrl);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_returns_null_when_no_release_has_been_published()
    {
        GitHubUpdateChecker checker = CreateChecker(
            """{ "message": "Not Found" }""",
            statusCode: HttpStatusCode.NotFound);

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.Null(info);
    }

    [Theory]
    [InlineData("""{ "tag_name": "nightly", "html_url": "https://example.test" }""")]
    [InlineData("""{ "html_url": "https://example.test" }""")]
    [InlineData("not json at all")]
    public async Task CheckForUpdatesAsync_returns_null_when_the_payload_carries_no_usable_version(string json)
    {
        GitHubUpdateChecker checker = CreateChecker(json);

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.Null(info);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_returns_null_when_the_request_throws()
    {
        var checker = new GitHubUpdateChecker(new HttpClient(new ThrowingHandler()));

        UpdateInfo? info = await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.Null(info);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_queries_the_latest_release_with_the_github_media_type()
    {
        var handler = new StubHandler(_ => JsonResponse(LatestReleaseJson));
        var checker = new GitHubUpdateChecker(new HttpClient(handler));

        await checker.CheckForUpdatesAsync(new Version(1, 0, 0));

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(
            "https://api.github.com/repos/stigzler/1g1r-retroplay/releases/latest",
            handler.LastRequest!.RequestUri!.ToString());
        Assert.Contains("application/vnd.github+json", handler.LastRequest.Headers.Accept.ToString());
        Assert.Contains("1g1r-retroplay", handler.LastRequest.Headers.UserAgent.ToString());
    }

    private static GitHubUpdateChecker CreateChecker(
        string json,
        HttpStatusCode statusCode = HttpStatusCode.OK,
        string repository = GitHubUpdateChecker.DefaultRepository) =>
        new(new HttpClient(new StubHandler(_ => JsonResponse(json, statusCode))), repository: repository);

    private static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_responder(request));
        }
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("No network.");
    }
}
