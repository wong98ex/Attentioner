using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AttentionerLock
{
    internal sealed class TaskStore
    {
        private readonly string _taskPath;

        public TaskStore()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var root = Path.Combine(appDataPath, "AttentionerLock");
            Directory.CreateDirectory(root);
            _taskPath = Path.Combine(root, "tasks.csv");
        }

        public List<TaskDefinition> ReadAll()
        {
            var results = new List<TaskDefinition>();
            if (!File.Exists(_taskPath))
            {
                return results;
            }

            var lines = File.ReadAllLines(_taskPath, Encoding.UTF8);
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
                if (fields.Count < 5)
                {
                    continue;
                }

                var task = new TaskDefinition();
                task.TaskId = fields[0];
                task.Title = fields[1];
                task.Mode = TaskModeHelper.Normalize(fields[2]);

                DateTime createdAt;
                if (DateTime.TryParse(fields[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out createdAt))
                {
                    task.CreatedAtLocal = createdAt;
                }

                DateTime targetDate;
                if (DateTime.TryParse(fields[4], CultureInfo.InvariantCulture, DateTimeStyles.None, out targetDate))
                {
                    task.TargetDateLocal = targetDate;
                }

                results.Add(task);
            }

            results.Sort(CompareTaskByCreatedTimeAsc);
            return results;
        }

        public void SaveAll(List<TaskDefinition> tasks)
        {
            var lines = new List<string>();
            lines.Add(HeaderLine);

            if (tasks != null)
            {
                tasks.Sort(CompareTaskByCreatedTimeAsc);
                for (var i = 0; i < tasks.Count; i++)
                {
                    var task = tasks[i];
                    if (task == null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.Title))
                    {
                        continue;
                    }

                    lines.Add(string.Join(",",
                        Escape(task.TaskId),
                        Escape(task.Title),
                        Escape(TaskModeHelper.Normalize(task.Mode)),
                        Escape(FormatDateTime(task.CreatedAtLocal)),
                        Escape(FormatDateTime(task.TargetDateLocal))));
                }
            }

            File.WriteAllLines(_taskPath, lines.ToArray(), Encoding.UTF8);
        }

        private static int CompareTaskByCreatedTimeAsc(TaskDefinition left, TaskDefinition right)
        {
            var leftTime = left == null ? DateTime.MinValue : left.CreatedAtLocal;
            var rightTime = right == null ? DateTime.MinValue : right.CreatedAtLocal;
            var result = leftTime.CompareTo(rightTime);
            if (result != 0)
            {
                return result;
            }

            var leftTitle = left == null ? string.Empty : (left.Title ?? string.Empty);
            var rightTitle = right == null ? string.Empty : (right.Title ?? string.Empty);
            return string.Compare(leftTitle, rightTitle, StringComparison.OrdinalIgnoreCase);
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
            "\"task_id\",\"title\",\"mode\",\"created_at_local\",\"target_date_local\"";
    }
}
