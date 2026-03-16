namespace AttentionerLock
{
    internal sealed class UpdateCheckResult
    {
        public bool IsConfigured { get; set; }
        public bool IsUpdateAvailable { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string DownloadUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public string ManifestUrl { get; set; }
        public string ErrorMessage { get; set; }
    }
}
