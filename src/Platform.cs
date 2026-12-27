using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Media;
using System.Diagnostics;
using Forms = System.Windows.Forms;
using System.IO;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
namespace Lilac
{
    internal static class Desk
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct XY
        {
            public int X, Y;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct Edges
        {
            public int L, T, R, B;
        }
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out XY p);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr wnd, out Edges r);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr insert, int x, int y, int w, int ht, uint flags);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr wnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr wnd);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(XY point);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string text);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr handle);
        public static int Mid(int x, int min, int max)
        {
            return Math.Max(min, Math.Min(max, x));
        }
        public static IntPtr H(Window w)
        {
            return new WindowInteropHelper(w).Handle;
        }
        public static double Ratio(Window w)
        {
            uint dpi = GetDpiForWindow(H(w));
            return dpi == 0 ? 1.0 : dpi / 96.0;
        }
        public static XY Cursor()
        {
            XY xy;
            GetCursorPos(out xy);
            return xy;
        }
        public static Edges Box(Window w)
        {
            Edges e;
            GetWindowRect(H(w), out e);
            return e;
        }
        public static void NoActivate(Window w, bool pass)
        {
            IntPtr h = H(w);
            int st = (GetWindowLong(h, -20) | 0x08000000 | 0x80) & ~0x40000;
            SetWindowLong(h, -20, pass ? st | 32 : st & ~32);
        }
        public static void Move(Window w, int x, int y)
        {
            SetWindowPos(H(w), IntPtr.Zero, x, y, 0, 0, 0x15);
        }
        public static System.Drawing.Rectangle Area(int x, int y)
        {
            return Forms.Screen.FromPoint(new System.Drawing.Point(x, y)).WorkingArea;
        }
        public static bool FullScreen(Window w)
        {
            IntPtr other = GetForegroundWindow();
            if (other == IntPtr.Zero || other == H(w) || other == GetDesktopWindow() || other == GetShellWindow() || IsIconic(other))
                return false;
            var rect = Forms.Screen.FromHandle(H(w)).Bounds;
            Edges box;
            if (!GetWindowRect(other, out box) || box.L > rect.Left || box.R < rect.Right || box.T > rect.Top || box.B < rect.Bottom)
                return false;
            var name = new StringBuilder(100);
            GetClassName(other, name, 100);
            return name.ToString() != "WorkerW" && name.ToString() != "Progman" && name.ToString() != "Shell_TrayWnd";
        }
        public static System.IO.Stream Read(string name)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null)
                throw new FileNotFoundException("找不到程序内的资源文件 " + name);
            return s;
        }
        public static string Local(string file)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LilacDesktop");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, file);
        }
    }
    internal sealed class Prefs
    {
        public int X = int.MinValue, Y = int.MinValue, Percent = 20, Tongue = 100;
        public bool OnTop = true, AutoHide = true, HoverOnly = true, Mirror = false;
        public int IdleMode = 0, Pixels = 1;
        public bool ShowWings = true;
        public bool ShowTail = true;
        public bool CheckUpdates = true;
        public int LastCheckDay = 0;
        public static Prefs Load()
        {
            var p = new Prefs();
            try
            {
                string file = Desk.Local("preferences.ini");
                if (!File.Exists(file))
                    return p;
                foreach (string l in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string[] pair = l.Split('=');
                    if (pair.Length != 2)
                        continue;
                    FieldInfo f = typeof(Prefs).GetField(pair[0]);
                    if (f == null || f.IsStatic)
                        continue;
                    if (f.FieldType == typeof(int))
                    {
                        int n;
                        if (int.TryParse(pair[1], out n))
                            f.SetValue(p, n);
                    }
                    if (f.FieldType == typeof(bool))
                    {
                        bool b;
                        if (bool.TryParse(pair[1], out b))
                            f.SetValue(p, b);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            p.Percent = Desk.Mid(p.Percent, 12, 48);
            p.Tongue = p.Tongue < 83 ? 65 : p.Tongue >= 118 ? 135 : 100;
            p.IdleMode = Desk.Mid(p.IdleMode, 0, 2);
            p.Pixels = Desk.Mid(p.Pixels, 0, 1);
            return p;
        }
        public void Save()
        {
            try
            {
                var b = new StringBuilder();
                foreach (var f in typeof(Prefs).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    b.Append(f.Name).Append('=').Append(f.GetValue(this)).AppendLine();
                string dst = Desk.Local("preferences.ini"), tmp = dst + ".new";
                File.WriteAllText(tmp, b.ToString(), Encoding.UTF8);
                if (File.Exists(dst))
                    File.Replace(tmp, dst, null);
                else
                    File.Move(tmp, dst);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
