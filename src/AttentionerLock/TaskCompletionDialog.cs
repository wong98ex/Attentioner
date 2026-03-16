using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AttentionerLock
{
    internal sealed class TaskCompletionDialog : Form
    {
        private readonly string _language;
        private readonly List<TaskDailyStatus> _statuses;
        private readonly Label _titleLabel;
        private readonly Label _messageLabel;
        private readonly CheckedListBox _taskList;
        private readonly Button _saveButton;
        private readonly Button _skipButton;

        public TaskCompletionDialog(string language, List<TaskDailyStatus> statuses)
        {
            _language = AppLanguage.Normalize(language);
            _statuses = CloneStatuses(statuses);

            Text = I18n.T(_language, "task_completion_title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(520, 420);
            BackColor = Color.FromArgb(247, 249, 252);
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Keep default icon.
            }

            _titleLabel = new Label();
            _titleLabel.SetBounds(20, 18, 480, 30);
            _titleLabel.Font = new Font("Microsoft YaHei UI", 15, FontStyle.Bold);
            _titleLabel.ForeColor = Color.FromArgb(24, 47, 89);
            _titleLabel.Text = I18n.T(_language, "task_completion_title");

            _messageLabel = new Label();
            _messageLabel.SetBounds(20, 56, 480, 44);
            _messageLabel.Font = new Font("Microsoft YaHei UI", 9, FontStyle.Regular);
            _messageLabel.ForeColor = Color.FromArgb(88, 101, 125);
            _messageLabel.Text = I18n.T(_language, "task_completion_message");

            _taskList = new CheckedListBox();
            _taskList.SetBounds(20, 108, 480, 246);
            _taskList.BorderStyle = BorderStyle.FixedSingle;
            _taskList.CheckOnClick = true;
            _taskList.BackColor = Color.White;
            _taskList.ForeColor = Color.FromArgb(40, 53, 76);
            _taskList.Font = new Font("Microsoft YaHei UI", 10, FontStyle.Regular);

            _saveButton = new Button();
            _saveButton.Text = I18n.T(_language, "button_save");
            _saveButton.SetBounds(380, 372, 120, 34);
            _saveButton.FlatStyle = FlatStyle.Flat;
            _saveButton.FlatAppearance.BorderSize = 0;
            _saveButton.BackColor = Color.FromArgb(48, 116, 230);
            _saveButton.ForeColor = Color.White;
            _saveButton.Click += OnSaveClicked;

            _skipButton = new Button();
            _skipButton.Text = I18n.T(_language, "button_skip");
            _skipButton.SetBounds(248, 372, 120, 34);
            _skipButton.FlatStyle = FlatStyle.Flat;
            _skipButton.FlatAppearance.BorderColor = Color.FromArgb(196, 208, 226);
            _skipButton.FlatAppearance.BorderSize = 1;
            _skipButton.BackColor = Color.FromArgb(251, 252, 254);
            _skipButton.ForeColor = Color.FromArgb(62, 77, 104);
            _skipButton.Click += OnSkipClicked;

            Controls.Add(_titleLabel);
            Controls.Add(_messageLabel);
            Controls.Add(_taskList);
            Controls.Add(_saveButton);
            Controls.Add(_skipButton);

            AcceptButton = _saveButton;
            CancelButton = _skipButton;

            PopulateTaskList();
        }

        public List<TaskDailyStatus> SelectedStatuses
        {
            get { return CloneStatuses(_statuses); }
        }

        private void PopulateTaskList()
        {
            _taskList.Items.Clear();
            for (var i = 0; i < _statuses.Count; i++)
            {
                var status = _statuses[i];
                var itemText = status.Title;
                if (!string.IsNullOrWhiteSpace(status.Mode))
                {
                    itemText += "  [" + TaskModeHelper.ToLocalizedText(_language, status.Mode) + "]";
                }

                _taskList.Items.Add(itemText, status.Completed);
            }
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            for (var i = 0; i < _statuses.Count; i++)
            {
                _statuses[i].Completed = _taskList.GetItemChecked(i);
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnSkipClicked(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private static List<TaskDailyStatus> CloneStatuses(List<TaskDailyStatus> statuses)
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

                var item = new TaskDailyStatus();
                item.TaskId = status.TaskId;
                item.Title = status.Title;
                item.Mode = status.Mode;
                item.DateLocal = status.DateLocal;
                item.Completed = status.Completed;
                results.Add(item);
            }

            return results;
        }
    }
}
