using System;
using System.IO;
using System.Text.Json;

namespace ReWindows.ViewModels
{
    public class AppSettings
    {
        public bool IsDarkMode { get; set; } = true;
        public string BackgroundStyle { get; set; } = "Gradient";
        public bool SoftGradient { get; set; }
        public bool AnimatedBackground { get; set; } = false;
        public bool CreateRestorePoint { get; set; } = true;
        public bool CheckForUpdates { get; set; } = true;
    }

    public static class TweakTracker
    {
        private static readonly string FolderPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ReWindows");

        private static readonly string SettingsFile = Path.Combine(FolderPath, "settings.json");

        public static void SaveSettings(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(FolderPath);
                // Write to a temp file and swap it in, so a crash mid-write can never leave half a settings file.
                string temp = SettingsFile + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(settings));
                File.Move(temp, SettingsFile, overwrite: true);
            }
            catch { }
        }

        public static AppSettings LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsFile))
                    return new AppSettings();

                string json = File.ReadAllText(SettingsFile);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }
    }
}