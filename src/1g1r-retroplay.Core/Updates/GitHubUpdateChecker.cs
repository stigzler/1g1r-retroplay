using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace _1g1r_retroplay.Core.Updates;

/// <summary>
/// Reads the newest GitHub release for this app and compares its tag with the running build.
/// Every failure is swallowed: an update check must never interrupt the user.
/// </summary>
public sealed class GitHubUpdateChecker : IUpdateChecker
{
    public const string DefaultOwner = "stigzler";
    public const string DefaultRepository = "1g1r-retroplay";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _httpClient;
    private readonly string _owner;
    private readonly string _repository;

    public GitHubUpdateChecker(HttpClient httpClient, string owner = DefaultOwner, string repository = DefaultRepository)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repository);

        _httpClient = httpClient;
        _owner = owner;
        _repository = repository;
    }

    public async Task<UpdateInfo?> CheckForUpdatesAsync(Version currentVersion, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentVersion);

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(RequestTimeout);

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                new Uri($"https://api.github.com/repos/{_owner}/{_repository}/releases/latest"));
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue(_repository, "1.0"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            using HttpResponseMessage response = await _httpClient
                .SendAsync(request, timeout.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using Stream stream = await response.Content
                .ReadAsStreamAsync(timeout.Token)
                .ConfigureAwait(false);

            ReleasePayload? payload = await JsonSerializer
                .DeserializeAsync<ReleasePayload>(stream, cancellationToken: timeout.Token)
                .ConfigureAwait(false);

            Version? latest = ParseTag(payload?.TagName);
            if (latest is null)
            {
                return null;
            }

            Version current = Normalize(currentVersion);
            string pageUrl = string.IsNullOrWhiteSpace(payload!.HtmlUrl)
                ? $"https://github.com/{_owner}/{_repository}/releases"
                : payload.HtmlUrl;

            return new UpdateInfo(latest > current, current, latest, pageUrl, payload.Body);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static Version? ParseTag(string? tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName))
        {
            return null;
        }

        string trimmed = tagName.Trim();
        if (trimmed[0] is 'v' or 'V')
        {
            trimmed = trimmed[1..];
        }

        return Version.TryParse(trimmed, out Version? parsed) ? Normalize(parsed) : null;
    }

    /// <summary>
    /// Pads to four parts so that "1.1" and "1.1.0" compare as equal instead of one beating the other
    /// on the missing-component rule.
    /// </summary>
    private static Version Normalize(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));

    private sealed class ReleasePayload
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }
    }
}
