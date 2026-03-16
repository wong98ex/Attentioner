using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AttentionerLock
{
    internal sealed class TaskDailyRecordStore
    {
        private readonly string _recordPath;

        public TaskDailyRecordStore()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var root = Path.Combine(appDataPath, "AttentionerLock");
            Directory.CreateDirectory(root);
            _recordPath = Path.Combine(root, "task-daily-records.csv");
        }

        public List<TaskDailyRecord> ReadAll()
        {
            var results = new List<TaskDailyRecord>();
            if (!File.Exists(_recordPath))
            {
                return results;
            }

            var lines = File.ReadAllLines(_recordPath, Encoding.UTF8);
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
                if (fields.Count < 4)
                {
                    continue;
                }

                var record = new TaskDailyRecord();
                record.TaskId = fields[0];

                DateTime dateLocal;
                if (DateTime.TryParse(fields[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out dateLocal))
                {
                    record.DateLocal = dateLocal.Date;
                }

                record.Completed = string.Equals(fields[2], "1", StringComparison.Ordinal) ||
                    string.Equals(fields[2], "true", StringComparison.OrdinalIgnoreCase);

                DateTime updatedAt;
                if (DateTime.TryParse(fields[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out updatedAt))
                {
                    record.UpdatedAtLocal = updatedAt;
                }

                results.Add(record);
            }

            return results;
        }

        public void SaveDailyStatuses(DateTime dateLocal, List<TaskDailyStatus> statuses)
        {
            var allRecords = ReadAll();
            var safeDate = dateLocal.Date;
            var targetTaskIds = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            if (statuses != null)
            {
                for (var i = 0; i < statuses.Count; i++)
                {
                    var status = statuses[i];
                    if (status == null || string.IsNullOrWhiteSpace(status.TaskId))
                    {
                        continue;
                    }

                    targetTaskIds[status.TaskId] = true;
                }
            }

            for (var i = allRecords.Count - 1; i >= 0; i--)
            {
                var record = allRecords[i];
                if (record == null)
                {
                    allRecords.RemoveAt(i);
                    continue;
                }

                if (record.DateLocal.Date == safeDate && targetTaskIds.ContainsKey(record.TaskId ?? string.Empty))
                {
                    allRecords.RemoveAt(i);
                }
            }

            var now = DateTime.Now;
            if (statuses != null)
            {
                for (var i = 0; i < statuses.Count; i++)
                {
                    var status = statuses[i];
                    if (status == null || string.IsNullOrWhiteSpace(status.TaskId))
                    {
                        continue;
                    }

                    var record = new TaskDailyRecord();
                    record.TaskId = status.TaskId;
                    record.DateLocal = safeDate;
                    record.Completed = status.Completed;
                    record.UpdatedAtLocal = now;
                    allRecords.Add(record);
                }
            }

            SaveAll(allRecords);
        }

        public void DeleteTask(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId))
            {
                return;
            }

            var allRecords = ReadAll();
            for (var i = allRecords.Count - 1; i >= 0; i--)
            {
                var record = allRecords[i];
                if (record == null || string.Equals(record.TaskId, taskId, StringComparison.OrdinalIgnoreCase))
                {
                    allRecords.RemoveAt(i);
                }
            }

            SaveAll(allRecords);
        }

        private void SaveAll(List<TaskDailyRecord> records)
        {
            var lines = new List<string>();
            lines.Add(HeaderLine);

            if (records != null)
            {
                for (var i = 0; i < records.Count; i++)
                {
                    var record = records[i];
                    if (record == null || string.IsNullOrWhiteSpace(record.TaskId))
                    {
                        continue;
                    }

                    lines.Add(string.Join(",",
                        Escape(record.TaskId),
                        Escape(FormatDate(record.DateLocal)),
                        Escape(record.Completed ? "1" : "0"),
                        Escape(FormatDateTime(record.UpdatedAtLocal))));
                }
            }

            File.WriteAllLines(_recordPath, lines.ToArray(), Encoding.UTF8);
        }

        private static string FormatDate(DateTime value)
        {
            if (value == DateTime.MinValue)
            {
                return string.Empty;
            }

            return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static string FormatDateTime(DateTime value)
        {
            if (value == DateTime.MinValue)
            {
                return string.Empty;
            }

            return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        private static string Escape(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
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
            "\"task_id\",\"date_local\",\"completed\",\"updated_at_local\"";
    }
}
