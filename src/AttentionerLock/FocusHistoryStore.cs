using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AttentionerLock
{
    internal sealed class FocusHistoryStore
    {
        private readonly string _historyPath;

        public FocusHistoryStore()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var root = Path.Combine(appDataPath, "AttentionerLock");
            Directory.CreateDirectory(root);
            _historyPath = Path.Combine(root, "focus-history.csv");
        }

        public string HistoryPath
        {
            get { return _historyPath; }
        }

        public void Append(FocusSessionRecord record)
        {
            if (record == null)
            {
                return;
            }

            if (!File.Exists(_historyPath))
            {
                File.WriteAllText(_historyPath, HeaderLine + Environment.NewLine, Encoding.UTF8);
            }

            var line = string.Join(",",
                Escape(record.SessionId),
                Escape(record.StartedAtLocal.ToString("yyyy-MM-dd HH:mm:ss")),
                Escape(record.EndedAtLocal.ToString("yyyy-MM-dd HH:mm:ss")),
                Escape(record.PlannedMinutes.ToString(CultureInfo.InvariantCulture)),
                Escape(record.ActualMinutes.ToString("F2", CultureInfo.InvariantCulture)),
                Escape(record.EndType),
                Escape(record.EarlyEndReason),
                Escape(record.WallpaperPath),
                Escape(record.Language));

            File.AppendAllText(_historyPath, line + Environment.NewLine, Encoding.UTF8);
        }

        public List<FocusSessionRecord> ReadAll()
        {
            var results = new List<FocusSessionRecord>();
            if (!File.Exists(_historyPath))
            {
                return results;
            }

            var lines = File.ReadAllLines(_historyPath, Encoding.UTF8);
            if (lines.Length <= 1)
            {
                return results;
            }

            for (var i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var fields = ParseCsvLine(line);
                if (fields.Count < 9)
                {
                    continue;
                }

                var record = new FocusSessionRecord();
                record.SessionId = fields[0];

                DateTime startedAt;
                if (DateTime.TryParse(fields[1], out startedAt))
                {
                    record.StartedAtLocal = startedAt;
                }

                DateTime endedAt;
                if (DateTime.TryParse(fields[2], out endedAt))
                {
                    record.EndedAtLocal = endedAt;
                }

                int plannedMinutes;
                if (int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out plannedMinutes))
                {
                    record.PlannedMinutes = plannedMinutes;
                }

                double actualMinutes;
                if (double.TryParse(fields[4], NumberStyles.Float, CultureInfo.InvariantCulture, out actualMinutes))
                {
                    record.ActualMinutes = actualMinutes;
                }

                record.EndType = fields[5];
                record.EarlyEndReason = fields[6];
                record.WallpaperPath = fields[7];
                record.Language = fields[8];

                results.Add(record);
            }

            return results;
        }

        private static string Escape(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }

            var normalized = value.Replace("\"", "\"\"");
            return "\"" + normalized + "\"";
        }

        private static List<string> ParseCsvLine(string line)
        {
            var fields = new List<string>();
            var sb = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            sb.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    if (ch == ',')
                    {
                        fields.Add(sb.ToString());
                        sb.Length = 0;
                    }
                    else if (ch == '"')
                    {
                        inQuotes = true;
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
            }

            fields.Add(sb.ToString());
            return fields;
        }

        private const string HeaderLine =
            "\"session_id\",\"started_at_local\",\"ended_at_local\",\"planned_minutes\",\"actual_minutes\",\"end_type\",\"early_end_reason\",\"wallpaper_path\",\"language\"";
    }
}
