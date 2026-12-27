using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading;
using System.Drawing;
using Forms = System.Windows.Forms;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using Cursor = System.Windows.Input.Cursor;

namespace Lilac
{
    // The compositor can deliver a long frame immediately followed by a very
    // short one. Keep some of the excess movement for the next few paints.
    // This adjusts animation travel only. Input is sampled on every update.
    internal struct FramePacing
    {
        double nominal, held;
        internal double Tick(double elapsed, bool playing)
        {
            if (!playing)
            {
                held = nominal = 0;
                return elapsed;
            }
            if (nominal == 0)
            {
                nominal = elapsed;
                return elapsed;
            }
            double recent = nominal;
            // Estimate the local cadence with a bounded influence per sample.
            // A steady 24/30 Hz machine must not run the animation in slow motion.
            nominal += .19 * Ink.Clamp(elapsed - recent, -.50 * recent, .64 * recent);
            double ceiling = Math.Max(.016, 1.44 * recent);
            if (elapsed > ceiling)
            {
                double keep = Math.Min(.036 - held, elapsed - ceiling);
                held += keep;
                return elapsed - keep;
            }
            if (held <= 0)
                return elapsed;
            double room = Math.Max(0, recent - elapsed) + Math.Min(recent * .18, Math.Max(.0002, held * .28));
            double repay = Math.Min(held, Math.Min(room, ceiling - elapsed));
            held -= repay;
            return elapsed + repay;
        }
    }
    internal sealed partial class Companion : Window
    {
        readonly bool test;
        internal readonly Prefs Config;
        internal readonly Stage Pet;
        readonly DispatcherTimer loop = new DispatcherTimer(DispatcherPriority.Render);
        readonly Stopwatch watch = Stopwatch.StartNew();
        double since, lastPulse;
        bool synced;
        FramePacing pacing;
        double lastComposed, assistUntil;
        bool fromTimer;
        long lastPresentation = -1;
        bool shut, away, hiddenByFullscreen, pass, choosingCorner, hovered;
        internal bool OpenMenu;
        Desk.XY downMouse;
        // Pressing the icon is reversible. Start the drag only after the
        // pointer has crossed the system's threshold in physical pixels.
        bool pendingGrip, endingGesture, homePress;
        Point gripPress;
        int dragWidth, dragHeight;
        int cornerX, cornerY;
        int basePixelsW, basePixelsH;
        internal Forms.NotifyIcon tray;
        Icon mark;
        Forms.ContextMenuStrip menu;
        HwndSource source;
        internal Companion(Prefs settings, bool testing)
        {
            Config = settings;
            test = testing;
            Title = "GPT小姐";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Focusable = false;
            Topmost = settings.OnTop;
            UseLayoutRounding = false;
            Left = 0;
            Top = 0;
            Width = 270;
            Height = 220;
            Pet = new Stage(Config);
            Content = Pet;
            RenderOptions.SetBitmapScalingMode(Pet, BitmapScalingMode.NearestNeighbor);
            loop.Interval = TimeSpan.FromMilliseconds(33);
            loop.Tick += Update;
            SourceInitialized += Ready;
            Loaded += delegate
            {
                if (!test)
                {
                    BuildTray();
                    InitUpdates();
                    loop.Start();
                }
                Dock(false);
                Pet.InvalidateVisual();
            };
            PreviewMouseDown += OnPress;
            PreviewMouseMove += OnSlide;
            PreviewMouseUp += OnRelease;
            PreviewMouseWheel += OnWheel;
            LostMouseCapture += delegate
            {
                CancelHands();
            };
            Closed += delegate
            {
                shut = true;
                EndFlightClicks();
                StopUpdates();
                SetRendering(false);
                loop.Stop();
                CloseGripLayer();
                if (source != null)
                    source.RemoveHook(Filter);
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
                if (mark != null)
                    mark.Dispose();
                if (menu != null)
                    menu.Dispose();
                if (!test)
                    Config.Save();
            };
        }
        void Ready(object sender, EventArgs e)
        {
            Desk.NoActivate(this, false);
            source = HwndSource.FromHwnd(Desk.H(this));
            source.AddHook(Filter);
            Dock(false);
        }
        IntPtr Filter(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (msg == Program.Wake && Program.Wake != 0)
            {
                Dispatcher.BeginInvoke(new Action(Recall));
                handled = true;
            }
            if (msg == 0x21)
            {
                handled = true;
                return new IntPtr(3);
            }
            if (msg == 0x7e || msg == 0x2e0 || (msg == 0x1a && wp.ToInt64() == 47))
            {
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(delegate
                {
                    if (!shut && IsLoaded)
                        Dock(false);
                }));
            }
            return IntPtr.Zero;
        }
        internal void Dock(bool reset)
        {
            if (shut || Desk.H(this) == IntPtr.Zero)
                return;
            EndFlightClicks();
            var mon = reset || Config.X == int.MinValue ? Forms.Screen.PrimaryScreen : Forms.Screen.FromPoint(new System.Drawing.Point(Config.X, Config.Y));
            var area = mon.WorkingArea;
            int px = Math.Min((int)(area.Width * Stage.H / Stage.W * .94), Math.Max(130, (int)Math.Round(mon.Bounds.Height * Config.Percent * .01)));
            int pw = (int)Math.Round(px * Stage.W / Stage.H);
            cornerX = Config.Mirror ? area.Left : area.Right - pw;
            cornerY = area.Bottom - px;
            basePixelsW = pw;
            basePixelsH = px;
            PrepareDock(new Rect(area.X, area.Y, area.Width, area.Height));
            Pet.AvailableSky = Math.Min(Stage.Sky, Math.Max(176, (area.Height - px) * Stage.H / px));
            CloseGripLayer();
            double dpi = Desk.Ratio(this);
            Width = basePixelsW / dpi;
            Height = basePixelsH / dpi;
            UpdateLayout();
            if (Pet.Air.Active)
                Desk.Move(this, (int)Math.Round(Pet.Air.Position.X), (int)Math.Round(Pet.Air.Position.Y));
            else
                Desk.Move(this, cornerX, cornerY);
            FitGrip();
            Pet.InvalidateVisual();
            if (!test)
            {
                Config.X = area.Left + area.Width / 2;
                Config.Y = area.Top + area.Height / 2;
            }
        }
        internal Desk.Edges HomeBox()
        {
            return Desk.Box(this);
        }
        void Resize(int size)
        {
            Config.Percent = Desk.Mid(size, 12, 48);
            Dock(false);
            Save();
        }
        internal Point ToPet(int x, int y)
        {
            var box = HomeBox();
            double dx = (x - box.L) * Stage.W / Math.Max(1, box.R - box.L);
            double dy = (y - box.T) * Stage.H / Math.Max(1, box.B - box.T);
            return new Point(Config.Mirror ? Stage.W - dx : dx, dy);
        }
        FlightClock flightClock;
        bool clockUnavailable;

        // Use one source at a time. Keep the existing low-frequency watchdog
        // for both clocks and no periodic flight work at all when grounded.
        void SetRendering(bool active)
        {
            bool flying = active && Pet.Air.Active && !clockUnavailable;
            if (active == synced && flying == (flightClock != null)) return;
            if (flightClock != null)
            {
                flightClock.Dispose();
                flightClock = null;
            }
            else if (synced)
                CompositionTarget.Rendering -= PaintFrame;
            synced = active;
            lastComposed = assistUntil = 0;
            lastPresentation = -1;
            fromTimer = false;
            pacing = default;
            if (!active) return;
            if (flying)
            {
                flightClock = FlightClock.Start(Dispatcher, AdvanceFlight);
                if (flightClock != null) return;
                clockUnavailable = true;
            }
            CompositionTarget.Rendering += PaintFrame;
        }
        void AdvanceFlight()
        {
            Update(this, EventArgs.Empty);
        }
        void PaintFrame(object sender, EventArgs e)
        {
            long tick = ((RenderingEventArgs)e).RenderingTime.Ticks;
            if (tick == lastPresentation || !synced || flightClock != null || shut)
                return;
            lastPresentation = tick;
            double clock = watch.Elapsed.TotalSeconds;
            // Some layered windows briefly receive only every second vblank.
            // During a moving pose, let the existing dispatcher timer fill in
            // missed updates for a second. Never add a timer while at rest.
            if (lastComposed > 0 && clock - lastComposed > .025)
                assistUntil = clock + 1.10;
            lastComposed = clock;
            // A normal presentation can arrive just after the timer painted.
            // Do not spend a second update on the same short slice of time.
            if (clock - since < (fromTimer ? .011 : .0045))
                return;
            Update(null, e);
        }
        void Update(object sender, EventArgs e)
        {
            if (shut)
                return;
            if (flightClock != null)
            {
                if (watch.Elapsed.TotalSeconds - since < (sender == loop ? .046 : .0108)) return;
            }
            else if (sender == loop && synced)
            {
                double sample = watch.Elapsed.TotalSeconds;
                if (sample - since < (sample < assistUntil ? .014 : .048))
                    return;
            }
            fromTimer = sender == loop && synced;
            double now = watch.Elapsed.TotalSeconds, dt = Math.Min(.125, Math.Max(.001, now - since));
            since = now;
            if (now > lastPulse + .65)
            {
                lastPulse = now;
                bool soft = Config.AutoHide && !OpenMenu && !IsMouseCaptured && Desk.FullScreen(this);
                if (hiddenByFullscreen != soft)
                {
                    hiddenByFullscreen = soft;
                    ApplyVisibility();
                }
            }
            if (away || hiddenByFullscreen || (OpenMenu && !Pet.Air.Active))
            {
                SetRendering(false);
                loop.Interval = TimeSpan.FromMilliseconds(220);
                return;
            }
            var pt = Desk.Cursor();
            if (liftCandidate && IsMouseCaptured && Mouse.LeftButton == MouseButtonState.Pressed)
                TryLift(pt);
            bool casual = synced && !pendingGrip && !choosingCorner && !Pet.UsingSpace &&
                (Pet.Frame == Beat.Watch || Pet.Frame == Beat.Soft || Pet.Frame == Beat.Horn);
            // A late UI wake must not skip the entire toe contact or the
            // fastest half of a downstroke. Normal frame times pass through.
            if (Pet.Air.Active) dt = Math.Min(dt, .057);
            double elapsed = pacing.Tick(dt, casual);
            FlyStep(pt, elapsed, IsMouseCaptured);
            Point p = ToPet(pt.X, pt.Y);
            // A delayed button-up may still be queued after the physical
            // button has risen. Never turn that pointer sample into a drag.
            if (pendingGrip && IsMouseCaptured && Mouse.LeftButton == MouseButtonState.Pressed)
                BeginGripIfMoved(pt);
            bool over = !pass && p.X > -135 && p.X < Stage.W + 65 && p.Y > -140 && p.Y < Stage.H + 70;
            if (pass)
                p = new Point(-950, 220);
            if (Pet.Air.Returning)
                p = ToPet((int)Pet.Air.Aim.X, (int)Pet.Air.Aim.Y);
            Pet.Advance(elapsed, p, over || pendingGrip);
            // Each flight tick has already moved the native window. Record
            // the pose in this same dispatcher turn, before another tick
            // can move the window again and supersede the pending drawing.
            if (flightClock != null && IsVisible)
                Pet.UpdateLayout();
            if (!test) TrackFlightClicks(pt);
            FitGrip();
            if (over || hovered || IsMouseCaptured)
            {
                Cursor = Pet.Air.Held ? Cursors.SizeAll : choosingCorner ? Cursors.SizeWE : Pet.Pulling ? Cursors.Hand : Pet.OverGrip(p) ? Cursors.Hand :
                    Pet.IsHead(p) ? Cursors.Hand : Cursors.Arrow;
            }
            hovered = over;
            SetRendering(Pet.Animating);
            var next = TimeSpan.FromMilliseconds(synced ? (now < assistUntil ? 8 : 64) : over ? 32 : 66);
            if (loop.Interval != next)
                loop.Interval = next;
        }
        void OnWheel(object sender, MouseWheelEventArgs e)
        {
            if (pass || pendingGrip || choosingCorner || Pet.UsingSpace || Pet.Air.Held || Pet.Air.Returning)
                return;
            Resize(Config.Percent + (e.Delta < 0 ? -2 : 2));
            e.Handled = true;
        }
        void OnPress(object sender, MouseButtonEventArgs e)
        {
            if (pass || OpenMenu)
                return;
            if (homePress)
            {
                e.Handled = true;
                return;
            }
            if (e.ChangedButton == MouseButton.Right)
            {
                if (!RightClickHome())
                {
                    var pt = Desk.Cursor();
                    CancelHands();
                    Pop(pt.X, pt.Y);
                }
                e.Handled = true;
                return;
            }
            if (e.ChangedButton != MouseButton.Left)
                return;
            BeginPress(Desk.Cursor());
            if (!CaptureMouse())
                CancelHands();
            e.Handled = true;
        }
        // A routed press still needs its button-up. A click in the enlarged
        // area is paired by FlightClicks before it reaches this window.
        internal bool RightClickHome(bool routed = true)
        {
            if (!Pet.Air.Active) return false;
            // Preserve the lift phase so a very short pickup can be set
            // down gently. Releasing the drag first would launch her.
            ReturnHome();
            CancelHands(routed || IsMouseCaptured);
            return true;
        }
        internal void BeginPress(Desk.XY pt)
        {
            Point p = ToPet(pt.X, pt.Y);
            downMouse = pt;
            choosingCorner = false;
            pendingGrip = Pet.OverGrip(p);
            double dpi = Desk.Ratio(this);
            liftFromHead = Pet.IsHead(p);
            liftCandidate = !pendingGrip && Pet.CanLift;
            dragWidth = Math.Max(3, (int)Math.Ceiling(dpi * SystemParameters.MinimumHorizontalDragDistance));
            dragHeight = Math.Max(3, (int)Math.Ceiling(dpi * SystemParameters.MinimumVerticalDragDistance));
            if (pendingGrip)
                gripPress = p;
            else if (liftFromHead)
                Pet.Pat(p, true);
            else if (!Pet.UsingSpace && !Pet.Air.Active)
            {
                choosingCorner = true;
                Cursor = Cursors.SizeWE;
            }
            if (!test && Pet.Animating)
            {
                since = watch.Elapsed.TotalSeconds;
                SetRendering(true);
            }
        }
        internal void BeginGripIfMoved(Desk.XY pt)
        {
            if (!pendingGrip || !IsMouseCaptured || pass || OpenMenu)
                return;
            if (Math.Abs(pt.X - downMouse.X) < dragWidth && Math.Abs(pt.Y - downMouse.Y) < dragHeight)
                return;
            pendingGrip = false;
            Pet.Grab(gripPress);
            Pet.Pull(ToPet(pt.X, pt.Y));
            FitGrip();
            if (!test)
            {
                since = watch.Elapsed.TotalSeconds;
                SetRendering(true);
            }
        }
        void OnSlide(object sender, MouseEventArgs e)
        {
            if (!IsMouseCaptured || pass || homePress)
                return;
            if (e.LeftButton != MouseButtonState.Pressed)
                return;
            var pt = Desk.Cursor();
            if (TryLift(pt) || choosingCorner)
            {
                e.Handled = true;
                return;
            }
            if (pendingGrip)
            {
                BeginGripIfMoved(pt);
                e.Handled = true;
                return;
            }
            Point p = ToPet(pt.X, pt.Y);
            if (Pet.Pulling)
                Pet.Pull(p);
            else
                Pet.SlideHead(p);
            e.Handled = true;
        }
        void OnRelease(object sender, MouseButtonEventArgs e)
        {
            // A non-activating window may be denied capture. Still handle
            // the matching right release if it reaches us during the return.
            if (homePress || (e.ChangedButton == MouseButton.Right && Pet.Air.Returning))
            {
                // She can already have left the pointer. Consume both ups
                // in either order without leaking a menu to the desktop.
                if (homePress && e.LeftButton == MouseButtonState.Released && e.RightButton == MouseButtonState.Released)
                    CancelHands();
                e.Handled = true;
                return;
            }
            if (e.ChangedButton != MouseButton.Left)
                return;
            EndPress(Desk.Cursor(), IsMouseCaptured);
            e.Handled = true;
        }
        internal void EndPress(Desk.XY pt, bool captured)
        {
            if (captured && TryLift(pt))
                Pet.Air.Release(ScreenPoint(pt));
            bool select = choosingCorner && captured && !pass && !OpenMenu;
            if (Pet.Pulling)
                Pet.Pull(ToPet(pt.X, pt.Y));
            CancelHands();
            if (select)
                ChooseCorner(pt);
            // A quick right tap after dropping her may precede the
            // first follow tick. Use the last carried pose in the gap.
            if (!test && Pet.Air.Following) TrackFlightClicks(pt);
        }
        // A skirt drag selects a destination, never a free window position.
        // Only a real mouse-up commits it. Losing capture leaves the pet at home.
        void ChooseCorner(Desk.XY pt)
        {
            if (Math.Abs(pt.X - downMouse.X) < dragWidth)
                return;
            var work = Desk.Area(pt.X, pt.Y);
            bool left = pt.X < work.Left + work.Width / 2;
            if (Config.Mirror == left && work.Contains(cornerX, cornerY))
                return;
            Config.Mirror = left;
            Config.X = work.Left + work.Width / 2;
            Config.Y = work.Top + work.Height / 2;
            Dock(false);
            Save();
        }
        void CancelHands(bool untilButtonsUp = false)
        {
            if (endingGesture)
                return;
            endingGesture = true;
            if (choosingCorner || Pet.Air.Active || untilButtonsUp)
                Cursor = Cursors.Arrow;
            liftCandidate = choosingCorner = false;
            if (Pet.Air.Held)
                Pet.Air.Release(ScreenPoint(Desk.Cursor()), false);
            if (!pendingGrip)
                Pet.LetGo();
            if (Pet.Expanded && !Pet.UsingSpace)
                CloseGripLayer();
            pendingGrip = false;
            homePress = untilButtonsUp && (IsMouseCaptured || (IsVisible && CaptureMouse()));
            if (!homePress && IsMouseCaptured)
                ReleaseMouseCapture();
            endingGesture = false;
        }
        void Save()
        {
            if (!test)
                Config.Save();
        }
        void ApplyVisibility()
        {
            if (away || hiddenByFullscreen)
            {
                EndFlightClicks();
                CloseGripLayer();
                if (IsVisible)
                    Hide();
            }
            else if (!IsVisible)
            {
                Show();
                Dock(false);
            }
            if (tray != null)
                tray.Text = away ? "GPT小姐 · 双击叫回" : pass ? "GPT小姐 · 双击恢复互动" : "GPT小姐 · 右键打开菜单";
        }
        internal void Recall()
        {
            if (shut || (!away && !hiddenByFullscreen && !pass && IsVisible))
                return;
            away = hiddenByFullscreen = pass = false;
            Desk.NoActivate(this, crossing);
            ApplyVisibility();
        }
        internal void Through(bool value)
        {
            pass = value;
            Desk.NoActivate(this, pass || crossing);
            if (value)
            {
                EndFlightClicks();
                CancelHands();
            }
            ApplyVisibility();
        }
    }
}
