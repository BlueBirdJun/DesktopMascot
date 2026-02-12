using System.IO;
using System.Text.Json;

namespace DesktopMascot.Models;

/// <summary>
/// Persistent application settings saved as JSON
/// </summary>
public class AppSettings
{
    public string CharacterName { get; set; } = "아리";
    public string OwnerName { get; set; } = "주인님";
    public double MoveSpeed { get; set; } = 1.5;
    public double CharacterScale { get; set; } = 1.0;
    public bool StartWithWindows { get; set; } = false;
    public double LastX { get; set; } = -1;
    public double LastY { get; set; } = -1;
    public string CharacterImageFile { get; set; } = "character.png";

    // ------- File path -------
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopMascot");

    private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

    /// <summary>
    /// Load settings from disk, or return defaults if file doesn't exist
    /// </summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                    return settings;
            }
        }
        catch
        {
            // Corrupted file → return defaults
        }

        return new AppSettings();
    }

    /// <summary>
    /// Save current settings to disk
    /// </summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(SettingsFile, json);
        }
        catch
        {
            // Don't crash the app if save fails
        }
    }

    /// <summary>
    /// Get all PNG/JPG files available in the Assets folder.
    /// Searches both the app directory Assets folder and %LocalAppData%\DesktopMascot\Characters\ folder.
    /// </summary>
    public static List<string> GetAvailableCharacterImages()
    {
        var images = new List<string>();

        try
        {
            // 1. App directory Assets folder
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            var assetsDir = Path.Combine(appDir, "Assets");
            if (Directory.Exists(assetsDir))
            {
                foreach (var file in Directory.GetFiles(assetsDir, "*.png"))
                    images.Add(Path.GetFileName(file));
                foreach (var file in Directory.GetFiles(assetsDir, "*.jpg"))
                    images.Add(Path.GetFileName(file));
            }
        }
        catch { }

        try
        {
            // 2. User characters folder
            var userCharDir = Path.Combine(SettingsDir, "Characters");
            if (Directory.Exists(userCharDir))
            {
                foreach (var file in Directory.GetFiles(userCharDir, "*.png"))
                    images.Add("user:" + Path.GetFileName(file));
                foreach (var file in Directory.GetFiles(userCharDir, "*.jpg"))
                    images.Add("user:" + Path.GetFileName(file));
            }
        }
        catch { }

        // Remove duplicates and sort
        return images.Distinct().OrderBy(x => x).ToList();
    }

    /// <summary>
    /// Get the full path of a character image file
    /// </summary>
    public static string GetCharacterImagePath(string fileName)
    {
        if (fileName.StartsWith("user:"))
        {
            var name = fileName.Substring(5);
            return Path.Combine(SettingsDir, "Characters", name);
        }

        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(appDir, "Assets", fileName);
    }
}
