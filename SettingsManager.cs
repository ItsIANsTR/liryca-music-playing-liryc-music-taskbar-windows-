
using System;
using System.IO;
using System.Text.Json;

namespace liryc_music.Settings
{
    public class SettingsManager
    {
        private readonly string _settingsPath;

        public AppSettings CurrentSettings { get; private set; }

        public SettingsManager()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "Lyrica"
            );

            Directory.CreateDirectory(folder);

            _settingsPath = Path.Combine(
                folder,
                "settings.json"
            );

            CurrentSettings = LoadSettings();
        }

        private AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string json = File.ReadAllText(_settingsPath);

                    return JsonSerializer.Deserialize<AppSettings>(json)
                           ?? new AppSettings();
                }
            }
            catch
            {
                // Gunakan pengaturan default jika file gagal dibaca.
            }

            return new AppSettings();
        }

        public void SaveSettings()
        {
            string json = JsonSerializer.Serialize(
                CurrentSettings,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

            File.WriteAllText(_settingsPath, json);
        }
    }
}
