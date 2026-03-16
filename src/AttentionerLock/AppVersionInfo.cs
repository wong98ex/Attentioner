using System;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal static class AppVersionInfo
    {
        public const string DefaultVersion = "1.0.0";

        public static string GetCurrentVersion()
        {
            var text = Application.ProductVersion;
            if (string.IsNullOrWhiteSpace(text))
            {
                text = DefaultVersion;
            }

            return NormalizeVersionText(text);
        }

        public static string NormalizeVersionText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return DefaultVersion;
            }

            var value = text.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(1);
            }

            var dashIndex = value.IndexOf('-');
            if (dashIndex >= 0)
            {
                value = value.Substring(0, dashIndex);
            }

            var plusIndex = value.IndexOf('+');
            if (plusIndex >= 0)
            {
                value = value.Substring(0, plusIndex);
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                return DefaultVersion;
            }

            return value;
        }
    }
}
