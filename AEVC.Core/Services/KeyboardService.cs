using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;

namespace AEVC.Core.Services
{
    public class KeyboardService
    {
        [StructLayout(LayoutKind.Sequential)]
        struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
        
        [StructLayout(LayoutKind.Sequential)]
        struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }

        const uint INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private static readonly Dictionary<string, ushort> KeyMap = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase)
        {
            { "LSHIFT", 0xA0 }, { "RSHIFT", 0xA1 }, { "LCTRL", 0xA2 }, { "RCTRL", 0xA3 }, { "LALT", 0xA4 }, { "RALT", 0xA5 },
            { "LeftShift", 0xA0 }, { "RightShift", 0xA1 }, { "LeftControl", 0xA2 }, { "RightControl", 0xA3 }, { "LeftAlt", 0xA4 }, { "RightAlt", 0xA5 },
            { "VcLeftShift", 0xA0 }, { "VcRightShift", 0xA1 }, { "VcLeftControl", 0xA2 }, { "VcRightControl", 0xA3 }, { "VcLeftAlt", 0xA4 }, { "VcRightAlt", 0xA5 },
            { "A", 0x41 }, { "B", 0x42 }, { "C", 0x43 }, { "D", 0x44 }, { "E", 0x45 }, { "F", 0x46 }, { "G", 0x47 }, { "H", 0x48 }, 
            { "I", 0x49 }, { "J", 0x4A }, { "K", 0x4B }, { "L", 0x4C }, { "M", 0x4D }, { "N", 0x4E }, { "O", 0x4F }, { "P", 0x50 }, 
            { "Q", 0x51 }, { "R", 0x52 }, { "S", 0x53 }, { "T", 0x54 }, { "U", 0x55 }, { "V", 0x56 }, { "W", 0x57 }, { "X", 0x58 }, 
            { "Y", 0x59 }, { "Z", 0x5A },
            { "VcA", 0x41 }, { "VcB", 0x42 }, { "VcC", 0x43 }, { "VcD", 0x44 }, { "VcE", 0x45 }, { "VcF", 0x46 }, { "VcG", 0x47 }, { "VcH", 0x48 },
            { "0", 0x30 }, { "1", 0x31 }, { "2", 0x32 }, { "3", 0x33 }, { "4", 0x34 }, { "5", 0x35 }, { "6", 0x36 }, { "7", 0x37 }, { "8", 0x38 }, { "9", 0x39 },
            { "Vc0", 0x30 }, { "Vc1", 0x31 }, { "Vc2", 0x32 }, { "Vc3", 0x33 }, { "Vc4", 0x34 }, { "Vc5", 0x35 }, { "Vc6", 0x36 }, { "Vc7", 0x37 }, { "Vc8", 0x38 }, { "Vc9", 0x39 },
            { "F1", 0x70 }, { "F2", 0x71 }, { "F3", 0x72 }, { "F4", 0x73 }, { "F5", 0x74 }, { "F6", 0x75 }, { "F7", 0x76 }, { "F8", 0x77 }, { "F9", 0x78 }, { "F10", 0x79 }, { "F11", 0x7A }, { "F12", 0x7B },
            { "VcF1", 0x70 }, { "VcF2", 0x71 }, { "VcF3", 0x72 }, { "VcF4", 0x73 }, { "VcF5", 0x74 }, { "VcF6", 0x75 }, { "VcF7", 0x76 }, { "VcF8", 0x77 }, { "VcF9", 0x78 }, { "VcF10", 0x79 }, { "VcF11", 0x7A }, { "VcF12", 0x7B },
            { "UP", 0x26 }, { "DOWN", 0x28 }, { "LEFT", 0x25 }, { "RIGHT", 0x27 },
            { "VcUp", 0x26 }, { "VcDown", 0x28 }, { "VcLeft", 0x25 }, { "VcRight", 0x27 },
            { "SPACE", 0x20 }, { "ENTER", 0x0D }, { "ESCAPE", 0x1B }, { "TAB", 0x09 }, { "BACKSPACE", 0x08 }, { "LWIN", 0x5B }, { "DELETE", 0x2E },
            { "VcSpace", 0x20 }, { "VcEnter", 0x0D }, { "VcEscape", 0x1B }, { "VcTab", 0x09 }, { "VcBackspace", 0x08 }, { "VcDelete", 0x2E }
        };

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        private const uint WM_KEYDOWN = 0x0100;
        private const uint WM_KEYUP = 0x0101;

        public void SendKeys(List<string> keys, string? targetProcess = null)
        {
            var vkCodes = keys.Select(k => KeyMap.ContainsKey(k) ? KeyMap[k] : (ushort)0).Where(v => v != 0).ToList();
            if (vkCodes.Count == 0) return;

            IntPtr targetHwnd = IntPtr.Zero;
            if (!string.IsNullOrEmpty(targetProcess))
            {
                var process = System.Diagnostics.Process.GetProcessesByName(targetProcess).FirstOrDefault();
                if (process != null) targetHwnd = process.MainWindowHandle;
            }

            if (targetHwnd != IntPtr.Zero && GetForegroundWindow() != targetHwnd)
            {
                // Background execution (PostMessage)
                foreach (var vk in vkCodes) PostMessage(targetHwnd, WM_KEYDOWN, (IntPtr)vk, IntPtr.Zero);
                foreach (var vk in vkCodes.AsEnumerable().Reverse()) PostMessage(targetHwnd, WM_KEYUP, (IntPtr)vk, IntPtr.Zero);
            }
            else
            {
                // Foreground/Active execution (SendInput)
                var inputs = new List<INPUT>();
                foreach (var vk in vkCodes)
                    inputs.Add(new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = vk } } });

                foreach (var vk in vkCodes.AsEnumerable().Reverse())
                    inputs.Add(new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = KEYEVENTF_KEYUP } } });

                SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            }
        }
    }
}
