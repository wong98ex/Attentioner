using System;
using System.Collections.Generic;
using System.Globalization;

namespace AttentionerLock
{
    internal static class AppLanguage
    {
        public const string Chinese = "zh-CN";
        public const string English = "en-US";

        public static string DetectDefault()
        {
            var name = CultureInfo.CurrentUICulture.Name;
            if (!string.IsNullOrWhiteSpace(name) && name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                return Chinese;
            }

            return English;
        }

        public static string Normalize(string language)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                return DetectDefault();
            }

            var text = language.Trim();
            if (text.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "\u4e2d\u6587", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "\u7b80\u4f53\u4e2d\u6587", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "Chinese (Simplified)", StringComparison.OrdinalIgnoreCase))
            {
                return Chinese;
            }

            if (text.StartsWith("en", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "English", StringComparison.OrdinalIgnoreCase))
            {
                return English;
            }

            return DetectDefault();
        }
    }

    internal static class I18n
    {
        private static readonly Dictionary<string, string> En = CreateEn();
        private static readonly Dictionary<string, string> Zh = CreateZh();

        public static string T(string language, string key)
        {
            var lang = AppLanguage.Normalize(language);
            var map = lang == AppLanguage.Chinese ? Zh : En;

            string text;
            if (map.TryGetValue(key, out text))
            {
                return text;
            }

            if (En.TryGetValue(key, out text))
            {
                return text;
            }

            return key;
        }

        public static string F(string language, string key, params object[] args)
        {
            return string.Format(T(language, key), args);
        }

        private static Dictionary<string, string> CreateEn()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "win_title", "Attentioner Lock" },
                { "main_title", "Desktop Focus Locker" },
                { "subtitle", "Set wallpaper, lock duration, early unlock password and countdown style." },
                { "home_focus_mode", "Focus Mode" },
                { "home_layout_prototype", "Home" },
                { "home_focus_duration", "Focused for {0}" },
                { "home_session_minutes", "Session Focus Time (minutes)" },
                { "home_today_total", "Today's Focus Time" },
                { "home_minutes_value", "{0} min" },
                { "home_today_tasks_title", "Today's Tasks" },
                { "top_tab_today_goal", "Today Goal" },
                { "top_tab_history", "History" },
                { "nav_home", "Home" },
                { "nav_task_list", "Task Manager" },
                { "nav_time_stats", "Time Stats" },
                { "nav_settings", "Settings" },
                { "nav_history", "History" },
                { "section_basic", "Basic Settings" },
                { "section_task_manager", "Task Manager" },
                { "section_display", "Display Settings" },
                { "section_stats", "Focus Statistics" },
                { "label_language", "Language" },
                { "label_wallpaper_source", "Background image source" },
                { "language_option_zh", "Chinese (Simplified)" },
                { "language_option_en", "English" },
                { "wallpaper_source_auto", "Ask each browse" },
                { "wallpaper_source_file", "Image file" },
                { "wallpaper_source_folder", "Image folder" },
                { "label_wallpaper", "Wallpaper file/folder" },
                { "button_browse", "Browse" },
                { "button_generate_password", "Generate" },
                { "label_lock_minutes", "Lock minutes (1-720)" },
                { "label_daily_minimum_focus", "Daily minimum focus (minutes)" },
                { "label_password", "Early unlock password" },
                { "label_font_size", "Countdown font size (24-180)" },
                { "label_color", "Countdown color" },
                { "button_choose_color", "Choose Color" },
                { "button_color_prefix", "Color {0}" },
                { "label_position", "Countdown position" },
                { "label_today_focus", "Today focus" },
                { "label_week_focus", "This week focus" },
                { "label_month_focus", "This month focus" },
                { "label_year_focus", "This year focus" },
                { "label_max_single", "Best single session" },
                { "label_max_day", "Best day total" },
                { "label_max_week", "Best week total" },
                { "label_max_month", "Best month total" },
                { "stats_calendar_hint", "Green >= {0}m, Yellow < {0}m, Red = 0m" },
                { "position_top", "Top" },
                { "position_center", "Center" },
                { "position_bottom", "Bottom" },
                { "button_start_lock", "Start Focus" },
                { "button_exit_app", "Exit App" },
                { "button_view_history", "View History" },
                { "button_check_update", "Check Update" },
                { "button_checking_update", "Checking..." },
                { "button_close", "Close" },
                { "button_save", "Save" },
                { "button_skip", "Skip" },
                { "button_add_task", "Add Task" },
                { "button_delete", "Delete" },
                { "label_version_value", "Version {0}" },
                { "label_task_name", "Task name" },
                { "label_task_mode", "Task mode" },
                { "status_tip", "Tip: lock mode blocks common shortcut keys." },
                { "status_task_name_empty", "Task name cannot be empty." },
                { "status_task_added", "Task added." },
                { "status_task_deleted", "Task deleted." },
                { "status_task_save_failed", "Failed to save task data: {0}" },
                { "status_task_load_failed", "Failed to load task data: {0}" },
                { "status_task_record_saved", "Today's task record has been updated." },
                { "dialog_select_wallpaper", "Select lock wallpaper" },
                { "dialog_select_wallpaper_folder", "Select wallpaper folder" },
                { "dialog_choose_wallpaper_source_title", "Wallpaper Source" },
                { "dialog_choose_wallpaper_source_message", "Yes: choose image file\nNo: choose folder (auto switch every 10 minutes)." },
                { "dialog_filter_images", "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp|All Files|*.*" },
                { "status_wallpaper_selected", "Wallpaper selected." },
                { "status_wallpaper_folder_selected", "Wallpaper folder selected." },
                { "status_wallpaper_not_exist", "Wallpaper path does not exist." },
                { "status_wallpaper_folder_empty", "No image files found in selected folder." },
                { "status_password_empty", "Unlock password cannot be empty." },
                { "status_password_generated", "Random unlock password generated." },
                { "status_save_failed", "Failed to save config: {0}" },
                { "status_start_failed", "Failed to start lock: {0}" },
                { "status_history_load_failed", "Failed to load focus history: {0}" },
                { "status_update_checking", "Checking for updates..." },
                { "status_update_not_configured", "Update URL is not configured. Set UpdateManifestUrl in config.ini." },
                { "status_update_failed", "Failed to check updates: {0}" },
                { "status_update_available", "New version available: {0}" },
                { "status_update_latest", "You are already on the latest version." },
                { "status_open_update_url_failed", "Cannot open update URL: {0}" },
                { "status_unlocked_early", "Unlocked early by password." },
                { "status_password_incorrect", "Password incorrect." },
                { "status_early_reason_required", "Please enter the reason for ending early." },
                { "status_lock_completed", "Lock completed. Good focus session." },
                { "overlay_focus_running", "Focus lock is running" },
                { "overlay_footer", "System secure key Ctrl+Alt+Del cannot be blocked by normal apps." },
                { "overlay_unlock_title", "Enter password to unlock early" },
                { "overlay_reason_title", "Reason for ending early" },
                { "overlay_unlock_button", "Unlock" },
                { "overlay_locked_until", "Locked until {0}" },
                { "history_title", "Focus History" },
                { "history_subtitle_count", "Total sessions: {0}" },
                { "history_empty", "No focus history yet." },
                { "history_col_started", "Started At" },
                { "history_col_ended", "Ended At" },
                { "history_col_planned", "Planned" },
                { "history_col_actual", "Actual" },
                { "history_col_end_type", "End Type" },
                { "history_col_reason", "Early End Reason" },
                { "history_end_type_completed", "Completed" },
                { "history_end_type_early_unlock", "Early Unlock" },
                { "history_end_type_interrupted", "Interrupted" },
                { "task_mode_daily", "Every day" },
                { "task_mode_monday", "Every Monday" },
                { "task_mode_tuesday", "Every Tuesday" },
                { "task_mode_wednesday", "Every Wednesday" },
                { "task_mode_thursday", "Every Thursday" },
                { "task_mode_friday", "Every Friday" },
                { "task_mode_saturday", "Every Saturday" },
                { "task_mode_sunday", "Every Sunday" },
                { "task_mode_today_only", "Today only" },
                { "task_list_title", "Task List" },
                { "task_list_empty", "No tasks yet. Add one on the right." },
                { "task_col_name", "Task" },
                { "task_col_mode", "Mode" },
                { "task_col_today_status", "Today" },
                { "task_col_action", "Action" },
                { "task_today_status_completed", "Completed" },
                { "task_today_status_pending", "Pending" },
                { "task_today_status_not_due", "Not scheduled" },
                { "task_today_panel_title", "Today's Task Record" },
                { "task_today_panel_empty", "No task scheduled for today." },
                { "task_today_panel_summary", "Completed {0}/{1}" },
                { "stats_history_panel_title", "Focus Summary" },
                { "task_completion_title", "Today's Tasks" },
                { "task_completion_message", "Focus session ended. Mark the tasks you have completed today." },
                { "message_update_title", "Update Available" },
                { "message_update_available", "New version {0} is available. Open download page now?" }
            };
        }

        private static Dictionary<string, string> CreateZh()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "win_title", "\u4e13\u6ce8\u9501\u5b9a" },
                { "main_title", "\u684c\u9762\u4e13\u6ce8\u9501\u5b9a\u5668" },
                { "subtitle", "\u8bbe\u7f6e\u58c1\u7eb8\u3001\u9501\u5b9a\u65f6\u957f\u3001\u63d0\u524d\u89e3\u9501\u5bc6\u7801\u548c\u5012\u8ba1\u65f6\u6837\u5f0f\u3002" },
                { "home_focus_mode", "\u4e13\u6ce8\u6a21\u5f0f" },
                { "home_layout_prototype", "\u4e3b\u9875" },
                { "home_focus_duration", "\u5df2\u4e13\u6ce8{0}" },
                { "home_session_minutes", "\u672c\u6b21\u4e13\u6ce8\u65f6\u95f4\uff08\u5206\u949f\uff09" },
                { "home_today_total", "\u4eca\u65e5\u4e13\u6ce8\u65f6\u95f4" },
                { "home_minutes_value", "{0} \u5206\u949f" },
                { "home_today_tasks_title", "\u4eca\u65e5\u4efb\u52a1" },
                { "top_tab_today_goal", "\u4eca\u65e5\u76ee\u6807" },
                { "top_tab_history", "\u5386\u53f2\u8bb0\u5f55" },
                { "nav_home", "\u4e3b\u9875" },
                { "nav_task_list", "\u4efb\u52a1\u7ba1\u7406" },
                { "nav_time_stats", "\u65f6\u95f4\u7edf\u8ba1" },
                { "nav_settings", "\u8bbe\u7f6e" },
                { "nav_history", "\u5386\u53f2\u8bb0\u5f55" },
                { "section_basic", "\u57fa\u7840\u8bbe\u7f6e" },
                { "section_task_manager", "\u4efb\u52a1\u7ba1\u7406" },
                { "section_display", "\u663e\u793a\u8bbe\u7f6e" },
                { "section_stats", "\u4e13\u6ce8\u7edf\u8ba1" },
                { "label_language", "\u8bed\u8a00" },
                { "label_wallpaper_source", "\u80cc\u666f\u56fe\u7247\u6765\u6e90" },
                { "language_option_zh", "\u4e2d\u6587\uff08\u7b80\u4f53\uff09" },
                { "language_option_en", "English" },
                { "wallpaper_source_auto", "\u6bcf\u6b21\u6d4f\u89c8\u65f6\u9009\u62e9" },
                { "wallpaper_source_file", "\u56fe\u7247\u6587\u4ef6" },
                { "wallpaper_source_folder", "\u56fe\u7247\u6587\u4ef6\u5939" },
                { "label_wallpaper", "\u9501\u5b9a\u58c1\u7eb8\u6587\u4ef6/\u6587\u4ef6\u5939" },
                { "button_browse", "\u6d4f\u89c8" },
                { "button_generate_password", "\u968f\u673a\u751f\u6210" },
                { "label_lock_minutes", "\u9501\u5b9a\u65f6\u957f\uff08\u5206\u949f\uff0c1-720\uff09" },
                { "label_daily_minimum_focus", "\u6bcf\u65e5\u6700\u4f4e\u4e13\u6ce8\u65f6\u957f\uff08\u5206\u949f\uff09" },
                { "label_password", "\u63d0\u524d\u89e3\u9501\u5bc6\u7801" },
                { "label_font_size", "\u5012\u8ba1\u65f6\u5b57\u53f7\uff0824-180\uff09" },
                { "label_color", "\u5012\u8ba1\u65f6\u989c\u8272" },
                { "button_choose_color", "\u9009\u62e9\u989c\u8272" },
                { "button_color_prefix", "\u989c\u8272 {0}" },
                { "label_position", "\u5012\u8ba1\u65f6\u4f4d\u7f6e" },
                { "label_today_focus", "\u4eca\u65e5\u4e13\u6ce8\u65f6\u957f" },
                { "label_week_focus", "\u672c\u5468\u4e13\u6ce8\u65f6\u957f" },
                { "label_month_focus", "\u672c\u6708\u4e13\u6ce8\u65f6\u957f" },
                { "label_year_focus", "\u672c\u5e74\u4e13\u6ce8\u65f6\u957f" },
                { "label_max_single", "\u5355\u6b21\u6700\u9ad8\u4e13\u6ce8" },
                { "label_max_day", "\u5355\u65e5\u6700\u9ad8\u4e13\u6ce8" },
                { "label_max_week", "\u5355\u5468\u6700\u9ad8\u4e13\u6ce8" },
                { "label_max_month", "\u5355\u6708\u6700\u9ad8\u4e13\u6ce8" },
                { "stats_calendar_hint", "\u7eff\u8272\u2265{0}\u5206\u949f\uff0c\u9ec4\u8272<{0}\u5206\u949f\uff0c\u7ea2\u8272=0\u5206\u949f" },
                { "position_top", "\u4e0a\u65b9" },
                { "position_center", "\u5c45\u4e2d" },
                { "position_bottom", "\u4e0b\u65b9" },
                { "button_start_lock", "\u5f00\u59cb\u4e13\u6ce8" },
                { "button_exit_app", "\u9000\u51fa\u5e94\u7528" },
                { "button_view_history", "\u67e5\u770b\u5386\u53f2\u8bb0\u5f55" },
                { "button_check_update", "\u68c0\u67e5\u66f4\u65b0" },
                { "button_checking_update", "\u68c0\u67e5\u4e2d..." },
                { "button_close", "\u5173\u95ed" },
                { "button_save", "\u4fdd\u5b58" },
                { "button_skip", "\u7a0d\u540e" },
                { "button_add_task", "\u65b0\u589e\u4efb\u52a1" },
                { "button_delete", "\u5220\u9664" },
                { "label_version_value", "\u7248\u672c {0}" },
                { "label_task_name", "\u4efb\u52a1\u540d\u79f0" },
                { "label_task_mode", "\u4efb\u52a1\u6a21\u5f0f" },
                { "status_tip", "\u63d0\u793a\uff1a\u9501\u5b9a\u6a21\u5f0f\u4f1a\u62e6\u622a\u5e38\u89c1\u5feb\u6377\u952e\u3002" },
                { "status_task_name_empty", "\u4efb\u52a1\u540d\u79f0\u4e0d\u80fd\u4e3a\u7a7a\u3002" },
                { "status_task_added", "\u4efb\u52a1\u5df2\u65b0\u589e\u3002" },
                { "status_task_deleted", "\u4efb\u52a1\u5df2\u5220\u9664\u3002" },
                { "status_task_save_failed", "\u4fdd\u5b58\u4efb\u52a1\u6570\u636e\u5931\u8d25\uff1a{0}" },
                { "status_task_load_failed", "\u52a0\u8f7d\u4efb\u52a1\u6570\u636e\u5931\u8d25\uff1a{0}" },
                { "status_task_record_saved", "\u4eca\u65e5\u4efb\u52a1\u8bb0\u5f55\u5df2\u66f4\u65b0\u3002" },
                { "dialog_select_wallpaper", "\u9009\u62e9\u9501\u5b9a\u58c1\u7eb8" },
                { "dialog_select_wallpaper_folder", "\u9009\u62e9\u58c1\u7eb8\u6587\u4ef6\u5939" },
                { "dialog_choose_wallpaper_source_title", "\u58c1\u7eb8\u6765\u6e90" },
                { "dialog_choose_wallpaper_source_message", "\u9009\u201c\u662f\u201d\uff1a\u9009\u62e9\u5355\u5f20\u56fe\u7247\u6587\u4ef6\n\u9009\u201c\u5426\u201d\uff1a\u9009\u62e9\u6587\u4ef6\u5939\uff08\u6bcf10\u5206\u949f\u81ea\u52a8\u5207\u6362\uff09" },
                { "dialog_filter_images", "\u56fe\u7247\u6587\u4ef6|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp|\u6240\u6709\u6587\u4ef6|*.*" },
                { "status_wallpaper_selected", "\u58c1\u7eb8\u5df2\u9009\u62e9\u3002" },
                { "status_wallpaper_folder_selected", "\u58c1\u7eb8\u6587\u4ef6\u5939\u5df2\u9009\u62e9\u3002" },
                { "status_wallpaper_not_exist", "\u58c1\u7eb8\u8def\u5f84\u4e0d\u5b58\u5728\u3002" },
                { "status_wallpaper_folder_empty", "\u9009\u62e9\u7684\u6587\u4ef6\u5939\u4e2d\u6ca1\u6709\u627e\u5230\u56fe\u7247\u6587\u4ef6\u3002" },
                { "status_password_empty", "\u89e3\u9501\u5bc6\u7801\u4e0d\u80fd\u4e3a\u7a7a\u3002" },
                { "status_password_generated", "\u5df2\u968f\u673a\u751f\u6210\u89e3\u9501\u5bc6\u7801\u3002" },
                { "status_save_failed", "\u4fdd\u5b58\u914d\u7f6e\u5931\u8d25\uff1a{0}" },
                { "status_start_failed", "\u542f\u52a8\u9501\u5b9a\u5931\u8d25\uff1a{0}" },
                { "status_history_load_failed", "\u52a0\u8f7d\u4e13\u6ce8\u5386\u53f2\u5931\u8d25\uff1a{0}" },
                { "status_update_checking", "\u6b63\u5728\u68c0\u67e5\u66f4\u65b0..." },
                { "status_update_not_configured", "\u672a\u914d\u7f6e\u66f4\u65b0\u5730\u5740\uff0c\u8bf7\u5728 config.ini \u8bbe\u7f6e UpdateManifestUrl\u3002" },
                { "status_update_failed", "\u68c0\u67e5\u66f4\u65b0\u5931\u8d25\uff1a{0}" },
                { "status_update_available", "\u53d1\u73b0\u65b0\u7248\u672c\uff1a{0}" },
                { "status_update_latest", "\u5f53\u524d\u5df2\u662f\u6700\u65b0\u7248\u672c\u3002" },
                { "status_open_update_url_failed", "\u65e0\u6cd5\u6253\u5f00\u66f4\u65b0\u94fe\u63a5\uff1a{0}" },
                { "status_unlocked_early", "\u5df2\u901a\u8fc7\u5bc6\u7801\u63d0\u524d\u89e3\u9501\u3002" },
                { "status_password_incorrect", "\u5bc6\u7801\u9519\u8bef\u3002" },
                { "status_early_reason_required", "\u8bf7\u586b\u5199\u63d0\u524d\u7ed3\u675f\u539f\u56e0\u3002" },
                { "status_lock_completed", "\u9501\u5b9a\u5df2\u5b8c\u6210\uff0c\u672c\u6b21\u4e13\u6ce8\u7ed3\u675f\u3002" },
                { "overlay_focus_running", "\u4e13\u6ce8\u9501\u5b9a\u8fdb\u884c\u4e2d" },
                { "overlay_footer", "Ctrl+Alt+Del \u4e3a\u7cfb\u7edf\u5b89\u5168\u952e\uff0c\u666e\u901a\u5e94\u7528\u65e0\u6cd5\u62e6\u622a\u3002" },
                { "overlay_unlock_title", "\u8f93\u5165\u5bc6\u7801\u53ef\u63d0\u524d\u89e3\u9501" },
                { "overlay_reason_title", "\u63d0\u524d\u7ed3\u675f\u539f\u56e0" },
                { "overlay_unlock_button", "\u89e3\u9501" },
                { "overlay_locked_until", "\u9501\u5b9a\u81f3 {0}" },
                { "history_title", "\u4e13\u6ce8\u5386\u53f2\u8bb0\u5f55" },
                { "history_subtitle_count", "\u5171 {0} \u6761\u8bb0\u5f55" },
                { "history_empty", "\u6682\u65e0\u4e13\u6ce8\u8bb0\u5f55\u3002" },
                { "history_col_started", "\u5f00\u59cb\u65f6\u95f4" },
                { "history_col_ended", "\u7ed3\u675f\u65f6\u95f4" },
                { "history_col_planned", "\u8ba1\u5212\u65f6\u957f" },
                { "history_col_actual", "\u5b9e\u9645\u65f6\u957f" },
                { "history_col_end_type", "\u7ed3\u675f\u65b9\u5f0f" },
                { "history_col_reason", "\u63d0\u524d\u7ed3\u675f\u539f\u56e0" },
                { "history_end_type_completed", "\u81ea\u7136\u5b8c\u6210" },
                { "history_end_type_early_unlock", "\u63d0\u524d\u89e3\u9501" },
                { "history_end_type_interrupted", "\u5f02\u5e38\u4e2d\u65ad" },
                { "task_mode_daily", "\u6bcf\u5929" },
                { "task_mode_monday", "\u6bcf\u5468\u4e00" },
                { "task_mode_tuesday", "\u6bcf\u5468\u4e8c" },
                { "task_mode_wednesday", "\u6bcf\u5468\u4e09" },
                { "task_mode_thursday", "\u6bcf\u5468\u56db" },
                { "task_mode_friday", "\u6bcf\u5468\u4e94" },
                { "task_mode_saturday", "\u6bcf\u5468\u516d" },
                { "task_mode_sunday", "\u6bcf\u5468\u65e5" },
                { "task_mode_today_only", "\u4ec5\u4eca\u5929" },
                { "task_list_title", "\u4efb\u52a1\u6e05\u5355" },
                { "task_list_empty", "\u6682\u65e0\u4efb\u52a1\uff0c\u8bf7\u5148\u65b0\u589e\u3002" },
                { "task_col_name", "\u4efb\u52a1" },
                { "task_col_mode", "\u6a21\u5f0f" },
                { "task_col_today_status", "\u4eca\u65e5\u72b6\u6001" },
                { "task_col_action", "\u64cd\u4f5c" },
                { "task_today_status_completed", "\u5df2\u5b8c\u6210" },
                { "task_today_status_pending", "\u5f85\u5b8c\u6210" },
                { "task_today_status_not_due", "\u4eca\u65e5\u4e0d\u6267\u884c" },
                { "task_today_panel_title", "\u4eca\u65e5\u4efb\u52a1\u8bb0\u5f55" },
                { "task_today_panel_empty", "\u4eca\u5929\u6682\u65e0\u5e94\u6267\u884c\u4efb\u52a1\u3002" },
                { "task_today_panel_summary", "\u5df2\u5b8c\u6210 {0}/{1}" },
                { "stats_history_panel_title", "\u5386\u53f2\u65f6\u95f4\u7edf\u8ba1" },
                { "task_completion_title", "\u4eca\u65e5\u4efb\u52a1" },
                { "task_completion_message", "\u672c\u6b21\u4e13\u6ce8\u5df2\u7ed3\u675f\uff0c\u8bf7\u52fe\u9009\u4eca\u5929\u5df2\u5b8c\u6210\u7684\u4efb\u52a1\u3002" },
                { "message_update_title", "\u53ef\u7528\u66f4\u65b0" },
                { "message_update_available", "\u53d1\u73b0\u65b0\u7248\u672c {0}\uff0c\u662f\u5426\u73b0\u5728\u6253\u5f00\u4e0b\u8f7d\u9875\uff1f" }
            };
        }
    }
}
