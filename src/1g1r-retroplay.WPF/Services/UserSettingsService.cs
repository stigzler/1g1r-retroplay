using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Logging;

namespace _1g1r_retroplay.WPF.Services;

public sealed class UserSettingsService : IUserSettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ILogger<UserSettingsService> _logger;

    public UserSettingsService(ILogger<UserSettingsService> logger)
    {
        _logger = logger;

        SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "1g1r-retroplay",
            "user-settings.json");

        Current = Load(SettingsPath);
    }

    public UserSettings Current { get; }

    public string SettingsPath { get; }

    public void Save()
    {
        try
        {
            string? directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Write beside the target and swap it in, so a crash mid-write cannot leave a truncated file.
            string temporary = SettingsPath + ".tmp";
            File.WriteAllText(
                temporary,
                JsonSerializer.Serialize(Current, SerializerOptions),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            File.Move(temporary, SettingsPath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Losing preferences is not worth interrupting the user for.
            _logger.LogWarning(exception, "Could not save user settings to {Path}", SettingsPath);
        }
    }

    private UserSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            return new UserSettings();
        }

        try
        {
            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(path), SerializerOptions)
                ?? new UserSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(exception, "Could not read user settings from {Path}; using defaults", path);
            return new UserSettings();
        }
    }
}
