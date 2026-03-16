using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(ProcessDpiAwareness awareness);

        private enum ProcessDpiAwareness
        {
            ProcessDpiUnaware = 0,
            ProcessSystemDpiAware = 1,
            ProcessPerMonitorDpiAware = 2
        }

        [STAThread]
        private static void Main()
        {
            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FocusAppContext());
        }

        private static void EnableDpiAwareness()
        {
            try
            {
                // Prefer per-monitor DPI awareness to avoid bitmap scaling blur.
                SetProcessDpiAwareness(ProcessDpiAwareness.ProcessPerMonitorDpiAware);
                return;
            }
            catch
            {
                // Ignore and fallback.
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // Ignore on unsupported OS.
            }
        }
    }

    internal sealed class FocusAppContext : ApplicationContext
    {
        private const string EndTypeCompleted = "completed";
        private const string EndTypeEarlyUnlock = "early_unlock";
        private const string EndTypeInterrupted = "interrupted";
        private static readonly string[] WallpaperExtensions = new[]
        {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp"
        };
        private static readonly TimeSpan WallpaperSwitchInterval = TimeSpan.FromMinutes(10);

        private readonly ConfigStore _configStore;
        private readonly FocusHistoryStore _focusHistoryStore;
        private readonly TaskStore _taskStore;
        private readonly TaskDailyRecordStore _taskDailyRecordStore;
        private readonly KeyboardInterceptor _keyboardInterceptor;
        private readonly Timer _countdownTimer;
        private readonly Timer _focusTimer;
        private readonly List<LockOverlayForm> _lockForms;
        private readonly List<string> _folderWallpaperFiles;

        private SettingsForm _settingsForm;
        private AppConfig _config;
        private UpdateService _updateService;
        private readonly string _appVersion;
        private bool _lockActive;
        private bool _isCheckingUpdate;
        private DateTime _lockStartTimeLocal;
        private DateTime _lockEndTimeLocal;
        private DateTime _nextWallpaperSwitchTimeLocal;
        private int _folderWallpaperIndex;
        private LockOverlayForm _primaryLockForm;

        public FocusAppContext()
        {
            _configStore = new ConfigStore();
            _focusHistoryStore = new FocusHistoryStore();
            _taskStore = new TaskStore();
            _taskDailyRecordStore = new TaskDailyRecordStore();
            _keyboardInterceptor = new KeyboardInterceptor();
            _lockForms = new List<LockOverlayForm>();
            _folderWallpaperFiles = new List<string>();
            _config = _configStore.Load();
            _config.Language = AppLanguage.Normalize(_config.Language);
            _updateService = new UpdateService(_config.UpdateManifestUrl);
            _appVersion = AppVersionInfo.GetCurrentVersion();
            _isCheckingUpdate = false;
            _nextWallpaperSwitchTimeLocal = DateTime.MinValue;
            _folderWallpaperIndex = -1;

            _lockStartTimeLocal = DateTime.MinValue;

            _countdownTimer = new Timer();
            _countdownTimer.Interval = 1000;
            _countdownTimer.Tick += OnCountdownTick;

            _focusTimer = new Timer();
            _focusTimer.Interval = 250;
            _focusTimer.Tick += OnFocusTick;

            _settingsForm = new SettingsForm(
                _config,
                BrowseWallpaper,
                StartLock,
                OnSettingsConfigChanged,
                AddTaskDefinition,
                DeleteTaskDefinition,
                ExitApp,
                ShowHistoryRecords,
                CheckUpdatesFromUser);
            _settingsForm.FormClosing += OnSettingsFormClosing;
            _settingsForm.Activated += OnSettingsFormActivated;
            _settingsForm.Show();
            _settingsForm.Activate();
            _settingsForm.SetAppVersion(_appVersion);
            RefreshFocusSummaryOnHome();
            RefreshTaskDataOnHome();
            BeginCheckUpdates(false);
        }

        private void OnSettingsFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_lockActive)
            {
                e.Cancel = true;
                return;
            }

            ExitThread();
        }

        private void OnSettingsFormActivated(object sender, EventArgs e)
        {
            RefreshFocusSummaryOnHome();
            RefreshTaskDataOnHome();
        }

        private void BrowseWallpaper(string sourceMode)
        {
            var language = GetUiLanguage();
            var normalizedMode = NormalizeWallpaperSource(sourceMode);
            if (string.Equals(normalizedMode, "Folder", StringComparison.OrdinalIgnoreCase))
            {
                BrowseWallpaperFolder(language);
                return;
            }

            if (string.Equals(normalizedMode, "File", StringComparison.OrdinalIgnoreCase))
            {
                BrowseWallpaperFile(language);
                return;
            }

            var chooseSourceResult = MessageBox.Show(
                _settingsForm,
                I18n.T(language, "dialog_choose_wallpaper_source_message"),
                I18n.T(language, "dialog_choose_wallpaper_source_title"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);

            if (chooseSourceResult == DialogResult.Cancel)
            {
                return;
            }

            if (chooseSourceResult == DialogResult.No)
            {
                BrowseWallpaperFolder(language);
                return;
            }

            BrowseWallpaperFile(language);
        }

        private void BrowseWallpaperFolder(string language)
        {
            using (var folderDialog = new FolderBrowserDialog())
            {
                folderDialog.Description = I18n.T(language, "dialog_select_wallpaper_folder");
                folderDialog.ShowNewFolderButton = false;

                var currentPath = _settingsForm.WallpaperPath;
                if (!string.IsNullOrWhiteSpace(currentPath))
                {
                    if (Directory.Exists(currentPath))
                    {
                        folderDialog.SelectedPath = currentPath;
                    }
                    else if (File.Exists(currentPath))
                    {
                        var parent = Path.GetDirectoryName(currentPath);
                        if (!string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent))
                        {
                            folderDialog.SelectedPath = parent;
                        }
                    }
                }

                if (folderDialog.ShowDialog(_settingsForm) == DialogResult.OK)
                {
                    var files = GetWallpaperFiles(folderDialog.SelectedPath);
                    if (files.Count == 0)
                    {
                        _settingsForm.SetStatus(I18n.T(language, "status_wallpaper_folder_empty"), true);
                        return;
                    }

                    _settingsForm.WallpaperPath = folderDialog.SelectedPath;
                    _settingsForm.SetStatus(I18n.T(language, "status_wallpaper_folder_selected"), false);
                }
            }
        }

        private void BrowseWallpaperFile(string language)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = I18n.T(language, "dialog_select_wallpaper");
                dialog.Filter = I18n.T(language, "dialog_filter_images");
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (!string.IsNullOrWhiteSpace(_settingsForm.WallpaperPath))
                {
                    var current = _settingsForm.WallpaperPath;
                    if (File.Exists(current))
                    {
                        dialog.InitialDirectory = Path.GetDirectoryName(current);
                        dialog.FileName = Path.GetFileName(current);
                    }
                    else if (Directory.Exists(current))
                    {
                        dialog.InitialDirectory = current;
                    }
                }

                if (dialog.ShowDialog(_settingsForm) == DialogResult.OK)
                {
                    _settingsForm.WallpaperPath = dialog.FileName;
                    _settingsForm.SetStatus(I18n.T(language, "status_wallpaper_selected"), false);
                }
            }
        }

        private void OnSettingsConfigChanged(AppConfig incoming)
        {
            if (_lockActive)
            {
                return;
            }

            var sanitized = SanitizeConfigForSave(incoming);
            if (AreConfigsEquivalent(_config, sanitized))
            {
                return;
            }

            _config = sanitized;
            _updateService = new UpdateService(_config.UpdateManifestUrl);
            try
            {
                _configStore.Save(_config);
            }
            catch (Exception ex)
            {
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.F(_config.Language, "status_save_failed", ex.Message), true);
                }
            }
        }

        private AppConfig SanitizeConfigForSave(AppConfig incoming)
        {
            var source = incoming;
            if (source == null)
            {
                source = _config ?? new AppConfig();
            }

            var sanitized = new AppConfig();
            sanitized.WallpaperPath = source.WallpaperPath == null
                ? string.Empty
                : source.WallpaperPath.Trim();
            sanitized.WallpaperSource = NormalizeWallpaperSource(source.WallpaperSource);
            sanitized.LockMinutes = Math.Max(1, Math.Min(720, source.LockMinutes));
            sanitized.DailyMinimumMinutes = Math.Max(1, Math.Min(720, source.DailyMinimumMinutes));
            sanitized.UnlockPassword = source.UnlockPassword ?? string.Empty;
            sanitized.CountdownFontSize = Math.Max(24, Math.Min(180, source.CountdownFontSize));
            sanitized.CountdownPosition = NormalizePosition(source.CountdownPosition);
            sanitized.Language = AppLanguage.Normalize(source.Language);
            sanitized.UpdateManifestUrl = source.UpdateManifestUrl == null
                ? string.Empty
                : source.UpdateManifestUrl.Trim();

            Color parsedColor;
            if (TryParseHexColor(source.CountdownColorHex, out parsedColor))
            {
                sanitized.CountdownColorHex = ColorToHex(parsedColor);
            }
            else
            {
                sanitized.CountdownColorHex = "#FFFFFF";
            }

            return sanitized;
        }

        private static bool AreConfigsEquivalent(AppConfig left, AppConfig right)
        {
            if (left == null || right == null)
            {
                return left == right;
            }

            return string.Equals(left.WallpaperPath ?? string.Empty, right.WallpaperPath ?? string.Empty, StringComparison.Ordinal) &&
                   string.Equals(NormalizeWallpaperSource(left.WallpaperSource), NormalizeWallpaperSource(right.WallpaperSource), StringComparison.Ordinal) &&
                   left.LockMinutes == right.LockMinutes &&
                   left.DailyMinimumMinutes == right.DailyMinimumMinutes &&
                   string.Equals(left.UnlockPassword ?? string.Empty, right.UnlockPassword ?? string.Empty, StringComparison.Ordinal) &&
                   left.CountdownFontSize == right.CountdownFontSize &&
                   string.Equals(left.CountdownColorHex ?? "#FFFFFF", right.CountdownColorHex ?? "#FFFFFF", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(NormalizePosition(left.CountdownPosition), NormalizePosition(right.CountdownPosition), StringComparison.Ordinal) &&
                   string.Equals(AppLanguage.Normalize(left.Language), AppLanguage.Normalize(right.Language), StringComparison.Ordinal) &&
                   string.Equals(left.UpdateManifestUrl ?? string.Empty, right.UpdateManifestUrl ?? string.Empty, StringComparison.Ordinal);
        }

        private void StartLock(AppConfig incoming)
        {
            if (_lockActive)
            {
                return;
            }

            var sanitized = new AppConfig();
            if (incoming != null)
            {
                sanitized.WallpaperPath = incoming.WallpaperPath == null
                    ? string.Empty
                    : incoming.WallpaperPath.Trim();
                sanitized.WallpaperSource = NormalizeWallpaperSource(incoming.WallpaperSource);
                sanitized.LockMinutes = Math.Max(1, Math.Min(720, incoming.LockMinutes));
                sanitized.DailyMinimumMinutes = Math.Max(1, Math.Min(720, incoming.DailyMinimumMinutes));
                sanitized.UnlockPassword = incoming.UnlockPassword == null
                    ? string.Empty
                    : incoming.UnlockPassword;
                sanitized.CountdownFontSize = Math.Max(24, Math.Min(180, incoming.CountdownFontSize));
                sanitized.CountdownPosition = NormalizePosition(incoming.CountdownPosition);
                sanitized.Language = AppLanguage.Normalize(incoming.Language);
                sanitized.UpdateManifestUrl = incoming.UpdateManifestUrl == null
                    ? (_config == null ? string.Empty : (_config.UpdateManifestUrl ?? string.Empty))
                    : incoming.UpdateManifestUrl.Trim();

                Color parsedColor;
                if (TryParseHexColor(incoming.CountdownColorHex, out parsedColor))
                {
                    sanitized.CountdownColorHex = ColorToHex(parsedColor);
                }
                else
                {
                    sanitized.CountdownColorHex = "#FFFFFF";
                }
            }
            else
            {
                sanitized.Language = GetUiLanguage();
                sanitized.WallpaperSource = _config == null
                    ? "Auto"
                    : NormalizeWallpaperSource(_config.WallpaperSource);
                sanitized.DailyMinimumMinutes = _config == null
                    ? 60
                    : Math.Max(1, Math.Min(720, _config.DailyMinimumMinutes));
                sanitized.UpdateManifestUrl = _config == null
                    ? string.Empty
                    : (_config.UpdateManifestUrl ?? string.Empty);
            }

            if (string.IsNullOrWhiteSpace(sanitized.Language))
            {
                sanitized.Language = AppLanguage.DetectDefault();
            }

            if (string.IsNullOrWhiteSpace(sanitized.UnlockPassword))
            {
                _settingsForm.SetStatus(I18n.T(sanitized.Language, "status_password_empty"), true);
                return;
            }

            string initialWallpaperPath;
            List<string> folderWallpaperFiles;
            string wallpaperError;
            if (!TryResolveWallpaperSelection(
                sanitized.WallpaperPath,
                sanitized.Language,
                out initialWallpaperPath,
                out folderWallpaperFiles,
                out wallpaperError))
            {
                _settingsForm.SetStatus(wallpaperError, true);
                return;
            }

            _config = sanitized;
            _updateService = new UpdateService(_config.UpdateManifestUrl);
            try
            {
                _configStore.Save(_config);
            }
            catch (Exception ex)
            {
                _settingsForm.SetStatus(I18n.F(sanitized.Language, "status_save_failed", ex.Message), true);
                return;
            }

            try
            {
                BeginLockSession(initialWallpaperPath, folderWallpaperFiles);
            }
            catch (Exception ex)
            {
                EndLockSession(I18n.F(sanitized.Language, "status_start_failed", ex.Message), true, EndTypeInterrupted, string.Empty);
            }
        }

        private void BeginLockSession(string initialWallpaperPath, List<string> folderWallpaperFiles)
        {
            _settingsForm.SetLockedState(true);
            _settingsForm.Hide();

            _lockActive = true;
            _lockStartTimeLocal = DateTime.Now;
            _lockEndTimeLocal = _lockStartTimeLocal.AddMinutes(_config.LockMinutes);
            _primaryLockForm = null;
            _folderWallpaperFiles.Clear();
            if (folderWallpaperFiles != null)
            {
                _folderWallpaperFiles.AddRange(folderWallpaperFiles);
            }
            _folderWallpaperIndex = _folderWallpaperFiles.Count > 0 ? 0 : -1;
            _nextWallpaperSwitchTimeLocal = _folderWallpaperFiles.Count > 1
                ? _lockStartTimeLocal.Add(WallpaperSwitchInterval)
                : DateTime.MinValue;

            var primaryName = string.Empty;
            if (Screen.PrimaryScreen != null)
            {
                primaryName = Screen.PrimaryScreen.DeviceName;
            }

            Color countdownColor;
            if (!TryParseHexColor(_config.CountdownColorHex, out countdownColor))
            {
                countdownColor = Color.White;
            }

            foreach (var screen in Screen.AllScreens)
            {
                var isPrimary = string.Equals(screen.DeviceName, primaryName, StringComparison.OrdinalIgnoreCase);
                if (!isPrimary && _primaryLockForm == null)
                {
                    isPrimary = true;
                }

                var overlay = new LockOverlayForm(
                    screen,
                    initialWallpaperPath,
                    _config.CountdownFontSize,
                    countdownColor,
                    _config.CountdownPosition,
                    _config.Language,
                    isPrimary,
                    isPrimary ? new Action<string, string>(RequestEarlyUnlock) : null);

                overlay.AllowClose = false;
                overlay.SetEndTime(_lockEndTimeLocal);
                overlay.SetCountdown(_lockEndTimeLocal - DateTime.Now);
                _lockForms.Add(overlay);

                if (isPrimary)
                {
                    _primaryLockForm = overlay;
                }
            }

            _keyboardInterceptor.Start();

            foreach (var form in _lockForms)
            {
                form.Show();
            }

            BringLockFormsToFront();
            _countdownTimer.Start();
            _focusTimer.Start();
        }

        private void RequestEarlyUnlock(string inputPassword, string reason)
        {
            if (!_lockActive)
            {
                return;
            }

            var input = inputPassword ?? string.Empty;
            var expected = _config.UnlockPassword ?? string.Empty;
            if (!string.Equals(input, expected, StringComparison.Ordinal))
            {
                if (_primaryLockForm != null && !_primaryLockForm.IsDisposed)
                {
                    _primaryLockForm.ShowUnlockError(I18n.T(_config.Language, "status_password_incorrect"), false);
                }
                return;
            }

            var trimmedReason = reason == null ? string.Empty : reason.Trim();
            if (string.IsNullOrWhiteSpace(trimmedReason))
            {
                if (_primaryLockForm != null && !_primaryLockForm.IsDisposed)
                {
                    _primaryLockForm.ShowUnlockError(I18n.T(_config.Language, "status_early_reason_required"), true);
                }
                return;
            }

            EndLockSession(I18n.T(_config.Language, "status_unlocked_early"), false, EndTypeEarlyUnlock, trimmedReason);
        }

        private void OnCountdownTick(object sender, EventArgs e)
        {
            if (!_lockActive)
            {
                return;
            }

            var remaining = _lockEndTimeLocal - DateTime.Now;
            foreach (var form in _lockForms)
            {
                if (!form.IsDisposed)
                {
                    form.SetCountdown(remaining);
                }
            }

            RotateWallpaperIfNeeded(DateTime.Now);

            if (remaining <= TimeSpan.Zero)
            {
                EndLockSession(I18n.T(_config.Language, "status_lock_completed"), false, EndTypeCompleted, string.Empty);
            }
        }

        private void OnFocusTick(object sender, EventArgs e)
        {
            if (!_lockActive)
            {
                return;
            }

            BringLockFormsToFront();
        }

        private void BringLockFormsToFront()
        {
            foreach (var form in _lockForms)
            {
                if (form.IsDisposed)
                {
                    continue;
                }

                if (form.WindowState == FormWindowState.Minimized)
                {
                    form.WindowState = FormWindowState.Normal;
                }

                if (!form.TopMost)
                {
                    form.TopMost = true;
                }

                form.BringToFront();
            }

            if (_primaryLockForm != null && !_primaryLockForm.IsDisposed)
            {
                _primaryLockForm.Activate();
            }
        }

        private void EndLockSession(string statusMessage, bool isError)
        {
            EndLockSession(statusMessage, isError, EndTypeInterrupted, string.Empty);
        }

        private void EndLockSession(string statusMessage, bool isError, string endType, string earlyReason)
        {
            var hadActiveSession = _lockActive;
            var startedAt = _lockStartTimeLocal;
            var endedAt = DateTime.Now;

            _countdownTimer.Stop();
            _focusTimer.Stop();
            _keyboardInterceptor.Stop();

            foreach (var form in _lockForms)
            {
                if (!form.IsDisposed)
                {
                    form.AllowClose = true;
                    form.Close();
                    form.Dispose();
                }
            }

            _lockForms.Clear();
            _primaryLockForm = null;
            _lockActive = false;
            _lockStartTimeLocal = DateTime.MinValue;
            _nextWallpaperSwitchTimeLocal = DateTime.MinValue;
            _folderWallpaperIndex = -1;
            _folderWallpaperFiles.Clear();
            _nextWallpaperSwitchTimeLocal = DateTime.MinValue;
            _folderWallpaperIndex = -1;
            _folderWallpaperFiles.Clear();

            if (hadActiveSession)
            {
                SaveFocusSession(startedAt, endedAt, endType, earlyReason);
            }

            RefreshFocusSummaryOnHome();
            RefreshTaskDataOnHome();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.SetLockedState(false);
                _settingsForm.Show();
                _settingsForm.WindowState = FormWindowState.Normal;
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                _settingsForm.SetStatus(statusMessage, isError);
                PromptTodayTaskCompletion();
            }
        }

        private void SaveFocusSession(DateTime startedAt, DateTime endedAt, string endType, string earlyReason)
        {
            try
            {
                if (startedAt == DateTime.MinValue)
                {
                    startedAt = endedAt;
                }

                var duration = endedAt - startedAt;
                if (duration < TimeSpan.Zero)
                {
                    duration = TimeSpan.Zero;
                }

                var record = new FocusSessionRecord();
                record.SessionId = Guid.NewGuid().ToString("N");
                record.StartedAtLocal = startedAt;
                record.EndedAtLocal = endedAt;
                record.PlannedMinutes = _config == null ? 0 : _config.LockMinutes;
                record.ActualMinutes = Math.Round(duration.TotalMinutes, 2);
                record.EndType = endType ?? EndTypeInterrupted;
                record.EarlyEndReason = earlyReason ?? string.Empty;
                record.WallpaperPath = _config == null ? string.Empty : (_config.WallpaperPath ?? string.Empty);
                record.Language = _config == null ? AppLanguage.DetectDefault() : AppLanguage.Normalize(_config.Language);

                _focusHistoryStore.Append(record);
            }
            catch
            {
                // Keep focus flow resilient; do not block UI on history write failure.
            }
        }

        private void ExitApp()
        {
            if (_lockActive)
            {
                return;
            }

            ExitThread();
        }

        private void ShowHistoryRecords()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            var language = GetUiLanguage();
            try
            {
                var records = _focusHistoryStore.ReadAll();
                using (var dialog = new FocusHistoryDialog(language, records))
                {
                    dialog.ShowDialog(_settingsForm);
                }
            }
            catch (Exception ex)
            {
                _settingsForm.SetStatus(I18n.F(language, "status_history_load_failed", ex.Message), true);
            }
        }

        private void RefreshFocusSummaryOnHome()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            try
            {
                var records = _focusHistoryStore.ReadAll();
                var summary = FocusSummaryCalculator.Calculate(records, DateTime.Now);
                var dailyTotals = FocusSummaryCalculator.CalculateDailyTotals(records);
                var dailyMinimum = _config == null
                    ? 60
                    : Math.Max(1, Math.Min(720, _config.DailyMinimumMinutes));
                _settingsForm.SetStatisticsData(summary, dailyTotals, dailyMinimum);
            }
            catch
            {
                var dailyMinimum = _config == null
                    ? 60
                    : Math.Max(1, Math.Min(720, _config.DailyMinimumMinutes));
                _settingsForm.SetStatisticsData(new FocusSummary(), null, dailyMinimum);
            }
        }

        private void RefreshTaskDataOnHome()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            try
            {
                var tasks = LoadTasks(true);
                var todayStatuses = BuildTaskStatusesForDate(tasks, DateTime.Today);
                _settingsForm.SetTaskData(tasks, todayStatuses);
            }
            catch (Exception ex)
            {
                _settingsForm.SetTaskData(new List<TaskDefinition>(), new List<TaskDailyStatus>());
                _settingsForm.SetStatus(I18n.F(GetUiLanguage(), "status_task_load_failed", ex.Message), true);
            }
        }

        private bool AddTaskDefinition(string title, string mode)
        {
            var language = GetUiLanguage();
            var taskTitle = title == null ? string.Empty : title.Trim();
            if (string.IsNullOrWhiteSpace(taskTitle))
            {
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.T(language, "status_task_name_empty"), true);
                }
                return false;
            }

            try
            {
                var tasks = LoadTasks(true);
                var task = new TaskDefinition();
                task.TaskId = Guid.NewGuid().ToString("N");
                task.Title = taskTitle;
                task.Mode = TaskModeHelper.Normalize(mode);
                task.CreatedAtLocal = DateTime.Now;
                task.TargetDateLocal = string.Equals(task.Mode, TaskModeHelper.TodayOnly, StringComparison.Ordinal)
                    ? DateTime.Today
                    : DateTime.MinValue;

                tasks.Add(task);
                _taskStore.SaveAll(tasks);
                RefreshTaskDataOnHome();
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.T(language, "status_task_added"), false);
                }
                return true;
            }
            catch (Exception ex)
            {
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.F(language, "status_task_save_failed", ex.Message), true);
                }
                return false;
            }
        }

        private bool DeleteTaskDefinition(string taskId)
        {
            var language = GetUiLanguage();
            if (string.IsNullOrWhiteSpace(taskId))
            {
                return false;
            }

            try
            {
                var tasks = LoadTasks(true);
                var removed = false;
                for (var i = tasks.Count - 1; i >= 0; i--)
                {
                    var task = tasks[i];
                    if (task != null && string.Equals(task.TaskId, taskId, StringComparison.OrdinalIgnoreCase))
                    {
                        tasks.RemoveAt(i);
                        removed = true;
                    }
                }

                if (!removed)
                {
                    return false;
                }

                _taskStore.SaveAll(tasks);
                _taskDailyRecordStore.DeleteTask(taskId);
                RefreshTaskDataOnHome();
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.T(language, "status_task_deleted"), false);
                }
                return true;
            }
            catch (Exception ex)
            {
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SetStatus(I18n.F(language, "status_task_save_failed", ex.Message), true);
                }
                return false;
            }
        }

        private void PromptTodayTaskCompletion()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            try
            {
                var tasks = LoadTasks(true);
                var todayStatuses = BuildTaskStatusesForDate(tasks, DateTime.Today);
                if (todayStatuses.Count == 0)
                {
                    return;
                }

                var language = GetUiLanguage();
                using (var dialog = new TaskCompletionDialog(language, todayStatuses))
                {
                    if (dialog.ShowDialog(_settingsForm) == DialogResult.OK)
                    {
                        _taskDailyRecordStore.SaveDailyStatuses(DateTime.Today, dialog.SelectedStatuses);
                        RefreshTaskDataOnHome();
                        _settingsForm.SetStatus(I18n.T(language, "status_task_record_saved"), false);
                    }
                }
            }
            catch (Exception ex)
            {
                _settingsForm.SetStatus(I18n.F(GetUiLanguage(), "status_task_load_failed", ex.Message), true);
            }
        }

        private List<TaskDefinition> LoadTasks(bool persistCleanup)
        {
            var tasks = _taskStore.ReadAll();
            if (CleanupExpiredTodayOnlyTasks(tasks, DateTime.Today) && persistCleanup)
            {
                _taskStore.SaveAll(tasks);
            }

            return tasks;
        }

        private List<TaskDailyStatus> BuildTaskStatusesForDate(List<TaskDefinition> tasks, DateTime dateLocal)
        {
            var results = new List<TaskDailyStatus>();
            var safeDate = dateLocal.Date;
            var recordMap = new Dictionary<string, TaskDailyRecord>(StringComparer.OrdinalIgnoreCase);
            var records = _taskDailyRecordStore.ReadAll();
            for (var i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (record == null || string.IsNullOrWhiteSpace(record.TaskId))
                {
                    continue;
                }

                if (record.DateLocal.Date != safeDate)
                {
                    continue;
                }

                recordMap[record.TaskId] = record;
            }

            if (tasks == null)
            {
                return results;
            }

            for (var i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                if (task == null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.Title))
                {
                    continue;
                }

                if (!TaskModeHelper.IsDueOnDate(task, safeDate))
                {
                    continue;
                }

                var status = new TaskDailyStatus();
                status.TaskId = task.TaskId;
                status.Title = task.Title;
                status.Mode = task.Mode;
                status.DateLocal = safeDate;

                TaskDailyRecord record;
                if (recordMap.TryGetValue(task.TaskId, out record) && record != null)
                {
                    status.Completed = record.Completed;
                }

                results.Add(status);
            }

            return results;
        }

        private static bool CleanupExpiredTodayOnlyTasks(List<TaskDefinition> tasks, DateTime today)
        {
            if (tasks == null)
            {
                return false;
            }

            var changed = false;
            var safeToday = today.Date;
            for (var i = tasks.Count - 1; i >= 0; i--)
            {
                var task = tasks[i];
                if (task == null)
                {
                    tasks.RemoveAt(i);
                    changed = true;
                    continue;
                }

                task.Mode = TaskModeHelper.Normalize(task.Mode);
                if (string.Equals(task.Mode, TaskModeHelper.TodayOnly, StringComparison.Ordinal) &&
                    task.TargetDateLocal.Date != safeToday)
                {
                    tasks.RemoveAt(i);
                    changed = true;
                }
            }

            return changed;
        }

        private void CheckUpdatesFromUser()
        {
            BeginCheckUpdates(true);
        }

        private void BeginCheckUpdates(bool isManual)
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            if (_isCheckingUpdate)
            {
                if (isManual)
                {
                    _settingsForm.SetStatus(I18n.T(GetUiLanguage(), "status_update_checking"), false);
                }
                return;
            }

            _isCheckingUpdate = true;
            _settingsForm.SetUpdateChecking(true);
            if (isManual)
            {
                _settingsForm.SetStatus(I18n.T(GetUiLanguage(), "status_update_checking"), false);
            }

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                var service = _updateService ?? new UpdateService(string.Empty);
                var result = service.CheckForUpdates(_appVersion);

                if (_settingsForm == null || _settingsForm.IsDisposed)
                {
                    _isCheckingUpdate = false;
                    return;
                }

                try
                {
                    _settingsForm.BeginInvoke((MethodInvoker)delegate
                    {
                        HandleUpdateResult(result, isManual);
                    });
                }
                catch
                {
                    _isCheckingUpdate = false;
                }
            });
        }

        private void HandleUpdateResult(UpdateCheckResult result, bool isManual)
        {
            _isCheckingUpdate = false;
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            _settingsForm.SetUpdateChecking(false);
            var language = GetUiLanguage();
            if (result == null)
            {
                if (isManual)
                {
                    _settingsForm.SetStatus(I18n.F(language, "status_update_failed", "No result."), true);
                }
                return;
            }

            if (!result.IsConfigured)
            {
                if (isManual)
                {
                    _settingsForm.SetStatus(I18n.T(language, "status_update_not_configured"), true);
                }
                return;
            }

            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                if (isManual)
                {
                    _settingsForm.SetStatus(I18n.F(language, "status_update_failed", result.ErrorMessage), true);
                }
                return;
            }

            if (result.IsUpdateAvailable)
            {
                _settingsForm.SetStatus(I18n.F(language, "status_update_available", result.LatestVersion), false);
                if (isManual && !string.IsNullOrWhiteSpace(result.DownloadUrl))
                {
                    var answer = MessageBox.Show(
                        _settingsForm,
                        I18n.F(language, "message_update_available", result.LatestVersion),
                        I18n.T(language, "message_update_title"),
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (answer == DialogResult.Yes && !TryOpenUrl(result.DownloadUrl))
                    {
                        _settingsForm.SetStatus(I18n.F(language, "status_open_update_url_failed", result.DownloadUrl), true);
                    }
                }
                return;
            }

            if (isManual)
            {
                _settingsForm.SetStatus(I18n.T(language, "status_update_latest"), false);
            }
        }

        private static bool TryOpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            try
            {
                Process.Start(url);
                return true;
            }
            catch
            {
                return false;
            }
        }

        protected override void ExitThreadCore()
        {
            _countdownTimer.Stop();
            _focusTimer.Stop();
            _keyboardInterceptor.Dispose();

            foreach (var form in _lockForms)
            {
                if (!form.IsDisposed)
                {
                    form.AllowClose = true;
                    form.Close();
                    form.Dispose();
                }
            }

            _lockForms.Clear();
            _primaryLockForm = null;
            _lockActive = false;
            _lockStartTimeLocal = DateTime.MinValue;

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Activated -= OnSettingsFormActivated;
                _settingsForm.FormClosing -= OnSettingsFormClosing;
                _settingsForm.Close();
                _settingsForm.Dispose();
                _settingsForm = null;
            }

            base.ExitThreadCore();
        }

        private bool TryResolveWallpaperSelection(
            string configuredPath,
            string language,
            out string initialWallpaperPath,
            out List<string> folderWallpaperFiles,
            out string errorMessage)
        {
            initialWallpaperPath = string.Empty;
            folderWallpaperFiles = new List<string>();
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return true;
            }

            var path = configuredPath.Trim();
            if (File.Exists(path))
            {
                initialWallpaperPath = path;
                return true;
            }

            if (!Directory.Exists(path))
            {
                errorMessage = I18n.T(language, "status_wallpaper_not_exist");
                return false;
            }

            folderWallpaperFiles = GetWallpaperFiles(path);
            if (folderWallpaperFiles.Count == 0)
            {
                errorMessage = I18n.T(language, "status_wallpaper_folder_empty");
                return false;
            }

            initialWallpaperPath = folderWallpaperFiles[0];
            return true;
        }

        private static List<string> GetWallpaperFiles(string folderPath)
        {
            var files = new List<string>();
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            {
                return files;
            }

            try
            {
                foreach (var file in Directory.GetFiles(folderPath, "*", SearchOption.TopDirectoryOnly))
                {
                    if (IsSupportedWallpaperFile(file))
                    {
                        files.Add(file);
                    }
                }
            }
            catch
            {
                return new List<string>();
            }

            files.Sort(StringComparer.OrdinalIgnoreCase);
            return files;
        }

        private static bool IsSupportedWallpaperFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return false;
            }

            var ext = Path.GetExtension(filePath);
            if (string.IsNullOrWhiteSpace(ext))
            {
                return false;
            }

            for (var i = 0; i < WallpaperExtensions.Length; i++)
            {
                if (string.Equals(WallpaperExtensions[i], ext, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void RotateWallpaperIfNeeded(DateTime nowLocal)
        {
            if (!_lockActive)
            {
                return;
            }

            if (_folderWallpaperFiles.Count <= 1)
            {
                return;
            }

            if (_nextWallpaperSwitchTimeLocal == DateTime.MinValue || nowLocal < _nextWallpaperSwitchTimeLocal)
            {
                return;
            }

            var switchCount = 0;
            while (nowLocal >= _nextWallpaperSwitchTimeLocal)
            {
                _nextWallpaperSwitchTimeLocal = _nextWallpaperSwitchTimeLocal.Add(WallpaperSwitchInterval);
                switchCount++;
            }

            if (switchCount <= 0)
            {
                return;
            }

            _folderWallpaperIndex = (_folderWallpaperIndex + switchCount) % _folderWallpaperFiles.Count;
            var wallpaper = _folderWallpaperFiles[_folderWallpaperIndex];
            for (var i = 0; i < _lockForms.Count; i++)
            {
                var form = _lockForms[i];
                if (form != null && !form.IsDisposed)
                {
                    form.SetWallpaper(wallpaper);
                }
            }
        }

        private static string NormalizePosition(string position)
        {
            if (string.IsNullOrWhiteSpace(position))
            {
                return "Center";
            }

            if (string.Equals(position, "Top", StringComparison.OrdinalIgnoreCase))
            {
                return "Top";
            }

            if (string.Equals(position, "Bottom", StringComparison.OrdinalIgnoreCase))
            {
                return "Bottom";
            }

            return "Center";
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

        private static bool TryParseHexColor(string text, out Color color)
        {
            color = Color.White;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            try
            {
                var parsed = ColorTranslator.FromHtml(text.Trim());
                color = Color.FromArgb(255, parsed.R, parsed.G, parsed.B);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ColorToHex(Color color)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        private string GetUiLanguage()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                return AppLanguage.Normalize(_settingsForm.SelectedLanguage);
            }

            return AppLanguage.Normalize(_config.Language);
        }
    }
}
