using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HordeCreator
{
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
        public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion u; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }

    public static class Native
    {
        public delegate bool EnumWindowsProc(IntPtr h, IntPtr l);
        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool FlashWindow(IntPtr h, bool invert);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr hMod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);

        static readonly Random rnd = new Random();

        public static string GetTitle(IntPtr h)
        {
            int len = GetWindowTextLength(h);
            if (len <= 0) return "";
            StringBuilder sb = new StringBuilder(len + 1);
            GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        /// <summary>Zone cliente de la fenêtre, en coordonnées écran (pixels physiques).</summary>
        public static Rectangle ClientRectOnScreen(IntPtr h)
        {
            RECT r;
            if (!GetClientRect(h, out r)) return Rectangle.Empty;
            POINT p = new POINT();
            ClientToScreen(h, ref p);
            return new Rectangle(p.X, p.Y, r.Right - r.Left, r.Bottom - r.Top);
        }

        public static IntPtr RootWindowAt(Point pt)
        {
            POINT p = new POINT(); p.X = pt.X; p.Y = pt.Y;
            return GetAncestor(WindowFromPoint(p), 2 /* GA_ROOT */);
        }

        public static bool Focus(IntPtr h)
        {
            if (IsIconic(h)) ShowWindow(h, 9 /* SW_RESTORE */);
            if (GetForegroundWindow() == h) return true;
            // Astuce classique : un appui ALT autorise SetForegroundWindow depuis une appli en arrière-plan.
            keybd_event(0x12, 0, 0, UIntPtr.Zero);
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(h);
            Thread.Sleep(300);
            return GetForegroundWindow() == h;
        }

        public static void Click(int x, int y)
        {
            x += rnd.Next(-2, 3);
            y += rnd.Next(-2, 3);
            SetCursorPos(x, y);
            Thread.Sleep(60 + rnd.Next(40));
            INPUT[] inp = new INPUT[1];
            inp[0].type = 0;
            inp[0].u.mi.dwFlags = 0x0002; // LEFTDOWN
            SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
            Thread.Sleep(50 + rnd.Next(50));
            inp[0].u.mi.dwFlags = 0x0004; // LEFTUP
            SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
        }

        static void Key(ushort vk, ushort scan, uint flags)
        {
            INPUT[] inp = new INPUT[1];
            inp[0].type = 1; // KEYBOARD
            inp[0].u.ki.wVk = vk;
            inp[0].u.ki.wScan = scan;
            inp[0].u.ki.dwFlags = flags;
            SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
        }

        static void Press(ushort vk)
        {
            Key(vk, 0, 0);
            Thread.Sleep(15 + rnd.Next(20));
            Key(vk, 0, 2 /* KEYUP */);
            Thread.Sleep(15 + rnd.Next(20));
        }

        /// <summary>Vide le champ qui a le focus (Fin + Retour arrière) puis tape le texte.</summary>
        public static void TypeText(string text)
        {
            Press(0x23); // END
            for (int i = 0; i < 24; i++) Press(0x08); // BACKSPACE
            foreach (char c in text)
            {
                Key(0, c, 4 /* UNICODE */);
                Thread.Sleep(20 + rnd.Next(30));
                Key(0, c, 4 | 2);
                Thread.Sleep(30 + rnd.Next(50));
            }
        }
    }
}
