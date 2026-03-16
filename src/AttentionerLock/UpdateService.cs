using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AttentionerLock
{
    internal sealed class UpdateService
    {
        private readonly string _manifestUrl;

        public UpdateService(string manifestUrl)
        {
            _manifestUrl = manifestUrl == null ? string.Empty : manifestUrl.Trim();
        }

        public UpdateCheckResult CheckForUpdates(string currentVersion)
        {
            var result = new UpdateCheckResult();
            result.CurrentVersion = AppVersionInfo.NormalizeVersionText(currentVersion);
            result.ManifestUrl = _manifestUrl;
            result.IsConfigured = !string.IsNullOrWhiteSpace(_manifestUrl);
            result.LatestVersion = string.Empty;
            result.DownloadUrl = string.Empty;
            result.ReleaseNotes = string.Empty;
            result.ErrorMessage = string.Empty;

            if (!result.IsConfigured)
            {
                return result;
            }

            try
            {
                var body = DownloadText(_manifestUrl);
                if (string.IsNullOrWhiteSpace(body))
                {
                    result.ErrorMessage = "Empty response.";
                    return result;
                }

                var latestVersion = ExtractFirst(body,
                    "latestVersion",
                    "version",
                    "tag_name");
                if (string.IsNullOrWhiteSpace(latestVersion))
                {
                    result.ErrorMessage = "Version field not found in update payload.";
                    return result;
                }

                result.LatestVersion = AppVersionInfo.NormalizeVersionText(latestVersion);
                result.DownloadUrl = ExtractFirst(body,
                    "downloadUrl",
                    "browser_download_url",
                    "html_url");
                result.ReleaseNotes = ExtractFirst(body,
                    "notes",
                    "body",
                    "description");

                result.IsUpdateAvailable = IsNewerVersion(result.LatestVersion, result.CurrentVersion);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        private static string DownloadText(string url)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.UserAgent = "AttentionerLock/1.0";
            request.Timeout = 6000;
            request.ReadWriteTimeout = 6000;
            request.AutomaticDecompression = DecompressionMethods.Deflate | DecompressionMethods.GZip;

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static string ExtractFirst(string text, params string[] keys)
        {
            if (string.IsNullOrWhiteSpace(text) || keys == null)
            {
                return string.Empty;
            }

            foreach (var key in keys)
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                var pattern = "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]+)\"";
                var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    return DecodeJsonString(match.Groups[1].Value);
                }
            }

            return string.Empty;
        }

        private static string DecodeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\")
                .Replace("\\/", "/");
        }

        private static bool IsNewerVersion(string latestVersionText, string currentVersionText)
        {
            Version latestVersion;
            Version currentVersion;
            if (!TryParseVersion(latestVersionText, out latestVersion))
            {
                return false;
            }

            if (!TryParseVersion(currentVersionText, out currentVersion))
            {
                return false;
            }

            return latestVersion.CompareTo(currentVersion) > 0;
        }

        private static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            var normalized = AppVersionInfo.NormalizeVersionText(text);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return false;
            }

            var segments = normalized.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                return false;
            }

            if (segments.Length == 1)
            {
                normalized = normalized + ".0.0";
            }
            else if (segments.Length == 2)
            {
                normalized = normalized + ".0";
            }
            else if (segments.Length > 4)
            {
                normalized = string.Join(".", segments, 0, 4);
            }

            return Version.TryParse(normalized, out version);
        }
    }
}
