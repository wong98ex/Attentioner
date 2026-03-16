using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal sealed class SettingsForm : Form
    {
        private sealed class CardTheme
        {
            public readonly Color BorderColor;
            public readonly Color AccentColor;

            public CardTheme(Color borderColor, Color accentColor)
            {
                BorderColor = borderColor;
                AccentColor = accentColor;
            }
        }

        private readonly string[] _positionCodes = new[] { "Top", "Center", "Bottom" };
        private readonly string[] _taskModeCodes = new[]
        {
            TaskModeHelper.Daily,
            TaskModeHelper.Monday,
            TaskModeHelper.Tuesday,
            TaskModeHelper.Wednesday,
            TaskModeHelper.Thursday,
            TaskModeHelper.Friday,
            TaskModeHelper.Saturday,
            TaskModeHelper.Sunday,
            TaskModeHelper.TodayOnly
        };
        private static readonly char[] PasswordCharacters = "23456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz".ToCharArray();
        private const int RandomPasswordLength = 12;
        private const string TaskGridDeleteColumnName = "task_delete";

        private enum HomeSection
        {
            Basic,
            Tasks,
            Stats,
            Display
        }

        private readonly Panel _shellPanel;
        private readonly Panel _sidebarPanel;
        private readonly Panel _sidebarLogoPanel;
        private readonly Panel _homeHostPanel;
        private readonly Panel _homeCardPanel;
        private readonly Panel _homeFooterPanel;
        private readonly Panel _focusLaunchPanel;
        private readonly Panel _homeTodayTasksPanel;
        private readonly Panel _taskManagePanel;
        private readonly Panel _notifyPanel;
        private readonly Panel _notifyDotPanel;
        private readonly Panel _avatarPanel;
        private readonly Label _sidebarLogoLabel;
        private readonly Label _notifyIconLabel;
        private readonly Label _avatarLabel;
        private readonly Panel _headerPanel;
        private readonly Panel _basicCard;
        private readonly Panel _displayCard;
        private readonly Panel _statsCard;
        private readonly Panel _statsLeftPanel;
        private readonly Panel _statsRightPanel;
        private readonly Panel _statsTodayTasksPanel;
        private readonly Panel _statsMetricsPanel;
        private readonly Panel _statsCalendarPanel;

        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly Label _homeSessionMinutesLabel;
        private readonly Label _homeLockMinutesValueLabel;
        private readonly Label _homeTodayTotalLabel;
        private readonly Label _homeTodayTotalValue;
        private readonly Label _homeFooterLabel;
        private readonly Label _basicCardTitle;
        private readonly Label _displayCardTitle;
        private readonly Label _statsCardTitle;

        private readonly Label _languageLabel;
        private readonly Label _wallpaperSourceLabel;
        private readonly Label _wallpaperLabel;
        private readonly Label _lockMinutesLabel;
        private readonly Label _passwordLabel;
        private readonly Label _fontSizeLabel;
        private readonly Label _colorLabel;
        private readonly Label _positionLabel;
        private readonly Label _todayLabel;
        private readonly Label _weekLabel;
        private readonly Label _monthLabel;
        private readonly Label _yearLabel;
        private readonly Label _maxSingleLabel;
        private readonly Label _maxDayLabel;
        private readonly Label _maxWeekLabel;
        private readonly Label _maxMonthLabel;
        private readonly Label _todayValue;
        private readonly Label _weekValue;
        private readonly Label _monthValue;
        private readonly Label _yearValue;
        private readonly Label _maxSingleValue;
        private readonly Label _maxDayValue;
        private readonly Label _maxWeekValue;
        private readonly Label _maxMonthValue;
        private readonly Label _versionLabel;
        private readonly Label _statsMonthLabel;
        private readonly Label _statsDailyMinimumLabel;
        private readonly Label _statsCalendarHintLabel;
        private readonly Label _taskListTitleLabel;
        private readonly Label _taskNameLabel;
        private readonly Label _taskModeLabel;
        private readonly Label _taskEmptyLabel;
        private readonly Label _homeTodayTasksTitleLabel;
        private readonly Label _homeTodayTasksSummaryLabel;
        private readonly Label _homeTodayTaskEmptyLabel;
        private readonly Label _statsTodayTasksTitleLabel;
        private readonly Label _statsTodayTasksSummaryLabel;
        private readonly Label _statsTodayTaskEmptyLabel;
        private readonly Label _statsMetricsTitleLabel;

        private readonly TextBox _wallpaperPathBox;
        private readonly TextBox _unlockPasswordBox;
        private readonly TextBox _taskTitleInput;
        private readonly NumericUpDown _lockMinutesInput;
        private readonly NumericUpDown _homeLockMinutesInput;
        private readonly TrackBar _homeLockMinutesSlider;
        private readonly NumericUpDown _statsDailyMinimumInput;
        private readonly NumericUpDown _fontSizeInput;
        private readonly ComboBox _positionCombo;
        private readonly ComboBox _wallpaperSourceCombo;
        private readonly ComboBox _languageCombo;
        private readonly ComboBox _taskModeCombo;
        private readonly Button _browseButton;
        private readonly Button _generatePasswordButton;
        private readonly Button _pickColorButton;
        private readonly Button _viewHistoryButton;
        private readonly Button _taskAddButton;
        private readonly Button _checkUpdateButton;
        private readonly Button _startButton;
        private readonly Button _exitButton;
        private readonly Button _tabTodayButton;
        private readonly Button _tabHistoryButton;
        private readonly Button _navBasicButton;
        private readonly Button _navTasksButton;
        private readonly Button _navStatsButton;
        private readonly Button _navDisplayButton;
        private readonly Button _navHistoryButton;
        private readonly Button _statsPrevMonthButton;
        private readonly Button _statsNextMonthButton;
        private readonly Button[] _homeIconButtons;
        private readonly Label _statusLabel;
        private readonly Panel _colorPreview;
        private readonly DataGridView _taskGrid;
        private readonly DataGridView _homeTodayTaskGrid;
        private readonly DataGridView _statsTodayTaskGrid;

        private readonly Action<string> _browseAction;
        private readonly Action<AppConfig> _startAction;
        private readonly Action<AppConfig> _configChangedAction;
        private readonly Func<string, string, bool> _addTaskAction;
        private readonly Func<string, bool> _deleteTaskAction;
        private readonly Action _exitAction;
        private readonly Action _viewHistoryAction;
        private readonly Action _checkUpdateAction;

        private Color _countdownColor;
        private string _currentLanguage;
        private string _appVersionText;
        private string _updateManifestUrl;
        private bool _suppressLanguageEvent;
        private bool _suppressConfigChangedEvent;
        private bool _isCheckingUpdate;
        private FocusSummary _focusSummary;
        private Dictionary<DateTime, double> _dailyFocusByDate;
        private DateTime _statsMonthCursor;
        private int _dailyMinimumMinutes;
        private HomeSection _activeSection;
        private bool _deferredStatsLayoutPending;
        private List<TaskDefinition> _tasks;
        private List<TaskDailyStatus> _todayTaskStatuses;

        public SettingsForm(
            AppConfig initialConfig,
            Action<string> browseAction,
            Action<AppConfig> startAction,
            Action<AppConfig> configChangedAction,
            Func<string, string, bool> addTaskAction,
            Func<string, bool> deleteTaskAction,
            Action exitAction,
            Action viewHistoryAction,
            Action checkUpdateAction)
        {
            _browseAction = browseAction;
            _startAction = startAction;
            _configChangedAction = configChangedAction;
            _addTaskAction = addTaskAction;
            _deleteTaskAction = deleteTaskAction;
            _exitAction = exitAction;
            _viewHistoryAction = viewHistoryAction;
            _checkUpdateAction = checkUpdateAction;
            _countdownColor = Color.White;
            _currentLanguage = AppLanguage.DetectDefault();
            _appVersionText = AppVersionInfo.DefaultVersion;
            _updateManifestUrl = string.Empty;
            _suppressLanguageEvent = false;
            _suppressConfigChangedEvent = false;
            _isCheckingUpdate = false;
            _focusSummary = new FocusSummary();
            _dailyFocusByDate = new Dictionary<DateTime, double>();
            _statsMonthCursor = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _dailyMinimumMinutes = 60;
            _activeSection = HomeSection.Basic;
            _deferredStatsLayoutPending = false;
            _tasks = new List<TaskDefinition>();
            _todayTaskStatuses = new List<TaskDailyStatus>();

            DoubleBuffered = true;
            Text = "Attentioner Lock";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1120, 780);
            MinimumSize = new Size(1120, 780);
            BackColor = Color.FromArgb(236, 242, 250);
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Ignore icon extraction failure and keep default icon.
            }

            _shellPanel = new Panel();
            _shellPanel.BackColor = Color.FromArgb(250, 252, 255);
            _shellPanel.Paint += OnShellPanelPaint;

            _sidebarPanel = new Panel();
            _sidebarPanel.BackColor = Color.FromArgb(196, 220, 249);
            _sidebarPanel.Paint += OnSidebarPanelPaint;

            _sidebarLogoPanel = new Panel();
            _sidebarLogoPanel.BackColor = Color.FromArgb(246, 251, 255);
            _sidebarLogoPanel.Paint += OnSidebarLogoPaint;

            _homeHostPanel = new Panel();
            _homeHostPanel.BackColor = Color.White;
            _homeHostPanel.Paint += OnHomeHostPanelPaint;

            _homeCardPanel = new Panel();
            _homeCardPanel.BackColor = Color.White;
            _homeCardPanel.Paint += OnHomeCardPanelPaint;

            _homeFooterPanel = new Panel();
            _homeFooterPanel.BackColor = Color.White;
            _homeFooterPanel.Paint += OnHomeFooterPanelPaint;

            _focusLaunchPanel = CreateCardPanel(
                Color.FromArgb(248, 252, 255),
                Color.FromArgb(204, 218, 238),
                Color.FromArgb(73, 126, 210));

            _homeTodayTasksPanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(204, 218, 238),
                Color.FromArgb(85, 157, 113));

            _taskManagePanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(204, 218, 238),
                Color.FromArgb(85, 157, 113));

            _sidebarLogoLabel = new Label();
            _sidebarLogoLabel.Font = new Font("Microsoft YaHei UI", 16, FontStyle.Bold);
            _sidebarLogoLabel.ForeColor = Color.FromArgb(25, 66, 132);
            _sidebarLogoLabel.AutoSize = false;
            _sidebarLogoLabel.TextAlign = ContentAlignment.MiddleCenter;
            _sidebarLogoLabel.Text = "自律给我自由";

            _notifyPanel = new Panel();
            _notifyPanel.BackColor = Color.FromArgb(244, 248, 253);
            _notifyPanel.Paint += OnHeaderCirclePaint;
            _notifyPanel.Cursor = Cursors.Hand;
            _notifyPanel.Click += OnCheckUpdateClicked;

            _notifyIconLabel = new Label();
            _notifyIconLabel.AutoSize = false;
            _notifyIconLabel.TextAlign = ContentAlignment.MiddleCenter;
            _notifyIconLabel.Font = new Font("Segoe MDL2 Assets", 16, FontStyle.Regular);
            _notifyIconLabel.ForeColor = Color.FromArgb(110, 128, 156);
            _notifyIconLabel.Text = "\uE7F4";
            _notifyIconLabel.Click += OnCheckUpdateClicked;

            _notifyDotPanel = new Panel();
            _notifyDotPanel.BackColor = Color.FromArgb(255, 66, 66);
            _notifyDotPanel.Paint += OnNotifyDotPaint;
            _notifyDotPanel.Click += OnCheckUpdateClicked;

            _avatarPanel = new Panel();
            _avatarPanel.BackColor = Color.FromArgb(244, 248, 253);
            _avatarPanel.Paint += OnHeaderCirclePaint;
            _avatarPanel.Cursor = Cursors.Hand;
            _avatarPanel.Click += OnExitClicked;

            _avatarLabel = new Label();
            _avatarLabel.AutoSize = false;
            _avatarLabel.TextAlign = ContentAlignment.MiddleCenter;
            _avatarLabel.Font = new Font("Microsoft YaHei UI", 16, FontStyle.Bold);
            _avatarLabel.ForeColor = Color.FromArgb(83, 113, 160);
            _avatarLabel.Text = "\u4eba";
            _avatarLabel.Click += OnExitClicked;

            _headerPanel = new Panel();
            _headerPanel.BackColor = Color.FromArgb(249, 251, 255);
            _headerPanel.Paint += OnHeaderPanelPaint;

            _titleLabel = new Label();
            _titleLabel.Font = new Font("Microsoft YaHei UI", 46, FontStyle.Bold);
            _titleLabel.ForeColor = Color.FromArgb(16, 42, 92);
            _titleLabel.AutoSize = false;
            _titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            _subtitleLabel = new Label();
            _subtitleLabel.Font = new Font("Microsoft YaHei UI", 17, FontStyle.Regular);
            _subtitleLabel.ForeColor = Color.FromArgb(71, 92, 129);
            _subtitleLabel.AutoSize = false;
            _subtitleLabel.TextAlign = ContentAlignment.MiddleLeft;

            _homeSessionMinutesLabel = CreateFieldLabel();
            _homeSessionMinutesLabel.Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold);
            _homeSessionMinutesLabel.ForeColor = Color.FromArgb(30, 58, 106);

            _homeLockMinutesValueLabel = new Label();
            _homeLockMinutesValueLabel.AutoSize = false;
            _homeLockMinutesValueLabel.Font = new Font("Consolas", 24, FontStyle.Bold);
            _homeLockMinutesValueLabel.ForeColor = Color.FromArgb(33, 78, 145);
            _homeLockMinutesValueLabel.TextAlign = ContentAlignment.MiddleCenter;

            _homeTodayTotalLabel = CreateFieldLabel();
            _homeTodayTotalLabel.Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold);
            _homeTodayTotalLabel.ForeColor = Color.FromArgb(47, 95, 69);

            _homeTodayTotalValue = new Label();
            _homeTodayTotalValue.AutoSize = false;
            _homeTodayTotalValue.Font = new Font("Consolas", 42, FontStyle.Bold);
            _homeTodayTotalValue.ForeColor = Color.FromArgb(48, 110, 76);
            _homeTodayTotalValue.TextAlign = ContentAlignment.MiddleCenter;
            _homeTodayTotalValue.Text = "0m";

            _basicCard = CreateCardPanel(
                Color.FromArgb(247, 251, 255),
                Color.FromArgb(193, 211, 236),
                Color.FromArgb(75, 130, 212));
            _displayCard = CreateCardPanel(
                Color.FromArgb(247, 252, 248),
                Color.FromArgb(197, 219, 203),
                Color.FromArgb(85, 157, 113));
            _statsCard = CreateCardPanel(
                Color.FromArgb(255, 250, 242),
                Color.FromArgb(228, 208, 178),
                Color.FromArgb(206, 141, 52));
            _statsLeftPanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(201, 214, 232),
                Color.FromArgb(250, 252, 255));
            _statsRightPanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(201, 214, 232),
                Color.FromArgb(85, 157, 113));
            _statsTodayTasksPanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(201, 214, 232),
                Color.FromArgb(85, 157, 113));
            _statsMetricsPanel = CreateCardPanel(
                Color.FromArgb(250, 252, 255),
                Color.FromArgb(201, 214, 232),
                Color.FromArgb(206, 141, 52));
            _statsCalendarPanel = new Panel();
            _statsCalendarPanel.BackColor = Color.FromArgb(250, 252, 255);
            _statsCalendarPanel.Paint += OnStatsCalendarPanelPaint;

            _basicCardTitle = CreateSectionTitleLabel();
            _displayCardTitle = CreateSectionTitleLabel();
            _statsCardTitle = CreateSectionTitleLabel();

            _languageLabel = CreateFieldLabel();
            _wallpaperSourceLabel = CreateFieldLabel();
            _wallpaperLabel = CreateFieldLabel();
            _lockMinutesLabel = CreateFieldLabel();
            _passwordLabel = CreateFieldLabel();
            _fontSizeLabel = CreateFieldLabel();
            _colorLabel = CreateFieldLabel();
            _positionLabel = CreateFieldLabel();
            _todayLabel = CreateFieldLabel();
            _weekLabel = CreateFieldLabel();
            _monthLabel = CreateFieldLabel();
            _yearLabel = CreateFieldLabel();
            _maxSingleLabel = CreateFieldLabel();
            _maxDayLabel = CreateFieldLabel();
            _maxWeekLabel = CreateFieldLabel();
            _maxMonthLabel = CreateFieldLabel();
            _todayValue = CreateMetricValueLabel();
            _weekValue = CreateMetricValueLabel();
            _monthValue = CreateMetricValueLabel();
            _yearValue = CreateMetricValueLabel();
            _maxSingleValue = CreateMetricValueLabel();
            _maxDayValue = CreateMetricValueLabel();
            _maxWeekValue = CreateMetricValueLabel();
            _maxMonthValue = CreateMetricValueLabel();
            _versionLabel = new Label();
            _versionLabel.AutoSize = false;
            _versionLabel.TextAlign = ContentAlignment.MiddleRight;
            _versionLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            _versionLabel.ForeColor = Color.FromArgb(96, 115, 145);
            _statsMonthLabel = new Label();
            _statsMonthLabel.AutoSize = false;
            _statsMonthLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statsMonthLabel.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold);
            _statsMonthLabel.ForeColor = Color.FromArgb(39, 70, 117);
            _statsMonthLabel.BackColor = Color.FromArgb(250, 252, 255);
            _statsDailyMinimumLabel = CreateFieldLabel();
            _statsCalendarHintLabel = new Label();
            _statsCalendarHintLabel.AutoSize = false;
            _statsCalendarHintLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statsCalendarHintLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);
            _statsCalendarHintLabel.ForeColor = Color.FromArgb(84, 104, 136);
            _taskListTitleLabel = CreateSectionTitleLabel();
            _taskNameLabel = CreateFieldLabel();
            _taskModeLabel = CreateFieldLabel();
            _taskEmptyLabel = new Label();
            _taskEmptyLabel.AutoSize = false;
            _taskEmptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _taskEmptyLabel.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            _taskEmptyLabel.ForeColor = Color.FromArgb(112, 122, 138);
            _taskEmptyLabel.BackColor = Color.White;
            _homeTodayTasksTitleLabel = CreateSectionTitleLabel();
            _homeTodayTasksSummaryLabel = new Label();
            _homeTodayTasksSummaryLabel.AutoSize = false;
            _homeTodayTasksSummaryLabel.TextAlign = ContentAlignment.MiddleRight;
            _homeTodayTasksSummaryLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            _homeTodayTasksSummaryLabel.ForeColor = Color.FromArgb(67, 101, 74);
            _homeTodayTaskEmptyLabel = new Label();
            _homeTodayTaskEmptyLabel.AutoSize = false;
            _homeTodayTaskEmptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _homeTodayTaskEmptyLabel.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            _homeTodayTaskEmptyLabel.ForeColor = Color.FromArgb(112, 122, 138);
            _homeTodayTaskEmptyLabel.BackColor = Color.White;
            _statsTodayTasksTitleLabel = CreateSectionTitleLabel();
            _statsTodayTasksSummaryLabel = new Label();
            _statsTodayTasksSummaryLabel.AutoSize = false;
            _statsTodayTasksSummaryLabel.TextAlign = ContentAlignment.MiddleRight;
            _statsTodayTasksSummaryLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            _statsTodayTasksSummaryLabel.ForeColor = Color.FromArgb(67, 101, 74);
            _statsTodayTaskEmptyLabel = new Label();
            _statsTodayTaskEmptyLabel.AutoSize = false;
            _statsTodayTaskEmptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statsTodayTaskEmptyLabel.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            _statsTodayTaskEmptyLabel.ForeColor = Color.FromArgb(112, 122, 138);
            _statsTodayTaskEmptyLabel.BackColor = Color.White;
            _statsMetricsTitleLabel = CreateSectionTitleLabel();

            _languageCombo = new ComboBox();
            _languageCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _languageCombo.Font = Font;
            _languageCombo.FlatStyle = FlatStyle.Flat;
            _languageCombo.BackColor = Color.White;
            _languageCombo.ForeColor = Color.FromArgb(44, 60, 82);
            _languageCombo.SelectedIndexChanged += OnLanguageSelectionChanged;

            _taskModeCombo = new ComboBox();
            _taskModeCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _taskModeCombo.Font = Font;
            _taskModeCombo.FlatStyle = FlatStyle.Flat;
            _taskModeCombo.BackColor = Color.White;
            _taskModeCombo.ForeColor = Color.FromArgb(44, 60, 82);

            _wallpaperSourceCombo = new ComboBox();
            _wallpaperSourceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _wallpaperSourceCombo.Font = Font;
            _wallpaperSourceCombo.FlatStyle = FlatStyle.Flat;
            _wallpaperSourceCombo.BackColor = Color.White;
            _wallpaperSourceCombo.ForeColor = Color.FromArgb(44, 60, 82);
            _wallpaperSourceCombo.SelectedIndexChanged += OnConfigInputChanged;

            _wallpaperPathBox = new TextBox();
            _wallpaperPathBox.Font = new Font("Consolas", 11, FontStyle.Regular);
            _wallpaperPathBox.AutoSize = false;
            _wallpaperPathBox.BorderStyle = BorderStyle.FixedSingle;
            _wallpaperPathBox.BackColor = Color.White;
            _wallpaperPathBox.ForeColor = Color.FromArgb(42, 56, 78);
            _wallpaperPathBox.TextChanged += OnConfigInputChanged;

            _taskTitleInput = new TextBox();
            _taskTitleInput.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            _taskTitleInput.AutoSize = false;
            _taskTitleInput.BorderStyle = BorderStyle.FixedSingle;
            _taskTitleInput.BackColor = Color.White;
            _taskTitleInput.ForeColor = Color.FromArgb(42, 56, 78);
            _taskTitleInput.KeyDown += OnTaskTitleInputKeyDown;

            _browseButton = new Button();
            StyleGhostButton(_browseButton);
            _browseButton.Click += OnBrowseClicked;

            _generatePasswordButton = new Button();
            StyleGhostButton(_generatePasswordButton);
            _generatePasswordButton.Click += OnGeneratePasswordClicked;

            _lockMinutesInput = new NumericUpDown();
            _lockMinutesInput.Minimum = 1;
            _lockMinutesInput.Maximum = 720;
            _lockMinutesInput.Font = new Font("Consolas", 13, FontStyle.Bold);
            _lockMinutesInput.BorderStyle = BorderStyle.FixedSingle;
            _lockMinutesInput.BackColor = Color.White;
            _lockMinutesInput.ForeColor = Color.FromArgb(42, 56, 78);
            _lockMinutesInput.ValueChanged += OnLockMinutesInputChanged;

            _homeLockMinutesInput = new NumericUpDown();
            _homeLockMinutesInput.Minimum = 1;
            _homeLockMinutesInput.Maximum = 720;
            _homeLockMinutesInput.Font = new Font("Consolas", 18, FontStyle.Bold);
            _homeLockMinutesInput.BorderStyle = BorderStyle.FixedSingle;
            _homeLockMinutesInput.BackColor = Color.White;
            _homeLockMinutesInput.ForeColor = Color.FromArgb(33, 78, 145);
            _homeLockMinutesInput.TextAlign = HorizontalAlignment.Center;
            _homeLockMinutesInput.Increment = 5;

            _homeLockMinutesSlider = new TrackBar();
            _homeLockMinutesSlider.Minimum = 1;
            _homeLockMinutesSlider.Maximum = 720;
            _homeLockMinutesSlider.TickFrequency = 30;
            _homeLockMinutesSlider.SmallChange = 1;
            _homeLockMinutesSlider.LargeChange = 15;
            _homeLockMinutesSlider.AutoSize = false;
            _homeLockMinutesSlider.BackColor = Color.FromArgb(250, 252, 255);
            _homeLockMinutesSlider.ValueChanged += OnHomeMinutesSliderChanged;

            _statsDailyMinimumInput = new NumericUpDown();
            _statsDailyMinimumInput.Minimum = 1;
            _statsDailyMinimumInput.Maximum = 720;
            _statsDailyMinimumInput.Font = new Font("Consolas", 13, FontStyle.Bold);
            _statsDailyMinimumInput.BorderStyle = BorderStyle.FixedSingle;
            _statsDailyMinimumInput.BackColor = Color.White;
            _statsDailyMinimumInput.ForeColor = Color.FromArgb(42, 72, 118);
            _statsDailyMinimumInput.Increment = 5;
            _statsDailyMinimumInput.ValueChanged += OnStatsDailyMinimumChanged;

            _unlockPasswordBox = new TextBox();
            _unlockPasswordBox.Font = new Font("Consolas", 12, FontStyle.Regular);
            _unlockPasswordBox.AutoSize = false;
            _unlockPasswordBox.UseSystemPasswordChar = true;
            _unlockPasswordBox.MaxLength = 64;
            _unlockPasswordBox.BorderStyle = BorderStyle.FixedSingle;
            _unlockPasswordBox.BackColor = Color.White;
            _unlockPasswordBox.ForeColor = Color.FromArgb(42, 56, 78);
            _unlockPasswordBox.TextChanged += OnConfigInputChanged;

            _fontSizeInput = new NumericUpDown();
            _fontSizeInput.Minimum = 24;
            _fontSizeInput.Maximum = 180;
            _fontSizeInput.Font = new Font("Consolas", 13, FontStyle.Bold);
            _fontSizeInput.BorderStyle = BorderStyle.FixedSingle;
            _fontSizeInput.BackColor = Color.White;
            _fontSizeInput.ForeColor = Color.FromArgb(42, 56, 78);
            _fontSizeInput.ValueChanged += OnConfigInputChanged;

            _colorPreview = new Panel();
            _colorPreview.BorderStyle = BorderStyle.FixedSingle;
            _colorPreview.BackColor = _countdownColor;

            _pickColorButton = new Button();
            StyleGhostButton(_pickColorButton);
            _pickColorButton.Click += OnPickColorClicked;

            _positionCombo = new ComboBox();
            _positionCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _positionCombo.Font = Font;
            _positionCombo.FlatStyle = FlatStyle.Flat;
            _positionCombo.BackColor = Color.White;
            _positionCombo.ForeColor = Color.FromArgb(44, 60, 82);
            _positionCombo.SelectedIndexChanged += OnConfigInputChanged;

            _viewHistoryButton = new Button();
            StyleGhostButton(_viewHistoryButton);
            _viewHistoryButton.Click += OnViewHistoryClicked;

            _taskAddButton = new Button();
            StylePrimaryButton(_taskAddButton);
            _taskAddButton.Click += OnTaskAddClicked;

            _checkUpdateButton = new Button();
            StyleGhostButton(_checkUpdateButton);
            _checkUpdateButton.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            _checkUpdateButton.Click += OnCheckUpdateClicked;

            _startButton = new Button();
            StylePrimaryButton(_startButton);
            _startButton.Click += OnStartClicked;

            _exitButton = new Button();
            StyleGhostButton(_exitButton);
            _exitButton.Click += OnExitClicked;
            _exitButton.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold);

            _tabTodayButton = new Button();
            StyleTopTabButton(_tabTodayButton, true);
            _tabTodayButton.Click += OnTodayTabClicked;

            _tabHistoryButton = new Button();
            StyleTopTabButton(_tabHistoryButton, false);
            _tabHistoryButton.Click += OnHistoryTabClicked;

            _navBasicButton = new Button();
            StyleSidebarNavButton(_navBasicButton, true);
            _navBasicButton.Click += OnBasicNavClicked;

            _navTasksButton = new Button();
            StyleSidebarNavButton(_navTasksButton, false);
            _navTasksButton.Click += OnTasksNavClicked;

            _navStatsButton = new Button();
            StyleSidebarNavButton(_navStatsButton, false);
            _navStatsButton.Click += OnStatsNavClicked;

            _navDisplayButton = new Button();
            StyleSidebarNavButton(_navDisplayButton, false);
            _navDisplayButton.Click += OnDisplayNavClicked;

            _navHistoryButton = new Button();
            StyleSidebarNavButton(_navHistoryButton, false);
            _navHistoryButton.Click += OnNavHistoryClicked;

            _statsPrevMonthButton = new Button();
            StyleGhostButton(_statsPrevMonthButton);
            _statsPrevMonthButton.BackColor = Color.FromArgb(250, 252, 255);
            _statsPrevMonthButton.Text = "<";
            _statsPrevMonthButton.Click += OnStatsPrevMonthClicked;

            _statsNextMonthButton = new Button();
            StyleGhostButton(_statsNextMonthButton);
            _statsNextMonthButton.BackColor = Color.FromArgb(250, 252, 255);
            _statsNextMonthButton.Text = ">";
            _statsNextMonthButton.Click += OnStatsNextMonthClicked;

            _statusLabel = new Label();
            _statusLabel.ForeColor = Color.FromArgb(106, 112, 126);
            _statusLabel.AutoSize = false;
            _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statusLabel.Padding = new Padding(8, 0, 8, 0);
            _statusLabel.BackColor = Color.FromArgb(250, 252, 255);
            _statusLabel.Visible = false;

            _taskGrid = CreateReadOnlyGrid();
            _taskGrid.ReadOnly = false;
            _taskGrid.Columns.Add(CreateGridColumn("task_title", string.Empty, 180, 220));
            _taskGrid.Columns.Add(CreateGridColumn("task_mode", string.Empty, 120, 120));
            _taskGrid.Columns.Add(CreateGridColumn("task_today", string.Empty, 110, 110));
            var deleteColumn = new DataGridViewButtonColumn();
            deleteColumn.Name = TaskGridDeleteColumnName;
            deleteColumn.HeaderText = string.Empty;
            deleteColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            deleteColumn.Width = 88;
            deleteColumn.MinimumWidth = 80;
            deleteColumn.FlatStyle = FlatStyle.Flat;
            deleteColumn.UseColumnTextForButtonValue = true;
            _taskGrid.Columns.Add(deleteColumn);
            _taskGrid.CellContentClick += OnTaskGridCellContentClick;

            _homeTodayTaskGrid = CreateReadOnlyGrid();
            _homeTodayTaskGrid.Columns.Add(CreateGridColumn("home_today_task_title", string.Empty, 110, 180));
            _homeTodayTaskGrid.Columns.Add(CreateGridColumn("home_today_task_mode", string.Empty, 72, 88));
            _homeTodayTaskGrid.Columns.Add(CreateGridColumn("home_today_task_status", string.Empty, 84, 96));
            _homeTodayTaskGrid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);

            _statsTodayTaskGrid = CreateReadOnlyGrid();
            _statsTodayTaskGrid.Columns.Add(CreateGridColumn("today_task_title", string.Empty, 110, 180));
            _statsTodayTaskGrid.Columns.Add(CreateGridColumn("today_task_mode", string.Empty, 72, 88));
            _statsTodayTaskGrid.Columns.Add(CreateGridColumn("today_task_status", string.Empty, 84, 96));
            _statsTodayTaskGrid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);

            _homeFooterLabel = new Label();
            _homeFooterLabel.AutoSize = false;
            _homeFooterLabel.TextAlign = ContentAlignment.MiddleCenter;
            _homeFooterLabel.Font = new Font("Microsoft YaHei UI", 18, FontStyle.Regular);
            _homeFooterLabel.ForeColor = Color.FromArgb(26, 44, 94);
            _homeFooterLabel.Text = "\u5df2\u4e13\u6ce830\u5206\u949f";

            _homeIconButtons = new Button[8];
            var iconTexts = new[] { "\u25ce", "\u2630", "\u2713", "\u273F", "\u25A3", "\u25A6", "\u25A0", "\u263A" };
            for (var i = 0; i < _homeIconButtons.Length; i++)
            {
                var tile = new Button();
                tile.FlatStyle = FlatStyle.Flat;
                tile.FlatAppearance.BorderSize = 1;
                tile.FlatAppearance.BorderColor = Color.FromArgb(215, 226, 241);
                tile.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 248, 255);
                tile.FlatAppearance.MouseDownBackColor = Color.FromArgb(232, 241, 255);
                tile.BackColor = Color.White;
                tile.ForeColor = Color.FromArgb(49, 89, 151);
                tile.Font = new Font("Segoe UI Symbol", 24, FontStyle.Regular);
                tile.Text = iconTexts[i];
                tile.Tag = i;
                tile.Click += OnHomeIconClicked;
                _homeIconButtons[i] = tile;
            }

            _headerPanel.Controls.Add(_tabTodayButton);
            _headerPanel.Controls.Add(_tabHistoryButton);
            _headerPanel.Controls.Add(_checkUpdateButton);
            _headerPanel.Controls.Add(_versionLabel);
            _headerPanel.Controls.Add(_notifyPanel);
            _headerPanel.Controls.Add(_avatarPanel);

            _notifyPanel.Controls.Add(_notifyIconLabel);
            _notifyPanel.Controls.Add(_notifyDotPanel);
            _avatarPanel.Controls.Add(_avatarLabel);

            _displayCard.Controls.Add(_displayCardTitle);
            _displayCard.Controls.Add(_languageLabel);
            _displayCard.Controls.Add(_languageCombo);
            _displayCard.Controls.Add(_wallpaperSourceLabel);
            _displayCard.Controls.Add(_wallpaperSourceCombo);
            _displayCard.Controls.Add(_wallpaperLabel);
            _displayCard.Controls.Add(_wallpaperPathBox);
            _displayCard.Controls.Add(_browseButton);
            _displayCard.Controls.Add(_lockMinutesLabel);
            _displayCard.Controls.Add(_lockMinutesInput);
            _displayCard.Controls.Add(_passwordLabel);
            _displayCard.Controls.Add(_unlockPasswordBox);
            _displayCard.Controls.Add(_generatePasswordButton);
            _displayCard.Controls.Add(_fontSizeLabel);
            _displayCard.Controls.Add(_fontSizeInput);
            _displayCard.Controls.Add(_colorLabel);
            _displayCard.Controls.Add(_colorPreview);
            _displayCard.Controls.Add(_pickColorButton);
            _displayCard.Controls.Add(_statsDailyMinimumLabel);
            _displayCard.Controls.Add(_statsDailyMinimumInput);
            _displayCard.Controls.Add(_positionLabel);
            _displayCard.Controls.Add(_positionCombo);

            _statsCard.Controls.Add(_statsCardTitle);
            _statsCard.Controls.Add(_statsLeftPanel);
            _statsCard.Controls.Add(_statsRightPanel);
            _statsLeftPanel.Controls.Add(_statsPrevMonthButton);
            _statsLeftPanel.Controls.Add(_statsMonthLabel);
            _statsLeftPanel.Controls.Add(_statsNextMonthButton);
            _statsLeftPanel.Controls.Add(_statsCalendarPanel);
            _statsLeftPanel.Controls.Add(_statsCalendarHintLabel);
            _statsRightPanel.Controls.Add(_statsTodayTasksPanel);
            _statsRightPanel.Controls.Add(_statsMetricsPanel);
            _statsTodayTasksPanel.Controls.Add(_statsTodayTasksTitleLabel);
            _statsTodayTasksPanel.Controls.Add(_statsTodayTasksSummaryLabel);
            _statsTodayTasksPanel.Controls.Add(_statsTodayTaskGrid);
            _statsTodayTasksPanel.Controls.Add(_statsTodayTaskEmptyLabel);
            _statsMetricsPanel.Controls.Add(_statsMetricsTitleLabel);
            _statsMetricsPanel.Controls.Add(_todayLabel);
            _statsMetricsPanel.Controls.Add(_weekLabel);
            _statsMetricsPanel.Controls.Add(_monthLabel);
            _statsMetricsPanel.Controls.Add(_yearLabel);
            _statsMetricsPanel.Controls.Add(_maxDayLabel);
            _statsMetricsPanel.Controls.Add(_maxWeekLabel);
            _statsMetricsPanel.Controls.Add(_maxMonthLabel);
            _statsMetricsPanel.Controls.Add(_todayValue);
            _statsMetricsPanel.Controls.Add(_weekValue);
            _statsMetricsPanel.Controls.Add(_monthValue);
            _statsMetricsPanel.Controls.Add(_yearValue);
            _statsMetricsPanel.Controls.Add(_maxDayValue);
            _statsMetricsPanel.Controls.Add(_maxWeekValue);
            _statsMetricsPanel.Controls.Add(_maxMonthValue);

            _sidebarLogoPanel.Controls.Add(_sidebarLogoLabel);
            _sidebarPanel.Controls.Add(_sidebarLogoPanel);
            _sidebarPanel.Controls.Add(_navBasicButton);
            _sidebarPanel.Controls.Add(_navTasksButton);
            _sidebarPanel.Controls.Add(_navStatsButton);
            _sidebarPanel.Controls.Add(_navDisplayButton);
            _sidebarPanel.Controls.Add(_navHistoryButton);
            _sidebarPanel.Controls.Add(_exitButton);

            _homeFooterPanel.Controls.Add(_homeFooterLabel);
            _homeCardPanel.Controls.Add(_focusLaunchPanel);
            _homeCardPanel.Controls.Add(_homeTodayTasksPanel);
            for (var i = 0; i < _homeIconButtons.Length; i++)
            {
                _homeCardPanel.Controls.Add(_homeIconButtons[i]);
            }
            _focusLaunchPanel.Controls.Add(_homeTodayTotalLabel);
            _focusLaunchPanel.Controls.Add(_homeTodayTotalValue);
            _focusLaunchPanel.Controls.Add(_homeSessionMinutesLabel);
            _focusLaunchPanel.Controls.Add(_homeLockMinutesValueLabel);
            _focusLaunchPanel.Controls.Add(_homeLockMinutesSlider);
            _focusLaunchPanel.Controls.Add(_startButton);
            _homeTodayTasksPanel.Controls.Add(_homeTodayTasksTitleLabel);
            _homeTodayTasksPanel.Controls.Add(_homeTodayTasksSummaryLabel);
            _homeTodayTasksPanel.Controls.Add(_homeTodayTaskGrid);
            _homeTodayTasksPanel.Controls.Add(_homeTodayTaskEmptyLabel);
            _basicCard.Controls.Add(_basicCardTitle);
            _basicCard.Controls.Add(_taskManagePanel);
            _taskManagePanel.Controls.Add(_taskListTitleLabel);
            _taskManagePanel.Controls.Add(_taskNameLabel);
            _taskManagePanel.Controls.Add(_taskModeLabel);
            _taskManagePanel.Controls.Add(_taskTitleInput);
            _taskManagePanel.Controls.Add(_taskModeCombo);
            _taskManagePanel.Controls.Add(_taskAddButton);
            _taskManagePanel.Controls.Add(_taskGrid);
            _taskManagePanel.Controls.Add(_taskEmptyLabel);

            _homeHostPanel.Controls.Add(_titleLabel);
            _homeHostPanel.Controls.Add(_homeCardPanel);

            _shellPanel.Controls.Add(_sidebarPanel);
            _shellPanel.Controls.Add(_headerPanel);
            _shellPanel.Controls.Add(_subtitleLabel);
            _shellPanel.Controls.Add(_homeHostPanel);
            _shellPanel.Controls.Add(_basicCard);
            _shellPanel.Controls.Add(_displayCard);
            _shellPanel.Controls.Add(_statsCard);
            _shellPanel.Controls.Add(_statusLabel);

            Controls.Add(_shellPanel);

            Resize += OnFormResize;

            ApplyConfig(initialConfig);
            SetActiveSection(_activeSection);
            LayoutControls();
        }

        public string SelectedLanguage
        {
            get
            {
                if (_languageCombo.SelectedIndex == 0)
                {
                    return AppLanguage.Chinese;
                }

                if (_languageCombo.SelectedIndex == 1)
                {
                    return AppLanguage.English;
                }

                return AppLanguage.Normalize(_currentLanguage);
            }
            set
            {
                var normalized = AppLanguage.Normalize(value);
                _suppressLanguageEvent = true;
                _languageCombo.SelectedIndex = normalized == AppLanguage.Chinese ? 0 : 1;
                _suppressLanguageEvent = false;
                _currentLanguage = normalized;
            }
        }

        public string WallpaperPath
        {
            get { return _wallpaperPathBox.Text.Trim(); }
            set { _wallpaperPathBox.Text = value ?? string.Empty; }
        }

        public string WallpaperSource
        {
            get
            {
                if (_wallpaperSourceCombo.SelectedIndex == 1)
                {
                    return "File";
                }

                if (_wallpaperSourceCombo.SelectedIndex == 2)
                {
                    return "Folder";
                }

                return "Auto";
            }
            set
            {
                var normalized = NormalizeWallpaperSource(value);
                if (string.Equals(normalized, "File", StringComparison.OrdinalIgnoreCase))
                {
                    _wallpaperSourceCombo.SelectedIndex = 1;
                    return;
                }

                if (string.Equals(normalized, "Folder", StringComparison.OrdinalIgnoreCase))
                {
                    _wallpaperSourceCombo.SelectedIndex = 2;
                    return;
                }

                _wallpaperSourceCombo.SelectedIndex = 0;
            }
        }

        public string UnlockPassword
        {
            get { return _unlockPasswordBox.Text; }
            set { _unlockPasswordBox.Text = value ?? string.Empty; }
        }

        public int CountdownFontSize
        {
            get { return (int)_fontSizeInput.Value; }
            set
            {
                var safe = Math.Max(24, Math.Min(180, value));
                _fontSizeInput.Value = safe;
            }
        }

        public string CountdownPosition
        {
            get
            {
                var idx = _positionCombo.SelectedIndex;
                if (idx < 0 || idx >= _positionCodes.Length)
                {
                    return "Center";
                }

                return _positionCodes[idx];
            }
            set
            {
                var normalized = NormalizePosition(value);
                for (var i = 0; i < _positionCodes.Length; i++)
                {
                    if (string.Equals(_positionCodes[i], normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        _positionCombo.SelectedIndex = i;
                        return;
                    }
                }

                _positionCombo.SelectedIndex = 1;
            }
        }

        private string TaskMode
        {
            get
            {
                var idx = _taskModeCombo.SelectedIndex;
                if (idx < 0 || idx >= _taskModeCodes.Length)
                {
                    return TaskModeHelper.Daily;
                }

                return _taskModeCodes[idx];
            }
            set
            {
                var normalized = TaskModeHelper.Normalize(value);
                for (var i = 0; i < _taskModeCodes.Length; i++)
                {
                    if (string.Equals(_taskModeCodes[i], normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        _taskModeCombo.SelectedIndex = i;
                        return;
                    }
                }

                _taskModeCombo.SelectedIndex = 0;
            }
        }

        public string CountdownColorHex
        {
            get { return ColorToHex(_countdownColor); }
            set
            {
                Color parsed;
                if (TryParseHexColor(value, out parsed))
                {
                    SetCountdownColor(parsed);
                }
                else
                {
                    SetCountdownColor(Color.White);
                }
            }
        }

        public void ApplyConfig(AppConfig config)
        {
            if (config == null)
            {
                config = new AppConfig();
            }

            RunWithoutConfigChangedNotification(delegate
            {
                WallpaperPath = config.WallpaperPath;
                var lockMinutes = Math.Max(1, Math.Min(720, config.LockMinutes));
                SetHomeLockMinutes(lockMinutes);
                _dailyMinimumMinutes = Math.Max(1, Math.Min(720, config.DailyMinimumMinutes));
                _statsDailyMinimumInput.Value = _dailyMinimumMinutes;
                var wallpaperSource = NormalizeWallpaperSource(config.WallpaperSource);
                UnlockPassword = config.UnlockPassword;
                CountdownFontSize = config.CountdownFontSize;
                CountdownColorHex = config.CountdownColorHex;
                _updateManifestUrl = config.UpdateManifestUrl ?? string.Empty;

                InitializeLanguageItems(config.Language);
                RefreshPositionItems(config.CountdownPosition);
                RefreshWallpaperSourceItems(wallpaperSource);
                ApplyLanguage(SelectedLanguage, true);
            });
        }

        public void SetFocusSummary(FocusSummary summary)
        {
            SetStatisticsData(summary, null, _dailyMinimumMinutes);
        }

        public void SetStatisticsData(FocusSummary summary, Dictionary<DateTime, double> dailyTotals, int dailyMinimumMinutes)
        {
            if (summary == null)
            {
                _focusSummary = new FocusSummary();
            }
            else
            {
                _focusSummary = summary;
            }

            _dailyMinimumMinutes = Math.Max(1, Math.Min(720, dailyMinimumMinutes));
            if (_statsDailyMinimumInput.Value != _dailyMinimumMinutes)
            {
                RunWithoutConfigChangedNotification(delegate
                {
                    _statsDailyMinimumInput.Value = _dailyMinimumMinutes;
                });
            }

            _dailyFocusByDate = new Dictionary<DateTime, double>();
            if (dailyTotals != null)
            {
                foreach (var pair in dailyTotals)
                {
                    _dailyFocusByDate[pair.Key.Date] = pair.Value;
                }
            }

            UpdateSummaryValues();
            UpdateStatsCalendarHintText();
            _statsCalendarPanel.Invalidate();
        }

        public void SetTaskData(List<TaskDefinition> tasks, List<TaskDailyStatus> todayStatuses)
        {
            _tasks = CloneTasks(tasks);
            _todayTaskStatuses = CloneTaskStatuses(todayStatuses);
            RefreshTaskGrid();
            RefreshHomeTodayTaskGrid();
            RefreshTodayTaskGrid();
        }

        public void SetAppVersion(string versionText)
        {
            if (string.IsNullOrWhiteSpace(versionText))
            {
                _appVersionText = AppVersionInfo.DefaultVersion;
            }
            else
            {
                _appVersionText = AppVersionInfo.NormalizeVersionText(versionText);
            }

            UpdateVersionLabel();
        }

        public void SetUpdateChecking(bool checking)
        {
            _isCheckingUpdate = checking;
            if (_checkUpdateButton != null)
            {
                _checkUpdateButton.Enabled = !checking;
            }

            UpdateCheckButtonText();
        }

        public void SetStatus(string text, bool isError)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isError ? Color.FromArgb(178, 62, 62) : Color.FromArgb(56, 76, 108);
            _statusLabel.BackColor = isError
                ? Color.FromArgb(252, 233, 233)
                : Color.FromArgb(229, 238, 252);
        }

        public void SetLockedState(bool locked)
        {
            _startButton.Enabled = !locked;
            _homeLockMinutesInput.Enabled = !locked;
            _homeLockMinutesSlider.Enabled = !locked;
            _statsDailyMinimumInput.Enabled = !locked;
            _statsPrevMonthButton.Enabled = !locked;
            _statsNextMonthButton.Enabled = !locked;
            _browseButton.Enabled = !locked;
            _lockMinutesInput.Enabled = !locked;
            _wallpaperPathBox.Enabled = !locked;
            _unlockPasswordBox.Enabled = !locked;
            _generatePasswordButton.Enabled = !locked;
            _fontSizeInput.Enabled = !locked;
            _positionCombo.Enabled = !locked;
            _pickColorButton.Enabled = !locked;
            _languageCombo.Enabled = !locked;
            _wallpaperSourceCombo.Enabled = !locked;
            _taskTitleInput.Enabled = !locked;
            _taskModeCombo.Enabled = !locked;
            _taskAddButton.Enabled = !locked;
            _taskGrid.Enabled = !locked;
            _viewHistoryButton.Enabled = !locked;
            _tabTodayButton.Enabled = !locked;
            _tabHistoryButton.Enabled = !locked;
            _navBasicButton.Enabled = !locked;
            _navTasksButton.Enabled = !locked;
            _navStatsButton.Enabled = !locked;
            _navDisplayButton.Enabled = !locked;
            _navHistoryButton.Enabled = !locked;
            _notifyPanel.Enabled = !locked;
            _notifyIconLabel.Enabled = !locked;
            _avatarPanel.Enabled = !locked;
            _avatarLabel.Enabled = !locked;
            if (_homeIconButtons != null)
            {
                for (var i = 0; i < _homeIconButtons.Length; i++)
                {
                    _homeIconButtons[i].Enabled = !locked;
                }
            }
            _checkUpdateButton.Enabled = !locked && !_isCheckingUpdate;
            _exitButton.Enabled = !locked;
        }

        private static Panel CreateCardPanel(Color backColor, Color borderColor, Color accentColor)
        {
            var panel = new Panel();
            panel.BackColor = backColor;
            panel.Tag = new CardTheme(borderColor, accentColor);
            panel.Paint += DrawCardBorder;
            return panel;
        }

        private static void DrawCardBorder(object sender, PaintEventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var width = panel.ClientSize.Width;
            var height = panel.ClientSize.Height;
            if (width <= 1 || height <= 1)
            {
                return;
            }

            var borderColor = Color.FromArgb(201, 214, 232);
            var accentColor = Color.FromArgb(75, 130, 212);
            var theme = panel.Tag as CardTheme;
            if (theme != null)
            {
                borderColor = theme.BorderColor;
                accentColor = theme.AccentColor;
            }

            var borderRect = new Rectangle(0, 0, width - 1, height - 1);
            using (var path = CreateRoundedPath(borderRect, 18))
            using (var pen = new Pen(borderColor))
            {
                e.Graphics.DrawPath(pen, path);
            }

            using (var glow = new SolidBrush(Color.FromArgb(26, accentColor)))
            {
                e.Graphics.FillEllipse(glow, width - 180, -140, 260, 220);
            }
        }

        private static Label CreateSectionTitleLabel()
        {
            var label = new Label();
            label.AutoSize = true;
            label.Font = new Font("Microsoft YaHei UI", 11, FontStyle.Bold);
            label.ForeColor = Color.FromArgb(36, 53, 78);
            return label;
        }

        private static Label CreateFieldLabel()
        {
            var label = new Label();
            label.AutoSize = true;
            label.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            label.ForeColor = Color.FromArgb(64, 81, 106);
            return label;
        }

        private static Label CreateMetricValueLabel()
        {
            var label = new Label();
            label.AutoSize = false;
            label.Font = new Font("Consolas", 11, FontStyle.Bold);
            label.ForeColor = Color.FromArgb(33, 89, 168);
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Text = "0m";
            return label;
        }

        private static DataGridView CreateReadOnlyGrid()
        {
            var grid = new DataGridView();
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.BackgroundColor = Color.White;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToOrderColumns = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 30;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(55, 67, 85);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(52, 63, 80);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 236, 252);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(36, 48, 67);
            grid.GridColor = Color.FromArgb(229, 233, 239);
            grid.ReadOnly = true;
            return grid;
        }

        private static DataGridViewTextBoxColumn CreateGridColumn(string name, string headerText, int minWidth, float fillWeight)
        {
            var column = new DataGridViewTextBoxColumn();
            column.Name = name;
            column.HeaderText = headerText;
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            column.MinimumWidth = minWidth;
            column.FillWeight = fillWeight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.ReadOnly = true;
            return column;
        }

        private static List<TaskDefinition> CloneTasks(List<TaskDefinition> tasks)
        {
            var results = new List<TaskDefinition>();
            if (tasks == null)
            {
                return results;
            }

            for (var i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                if (task == null)
                {
                    continue;
                }

                var copy = new TaskDefinition();
                copy.TaskId = task.TaskId;
                copy.Title = task.Title;
                copy.Mode = task.Mode;
                copy.CreatedAtLocal = task.CreatedAtLocal;
                copy.TargetDateLocal = task.TargetDateLocal;
                results.Add(copy);
            }

            return results;
        }

        private static List<TaskDailyStatus> CloneTaskStatuses(List<TaskDailyStatus> statuses)
        {
            var results = new List<TaskDailyStatus>();
            if (statuses == null)
            {
                return results;
            }

            for (var i = 0; i < statuses.Count; i++)
            {
                var status = statuses[i];
                if (status == null)
                {
                    continue;
                }

                var copy = new TaskDailyStatus();
                copy.TaskId = status.TaskId;
                copy.Title = status.Title;
                copy.Mode = status.Mode;
                copy.DateLocal = status.DateLocal;
                copy.Completed = status.Completed;
                results.Add(copy);
            }

            return results;
        }

        private static string GenerateRandomUnlockPassword(int length)
        {
            if (length <= 0)
            {
                return string.Empty;
            }

            var chars = new char[length];
            var max = uint.MaxValue - (uint.MaxValue % (uint)PasswordCharacters.Length);
            var index = 0;
            var randomBuffer = new byte[4];

            using (var rng = new RNGCryptoServiceProvider())
            {
                while (index < length)
                {
                    rng.GetBytes(randomBuffer);
                    var value = BitConverter.ToUInt32(randomBuffer, 0);
                    if (value >= max)
                    {
                        continue;
                    }

                    chars[index] = PasswordCharacters[value % (uint)PasswordCharacters.Length];
                    index++;
                }
            }

            return new string(chars);
        }

        private static void StyleGhostButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(189, 204, 229);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 245, 255);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(222, 236, 255);
            button.BackColor = Color.FromArgb(248, 252, 255);
            button.ForeColor = Color.FromArgb(50, 71, 106);
            button.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
        }

        private static void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 108, 222);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(39, 93, 194);
            button.BackColor = Color.FromArgb(55, 120, 233);
            button.ForeColor = Color.White;
            button.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold);
        }

        private static void StyleTopTabButton(Button button, bool active)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = active
                ? Color.FromArgb(56, 123, 238)
                : Color.FromArgb(220, 229, 244);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 247, 255);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(228, 239, 255);
            button.BackColor = active ? Color.FromArgb(245, 250, 255) : Color.FromArgb(250, 252, 255);
            button.ForeColor = active ? Color.FromArgb(20, 49, 101) : Color.FromArgb(83, 103, 137);
            button.Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold);
        }

        private static void StyleSidebarNavButton(Button button, bool active)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = active
                ? Color.FromArgb(36, 108, 230)
                : Color.FromArgb(188, 209, 238);
            button.FlatAppearance.MouseOverBackColor = active
                ? Color.FromArgb(48, 126, 244)
                : Color.FromArgb(236, 245, 255);
            button.FlatAppearance.MouseDownBackColor = active
                ? Color.FromArgb(44, 112, 224)
                : Color.FromArgb(226, 238, 255);
            button.BackColor = active
                ? Color.FromArgb(42, 118, 236)
                : Color.FromArgb(247, 251, 255);
            button.ForeColor = active
                ? Color.White
                : Color.FromArgb(33, 61, 112);
            button.Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold);
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
        }

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                return path;
            }

            var safeRadius = Math.Max(2, radius);
            var diameter = safeRadius * 2;
            path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0)
            {
                return;
            }

            using (var path = CreateRoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius))
            {
                control.Region = new Region(path);
            }
        }

        private void OnShellPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _shellPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 28))
            using (var brush = new SolidBrush(Color.FromArgb(250, 252, 255)))
            using (var pen = new Pen(Color.FromArgb(204, 221, 244)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void OnSidebarPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _sidebarPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 24))
            using (var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(183, 210, 245),
                Color.FromArgb(159, 198, 244),
                LinearGradientMode.Vertical))
            using (var pen = new Pen(Color.FromArgb(173, 199, 233)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void OnSidebarLogoPaint(object sender, PaintEventArgs e)
        {
            var rect = _sidebarLogoPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 20))
            using (var brush = new SolidBrush(Color.FromArgb(246, 251, 255)))
            using (var pen = new Pen(Color.FromArgb(198, 216, 241)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void OnHomeHostPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _homeHostPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 0))
            using (var brush = new SolidBrush(Color.White))
            {
                e.Graphics.FillPath(brush, path);
            }
        }

        private void OnHomeCardPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _homeCardPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 22))
            using (var brush = new SolidBrush(Color.White))
            using (var pen = new Pen(Color.FromArgb(217, 229, 246)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void OnHomeFooterPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _homeFooterPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 22))
            using (var brush = new SolidBrush(Color.White))
            using (var pen = new Pen(Color.FromArgb(208, 224, 245)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void OnHeaderCirclePaint(object sender, PaintEventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            var rect = panel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(Color.FromArgb(242, 247, 253)))
            using (var pen = new Pen(Color.FromArgb(214, 226, 243)))
            {
                e.Graphics.FillEllipse(brush, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                e.Graphics.DrawEllipse(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }

        private void OnNotifyDotPaint(object sender, PaintEventArgs e)
        {
            var rect = _notifyDotPanel.ClientRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(Color.FromArgb(255, 66, 66)))
            {
                e.Graphics.FillEllipse(brush, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }

        private void OnHeaderPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _headerPanel.ClientRectangle;
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 16))
            using (var brush = new SolidBrush(Color.FromArgb(249, 251, 255)))
            using (var pen = new Pen(Color.FromArgb(214, 227, 247)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        private void LayoutControls()
        {
            var outerMargin = 18;
            _shellPanel.SetBounds(
                outerMargin,
                outerMargin,
                ClientSize.Width - outerMargin * 2,
                ClientSize.Height - outerMargin * 2);

            var shellPad = 12;
            var sidebarWidth = 210;
            _sidebarPanel.SetBounds(shellPad, shellPad, sidebarWidth, _shellPanel.Height - shellPad * 2);
            _sidebarLogoPanel.SetBounds(36, 26, sidebarWidth - 72, 96);
            _sidebarLogoLabel.SetBounds(0, 0, _sidebarLogoPanel.Width, _sidebarLogoPanel.Height);

            var navX = 22;
            var navWidth = sidebarWidth - 44;
            _navBasicButton.SetBounds(navX, 176, navWidth, 56);
            _navTasksButton.SetBounds(navX, 246, navWidth, 56);
            _navStatsButton.SetBounds(navX, 316, navWidth, 56);
            _navDisplayButton.SetBounds(navX, 386, navWidth, 56);
            _navHistoryButton.SetBounds(navX, 456, navWidth, 56);
            _exitButton.SetBounds(navX, _sidebarPanel.Height - 66, navWidth, 42);
            _exitButton.Visible = false;
            ApplyRoundedRegion(_navBasicButton, 30);
            ApplyRoundedRegion(_navTasksButton, 30);
            ApplyRoundedRegion(_navStatsButton, 30);
            ApplyRoundedRegion(_navDisplayButton, 30);
            ApplyRoundedRegion(_navHistoryButton, 30);

            var mainLeft = _sidebarPanel.Right + 14;
            var mainWidth = _shellPanel.Width - mainLeft - shellPad;
            _headerPanel.SetBounds(mainLeft, shellPad, mainWidth, 66);

            _tabTodayButton.Visible = false;
            _tabHistoryButton.Visible = false;
            _tabTodayButton.SetBounds(-5000, -5000, 10, 10);
            _tabHistoryButton.SetBounds(-5000, -5000, 10, 10);

            _checkUpdateButton.Visible = false;
            _versionLabel.Visible = false;
            _checkUpdateButton.SetBounds(0, 0, 1, 1);
            _versionLabel.SetBounds(0, 0, 1, 1);

            var circleSize = 46;
            _avatarPanel.Visible = false;
            _notifyPanel.Visible = false;
            _avatarPanel.SetBounds(-5000, -5000, circleSize, circleSize);
            _notifyPanel.SetBounds(-5000, -5000, circleSize, circleSize);
            _avatarLabel.SetBounds(0, 0, _avatarPanel.Width, _avatarPanel.Height);
            _notifyIconLabel.SetBounds(0, 0, _notifyPanel.Width, _notifyPanel.Height);
            _notifyDotPanel.SetBounds(0, 0, 10, 10);

            var contentTop = _headerPanel.Bottom;
            var contentHeight = _shellPanel.Height - contentTop - shellPad;
            var contentPad = 18;
            _subtitleLabel.SetBounds(mainLeft + contentPad, contentTop + contentPad, mainWidth - contentPad * 2, 40);

            var cardLeftAbs = mainLeft + contentPad;
            var cardTopAbs = _subtitleLabel.Bottom + 8;
            var cardWidth = mainWidth - contentPad * 2;
            var cardHeight = _shellPanel.Height - shellPad - cardTopAbs - 12;
            if (cardHeight < 200)
            {
                cardHeight = 200;
            }

            _homeHostPanel.Visible = _activeSection == HomeSection.Basic;
            _basicCard.Visible = _activeSection == HomeSection.Tasks;
            _statsCard.Visible = _activeSection == HomeSection.Stats;
            _displayCard.Visible = _activeSection == HomeSection.Display;

            _homeHostPanel.SetBounds(mainLeft, contentTop, mainWidth, contentHeight);
            _titleLabel.Visible = false;
            _titleLabel.SetBounds(-5000, -5000, 10, 10);

            _homeFooterPanel.Visible = false;
            _homeFooterPanel.SetBounds(-5000, -5000, 10, 10);
            for (var i = 0; i < _homeIconButtons.Length; i++)
            {
                _homeIconButtons[i].Visible = false;
                _homeIconButtons[i].SetBounds(-5000, -5000, 10, 10);
            }

            _homeLockMinutesInput.Visible = false;
            _homeLockMinutesInput.SetBounds(-5000, -5000, 10, 10);

            if (_activeSection == HomeSection.Basic)
            {
                var subtitleTopRel = _subtitleLabel.Top - _homeHostPanel.Top;
                var homeCardTop = subtitleTopRel + _subtitleLabel.Height + 8;
                _homeCardPanel.SetBounds(18, homeCardTop, _homeHostPanel.Width - 36, _homeHostPanel.Height - homeCardTop - 18);
                ApplyRoundedRegion(_homeCardPanel, 22);
                var innerPad = 20;
                var panelGap = 18;
                var focusWidth = _homeCardPanel.Width * 34 / 100;
                if (focusWidth < 290)
                {
                    focusWidth = 290;
                }

                if (focusWidth > 360)
                {
                    focusWidth = 360;
                }

                if (focusWidth > _homeCardPanel.Width - 340)
                {
                    focusWidth = Math.Max(260, _homeCardPanel.Width - 340);
                }

                var panelHeight = _homeCardPanel.Height - innerPad * 2;
                var taskWidth = _homeCardPanel.Width - innerPad * 2 - panelGap - focusWidth;
                if (taskWidth < 280)
                {
                    taskWidth = 280;
                    focusWidth = _homeCardPanel.Width - innerPad * 2 - panelGap - taskWidth;
                }

                _focusLaunchPanel.SetBounds(innerPad, innerPad, focusWidth, panelHeight);
                _homeTodayTasksPanel.SetBounds(_focusLaunchPanel.Right + panelGap, innerPad, taskWidth, panelHeight);
                ApplyRoundedRegion(_focusLaunchPanel, 18);
                ApplyRoundedRegion(_homeTodayTasksPanel, 18);

                var focusCenterX = _focusLaunchPanel.Width / 2;
                var todayLabelWidth = _homeTodayTotalLabel.PreferredWidth;
                _homeTodayTotalLabel.Location = new Point(Math.Max(0, focusCenterX - todayLabelWidth / 2), 28);
                var todayValueWidth = Math.Max(190, _focusLaunchPanel.Width - 40);
                _homeTodayTotalValue.SetBounds(
                    (_focusLaunchPanel.Width - todayValueWidth) / 2,
                    _homeTodayTotalLabel.Bottom + 6,
                    todayValueWidth,
                    82);

                var sliderWidth = Math.Max(180, _focusLaunchPanel.Width - 44);
                var sessionLabelY = Math.Max(_homeTodayTotalValue.Bottom + 18, _focusLaunchPanel.Height - 190);
                var sessionLabelWidth = _homeSessionMinutesLabel.PreferredWidth;
                _homeSessionMinutesLabel.Location = new Point(Math.Max(0, focusCenterX - sessionLabelWidth / 2), sessionLabelY);
                _homeLockMinutesValueLabel.SetBounds(
                    Math.Max(16, focusCenterX - 110),
                    _homeSessionMinutesLabel.Bottom + 8,
                    Math.Min(220, _focusLaunchPanel.Width - 32),
                    40);
                _homeLockMinutesSlider.SetBounds(
                    (_focusLaunchPanel.Width - sliderWidth) / 2,
                    _homeLockMinutesValueLabel.Bottom + 8,
                    sliderWidth,
                    40);
                _startButton.Visible = true;
                var startButtonWidth = Math.Min(220, _focusLaunchPanel.Width - 40);
                if (startButtonWidth < 180)
                {
                    startButtonWidth = Math.Max(140, _focusLaunchPanel.Width - 30);
                }
                _startButton.SetBounds(
                    (_focusLaunchPanel.Width - startButtonWidth) / 2,
                    _focusLaunchPanel.Height - 70,
                    startButtonWidth,
                    48);
                ApplyRoundedRegion(_startButton, 14);

                var taskPad = 16;
                _homeTodayTasksTitleLabel.Location = new Point(taskPad, 14);
                _homeTodayTasksSummaryLabel.SetBounds(taskPad + 120, 14, _homeTodayTasksPanel.Width - taskPad * 2 - 120, 24);
                var homeTaskGridTop = 46;
                var homeTaskGridHeight = _homeTodayTasksPanel.Height - homeTaskGridTop - taskPad;
                _homeTodayTaskGrid.SetBounds(taskPad, homeTaskGridTop, _homeTodayTasksPanel.Width - taskPad * 2, homeTaskGridHeight);
                _homeTodayTaskEmptyLabel.SetBounds(taskPad, homeTaskGridTop, _homeTodayTasksPanel.Width - taskPad * 2, homeTaskGridHeight);
            }
            else
            {
                _homeCardPanel.SetBounds(-5000, -5000, 10, 10);
                _focusLaunchPanel.SetBounds(-5000, -5000, 10, 10);
                _homeTodayTasksPanel.SetBounds(-5000, -5000, 10, 10);
            }

            if (_activeSection == HomeSection.Stats)
            {
                _statsCard.SetBounds(cardLeftAbs, cardTopAbs, cardWidth, cardHeight);
                ApplyRoundedRegion(_statsCard, 22);
            }
            else
            {
                _statsCard.SetBounds(-5000, -5000, 10, 10);
            }

            if (_activeSection == HomeSection.Display)
            {
                _displayCard.SetBounds(cardLeftAbs, cardTopAbs, cardWidth, cardHeight);
                ApplyRoundedRegion(_displayCard, 22);
            }
            else
            {
                _displayCard.SetBounds(-5000, -5000, 10, 10);
            }

            if (_activeSection == HomeSection.Tasks)
            {
                _basicCard.SetBounds(cardLeftAbs, cardTopAbs, cardWidth, cardHeight);
                ApplyRoundedRegion(_basicCard, 22);
            }
            else
            {
                _basicCard.SetBounds(-5000, -5000, 10, 10);
            }

            _statusLabel.Visible = false;
            _statusLabel.SetBounds(-5000, -5000, 10, 10);

            LayoutBasicCard();
            LayoutDisplayCard();
            LayoutStatsCard();
        }

        private void LayoutBasicCard()
        {
            if (_basicCard.Width <= 1 || _basicCard.Height <= 1)
            {
                return;
            }

            var pad = 20;
            _basicCardTitle.Location = new Point(pad, 16);
            _taskManagePanel.SetBounds(pad, 52, _basicCard.Width - pad * 2, _basicCard.Height - 68);
            ApplyRoundedRegion(_taskManagePanel, 18);

            var taskPad = 18;
            var controlHeight = Math.Max(30, GetControlHeight());
            _taskListTitleLabel.Location = new Point(taskPad, 18);
            var addButtonWidth = 122;
            var modeWidth = 148;
            var titleWidth = _taskManagePanel.Width - taskPad * 2 - addButtonWidth - modeWidth - 20;
            if (titleWidth < 220)
            {
                titleWidth = 220;
                modeWidth = Math.Max(120, _taskManagePanel.Width - taskPad * 2 - addButtonWidth - titleWidth - 20);
            }

            var formLabelY = 58;
            _taskNameLabel.Location = new Point(taskPad, formLabelY);
            _taskModeLabel.Location = new Point(taskPad + titleWidth + 10, formLabelY);
            var inputY = formLabelY + 24;
            _taskTitleInput.SetBounds(taskPad, inputY, titleWidth, controlHeight);
            _taskModeCombo.SetBounds(_taskTitleInput.Right + 10, inputY, modeWidth, controlHeight);
            _taskAddButton.SetBounds(_taskModeCombo.Right + 10, inputY - 1, addButtonWidth, controlHeight + 2);
            ApplyRoundedRegion(_taskAddButton, 12);

            var gridTop = inputY + controlHeight + 18;
            var gridHeight = _taskManagePanel.Height - gridTop - taskPad;
            _taskGrid.SetBounds(taskPad, gridTop, _taskManagePanel.Width - taskPad * 2, gridHeight);
            _taskEmptyLabel.SetBounds(taskPad, gridTop, _taskManagePanel.Width - taskPad * 2, gridHeight);
        }

        private void LayoutDisplayCard()
        {
            var pad = 20;
            var cardWidth = _displayCard.ClientSize.Width;
            var controlHeight = GetControlHeight();
            if (controlHeight < 30)
            {
                controlHeight = 30;
            }

            _displayCardTitle.Location = new Point(pad, 16);

            var labelColumnWidth = 0;
            var labels = new[]
            {
                _languageLabel,
                _wallpaperSourceLabel,
                _wallpaperLabel,
                _lockMinutesLabel,
                _statsDailyMinimumLabel,
                _passwordLabel,
                _fontSizeLabel,
                _colorLabel,
                _positionLabel
            };
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i].PreferredWidth > labelColumnWidth)
                {
                    labelColumnWidth = labels[i].PreferredWidth;
                }
            }
            labelColumnWidth += 8;

            var labelRight = pad + labelColumnWidth;
            var controlX = labelRight + 14;
            var controlWidth = cardWidth - controlX - pad;
            if (controlWidth < 220)
            {
                controlWidth = 220;
            }

            var numberWidth = 220;
            if (numberWidth > controlWidth)
            {
                numberWidth = controlWidth;
            }

            var rowY = 56;
            var rowGap = controlHeight + 14;

            PlaceDisplayLabel(_languageLabel, labelRight, rowY, controlHeight);
            _languageCombo.SetBounds(controlX, rowY, numberWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_wallpaperSourceLabel, labelRight, rowY, controlHeight);
            _wallpaperSourceCombo.SetBounds(controlX, rowY, numberWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_wallpaperLabel, labelRight, rowY, controlHeight);
            var browseWidth = 110;
            if (browseWidth > controlWidth - 80)
            {
                browseWidth = Math.Max(80, controlWidth / 3);
            }
            var pathWidth = controlWidth - browseWidth - 10;
            if (pathWidth < 120)
            {
                pathWidth = 120;
            }
            _wallpaperPathBox.SetBounds(controlX, rowY, pathWidth, controlHeight);
            _browseButton.SetBounds(controlX + pathWidth + 10, rowY, browseWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_lockMinutesLabel, labelRight, rowY, controlHeight);
            _lockMinutesInput.SetBounds(controlX, rowY, numberWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_statsDailyMinimumLabel, labelRight, rowY, controlHeight);
            _statsDailyMinimumInput.SetBounds(controlX, rowY, numberWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_passwordLabel, labelRight, rowY, controlHeight);
            var generateButtonWidth = 110;
            if (generateButtonWidth > controlWidth - 120)
            {
                generateButtonWidth = Math.Max(90, controlWidth - 120);
            }

            var passwordInputWidth = controlWidth - generateButtonWidth - 10;
            _unlockPasswordBox.SetBounds(controlX, rowY, passwordInputWidth, controlHeight);
            _generatePasswordButton.SetBounds(_unlockPasswordBox.Right + 10, rowY, generateButtonWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_fontSizeLabel, labelRight, rowY, controlHeight);
            _fontSizeInput.SetBounds(controlX, rowY, numberWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_colorLabel, labelRight, rowY, controlHeight);
            var colorPreviewWidth = 160;
            if (colorPreviewWidth > controlWidth - 120)
            {
                colorPreviewWidth = Math.Max(100, controlWidth / 2);
            }
            var chooseColorWidth = controlWidth - colorPreviewWidth - 10;
            if (chooseColorWidth < 100)
            {
                chooseColorWidth = 100;
            }
            _colorPreview.SetBounds(controlX, rowY, colorPreviewWidth, controlHeight);
            _pickColorButton.SetBounds(controlX + colorPreviewWidth + 10, rowY, chooseColorWidth, controlHeight);

            rowY += rowGap;
            PlaceDisplayLabel(_positionLabel, labelRight, rowY, controlHeight);
            _positionCombo.SetBounds(controlX, rowY, numberWidth, controlHeight);
        }

        private static void PlaceDisplayLabel(Label label, int labelRight, int rowY, int rowHeight)
        {
            var y = rowY + (rowHeight - label.PreferredHeight) / 2;
            if (y < rowY)
            {
                y = rowY;
            }

            label.Location = new Point(labelRight - label.PreferredWidth, y);
        }

        private void LayoutStatsCard()
        {
            if (_statsCard.Width <= 1 || _statsCard.Height <= 1)
            {
                return;
            }

            var pad = 20;
            var cardWidth = _statsCard.ClientSize.Width;
            var cardHeight = _statsCard.ClientSize.Height;
            var contentTop = 56;
            var contentHeight = cardHeight - contentTop - pad;
            var gap = 16;

            _statsCardTitle.Location = new Point(pad, 16);
            _viewHistoryButton.Visible = false;
            _viewHistoryButton.SetBounds(-5000, -5000, 10, 10);
            _maxSingleLabel.SetBounds(-5000, -5000, 10, 10);
            _maxSingleValue.SetBounds(-5000, -5000, 10, 10);

            var availableWidth = cardWidth - pad * 2 - gap;
            var leftWidth = availableWidth * 48 / 100;
            if (leftWidth < 300)
            {
                leftWidth = 300;
            }

            if (leftWidth > availableWidth - 400)
            {
                leftWidth = availableWidth - 400;
            }

            var rightWidth = availableWidth - leftWidth;
            _statsLeftPanel.SetBounds(pad, contentTop, leftWidth, contentHeight);
            _statsRightPanel.SetBounds(_statsLeftPanel.Right + gap, contentTop, rightWidth, contentHeight);
            ApplyRoundedRegion(_statsLeftPanel, 16);
            ApplyRoundedRegion(_statsRightPanel, 16);
            ApplyRoundedRegion(_statsTodayTasksPanel, 14);
            ApplyRoundedRegion(_statsMetricsPanel, 14);

            var monthHeaderHeight = 38;
            _statsPrevMonthButton.SetBounds(14, 8, 34, monthHeaderHeight - 10);
            _statsNextMonthButton.SetBounds(_statsLeftPanel.Width - 48, 8, 34, monthHeaderHeight - 10);
            _statsMonthLabel.SetBounds(54, 8, _statsLeftPanel.Width - 108, monthHeaderHeight - 10);
            _statsCalendarHintLabel.SetBounds(14, _statsLeftPanel.Height - 30, _statsLeftPanel.Width - 28, 20);
            _statsCalendarPanel.SetBounds(14, monthHeaderHeight + 6, _statsLeftPanel.Width - 28, _statsLeftPanel.Height - monthHeaderHeight - 40);

            var rightPad = 0;
            var sectionGap = 0;
            var halfHeight = (_statsRightPanel.Height - rightPad * 2 - sectionGap) / 2;
            if (halfHeight < 130)
            {
                halfHeight = (_statsRightPanel.Height - rightPad * 2 - sectionGap) / 2;
            }

            _statsTodayTasksPanel.SetBounds(rightPad, rightPad, _statsRightPanel.Width - rightPad * 2, halfHeight);
            _statsMetricsPanel.SetBounds(rightPad, _statsTodayTasksPanel.Bottom + sectionGap, _statsRightPanel.Width - rightPad * 2, _statsRightPanel.Height - rightPad - _statsTodayTasksPanel.Bottom - sectionGap);

            var todayTasksPad = 0;
            _statsTodayTasksTitleLabel.Location = new Point(0, 8);
            _statsTodayTasksSummaryLabel.SetBounds(96, 8, _statsTodayTasksPanel.Width - 96, 24);
            var todayGridTop = 34;
            var todayGridHeight = _statsTodayTasksPanel.Height - todayGridTop - todayTasksPad;
            _statsTodayTaskGrid.SetBounds(todayTasksPad, todayGridTop, _statsTodayTasksPanel.Width - todayTasksPad * 2, todayGridHeight);
            _statsTodayTaskEmptyLabel.SetBounds(todayTasksPad, todayGridTop, _statsTodayTasksPanel.Width - todayTasksPad * 2, todayGridHeight);

            _statsMetricsTitleLabel.Location = new Point(0, 8);
            var rowsTop = 34;
            var rowGap = 28;
            var labelX = 0;
            var valueWidth = 90;
            if (valueWidth > _statsMetricsPanel.Width - 24)
            {
                valueWidth = Math.Max(72, _statsMetricsPanel.Width - 24);
            }

            var valueX = _statsMetricsPanel.Width - valueWidth;
            var labelWidth = Math.Max(120, valueX - labelX - 8);

            LayoutMetricRow(_todayLabel, _todayValue, labelX, valueX, valueWidth, rowsTop + rowGap * 0, labelWidth);
            LayoutMetricRow(_weekLabel, _weekValue, labelX, valueX, valueWidth, rowsTop + rowGap * 1, labelWidth);
            LayoutMetricRow(_monthLabel, _monthValue, labelX, valueX, valueWidth, rowsTop + rowGap * 2, labelWidth);
            LayoutMetricRow(_yearLabel, _yearValue, labelX, valueX, valueWidth, rowsTop + rowGap * 3, labelWidth);
            LayoutMetricRow(_maxDayLabel, _maxDayValue, labelX, valueX, valueWidth, rowsTop + rowGap * 4, labelWidth);
            LayoutMetricRow(_maxWeekLabel, _maxWeekValue, labelX, valueX, valueWidth, rowsTop + rowGap * 5, labelWidth);
            LayoutMetricRow(_maxMonthLabel, _maxMonthValue, labelX, valueX, valueWidth, rowsTop + rowGap * 6, labelWidth);

            UpdateStatsMonthLabel();
        }

        private static void LayoutMetricRow(Label metricLabel, Label valueLabel, int labelX, int valueX, int valueWidth, int y, int labelWidth)
        {
            metricLabel.SetBounds(labelX, y + 2, labelWidth, 24);
            metricLabel.TextAlign = ContentAlignment.MiddleLeft;
            valueLabel.Visible = true;
            valueLabel.SetBounds(valueX, y, valueWidth, 24);
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
        }

        private void UpdateStatsMonthLabel()
        {
            if (_statsMonthCursor == DateTime.MinValue)
            {
                _statsMonthCursor = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            }

            if (string.Equals(_currentLanguage, AppLanguage.Chinese, StringComparison.OrdinalIgnoreCase))
            {
                _statsMonthLabel.Text = _statsMonthCursor.ToString("yyyy年MM月", CultureInfo.InvariantCulture);
            }
            else
            {
                _statsMonthLabel.Text = _statsMonthCursor.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            }

            UpdateStatsCalendarHintText();
            _statsCalendarPanel.Invalidate();
        }

        private void UpdateStatsCalendarHintText()
        {
            _statsCalendarHintLabel.Text = I18n.F(_currentLanguage, "stats_calendar_hint", _dailyMinimumMinutes);
        }

        private void OnStatsPrevMonthClicked(object sender, EventArgs e)
        {
            _statsMonthCursor = _statsMonthCursor.AddMonths(-1);
            UpdateStatsMonthLabel();
        }

        private void OnStatsNextMonthClicked(object sender, EventArgs e)
        {
            _statsMonthCursor = _statsMonthCursor.AddMonths(1);
            UpdateStatsMonthLabel();
        }

        private void OnStatsCalendarPanelPaint(object sender, PaintEventArgs e)
        {
            var rect = _statsCalendarPanel.ClientRectangle;
            if (rect.Width <= 10 || rect.Height <= 10)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.FromArgb(250, 252, 255));

            var weekNames = string.Equals(_currentLanguage, AppLanguage.Chinese, StringComparison.OrdinalIgnoreCase)
                ? new[] { "一", "二", "三", "四", "五", "六", "日" }
                : new[] { "M", "T", "W", "T", "F", "S", "S" };

            var weekHeaderHeight = 24;
            var gridTop = weekHeaderHeight + 4;
            var month = new DateTime(_statsMonthCursor.Year, _statsMonthCursor.Month, 1);
            var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
            var offset = ((int)month.DayOfWeek + 6) % 7;
            var totalCells = offset + daysInMonth;
            var rows = (int)Math.Ceiling(totalCells / 7.0);
            if (rows < 5)
            {
                rows = 5;
            }

            var cellWidth = rect.Width / 7;
            var cellHeight = (rect.Height - gridTop - 2) / rows;
            if (cellWidth <= 0 || cellHeight <= 0)
            {
                return;
            }

            using (var weekBrush = new SolidBrush(Color.FromArgb(86, 104, 132)))
            using (var weekFont = new Font("Microsoft YaHei UI", 9, FontStyle.Bold))
            {
                for (var i = 0; i < 7; i++)
                {
                    var weekRect = new Rectangle(i * cellWidth, 0, cellWidth, weekHeaderHeight);
                    DrawCenteredText(e.Graphics, weekNames[i], weekFont, weekBrush, weekRect);
                }
            }

            var today = DateTime.Today;
            using (var dayFont = new Font("Microsoft YaHei UI", 9, FontStyle.Bold))
            using (var minuteFont = new Font("Consolas", 8, FontStyle.Regular))
            using (var borderPen = new Pen(Color.FromArgb(218, 226, 238)))
            using (var todayPen = new Pen(Color.FromArgb(38, 102, 183), 2))
            using (var dayTextBrush = new SolidBrush(Color.FromArgb(42, 63, 94)))
            using (var minuteTextBrush = new SolidBrush(Color.FromArgb(77, 93, 122)))
            {
                for (var day = 1; day <= daysInMonth; day++)
                {
                    var index = offset + day - 1;
                    var row = index / 7;
                    var col = index % 7;
                    var cellRect = new Rectangle(
                        col * cellWidth + 2,
                        gridTop + row * cellHeight + 2,
                        Math.Max(12, cellWidth - 4),
                        Math.Max(12, cellHeight - 4));

                    var date = month.AddDays(day - 1);
                    var dayMinutes = GetDayFocusMinutes(date);
                    var fillColor = GetStatsDayColor(date, dayMinutes, today);
                    using (var fillBrush = new SolidBrush(fillColor))
                    using (var path = CreateRoundedPath(cellRect, 8))
                    {
                        e.Graphics.FillPath(fillBrush, path);
                        e.Graphics.DrawPath(borderPen, path);
                        if (date == today)
                        {
                            e.Graphics.DrawPath(todayPen, path);
                        }
                    }

                    var dayRect = new Rectangle(cellRect.X, cellRect.Y + 1, cellRect.Width, 18);
                    DrawCenteredText(e.Graphics, day.ToString(CultureInfo.InvariantCulture), dayFont, dayTextBrush, dayRect);

                    var minsText = FormatMinutes(dayMinutes);
                    var minsRect = new Rectangle(cellRect.X + 2, cellRect.Bottom - 17, cellRect.Width - 4, 14);
                    DrawCenteredText(e.Graphics, minsText, minuteFont, minuteTextBrush, minsRect);
                }
            }
        }

        private static void DrawCenteredText(Graphics graphics, string text, Font font, Brush brush, Rectangle rect)
        {
            using (var format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                graphics.DrawString(text, font, brush, rect, format);
            }
        }

        private double GetDayFocusMinutes(DateTime date)
        {
            if (_dailyFocusByDate == null)
            {
                return 0;
            }

            double value;
            if (_dailyFocusByDate.TryGetValue(date.Date, out value))
            {
                return value;
            }

            return 0;
        }

        private Color GetStatsDayColor(DateTime date, double minutes, DateTime today)
        {
            if (date.Date > today.Date)
            {
                return Color.FromArgb(246, 248, 252);
            }

            if (minutes <= 0)
            {
                return Color.FromArgb(252, 223, 223);
            }

            if (minutes >= _dailyMinimumMinutes)
            {
                return Color.FromArgb(222, 245, 228);
            }

            return Color.FromArgb(255, 242, 204);
        }

        private void SetActiveSection(HomeSection section)
        {
            _activeSection = section;
            UpdateNavButtonStates();
            UpdateCurrentSectionSubtitle();
            UpdateTopTabStates(true);
            LayoutControls();
            if (_activeSection == HomeSection.Stats)
            {
                ScheduleDeferredStatsLayout();
            }
        }

        private void ScheduleDeferredStatsLayout()
        {
            if (_deferredStatsLayoutPending || !IsHandleCreated)
            {
                return;
            }

            _deferredStatsLayoutPending = true;
            BeginInvoke((MethodInvoker)delegate
            {
                _deferredStatsLayoutPending = false;
                if (IsDisposed || _activeSection != HomeSection.Stats)
                {
                    return;
                }

                LayoutControls();
                _statsRightPanel.Invalidate();
                _statsTodayTasksPanel.Invalidate();
                _statsMetricsPanel.Invalidate();
            });
        }

        private void UpdateNavButtonStates()
        {
            StyleSidebarNavButton(_navBasicButton, _activeSection == HomeSection.Basic);
            StyleSidebarNavButton(_navTasksButton, _activeSection == HomeSection.Tasks);
            StyleSidebarNavButton(_navStatsButton, _activeSection == HomeSection.Stats);
            StyleSidebarNavButton(_navDisplayButton, _activeSection == HomeSection.Display);
            StyleSidebarNavButton(_navHistoryButton, false);
        }

        private void UpdateTopTabStates(bool todayActive)
        {
            StyleTopTabButton(_tabTodayButton, todayActive);
            StyleTopTabButton(_tabHistoryButton, !todayActive);
        }

        private void UpdateCurrentSectionSubtitle()
        {
            if (_activeSection == HomeSection.Tasks)
            {
                _subtitleLabel.Text = I18n.T(_currentLanguage, "nav_task_list");
                return;
            }

            if (_activeSection == HomeSection.Stats)
            {
                _subtitleLabel.Text = I18n.T(_currentLanguage, "nav_time_stats");
                return;
            }

            if (_activeSection == HomeSection.Display)
            {
                _subtitleLabel.Text = I18n.T(_currentLanguage, "nav_settings");
                return;
            }

            _subtitleLabel.Text = I18n.T(_currentLanguage, "nav_home");
        }

        private int GetControlHeight()
        {
            var height = _languageCombo.PreferredSize.Height;
            if (height < 28)
            {
                height = 28;
            }

            return height;
        }

        private void InitializeLanguageItems(string configuredLanguage)
        {
            var selectedLanguage = AppLanguage.Normalize(configuredLanguage);
            _suppressLanguageEvent = true;
            _languageCombo.Items.Clear();
            _languageCombo.Items.Add(I18n.T(selectedLanguage, "language_option_zh"));
            _languageCombo.Items.Add(I18n.T(selectedLanguage, "language_option_en"));
            _languageCombo.SelectedIndex = selectedLanguage == AppLanguage.Chinese ? 0 : 1;
            _suppressLanguageEvent = false;
            _currentLanguage = selectedLanguage;
        }

        private void RefreshPositionItems(string selectedCode)
        {
            var code = NormalizePosition(selectedCode);
            _positionCombo.Items.Clear();
            _positionCombo.Items.Add(I18n.T(_currentLanguage, "position_top"));
            _positionCombo.Items.Add(I18n.T(_currentLanguage, "position_center"));
            _positionCombo.Items.Add(I18n.T(_currentLanguage, "position_bottom"));
            CountdownPosition = code;
        }

        private void RefreshWallpaperSourceItems(string selectedCode)
        {
            var code = NormalizeWallpaperSource(selectedCode);
            _wallpaperSourceCombo.Items.Clear();
            _wallpaperSourceCombo.Items.Add(I18n.T(_currentLanguage, "wallpaper_source_auto"));
            _wallpaperSourceCombo.Items.Add(I18n.T(_currentLanguage, "wallpaper_source_file"));
            _wallpaperSourceCombo.Items.Add(I18n.T(_currentLanguage, "wallpaper_source_folder"));
            WallpaperSource = code;
        }

        private void RefreshTaskModeItems(string selectedCode)
        {
            var normalized = TaskModeHelper.Normalize(selectedCode);
            _taskModeCombo.Items.Clear();
            for (var i = 0; i < _taskModeCodes.Length; i++)
            {
                _taskModeCombo.Items.Add(TaskModeHelper.ToLocalizedText(_currentLanguage, _taskModeCodes[i]));
            }

            TaskMode = normalized;
        }

        private void ApplyLanguage(string language, bool resetTip)
        {
            _currentLanguage = AppLanguage.Normalize(language);

            var selectedPositionCode = CountdownPosition;
            var selectedLanguageCode = _currentLanguage;
            var selectedWallpaperSourceCode = WallpaperSource;
            var selectedTaskModeCode = TaskMode;

            Text = I18n.T(_currentLanguage, "win_title");
            _titleLabel.Text = string.Empty;
            _subtitleLabel.Text = I18n.T(_currentLanguage, "nav_home");
            _basicCardTitle.Text = I18n.T(_currentLanguage, "section_task_manager");
            _displayCardTitle.Text = I18n.T(_currentLanguage, "section_display");
            _statsCardTitle.Text = I18n.T(_currentLanguage, "section_stats");
            _tabTodayButton.Text = I18n.T(_currentLanguage, "top_tab_today_goal");
            _tabHistoryButton.Text = I18n.T(_currentLanguage, "top_tab_history");
            _navBasicButton.Text = I18n.T(_currentLanguage, "nav_home");
            _navTasksButton.Text = I18n.T(_currentLanguage, "nav_task_list");
            _navStatsButton.Text = I18n.T(_currentLanguage, "nav_time_stats");
            _navDisplayButton.Text = I18n.T(_currentLanguage, "nav_settings");
            _navHistoryButton.Text = I18n.T(_currentLanguage, "nav_history");
            _sidebarLogoLabel.Text = "自律给我自由";

            _languageLabel.Text = I18n.T(_currentLanguage, "label_language");
            _wallpaperSourceLabel.Text = I18n.T(_currentLanguage, "label_wallpaper_source");
            _wallpaperLabel.Text = I18n.T(_currentLanguage, "label_wallpaper");
            _lockMinutesLabel.Text = I18n.T(_currentLanguage, "label_lock_minutes");
            _passwordLabel.Text = I18n.T(_currentLanguage, "label_password");
            _fontSizeLabel.Text = I18n.T(_currentLanguage, "label_font_size");
            _colorLabel.Text = I18n.T(_currentLanguage, "label_color");
            _positionLabel.Text = I18n.T(_currentLanguage, "label_position");
            _todayLabel.Text = I18n.T(_currentLanguage, "label_today_focus");
            _weekLabel.Text = I18n.T(_currentLanguage, "label_week_focus");
            _monthLabel.Text = I18n.T(_currentLanguage, "label_month_focus");
            _yearLabel.Text = I18n.T(_currentLanguage, "label_year_focus");
            _maxSingleLabel.Text = I18n.T(_currentLanguage, "label_max_single");
            _maxDayLabel.Text = I18n.T(_currentLanguage, "label_max_day");
            _maxWeekLabel.Text = I18n.T(_currentLanguage, "label_max_week");
            _maxMonthLabel.Text = I18n.T(_currentLanguage, "label_max_month");

            _browseButton.Text = I18n.T(_currentLanguage, "button_browse");
            _generatePasswordButton.Text = I18n.T(_currentLanguage, "button_generate_password");
            _pickColorButton.Text = I18n.F(_currentLanguage, "button_color_prefix", ColorToHex(_countdownColor));
            _viewHistoryButton.Text = I18n.T(_currentLanguage, "button_view_history");
            UpdateCheckButtonText();
            UpdateVersionLabel();
            _startButton.Text = I18n.T(_currentLanguage, "button_start_lock");
            _exitButton.Text = I18n.T(_currentLanguage, "button_exit_app");
            _homeSessionMinutesLabel.Text = I18n.T(_currentLanguage, "home_session_minutes");
            _homeTodayTotalLabel.Text = I18n.T(_currentLanguage, "home_today_total");
            _statsDailyMinimumLabel.Text = I18n.T(_currentLanguage, "label_daily_minimum_focus");
            _taskListTitleLabel.Text = I18n.T(_currentLanguage, "task_list_title");
            _taskNameLabel.Text = I18n.T(_currentLanguage, "label_task_name");
            _taskModeLabel.Text = I18n.T(_currentLanguage, "label_task_mode");
            _taskEmptyLabel.Text = I18n.T(_currentLanguage, "task_list_empty");
            _taskAddButton.Text = I18n.T(_currentLanguage, "button_add_task");
            _homeTodayTasksTitleLabel.Text = I18n.T(_currentLanguage, "home_today_tasks_title");
            _homeTodayTaskEmptyLabel.Text = I18n.T(_currentLanguage, "task_today_panel_empty");
            _statsTodayTasksTitleLabel.Text = I18n.T(_currentLanguage, "task_today_panel_title");
            _statsTodayTaskEmptyLabel.Text = I18n.T(_currentLanguage, "task_today_panel_empty");
            _statsMetricsTitleLabel.Text = I18n.T(_currentLanguage, "stats_history_panel_title");
            UpdateHomeMinutesValueLabel(_homeLockMinutesSlider.Value);
            UpdateStatsCalendarHintText();
            _homeFooterLabel.Text = I18n.F(_currentLanguage, "home_focus_duration", FormatMinutes(30));

            _suppressLanguageEvent = true;
            _languageCombo.Items.Clear();
            _languageCombo.Items.Add(I18n.T(_currentLanguage, "language_option_zh"));
            _languageCombo.Items.Add(I18n.T(_currentLanguage, "language_option_en"));
            _languageCombo.SelectedIndex = selectedLanguageCode == AppLanguage.Chinese ? 0 : 1;
            _suppressLanguageEvent = false;

            RefreshPositionItems(selectedPositionCode);
            RefreshWallpaperSourceItems(selectedWallpaperSourceCode);
            RefreshTaskModeItems(selectedTaskModeCode);

            if (resetTip)
            {
                SetStatus(I18n.T(_currentLanguage, "status_tip"), false);
            }

            UpdateCurrentSectionSubtitle();
            UpdateNavButtonStates();
            UpdateTopTabStates(true);
            UpdateStatsMonthLabel();
            LayoutControls();
            UpdateSummaryValues();
            RefreshTaskGrid();
            RefreshHomeTodayTaskGrid();
            RefreshTodayTaskGrid();
        }

        private void UpdateSummaryValues()
        {
            if (_focusSummary == null)
            {
                _focusSummary = new FocusSummary();
            }

            _todayValue.Text = FormatMinutes(_focusSummary.TodayMinutes);
            _weekValue.Text = FormatMinutes(_focusSummary.WeekMinutes);
            _monthValue.Text = FormatMinutes(_focusSummary.MonthMinutes);
            _yearValue.Text = FormatMinutes(_focusSummary.YearMinutes);
            _maxSingleValue.Text = FormatMinutes(_focusSummary.MaxSingleMinutes);
            _maxDayValue.Text = FormatMinutes(_focusSummary.MaxDayMinutes);
            _maxWeekValue.Text = FormatMinutes(_focusSummary.MaxWeekMinutes);
            _maxMonthValue.Text = FormatMinutes(_focusSummary.MaxMonthMinutes);
            _homeTodayTotalValue.Text = FormatMinutes(_focusSummary.TodayMinutes);
            _statsCalendarPanel.Invalidate();

            var focusMinutes = _focusSummary.TodayMinutes;
            if (focusMinutes <= 0)
            {
                focusMinutes = 30;
            }

            _homeFooterLabel.Text = I18n.F(_currentLanguage, "home_focus_duration", FormatMinutes(focusMinutes));
        }

        private void UpdateVersionLabel()
        {
            var versionText = _appVersionText;
            if (string.IsNullOrWhiteSpace(versionText))
            {
                versionText = AppVersionInfo.DefaultVersion;
            }

            _versionLabel.Text = I18n.F(_currentLanguage, "label_version_value", versionText);
        }

        private void UpdateCheckButtonText()
        {
            if (_isCheckingUpdate)
            {
                _checkUpdateButton.Text = I18n.T(_currentLanguage, "button_checking_update");
                return;
            }

            _checkUpdateButton.Text = I18n.T(_currentLanguage, "button_check_update");
        }

        private void RefreshTaskGrid()
        {
            if (_taskGrid == null)
            {
                return;
            }

            _taskGrid.Rows.Clear();
            _taskGrid.Columns["task_title"].HeaderText = I18n.T(_currentLanguage, "task_col_name");
            _taskGrid.Columns["task_mode"].HeaderText = I18n.T(_currentLanguage, "task_col_mode");
            _taskGrid.Columns["task_today"].HeaderText = I18n.T(_currentLanguage, "task_col_today_status");

            var deleteColumn = _taskGrid.Columns[TaskGridDeleteColumnName] as DataGridViewButtonColumn;
            if (deleteColumn != null)
            {
                deleteColumn.HeaderText = I18n.T(_currentLanguage, "task_col_action");
                deleteColumn.Text = I18n.T(_currentLanguage, "button_delete");
            }

            for (var i = 0; i < _tasks.Count; i++)
            {
                var task = _tasks[i];
                if (task == null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.Title))
                {
                    continue;
                }

                var rowIndex = _taskGrid.Rows.Add(
                    task.Title,
                    TaskModeHelper.ToLocalizedText(_currentLanguage, task.Mode),
                    GetTodayStatusText(task),
                    I18n.T(_currentLanguage, "button_delete"));
                _taskGrid.Rows[rowIndex].Tag = task.TaskId;
            }

            _taskEmptyLabel.Visible = _taskGrid.Rows.Count == 0;
            _taskGrid.Visible = _taskGrid.Rows.Count > 0;
        }

        private void RefreshHomeTodayTaskGrid()
        {
            RefreshDailyStatusGrid(
                _homeTodayTaskGrid,
                _homeTodayTasksSummaryLabel,
                _homeTodayTaskEmptyLabel);
        }

        private void RefreshTodayTaskGrid()
        {
            RefreshDailyStatusGrid(
                _statsTodayTaskGrid,
                _statsTodayTasksSummaryLabel,
                _statsTodayTaskEmptyLabel);
        }

        private void RefreshDailyStatusGrid(DataGridView grid, Label summaryLabel, Label emptyLabel)
        {
            if (grid == null)
            {
                return;
            }

            grid.Rows.Clear();
            var titleColumn = grid.Columns.Count > 0 ? grid.Columns[0] : null;
            var modeColumn = grid.Columns.Count > 1 ? grid.Columns[1] : null;
            var statusColumn = grid.Columns.Count > 2 ? grid.Columns[2] : null;
            if (titleColumn != null)
            {
                titleColumn.HeaderText = I18n.T(_currentLanguage, "task_col_name");
                titleColumn.Visible = true;
            }

            if (modeColumn != null)
            {
                modeColumn.HeaderText = I18n.T(_currentLanguage, "task_col_mode");
                modeColumn.Visible = true;
            }

            if (statusColumn != null)
            {
                statusColumn.HeaderText = I18n.T(_currentLanguage, "task_col_today_status");
                statusColumn.Visible = true;
            }

            var completedCount = 0;
            for (var i = 0; i < _todayTaskStatuses.Count; i++)
            {
                var status = _todayTaskStatuses[i];
                if (status == null)
                {
                    continue;
                }

                if (status.Completed)
                {
                    completedCount++;
                }

                var rowIndex = grid.Rows.Add(
                    status.Title,
                    TaskModeHelper.ToLocalizedText(_currentLanguage, status.Mode),
                    status.Completed
                        ? I18n.T(_currentLanguage, "task_today_status_completed")
                        : I18n.T(_currentLanguage, "task_today_status_pending"));

                var row = grid.Rows[rowIndex];
                row.DefaultCellStyle.ForeColor = status.Completed
                    ? Color.FromArgb(44, 112, 68)
                    : Color.FromArgb(168, 92, 46);
            }

            if (summaryLabel != null)
            {
                if (_todayTaskStatuses.Count > 0)
                {
                    summaryLabel.Text = I18n.F(_currentLanguage, "task_today_panel_summary", completedCount, _todayTaskStatuses.Count);
                }
                else
                {
                    summaryLabel.Text = string.Empty;
                }
            }

            if (emptyLabel != null)
            {
                emptyLabel.Visible = grid.Rows.Count == 0;
            }

            grid.Visible = grid.Rows.Count > 0;
        }

        private string GetTodayStatusText(TaskDefinition task)
        {
            if (task == null)
            {
                return "-";
            }

            for (var i = 0; i < _todayTaskStatuses.Count; i++)
            {
                var status = _todayTaskStatuses[i];
                if (status == null)
                {
                    continue;
                }

                if (string.Equals(status.TaskId, task.TaskId, StringComparison.OrdinalIgnoreCase))
                {
                    return status.Completed
                        ? I18n.T(_currentLanguage, "task_today_status_completed")
                        : I18n.T(_currentLanguage, "task_today_status_pending");
                }
            }

            return I18n.T(_currentLanguage, "task_today_status_not_due");
        }

        private void ClearTaskInputs()
        {
            _taskTitleInput.Clear();
            TaskMode = TaskModeHelper.Daily;
            _taskTitleInput.Focus();
        }

        private void RunWithoutConfigChangedNotification(Action action)
        {
            var previous = _suppressConfigChangedEvent;
            _suppressConfigChangedEvent = true;
            try
            {
                if (action != null)
                {
                    action();
                }
            }
            finally
            {
                _suppressConfigChangedEvent = previous;
            }
        }

        private AppConfig BuildCurrentConfig()
        {
            var lockMinutes = _homeLockMinutesSlider.Value;

            var config = new AppConfig();
            config.WallpaperPath = WallpaperPath;
            config.WallpaperSource = WallpaperSource;
            config.LockMinutes = lockMinutes;
            config.UnlockPassword = UnlockPassword;
            config.CountdownFontSize = CountdownFontSize;
            config.CountdownColorHex = CountdownColorHex;
            config.CountdownPosition = CountdownPosition;
            config.Language = SelectedLanguage;
            config.DailyMinimumMinutes = _dailyMinimumMinutes;
            config.UpdateManifestUrl = _updateManifestUrl;
            return config;
        }

        private void NotifyConfigChanged()
        {
            if (_suppressConfigChangedEvent || _configChangedAction == null)
            {
                return;
            }

            _configChangedAction(BuildCurrentConfig());
        }

        private void OnConfigInputChanged(object sender, EventArgs e)
        {
            NotifyConfigChanged();
        }

        private void OnTaskTitleInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            OnTaskAddClicked(sender, EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void OnTaskAddClicked(object sender, EventArgs e)
        {
            if (_addTaskAction == null)
            {
                return;
            }

            var title = _taskTitleInput.Text == null ? string.Empty : _taskTitleInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                SetStatus(I18n.T(_currentLanguage, "status_task_name_empty"), true);
                _taskTitleInput.Focus();
                return;
            }

            if (_addTaskAction(title, TaskMode))
            {
                ClearTaskInputs();
            }
        }

        private void OnTaskGridCellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_deleteTaskAction == null || e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            if (!string.Equals(_taskGrid.Columns[e.ColumnIndex].Name, TaskGridDeleteColumnName, StringComparison.Ordinal))
            {
                return;
            }

            var row = _taskGrid.Rows[e.RowIndex];
            var taskId = row == null ? string.Empty : (row.Tag as string);
            if (string.IsNullOrWhiteSpace(taskId))
            {
                return;
            }

            _deleteTaskAction(taskId);
        }

        private void SetHomeLockMinutes(int minutes)
        {
            var safe = Math.Max(1, Math.Min(720, minutes));
            if (_lockMinutesInput.Value != safe)
            {
                _lockMinutesInput.Value = safe;
            }

            if (_homeLockMinutesInput.Value != safe)
            {
                _homeLockMinutesInput.Value = safe;
            }

            if (_homeLockMinutesSlider.Value != safe)
            {
                _homeLockMinutesSlider.Value = safe;
            }

            UpdateHomeMinutesValueLabel(safe);
        }

        private void UpdateHomeMinutesValueLabel(int minutes)
        {
            _homeLockMinutesValueLabel.Text = I18n.F(_currentLanguage, "home_minutes_value", minutes);
        }

        private string FormatMinutes(double minutes)
        {
            var rounded = (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
            if (rounded < 0)
            {
                rounded = 0;
            }

            var hours = rounded / 60;
            var mins = rounded % 60;
            var isChinese = string.Equals(_currentLanguage, AppLanguage.Chinese, StringComparison.OrdinalIgnoreCase);

            if (isChinese)
            {
                if (hours > 0 && mins > 0)
                {
                    return hours + "小时" + mins + "分钟";
                }

                if (hours > 0)
                {
                    return hours + "小时";
                }

                return mins + "分钟";
            }

            if (hours > 0 && mins > 0)
            {
                return hours + "h " + mins + "m";
            }

            if (hours > 0)
            {
                return hours + "h";
            }

            return mins + "m";
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            LayoutControls();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);

            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bubbleBrush = new SolidBrush(Color.FromArgb(78, 157, 207, 255)))
            {
                graphics.FillEllipse(bubbleBrush, 160, -120, 260, 180);
                graphics.FillEllipse(bubbleBrush, -120, 520, 180, 180);
                graphics.FillEllipse(bubbleBrush, ClientSize.Width - 140, 220, 210, 210);
            }
        }

        private void OnTodayTabClicked(object sender, EventArgs e)
        {
            UpdateTopTabStates(true);
        }

        private void OnHistoryTabClicked(object sender, EventArgs e)
        {
            UpdateTopTabStates(false);
            OnViewHistoryClicked(sender, e);
        }

        private void OnBasicNavClicked(object sender, EventArgs e)
        {
            SetActiveSection(HomeSection.Basic);
        }

        private void OnTasksNavClicked(object sender, EventArgs e)
        {
            SetActiveSection(HomeSection.Tasks);
        }

        private void OnStatsNavClicked(object sender, EventArgs e)
        {
            SetActiveSection(HomeSection.Stats);
        }

        private void OnDisplayNavClicked(object sender, EventArgs e)
        {
            SetActiveSection(HomeSection.Display);
        }

        private void OnNavHistoryClicked(object sender, EventArgs e)
        {
            OnViewHistoryClicked(sender, e);
        }

        private void OnHomeIconClicked(object sender, EventArgs e)
        {
            var tile = sender as Button;
            if (tile == null || !(tile.Tag is int))
            {
                return;
            }

            var index = (int)tile.Tag;
            if (index == 0)
            {
                OnStartClicked(sender, e);
                return;
            }

            if (index == 1)
            {
                OnBrowseClicked(sender, e);
                return;
            }

            if (index == 2)
            {
                OnViewHistoryClicked(sender, e);
                return;
            }

            if (index == 3)
            {
                OnCheckUpdateClicked(sender, e);
                return;
            }

            if (index == 7)
            {
                OnExitClicked(sender, e);
            }
        }

        private void OnLanguageSelectionChanged(object sender, EventArgs e)
        {
            if (_suppressLanguageEvent)
            {
                return;
            }

            RunWithoutConfigChangedNotification(delegate
            {
                ApplyLanguage(SelectedLanguage, true);
            });
            NotifyConfigChanged();
        }

        private void OnLockMinutesInputChanged(object sender, EventArgs e)
        {
            var minutes = (int)_lockMinutesInput.Value;
            if (_homeLockMinutesInput.Value != minutes)
            {
                _homeLockMinutesInput.Value = minutes;
            }

            if (_homeLockMinutesSlider.Value != minutes)
            {
                _homeLockMinutesSlider.Value = minutes;
            }

            UpdateHomeMinutesValueLabel(minutes);
        }

        private void OnHomeMinutesSliderChanged(object sender, EventArgs e)
        {
            var minutes = _homeLockMinutesSlider.Value;
            if (_lockMinutesInput.Value != minutes)
            {
                _lockMinutesInput.Value = minutes;
            }

            if (_homeLockMinutesInput.Value != minutes)
            {
                _homeLockMinutesInput.Value = minutes;
            }

            UpdateHomeMinutesValueLabel(minutes);
            NotifyConfigChanged();
        }

        private void OnStatsDailyMinimumChanged(object sender, EventArgs e)
        {
            _dailyMinimumMinutes = (int)_statsDailyMinimumInput.Value;
            UpdateStatsCalendarHintText();
            _statsCalendarPanel.Invalidate();
            NotifyConfigChanged();
        }

        private void OnStartClicked(object sender, EventArgs e)
        {
            var lockMinutes = _homeLockMinutesSlider.Value;
            SetHomeLockMinutes(lockMinutes);

            var config = BuildCurrentConfig();

            if (_startAction != null)
            {
                _startAction(config);
            }
        }

        private void OnBrowseClicked(object sender, EventArgs e)
        {
            if (_browseAction != null)
            {
                _browseAction(WallpaperSource);
            }
        }

        private void OnGeneratePasswordClicked(object sender, EventArgs e)
        {
            UnlockPassword = GenerateRandomUnlockPassword(RandomPasswordLength);
            _unlockPasswordBox.SelectionStart = _unlockPasswordBox.TextLength;
            _unlockPasswordBox.SelectionLength = 0;
            _unlockPasswordBox.Focus();
            SetStatus(I18n.T(_currentLanguage, "status_password_generated"), false);
        }

        private void OnPickColorClicked(object sender, EventArgs e)
        {
            using (var dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = _countdownColor;
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    SetCountdownColor(dialog.Color);
                    NotifyConfigChanged();
                }
            }
        }

        private void OnViewHistoryClicked(object sender, EventArgs e)
        {
            UpdateTopTabStates(false);
            if (_viewHistoryAction != null)
            {
                _viewHistoryAction();
            }
        }

        private void OnCheckUpdateClicked(object sender, EventArgs e)
        {
            if (_checkUpdateAction != null)
            {
                _checkUpdateAction();
            }
        }

        private void OnExitClicked(object sender, EventArgs e)
        {
            if (_exitAction != null)
            {
                _exitAction();
            }
        }

        private void SetCountdownColor(Color color)
        {
            _countdownColor = Color.FromArgb(255, color.R, color.G, color.B);
            _colorPreview.BackColor = _countdownColor;
            _pickColorButton.Text = I18n.F(_currentLanguage, "button_color_prefix", ColorToHex(_countdownColor));
        }

        private static string NormalizePosition(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "Center";
            }

            var value = text.Trim();
            if (string.Equals(value, "Top", StringComparison.OrdinalIgnoreCase))
            {
                return "Top";
            }

            if (string.Equals(value, "Bottom", StringComparison.OrdinalIgnoreCase))
            {
                return "Bottom";
            }

            return "Center";
        }

        private static string NormalizeWallpaperSource(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "Auto";
            }

            var value = text.Trim();
            if (string.Equals(value, "File", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "image", StringComparison.OrdinalIgnoreCase))
            {
                return "File";
            }

            if (string.Equals(value, "Folder", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "directory", StringComparison.OrdinalIgnoreCase))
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
    }
}
