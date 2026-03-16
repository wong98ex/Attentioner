using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal sealed class LockOverlayForm : Form
    {
        private readonly Label _countdownLabel;
        private readonly Label _tipLabel;
        private readonly Label _footerLabel;
        private readonly Panel _unlockPanel;
        private readonly TextBox _unlockInput;
        private readonly Button _unlockButton;
        private readonly Label _unlockStatusLabel;
        private readonly Label _reasonLabel;
        private readonly TextBox _reasonInput;
        private readonly string _countdownPosition;
        private readonly string _language;
        private readonly Action<string, string> _unlockRequestAction;

        private Image _wallpaperImage;

        public bool AllowClose { get; set; }

        public LockOverlayForm(
            Screen screen,
            string wallpaperPath,
            int countdownFontSize,
            Color countdownColor,
            string countdownPosition,
            string language,
            bool showUnlockControls,
            Action<string, string> unlockRequestAction)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            ControlBox = false;
            MinimizeBox = false;
            MaximizeBox = false;
            BackColor = Color.Black;
            KeyPreview = true;

            _countdownPosition = NormalizePosition(countdownPosition);
            _language = AppLanguage.Normalize(language);
            _unlockRequestAction = unlockRequestAction;

            LoadWallpaper(wallpaperPath);

            _tipLabel = new Label();
            _tipLabel.TextAlign = ContentAlignment.MiddleCenter;
            _tipLabel.ForeColor = Color.FromArgb(255, countdownColor.R, countdownColor.G, countdownColor.B);
            _tipLabel.BackColor = Color.Transparent;
            _tipLabel.Font = new Font("Microsoft YaHei UI", 18, FontStyle.Regular);
            _tipLabel.Text = I18n.T(_language, "overlay_focus_running");

            _countdownLabel = new Label();
            _countdownLabel.TextAlign = ContentAlignment.MiddleCenter;
            _countdownLabel.ForeColor = Color.FromArgb(255, countdownColor.R, countdownColor.G, countdownColor.B);
            _countdownLabel.BackColor = Color.Transparent;
            _countdownLabel.Font = new Font("Consolas", Math.Max(24, Math.Min(180, countdownFontSize)), FontStyle.Bold);
            _countdownLabel.Text = "00:00:00";

            _footerLabel = new Label();
            _footerLabel.TextAlign = ContentAlignment.MiddleCenter;
            _footerLabel.ForeColor = Color.Silver;
            _footerLabel.Font = new Font("Microsoft YaHei UI", 11, FontStyle.Regular);
            _footerLabel.Text = I18n.T(_language, "overlay_footer");

            Controls.Add(_tipLabel);
            Controls.Add(_countdownLabel);
            Controls.Add(_footerLabel);

            if (showUnlockControls)
            {
                _unlockPanel = new Panel();
                _unlockPanel.BackColor = Color.FromArgb(120, 0, 0, 0);
                _unlockPanel.BorderStyle = BorderStyle.FixedSingle;

                var unlockTitle = new Label();
                unlockTitle.Text = I18n.T(_language, "overlay_unlock_title");
                unlockTitle.ForeColor = Color.White;
                unlockTitle.Font = new Font("Microsoft YaHei UI", 11, FontStyle.Bold);
                unlockTitle.TextAlign = ContentAlignment.MiddleLeft;
                unlockTitle.SetBounds(14, 8, 580, 24);

                _unlockInput = new TextBox();
                _unlockInput.UseSystemPasswordChar = true;
                _unlockInput.Font = new Font("Consolas", 13, FontStyle.Regular);
                _unlockInput.AutoSize = false;
                _unlockInput.SetBounds(14, 38, 400, 30);
                _unlockInput.MaxLength = 64;
                _unlockInput.KeyDown += OnUnlockInputKeyDown;

                _unlockButton = new Button();
                _unlockButton.Text = I18n.T(_language, "overlay_unlock_button");
                _unlockButton.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold);
                _unlockButton.SetBounds(430, 38, 140, 30);
                _unlockButton.BackColor = Color.FromArgb(43, 104, 255);
                _unlockButton.ForeColor = Color.White;
                _unlockButton.FlatStyle = FlatStyle.Flat;
                _unlockButton.FlatAppearance.BorderSize = 0;
                _unlockButton.Click += OnUnlockClicked;

                _reasonLabel = new Label();
                _reasonLabel.Text = I18n.T(_language, "overlay_reason_title");
                _reasonLabel.ForeColor = Color.Gainsboro;
                _reasonLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);
                _reasonLabel.TextAlign = ContentAlignment.MiddleLeft;
                _reasonLabel.SetBounds(14, 73, 560, 22);

                _reasonInput = new TextBox();
                _reasonInput.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
                _reasonInput.AutoSize = false;
                _reasonInput.SetBounds(14, 96, 556, 30);
                _reasonInput.MaxLength = 200;
                _reasonInput.KeyDown += OnReasonInputKeyDown;

                _unlockStatusLabel = new Label();
                _unlockStatusLabel.Text = string.Empty;
                _unlockStatusLabel.ForeColor = Color.FromArgb(255, 130, 130);
                _unlockStatusLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);
                _unlockStatusLabel.TextAlign = ContentAlignment.MiddleLeft;
                _unlockStatusLabel.SetBounds(14, 130, 560, 24);

                _unlockPanel.Controls.Add(unlockTitle);
                _unlockPanel.Controls.Add(_unlockInput);
                _unlockPanel.Controls.Add(_unlockButton);
                _unlockPanel.Controls.Add(_reasonLabel);
                _unlockPanel.Controls.Add(_reasonInput);
                _unlockPanel.Controls.Add(_unlockStatusLabel);
                Controls.Add(_unlockPanel);
            }

            FormClosing += OnFormClosing;
            FormClosed += OnFormClosed;
            Deactivate += OnFormDeactivate;
            Shown += OnFormShown;
            Resize += OnFormResize;

            UpdateDynamicLayout();
        }

        public void SetCountdown(TimeSpan remaining)
        {
            var safe = remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
            _countdownLabel.Text = safe.ToString(@"hh\:mm\:ss");
        }

        public void SetEndTime(DateTime localEndTime)
        {
            _tipLabel.Text = I18n.F(_language, "overlay_locked_until", localEndTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        public bool SetWallpaper(string wallpaperPath)
        {
            return LoadWallpaper(wallpaperPath);
        }

        public void ShowUnlockError(string message, bool focusReasonInput)
        {
            if (_unlockStatusLabel == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                _unlockStatusLabel.Text = I18n.T(_language, "status_password_incorrect");
            }
            else
            {
                _unlockStatusLabel.Text = message;
            }

            if (focusReasonInput)
            {
                if (_reasonInput != null)
                {
                    _reasonInput.Focus();
                }
            }
            else
            {
                if (_unlockInput != null)
                {
                    _unlockInput.Clear();
                    _unlockInput.Focus();
                }
            }
        }

        private void OnUnlockInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                TriggerUnlock();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnReasonInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                TriggerUnlock();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnUnlockClicked(object sender, EventArgs e)
        {
            TriggerUnlock();
        }

        private void TriggerUnlock()
        {
            if (_unlockRequestAction == null || _unlockInput == null)
            {
                return;
            }

            var reason = string.Empty;
            if (_reasonInput != null)
            {
                reason = _reasonInput.Text;
            }

            _unlockRequestAction(_unlockInput.Text, reason);
        }

        private void OnFormShown(object sender, EventArgs e)
        {
            Activate();
            if (_unlockInput != null)
            {
                _unlockInput.Focus();
            }
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            UpdateDynamicLayout();
        }

        private void UpdateDynamicLayout()
        {
            var width = ClientSize.Width;
            var height = ClientSize.Height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            var countdownHeight = Math.Max(96, _countdownLabel.Font.Height + 30);
            var countdownY = GetCountdownY(height, countdownHeight);
            _countdownLabel.SetBounds(0, countdownY, width, countdownHeight);

            var tipHeight = 48;
            var tipY = Math.Max(20, countdownY - tipHeight - 10);
            _tipLabel.SetBounds(0, tipY, width, tipHeight);

            _footerLabel.SetBounds(0, height - 38, width, 28);

            if (_unlockPanel != null)
            {
                var panelWidth = Math.Min(620, width - 40);
                var panelX = (width - panelWidth) / 2;
                var panelHeight = 166;
                var panelY = Math.Max(20, height - panelHeight - 60);
                _unlockPanel.SetBounds(panelX, panelY, panelWidth, panelHeight);

                if (_unlockInput != null && _unlockButton != null && _unlockStatusLabel != null && _reasonInput != null && _reasonLabel != null)
                {
                    var inputHeight = 30;
                    var inputWidth = Math.Max(220, panelWidth - 200);
                    var rightButtonX = inputWidth + 24;
                    var buttonWidth = panelWidth - inputWidth - 38;

                    _unlockInput.SetBounds(14, 38, inputWidth, inputHeight);
                    _unlockButton.SetBounds(rightButtonX, 38, buttonWidth, inputHeight);
                    _reasonLabel.SetBounds(14, 73, panelWidth - 28, 22);
                    _reasonInput.SetBounds(14, 96, panelWidth - 28, inputHeight);
                    _unlockStatusLabel.SetBounds(14, 130, panelWidth - 28, 24);
                }
            }
        }

        private int GetCountdownY(int formHeight, int countdownHeight)
        {
            if (string.Equals(_countdownPosition, "Top", StringComparison.OrdinalIgnoreCase))
            {
                return Math.Max(40, (int)(formHeight * 0.18));
            }

            if (string.Equals(_countdownPosition, "Bottom", StringComparison.OrdinalIgnoreCase))
            {
                return Math.Max(40, (int)(formHeight * 0.64));
            }

            return Math.Max(40, (formHeight - countdownHeight) / 2);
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

        private void OnFormDeactivate(object sender, EventArgs e)
        {
            if (!AllowClose)
            {
                Activate();
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
            }
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            ClearWallpaper();
        }

        private void ClearWallpaper()
        {
            BackgroundImage = null;
            if (_wallpaperImage != null)
            {
                _wallpaperImage.Dispose();
                _wallpaperImage = null;
            }
        }

        private bool LoadWallpaper(string wallpaperPath)
        {
            if (string.IsNullOrWhiteSpace(wallpaperPath) || !File.Exists(wallpaperPath))
            {
                ClearWallpaper();
                return false;
            }

            Bitmap nextWallpaper = null;
            try
            {
                using (var stream = new FileStream(wallpaperPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var image = Image.FromStream(stream))
                {
                    nextWallpaper = new Bitmap(image);
                }
            }
            catch
            {
                if (nextWallpaper != null)
                {
                    nextWallpaper.Dispose();
                }
                return false;
            }

            var oldWallpaper = _wallpaperImage;
            _wallpaperImage = nextWallpaper;
            BackgroundImage = _wallpaperImage;
            BackgroundImageLayout = ImageLayout.Stretch;
            if (oldWallpaper != null)
            {
                oldWallpaper.Dispose();
            }

            return true;
        }
    }
}
