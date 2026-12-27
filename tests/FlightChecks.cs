using System;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Runtime.InteropServices;
using Lilac;
using Forms = System.Windows.Forms;

internal static partial class Checks
{
    // Exercise the same physical-pixel path at several compositor cadences,
    // including a monitor whose origin is above and left of the primary.
    private static void FlightPaths()
    {
        foreach (int hz in new[] { 24, 60, 144 })
        foreach (bool left in new[] { false, true })
        {
            double dt = 1.0 / hz;
            var air = new Flight();
            var screen = new Rect(-1740, -280, 1650, 1000);
            var home = new Rect(left ? screen.Left : screen.Right - 247, screen.Bottom - 200, 247, 200);
            var start = home.TopLeft + new Vector(123, 137);
            var hand = start - new Vector(0, 185);
            Point pointer = new Point(-1050, 170);
            int touches = 0;
            void Step(Point cursor)
            {
                air.Step(dt, cursor);
                if (!screen.Contains(new Rect(air.Position, home.Size)))
                    throw new Exception("Flight left the work area");
                if (air.Contact)
                {
                    touches++;
                    var forehead = air.Position + new Vector(home.Width * (left ?
                        1 - Flight.Centre / Stage.W : Flight.Centre / Stage.W) - Flight.PointerInset * home.Height / Stage.H,
                        Flight.Brow * home.Height / Stage.H);
                    if ((forehead - cursor).Length > 12 || !air.Passing)
                        throw new Exception("Contact missed the cursor");
                }
            }
            air.Take(start, screen, home, left);
            for (int i = 0; i < hz; i++) Step(hand);
            air.Release(hand);
            for (int i = 0; i < 5 * hz; i++) Step(pointer);
            if (touches != 1) throw new Exception("Expected one nuzzle");
            var waiting = air.Position;
            for (int i = 0; i < 72 * hz; i++) Step(pointer + new Vector(i % 2, 0));
            if (!air.Following || air.Passing || touches != 1 || (air.Position - waiting).Length > 18)
                throw new Exception("Hover drift or repeated contact");
            // A resize during the wait keeps her in the air, within reach.
            var bigger = new Rect(left ? screen.Left : screen.Right - 309, screen.Bottom - 250, 309, 250);
            air.Reframe(screen, bigger, left);
            Point centre = air.Position + new Vector(154, 112);
            if (!air.Following || (centre - waiting - new Vector(123, 90)).Length > 10)
                throw new Exception("Resizing lost the hovering spot");
            air.Reframe(screen, home, left);
            var pat = air.Position + new Vector(125, 88);
            for (int i = 0; i < hz; ++i) Step(pat);
            if ((air.Position - waiting).Length > 20 || touches != 1)
                throw new Exception("Pet dodged a pat");
            pointer.X += 560;
            for (int i = 0; i < 7 * hz; i++) Step(pointer);
            if (touches != 2) throw new Exception("Second chase failed");
            // Visiting the taskbar without picking her up cannot land her.
            for (int i = 0; i < 4 * hz; i++) Step(screen.BottomLeft + new Vector(-50, 500));
            if (!air.Following) throw new Exception("Taskbar caused an unsolicited landing");
            for (int i = 0; i < 3 * hz; i++) Step(screen.TopRight);
            air.Take(air.Position + new Vector(130, 129), screen, home, left);
            var floor = new Point(screen.Left + 675, screen.Bottom - 59);
            for (int i = 0; i < hz; i++) Step(floor);
            air.Release(floor);
            if (!air.Returning) throw new Exception("Feet did not register at the bottom");
            for (int i = 0; i < 6 * hz; i++) Step(pointer);
            if (air.Active || air.Position != home.TopLeft || air.Passing || air.Weight != 0)
                throw new Exception("Did not settle back in the original corner");
        }
        foreach (bool left in new[] { false, true }) CancelEarlyLift(left);
        Require(true, "a short pickup from a peek eases back onto both feet without snapping");
        Require(true, "flight paths, two contacts, long hover, edge and landing at 24/60/144 Hz");
    }

    // Once she is on her way back, letting go of the old footholds must
    // not snap the waist (and the attached tail and wings) into a new pose.
    static void CancelEarlyLift(bool left)
    {
        const double dt = 1.0 / 60;
        var stage = new Stage(new Prefs { Mirror = left, IdleMode = 2 });
        var dock = new Rect(left ? 0 : 1193, 700, 247, 200);
        var away = new Point(-420, -300);
        for (int i = 0; i < 125; ++i) stage.Advance(dt, away, false);
        var head = stage.TopHair;
        var hand = dock.TopLeft + new Vector(dock.Width * (left ? 1 - head.X / Stage.W : head.X / Stage.W),
            dock.Height * head.Y / Stage.H);
        stage.Pat(head, true);
        for (int i = 0; i < 21; ++i) stage.Advance(dt, head, true);
        stage.StartLift(hand, new Rect(0, 0, 1440, 900), dock);
        hand.Y -= dock.Height * .29;
        var air = stage.Air;
        for (int i = 0; i < 200 && air.Active; ++i)
        {
            if (i == 8) air.GoHome();
            double roll = stage.Shoulders.Roll;
            air.Step(dt, hand, air.Held);
            var delta = hand - (air.Active ? air.Position : dock.TopLeft);
            stage.Advance(dt, new Point(Stage.W * (left ? 1 - delta.X / dock.Width : delta.X / dock.Width),
                Stage.H * delta.Y / dock.Height), true);
            if (i > 8 && Math.Abs(stage.Shoulders.Roll - roll) > .065)
                throw new Exception($"Shoulder snap on an early return at frame {i}");
        }
        if (air.Active || air.Position != dock.TopLeft)
            throw new Exception("Cancelled pickup did not finish at the original edge");
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int WindowStyle(IntPtr hwnd, int index);

    // Exercise WPF placement and event handling on a hidden native window.
    // No system cursor calls, simulated system input or user settings writes.
    private static void FlightWindow(bool left)
    {
        var settings = new Prefs { IdleMode = 1, Mirror = left, CheckUpdates = false, OnTop = false };
        var w = new Companion(settings, true);
        try
        {
            var handle = new WindowInteropHelper(w).EnsureHandle();
            var bounds = w.HomeBox();
            var area = Desk.Area(bounds.L + 5, bounds.T + 5);
            int width = bounds.R - bounds.L, height = bounds.B - bounds.T;
            if (width < 100 || height < 90)
                throw new Exception("Window geometry is not ready");
            var pet = w.Pet;
            Desk.XY Screen(double x, double y)
            {
                var box = w.HomeBox();
                return new Desk.XY { X = box.L + (int)Math.Round((left ? 1 - x / Stage.W : x / Stage.W) * width),
                    Y = box.T + (int)Math.Round(height * y / Stage.H) };
            }
            var cursor = new Desk.XY { X = area.Left + area.Width / 2, Y = area.Top + area.Height / 2 };
            int touched = 0;
            void Tick(int frames, Desk.XY pos)
            {
                for (int i = 0; i < frames; i++)
                {
                    w.FlyStep(pos, 1.0 / 60, pet.Air.Held);
                    var pointer = w.ToPet(pos.X, pos.Y);
                    pet.Advance(1.0 / 60, pointer, false);
                    if (pet.Air.Contact)
                    {
                        ++touched;
                        if (touched == 1) CheckFlightTarget(pet, left, pointer);
                    }
                    if (pet.Air.Passing != ((WindowStyle(handle, -20) & 32) != 0))
                        throw new Exception("Window hit testing mismatch");
                    if (i % 31 == 0 && Visible(Draw(pet)) < 8000)
                        throw new Exception("Missing flight pose");
                }
            }
            Tick(40, cursor);
            var head = Screen(pet.TopHair.X, pet.TopHair.Y);
            w.BeginPress(head);
            var rub = new Desk.XY { X = head.X + 3, Y = head.Y - 4 };
            w.EndPress(rub, true);
            if (pet.Air.Active || pet.Pats != 1) throw new Exception("A pat launched the pet");
            Tick(118, cursor);
            var dress = Screen(pet.EyeCenter.X + 20, 1056);
            w.BeginPress(dress);
            var lift = new Desk.XY { X = dress.X, Y = dress.Y - height / 2 };
            if (!w.TryLift(lift)) throw new Exception("Lift gesture ignored");
            Tick(26, lift);
            if (!pet.Air.Held || w.HomeBox().T >= bounds.T - height / 4)
                throw new Exception("Window did not leave the corner");
            w.EndPress(lift, true);
            Tick(395, cursor);
            if (!pet.Air.Following || touched != 1 || pet.VisibleGrip > .03)
                throw new Exception($"Follow failed ({pet.Air.Phase}, {touched})");
            // Roam through a context menu. She should wait in place, still
            // beating her wings, without nuzzling the highlighted command.
            Point perched = pet.Air.Position;
            w.OpenMenu = true;
            double lo = double.MaxValue, hi = double.MinValue;
            for (int i = 0; i < 52; ++i)
            {
                Tick(1, new Desk.XY { X = area.Left + 10 + i * 3, Y = area.Top + height });
                double angle = new WingCycle(pet.Air, false).Angle;
                lo = Math.Min(lo, angle);
                hi = Math.Max(hi, angle);
                if (pet.Air.Position != perched || pet.Air.Passing || touched != 1)
                    throw new Exception("Chased the menu pointer");
            }
            w.OpenMenu = false;
            if (hi - lo < 24) throw new Exception("Wings stopped at the menu");
            ToggleTail(w);
            using (var menu = w.Options())
            {
                var back = menu.Items.Cast<Forms.ToolStripItem>().Single(item => item.Text == "飞回桌角");
                back.PerformClick();
            }
            Tick(336, cursor);
            if (pet.Air.Active || w.HomeBox().L != bounds.L || w.HomeBox().T != bounds.T)
                throw new Exception("Menu did not return home");
            // A fast drag can arrive as a down/up pair without a move event.
            w.BeginPress(dress);
            w.EndPress(lift, true);
            Tick(370, cursor);
            var skirt = Screen(pet.EyeCenter.X + 34, 1010);
            w.BeginPress(skirt);
            var low = new Desk.XY { X = skirt.X, Y = area.Bottom - 8 };
            if (!w.TryLift(low)) throw new Exception("Cannot pick up a hovering pet");
            Tick(35, low);
            w.EndPress(low, true);
            Tick(336, cursor);
            if (pet.Air.Active || w.HomeBox().L != bounds.L || w.HomeBox().T != bounds.T || settings.Mirror != left)
                throw new Exception("Landing moved home");
            // Once airborne a right press initiates the same return without
            // opening the menu. Do not turn a stale left up into a new lift.
            if (w.RightClickHome()) throw new Exception("Lost the ground menu");
            foreach (int hold in new[] { 0, 5, 27, -1, -2 })
            {
                w.BeginPress(dress);
                if (!w.TryLift(lift)) throw new Exception("Cannot lift for right click");
                Tick(hold < 0 ? 27 : hold, lift);
                if (hold < 0)
                {
                    w.EndPress(lift, true);
                    Tick(hold == -1 ? 34 : 295, cursor);
                    if (!pet.Air.Following) throw new Exception("Not following at right click");
                }
                var right = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent, Source = w
                };
                w.RaiseEvent(right);
                if (!right.Handled || w.OpenMenu || (pet.Air.Active && !pet.Air.Returning)
                    || w.Cursor == Cursors.SizeAll)
                    throw new Exception("No direct return on right press");
                var up = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
                {
                    RoutedEvent = Mouse.PreviewMouseUpEvent, Source = w
                };
                w.RaiseEvent(up);
                if (pet.Air.Returning && !up.Handled)
                    throw new Exception("Right release escaped during the return");
                w.EndPress(lift, true);
                Tick(9, cursor);
                if (pet.Air.Active && (!pet.Air.Returning || !w.RightClickHome()))
                    throw new Exception("A stale release restarted the flight");
                Tick(333, cursor);
                if (pet.Air.Active || w.HomeBox().L != bounds.L || w.HomeBox().T != bounds.T
                    || settings.Mirror != left || w.IsMouseCaptured || w.RightClickHome())
                    throw new Exception("Right click did not restore the original corner and controls");
            }
            Require(true, "right click during pickup, chase and hover returns directly " + (left ? "left" : "right"));
            // The old skirt gesture still selects the opposite corner.
            w.BeginPress(dress);
            var across = new Desk.XY { X = left ? area.Right - 40 : area.Left + 40, Y = dress.Y - 3 };
            w.EndPress(across, true);
            if (pet.Air.Active || settings.Mirror == left)
                throw new Exception("Horizontal corner selection was lost");
            settings.Mirror = left;
            w.Dock(false);
            settings.ShowWings = false;
            w.BeginPress(dress);
            w.EndPress(lift, true);
            if (pet.Air.Active) throw new Exception("Hidden wings still triggered a flight");
            Require(true, "hidden native window: gestures, hit testing, both return paths " + (left ? "left" : "right"));
        }
        finally { w.Close(); }
    }
}
