namespace AttentionerLock
{
    internal sealed class AppConfig
    {
        public AppConfig()
        {
            WallpaperPath = string.Empty;
            WallpaperSource = "Auto";
            LockMinutes = 25;
            DailyMinimumMinutes = 60;
            UnlockPassword = "1234";
            CountdownFontSize = 72;
            CountdownColorHex = "#FFFFFF";
            CountdownPosition = "Center";
            Language = AppLanguage.DetectDefault();
            UpdateManifestUrl = string.Empty;
        }

        public string WallpaperPath { get; set; }
        public string WallpaperSource { get; set; }
        public int LockMinutes { get; set; }
        public int DailyMinimumMinutes { get; set; }
        public string UnlockPassword { get; set; }
        public int CountdownFontSize { get; set; }
        public string CountdownColorHex { get; set; }
        public string CountdownPosition { get; set; }
        public string Language { get; set; }
        public string UpdateManifestUrl { get; set; }
    }
}
