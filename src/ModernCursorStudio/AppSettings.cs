using System.IO;
using System.Text.Json;

namespace ModernCursorStudio;

public sealed class AppSettings
{
    public string Language { get; set; } = "";
    public string LastFamily { get; set; } = "Bubbly (Ref)";
    public string LastMode { get; set; } = "Light";
    public string LastSize { get; set; } = "Regular";
    public string? LastColorFolder { get; set; }
    public string PreviewCanvas { get; set; } = "Auto"; // Auto, Dark, Light
    public bool ShowHotspot { get; set; } = true;
    public List<string> FavoritePackIds { get; set; } = [];

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ModernCursorStudio",
        "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null)
                {
                    loaded.FavoritePackIds ??= [];
                    return loaded;
                }
            }
        }
        catch { }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch { }
    }
}
