param(
    [Parameter(Mandatory = $false)]
    [string]$UnlockCode = "focus-1234"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$keyboardBlockerSource = @"
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

public static class KeyboardBlocker
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private static IntPtr _hookId = IntPtr.Zero;
    private static LowLevelKeyboardProc _proc = HookCallback;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    public static void Start()
    {
        if (_hookId != IntPtr.Zero)
        {
            return;
        }

        using (Process process = Process.GetCurrentProcess())
        using (ProcessModule module = process.MainModule)
        {
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(module.ModuleName), 0);
            if (_hookId == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to install keyboard hook.");
            }
        }
    }

    public static void Stop()
    {
        if (_hookId == IntPtr.Zero)
        {
            return;
        }

        UnhookWindowsHookEx(_hookId);
        _hookId = IntPtr.Zero;
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam.ToInt32() == WM_KEYDOWN || wParam.ToInt32() == WM_SYSKEYDOWN))
        {
            int vkCode = Marshal.ReadInt32(lParam);
            bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
            bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;

            if (vkCode == 0x5B || vkCode == 0x5C || vkCode == 0x5D)
            {
                return (IntPtr)1;
            }

            if (alt && (vkCode == 0x09 || vkCode == 0x1B || vkCode == 0x73 || vkCode == 0x20))
            {
                return (IntPtr)1;
            }

            if (ctrl && vkCode == 0x1B)
            {
                return (IntPtr)1;
            }

            if (ctrl && alt && vkCode == 0x09)
            {
                return (IntPtr)1;
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
}
"@

Add-Type -TypeDefinition $keyboardBlockerSource -Language CSharp
[System.Windows.Forms.Application]::EnableVisualStyles()

$script:allowExit = $false
$script:allForms = New-Object 'System.Collections.Generic.List[System.Windows.Forms.Form]'
$script:primaryForm = $null

function New-LockForm {
    param(
        [Parameter(Mandatory = $true)]
        [System.Windows.Forms.Screen]$Screen,
        [Parameter(Mandatory = $true)]
        [bool]$IsPrimary
    )

    $form = New-Object System.Windows.Forms.Form
    $form.FormBorderStyle = [System.Windows.Forms.FormBorderStyle]::None
    $form.StartPosition = [System.Windows.Forms.FormStartPosition]::Manual
    $form.Bounds = $Screen.Bounds
    $form.BackColor = [System.Drawing.Color]::FromArgb(16, 16, 16)
    $form.TopMost = $true
    $form.ShowInTaskbar = $false
    $form.ControlBox = $false
    $form.MinimizeBox = $false
    $form.MaximizeBox = $false
    $form.KeyPreview = $true

    $form.Add_FormClosing({
        param($sender, $e)
        if (-not $script:allowExit) {
            $e.Cancel = $true
        }
    })

    $form.Add_Deactivate({
        param($sender, $e)
        if (-not $script:allowExit) {
            $sender.TopMost = $true
            $sender.Activate()
        }
    })

    if ($IsPrimary) {
        $layout = New-Object System.Windows.Forms.TableLayoutPanel
        $layout.Dock = [System.Windows.Forms.DockStyle]::Fill
        $layout.ColumnCount = 1
        $layout.RowCount = 8
        $layout.BackColor = [System.Drawing.Color]::Transparent

        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 18)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 62)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 40)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 56)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 56)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 36)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 32)))
        $layout.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 40)))

        $title = New-Object System.Windows.Forms.Label
        $title.Text = "Focus mode is active"
        $title.ForeColor = [System.Drawing.Color]::White
        $title.Font = New-Object System.Drawing.Font("Segoe UI", 30, [System.Drawing.FontStyle]::Bold)
        $title.Dock = [System.Windows.Forms.DockStyle]::Fill
        $title.TextAlign = [System.Drawing.ContentAlignment]::MiddleCenter

        $subtitle = New-Object System.Windows.Forms.Label
        $subtitle.Text = "Enter unlock code to exit"
        $subtitle.ForeColor = [System.Drawing.Color]::FromArgb(200, 200, 200)
        $subtitle.Font = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Regular)
        $subtitle.Dock = [System.Windows.Forms.DockStyle]::Fill
        $subtitle.TextAlign = [System.Drawing.ContentAlignment]::MiddleCenter

        $codeInput = New-Object System.Windows.Forms.TextBox
        $codeInput.Font = New-Object System.Drawing.Font("Consolas", 18, [System.Drawing.FontStyle]::Regular)
        $codeInput.Width = 320
        $codeInput.Anchor = [System.Windows.Forms.AnchorStyles]::None
        $codeInput.UseSystemPasswordChar = $true
        $codeInput.MaxLength = 80

        $unlockButton = New-Object System.Windows.Forms.Button
        $unlockButton.Text = "Unlock and Exit"
        $unlockButton.Font = New-Object System.Drawing.Font("Segoe UI", 13, [System.Drawing.FontStyle]::Bold)
        $unlockButton.Width = 320
        $unlockButton.Height = 42
        $unlockButton.Anchor = [System.Windows.Forms.AnchorStyles]::None
        $unlockButton.BackColor = [System.Drawing.Color]::FromArgb(43, 104, 255)
        $unlockButton.ForeColor = [System.Drawing.Color]::White
        $unlockButton.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat

        $statusLabel = New-Object System.Windows.Forms.Label
        $statusLabel.Text = "Default unlock code: focus-1234"
        $statusLabel.ForeColor = [System.Drawing.Color]::FromArgb(150, 150, 150)
        $statusLabel.Font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Regular)
        $statusLabel.Dock = [System.Windows.Forms.DockStyle]::Fill
        $statusLabel.TextAlign = [System.Drawing.ContentAlignment]::MiddleCenter

        $footer = New-Object System.Windows.Forms.Label
        $footer.Text = "Ctrl+Alt+Del is a system secure key and cannot be blocked."
        $footer.ForeColor = [System.Drawing.Color]::FromArgb(122, 122, 122)
        $footer.Font = New-Object System.Drawing.Font("Segoe UI", 9, [System.Drawing.FontStyle]::Regular)
        $footer.Dock = [System.Windows.Forms.DockStyle]::Fill
        $footer.TextAlign = [System.Drawing.ContentAlignment]::MiddleCenter

        $tryUnlock = {
            if ($codeInput.Text -ceq $UnlockCode) {
                $script:allowExit = $true
                foreach ($lockForm in @($script:allForms)) {
                    if (-not $lockForm.IsDisposed) {
                        $lockForm.Close()
                    }
                }
            }
            else {
                $statusLabel.Text = "Wrong code, try again."
                $statusLabel.ForeColor = [System.Drawing.Color]::FromArgb(255, 120, 120)
                $codeInput.Clear()
            }
        }

        $unlockButton.Add_Click($tryUnlock)
        $codeInput.Add_KeyDown({
            param($sender, $e)
            if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Enter) {
                & $tryUnlock
                $e.Handled = $true
                $e.SuppressKeyPress = $true
            }
        })

        $form.Add_Shown({
            param($sender, $e)
            $sender.Activate()
            $codeInput.Focus()
        })

        $layout.Controls.Add((New-Object System.Windows.Forms.Panel), 0, 0) | Out-Null
        $layout.Controls.Add($title, 0, 1) | Out-Null
        $layout.Controls.Add($subtitle, 0, 2) | Out-Null
        $layout.Controls.Add($codeInput, 0, 3) | Out-Null
        $layout.Controls.Add($unlockButton, 0, 4) | Out-Null
        $layout.Controls.Add($statusLabel, 0, 5) | Out-Null
        $layout.Controls.Add((New-Object System.Windows.Forms.Panel), 0, 6) | Out-Null
        $layout.Controls.Add($footer, 0, 7) | Out-Null

        $form.Controls.Add($layout)
    }

    return $form
}

$screens = [System.Windows.Forms.Screen]::AllScreens
$primaryScreen = [System.Windows.Forms.Screen]::PrimaryScreen

foreach ($screen in $screens) {
    $isPrimary = $screen.DeviceName -eq $primaryScreen.DeviceName
    $lockForm = New-LockForm -Screen $screen -IsPrimary:$isPrimary
    $script:allForms.Add($lockForm)
    if ($isPrimary) {
        $script:primaryForm = $lockForm
    }
}

if ($null -eq $script:primaryForm) {
    throw "Primary screen form was not created."
}

$enforceTimer = New-Object System.Windows.Forms.Timer
$enforceTimer.Interval = 250
$enforceTimer.Add_Tick({
    if ($script:allowExit) {
        return
    }

    foreach ($lockForm in @($script:allForms)) {
        if ($lockForm.IsDisposed) {
            continue
        }

        if ($lockForm.WindowState -eq [System.Windows.Forms.FormWindowState]::Minimized) {
            $lockForm.WindowState = [System.Windows.Forms.FormWindowState]::Normal
        }

        if (-not $lockForm.TopMost) {
            $lockForm.TopMost = $true
        }
    }

    if (-not $script:primaryForm.IsDisposed) {
        $script:primaryForm.Activate()
    }
})

try {
    [KeyboardBlocker]::Start()
    $enforceTimer.Start()

    foreach ($lockForm in @($script:allForms)) {
        if ($lockForm -ne $script:primaryForm) {
            $lockForm.Show()
        }
    }

    [System.Windows.Forms.Application]::Run($script:primaryForm)
}
finally {
    $enforceTimer.Stop()
    [KeyboardBlocker]::Stop()

    foreach ($lockForm in @($script:allForms)) {
        if (-not $lockForm.IsDisposed) {
            $lockForm.Dispose()
        }
    }
}
