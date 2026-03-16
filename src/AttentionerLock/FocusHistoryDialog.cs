using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal sealed class FocusHistoryDialog : Form
    {
        private readonly string _language;
        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly DataGridView _grid;
        private readonly Label _emptyLabel;
        private readonly Button _closeButton;

        public FocusHistoryDialog(string language, List<FocusSessionRecord> records)
        {
            _language = AppLanguage.Normalize(language);
            if (records == null)
            {
                records = new List<FocusSessionRecord>();
            }

            Text = I18n.T(_language, "history_title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = true;
            ClientSize = new Size(1040, 620);
            MinimumSize = new Size(860, 480);
            BackColor = Color.FromArgb(246, 247, 244);
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Keep default icon if extraction fails.
            }

            var headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 78;
            headerPanel.BackColor = Color.FromArgb(252, 252, 250);
            headerPanel.Padding = new Padding(18, 12, 18, 8);

            _titleLabel = new Label();
            _titleLabel.AutoSize = false;
            _titleLabel.Dock = DockStyle.Top;
            _titleLabel.Height = 36;
            _titleLabel.Font = new Font("Microsoft YaHei UI", 16, FontStyle.Bold);
            _titleLabel.ForeColor = Color.FromArgb(35, 46, 62);
            _titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            _titleLabel.Text = I18n.T(_language, "history_title");

            _subtitleLabel = new Label();
            _subtitleLabel.AutoSize = false;
            _subtitleLabel.Dock = DockStyle.Fill;
            _subtitleLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);
            _subtitleLabel.ForeColor = Color.FromArgb(98, 108, 124);
            _subtitleLabel.TextAlign = ContentAlignment.MiddleLeft;
            _subtitleLabel.Text = I18n.F(_language, "history_subtitle_count", records.Count);

            headerPanel.Controls.Add(_subtitleLabel);
            headerPanel.Controls.Add(_titleLabel);

            var bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 56;
            bottomPanel.Padding = new Padding(0, 10, 16, 10);
            bottomPanel.BackColor = Color.FromArgb(246, 247, 244);

            _closeButton = new Button();
            _closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _closeButton.Text = I18n.T(_language, "button_close");
            _closeButton.Size = new Size(120, 34);
            _closeButton.Location = new Point(bottomPanel.Width - _closeButton.Width, 10);
            _closeButton.FlatStyle = FlatStyle.Flat;
            _closeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 211, 219);
            _closeButton.FlatAppearance.BorderSize = 1;
            _closeButton.BackColor = Color.FromArgb(250, 250, 249);
            _closeButton.ForeColor = Color.FromArgb(66, 76, 92);
            _closeButton.Click += OnCloseClicked;
            bottomPanel.Controls.Add(_closeButton);
            bottomPanel.Resize += OnBottomPanelResize;

            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.BorderStyle = BorderStyle.FixedSingle;
            _grid.BackgroundColor = Color.White;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToOrderColumns = false;
            _grid.AllowUserToResizeRows = false;
            _grid.ReadOnly = true;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            _grid.RowTemplate.Height = 30;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersHeight = 34;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(55, 67, 85);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold);
            _grid.DefaultCellStyle.BackColor = Color.White;
            _grid.DefaultCellStyle.ForeColor = Color.FromArgb(52, 63, 80);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 236, 252);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(36, 48, 67);
            _grid.GridColor = Color.FromArgb(229, 233, 239);

            _grid.Columns.Add(CreateColumn("started", I18n.T(_language, "history_col_started"), 125, 150));
            _grid.Columns.Add(CreateColumn("ended", I18n.T(_language, "history_col_ended"), 125, 150));
            _grid.Columns.Add(CreateColumn("planned", I18n.T(_language, "history_col_planned"), 72, 85));
            _grid.Columns.Add(CreateColumn("actual", I18n.T(_language, "history_col_actual"), 72, 85));
            _grid.Columns.Add(CreateColumn("endType", I18n.T(_language, "history_col_end_type"), 90, 120));
            _grid.Columns.Add(CreateColumn("reason", I18n.T(_language, "history_col_reason"), 220, 330));

            _emptyLabel = new Label();
            _emptyLabel.Dock = DockStyle.Fill;
            _emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            _emptyLabel.Font = new Font("Microsoft YaHei UI", 11, FontStyle.Regular);
            _emptyLabel.ForeColor = Color.FromArgb(115, 123, 136);
            _emptyLabel.BackColor = Color.White;
            _emptyLabel.Text = I18n.T(_language, "history_empty");

            var contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(16, 12, 16, 12);
            contentPanel.BackColor = Color.FromArgb(246, 247, 244);
            contentPanel.Controls.Add(_grid);
            contentPanel.Controls.Add(_emptyLabel);

            Controls.Add(contentPanel);
            Controls.Add(bottomPanel);
            Controls.Add(headerPanel);

            PopulateRows(records);
        }

        private static DataGridViewTextBoxColumn CreateColumn(string name, string headerText, int minWidth, float fillWeight)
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

        private void PopulateRows(List<FocusSessionRecord> records)
        {
            records.Sort(CompareRecordsByTimeDesc);
            foreach (var record in records)
            {
                if (record == null)
                {
                    continue;
                }

                _grid.Rows.Add(
                    FormatDateTime(record.StartedAtLocal),
                    FormatDateTime(record.EndedAtLocal),
                    FormatMinutes(record.PlannedMinutes),
                    FormatMinutes(record.ActualMinutes),
                    GetEndTypeText(record.EndType),
                    FormatReason(record.EarlyEndReason));
            }

            _emptyLabel.Visible = _grid.Rows.Count == 0;
            _grid.Visible = _grid.Rows.Count > 0;
        }

        private int CompareRecordsByTimeDesc(FocusSessionRecord left, FocusSessionRecord right)
        {
            var leftTime = GetRecordTime(left);
            var rightTime = GetRecordTime(right);
            return rightTime.CompareTo(leftTime);
        }

        private static DateTime GetRecordTime(FocusSessionRecord record)
        {
            if (record == null)
            {
                return DateTime.MinValue;
            }

            if (record.StartedAtLocal != DateTime.MinValue)
            {
                return record.StartedAtLocal;
            }

            if (record.EndedAtLocal != DateTime.MinValue)
            {
                return record.EndedAtLocal;
            }

            return DateTime.MinValue;
        }

        private string FormatDateTime(DateTime value)
        {
            if (value == DateTime.MinValue)
            {
                return "-";
            }

            return value.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private string FormatMinutes(double value)
        {
            var rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            if (rounded < 0)
            {
                rounded = 0;
            }

            if (string.Equals(_language, AppLanguage.Chinese, StringComparison.OrdinalIgnoreCase))
            {
                return rounded + " 分钟";
            }

            return rounded + "m";
        }

        private string GetEndTypeText(string endType)
        {
            if (string.Equals(endType, "completed", StringComparison.OrdinalIgnoreCase))
            {
                return I18n.T(_language, "history_end_type_completed");
            }

            if (string.Equals(endType, "early_unlock", StringComparison.OrdinalIgnoreCase))
            {
                return I18n.T(_language, "history_end_type_early_unlock");
            }

            if (string.Equals(endType, "interrupted", StringComparison.OrdinalIgnoreCase))
            {
                return I18n.T(_language, "history_end_type_interrupted");
            }

            if (string.IsNullOrWhiteSpace(endType))
            {
                return "-";
            }

            return endType;
        }

        private static string FormatReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return "-";
            }

            return reason.Trim();
        }

        private void OnBottomPanelResize(object sender, EventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null)
            {
                return;
            }

            _closeButton.Location = new Point(panel.ClientSize.Width - _closeButton.Width, 10);
        }

        private void OnCloseClicked(object sender, EventArgs e)
        {
            Close();
        }
    }
}
