using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace Lilac
{
    // A button pair is owned by the same target even if she flies out from
    // under the pointer between down and up. Never steal the up of a press
    // that started outside, and never consume the next press after landing.
    internal sealed class ReturnButton
    {
        internal bool Down { get; private set; }

        internal bool Press(ReturnTarget current, ReturnTarget previous, int x, int y, int now,
            Func<int, int, bool> uncovered, Func<bool> request)
        {
            Down = false;
            if (current == null || unchecked((uint)(now - current.Tick)) > 260) return false;
            // A wing can cross the pointer in less than one compositor frame.
            if (!current.Hit(x, y) && (previous == null || unchecked((uint)(now - previous.Tick)) > 64 ||
                !previous.Hit(x, y))) return false;
            if (!uncovered(x, y) || !request()) return false;
            Down = true;
            return true;
        }

        internal bool Release()
        {
            bool mine = Down;
            Down = false;
            return mine;
        }
    }

    // The airborne window deliberately lets ordinary taps through when
    // greeting the pointer. A temporary secondary-button filter keeps the
    // return gesture available both there and in the gaps in the drawing.
    // Only installed near the flying pet. No move events are inspected.
    internal sealed class FlightClicks
    {
        const int MouseLL = 14, Down = 0x204, Up = 0x205, PreviousWindow = 3;
        delegate IntPtr Callback(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookExW(int kind, Callback action, IntPtr module, uint thread);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr handle);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr handle, int relation);
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

        readonly IntPtr window;
        readonly ReturnButton button = new ReturnButton();
        readonly Func<int, int, bool> visible;
        readonly Func<bool> request;
        readonly Callback callback;
        readonly Dispatcher ui;
        readonly Action recall;
        volatile ReturnTarget current, previous;
        volatile Dispatcher worker;
        volatile bool stopped;

        internal FlightClicks(IntPtr window, Dispatcher ui, Action recall, ReturnTarget first)
        {
            this.window = window;
            this.ui = ui;
            this.recall = recall;
            current = first;
            visible = Uncovered;
            request = Request;
            callback = Filter;
        }

        internal void Start()
        {
            new Thread(Run) { IsBackground = true, Name = "MissGPT.FlightClicks" }.Start();
        }

        internal void Update(ReturnTarget next)
        {
            previous = current;
            current = next;
        }

        internal void Stop()
        {
            stopped = true;
            current = previous = null;
            Dispatcher pump = worker;
            if (pump != null && !pump.HasShutdownStarted)
                pump.BeginInvoke(DispatcherPriority.Send, new Action(Retire));
        }

        void Run()
        {
            // Never run the input callback on the WPF rendering thread.
            // If Windows declines registration, normal on-pet clicks remain.
            var pump = Dispatcher.CurrentDispatcher;
            worker = pump;
            IntPtr hook = IntPtr.Zero;
            try
            {
                if (stopped) return;
                hook = SetWindowsHookExW(MouseLL, callback, GetModuleHandle(null), 0);
                if (hook != IntPtr.Zero && !stopped) Dispatcher.Run();
            }
            finally
            {
                if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
                if (!pump.HasShutdownStarted) pump.InvokeShutdown();
                worker = null;
                GC.KeepAlive(callback);
            }
        }

        void Retire()
        {
            var pump = Dispatcher.CurrentDispatcher;
            if (pump.HasShutdownStarted) return;
            if (!button.Down)
            {
                pump.BeginInvokeShutdown(DispatcherPriority.Send);
                return;
            }
            // Allow only the matching up through this branch. A lost release
            // (e.g. switching desktops) must not keep the listener running.
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240) };
            timer.Tick += delegate
            {
                if (button.Down && (GetAsyncKeyState(2) & 0x8000) != 0) return;
                timer.Stop();
                if (!pump.HasShutdownStarted) pump.BeginInvokeShutdown(DispatcherPriority.Send);
            };
            timer.Start();
        }

        bool Uncovered(int x, int y)
        {
            if (!Desk.IsWindowVisible(window)) return false;
            // A context menu, a window above a non-pinned pet, or any
            // other covering window should still receive its own clicks.
            var other = window;
            for (int limit = 0; limit < 512; ++limit)
            {
                other = GetWindow(other, PreviousWindow);
                if (other == IntPtr.Zero) return true;
                if (other == window) return false;
                if (!Desk.IsWindowVisible(other) || Desk.IsIconic(other) ||
                    (GetWindowLongW(other, -20) & 0x20) != 0) continue;
                if (Desk.GetWindowRect(other, out var r) && r.L <= x && x < r.R && r.T <= y && y < r.B)
                    return false;
            }
            return false;
        }

        bool Request()
        {
            return !stopped && !ui.HasShutdownStarted &&
                ui.BeginInvoke(DispatcherPriority.Send, recall).Status != DispatcherOperationStatus.Aborted;
        }

        internal bool FilterButton(bool down, int x, int y)
        {
            if (down) return !stopped && button.Press(current, previous, x, y,
                Environment.TickCount, visible, request);
            if (!button.Release()) return false;
            var pump = worker;
            if (stopped && pump != null && !pump.HasShutdownStarted)
                pump.BeginInvokeShutdown(DispatcherPriority.Send);
            return true;
        }

        IntPtr Filter(int code, IntPtr message, IntPtr data)
        {
            if (code == 0)
            {
                if (message == (IntPtr)Up && FilterButton(false, 0, 0))
                    return (IntPtr)1;
                if (message == (IntPtr)Down && !stopped &&
                    FilterButton(true, Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4)))
                    return (IntPtr)1;
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }
    }
}
