using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AttentionerLock
{
    internal sealed class ConfigStore
    {
        private readonly string _configPath;

        public ConfigStore()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var root = Path.Combine(appDataPath, "AttentionerLock");
            Directory.CreateDirectory(root);
            _configPath = Path.Combine(root, "config.ini");
        }

        public AppConfig Load()
        {
            var config = new AppConfig();
            if (!File.Exists(_configPath))
            {
                return config;
            }

            var lines = File.ReadAllLines(_configPath, Encoding.UTF8);
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                var idx = line.IndexOf('=');
                if (idx <= 0 || idx >= line.Length - 1)
                {
                    continue;
                }

                var key = line.Substring(0, idx).Trim();
                var value = line.Substring(idx + 1).Trim();
                map[key] = value;
            }

            string wallpaperPath;
            if (map.TryGetValue("WallpaperPath", out wallpaperPath))
            {
                config.WallpaperPath = wallpaperPath;
            }

            string wallpaperSource;
            if (map.TryGetValue("WallpaperSource", out wallpaperSource))
            {
                config.WallpaperSource = NormalizeWallpaperSource(wallpaperSource);
            }

            string minutesText;
            int lockMinutes;
            if (map.TryGetValue("LockMinutes", out minutesText) &&
                int.TryParse(minutesText, out lockMinutes))
            {
                config.LockMinutes = Math.Max(1, Math.Min(720, lockMinutes));
            }

            string dailyMinimumText;
            int dailyMinimum;
            if (map.TryGetValue("DailyMinimumMinutes", out dailyMinimumText) &&
                int.TryParse(dailyMinimumText, out dailyMinimum))
            {
                config.DailyMinimumMinutes = Math.Max(1, Math.Min(720, dailyMinimum));
            }

            string unlockPassword;
            if (map.TryGetValue("UnlockPassword", out unlockPassword))
            {
                config.UnlockPassword = unlockPassword;
            }

            string fontSizeText;
            int fontSize;
            if (map.TryGetValue("CountdownFontSize", out fontSizeText) &&
                int.TryParse(fontSizeText, out fontSize))
            {
                config.CountdownFontSize = Math.Max(24, Math.Min(180, fontSize));
            }

            string colorHex;
            if (map.TryGetValue("CountdownColorHex", out colorHex))
            {
                config.CountdownColorHex = colorHex;
            }

            string position;
            if (map.TryGetValue("CountdownPosition", out position))
            {
                config.CountdownPosition = position;
            }

            string language;
            if (map.TryGetValue("Language", out language))
            {
                config.Language = AppLanguage.Normalize(language);
            }

            string updateManifestUrl;
            if (map.TryGetValue("UpdateManifestUrl", out updateManifestUrl))
            {
                config.UpdateManifestUrl = updateManifestUrl ?? string.Empty;
            }

            return config;
        }

        public void Save(AppConfig config)
        {
            var lines = new[]
            {
                "# AttentionerLock config",
                "WallpaperPath=" + (config.WallpaperPath ?? string.Empty),
                "WallpaperSource=" + NormalizeWallpaperSource(config.WallpaperSource),
                "LockMinutes=" + config.LockMinutes,
                "DailyMinimumMinutes=" + Math.Max(1, Math.Min(720, config.DailyMinimumMinutes)),
                "UnlockPassword=" + (config.UnlockPassword ?? string.Empty),
                "CountdownFontSize=" + config.CountdownFontSize,
                "CountdownColorHex=" + (config.CountdownColorHex ?? "#FFFFFF"),
                "CountdownPosition=" + (config.CountdownPosition ?? "Center"),
                "Language=" + AppLanguage.Normalize(config.Language),
                "UpdateManifestUrl=" + (config.UpdateManifestUrl ?? string.Empty)
            };

            File.WriteAllLines(_configPath, lines, Encoding.UTF8);
        }

        private static string NormalizeWallpaperSource(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return "Auto";
            }

            if (string.Equals(source, "File", StringComparison.OrdinalIgnoreCase))
            {
                return "File";
            }

            if (string.Equals(source, "Folder", StringComparison.OrdinalIgnoreCase))
            {
                return "Folder";
            }

            return "Auto";
        }
    }
}
