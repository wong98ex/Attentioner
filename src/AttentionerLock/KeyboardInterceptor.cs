using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AttentionerLock
{
    internal sealed class KeyboardInterceptor : IDisposable
    {
        private const int WhKeyboardLl = 13;
        private const int WmKeyDown = 0x0100;
        private const int WmSysKeyDown = 0x0104;

        private const int VkLwin = 0x5B;
        private const int VkRwin = 0x5C;
        private const int VkApps = 0x5D;
        private const int VkTab = 0x09;
        private const int VkEsc = 0x1B;
        private const int VkF4 = 0x73;
        private const int VkSpace = 0x20;
        private const int VkMenu = 0x12;
        private const int VkControl = 0x11;
        private const int VkShift = 0x10;

        private readonly LowLevelKeyboardProc _proc;
        private IntPtr _hookId = IntPtr.Zero;

        public KeyboardInterceptor()
        {
            _proc = HookCallback;
        }

        public void Start()
        {
            if (_hookId != IntPtr.Zero)
            {
                return;
            }

            using (var process = Process.GetCurrentProcess())
            using (var module = process.MainModule)
            {
                _hookId = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(module.ModuleName), 0);
            }

            if (_hookId == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to install keyboard hook.");
            }
        }

        public void Stop()
        {
            if (_hookId == IntPtr.Zero)
            {
                return;
            }

            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WmKeyDown || wParam == (IntPtr)WmSysKeyDown))
            {
                var vkCode = Marshal.ReadInt32(lParam);
                var altPressed = IsPressed(VkMenu);
                var ctrlPressed = IsPressed(VkControl);
                var shiftPressed = IsPressed(VkShift);

                if (vkCode == VkLwin || vkCode == VkRwin || vkCode == VkApps)
                {
                    return (IntPtr)1;
                }

                if (altPressed && (vkCode == VkTab || vkCode == VkEsc || vkCode == VkF4 || vkCode == VkSpace))
                {
                    return (IntPtr)1;
                }

                if (ctrlPressed && vkCode == VkEsc)
                {
                    return (IntPtr)1;
                }

                if (ctrlPressed && shiftPressed && vkCode == VkEsc)
                {
                    return (IntPtr)1;
                }

                if (ctrlPressed && altPressed && vkCode == VkTab)
                {
                    return (IntPtr)1;
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private static bool IsPressed(int virtualKeyCode)
        {
            return (GetAsyncKeyState(virtualKeyCode) & 0x8000) != 0;
        }

        public void Dispose()
        {
            Stop();
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(
            int idHook,
            LowLevelKeyboardProc lpfn,
            IntPtr hMod,
            uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(
            IntPtr hhk,
            int nCode,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
    }
}
