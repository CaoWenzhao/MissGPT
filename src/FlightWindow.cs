using System;
using System.Windows;
using System.Windows.Input;

namespace Lilac
{
    internal sealed partial class Companion
    {
        bool liftCandidate, liftFromHead, crossing;
        Rect flightBounds;

        Rect DockBounds => new Rect(cornerX, cornerY, basePixelsW, basePixelsH);
        static Point ScreenPoint(Desk.XY p) => new Point(p.X, p.Y);

        // Only the captured press may lift her. Keep normal mouse clicks and
        // the little tool separate, even if a window moves under the cursor.
        internal bool TryLift(Desk.XY pt)
        {
            if (Pet.Air.Held) return true;
            if (!liftCandidate || !Pet.CanLift || pass || OpenMenu) return false;
            var delta = ScreenPoint(pt) - ScreenPoint(downMouse);
            if (Pet.Air.Active)
            {
                if (Math.Abs(delta.X) < dragWidth && Math.Abs(delta.Y) < dragHeight) return false;
                if (liftFromHead && delta.Length < basePixelsH * .124) return false;
            }
            else if (!Flight.LiftGesture(delta, basePixelsH, liftFromHead)) return false;
            choosingCorner = liftCandidate = false;
            EndFlightClicks();
            Pet.StartLift(ScreenPoint(downMouse), flightBounds, DockBounds);
            Cursor = Cursors.SizeAll;
            if (!test && !synced)
            {
                since = watch.Elapsed.TotalSeconds;
                SetRendering(true);
            }
            return true;
        }

        void FlightPass(bool enabled)
        {
            if (crossing == enabled) return;
            crossing = enabled;
            Desk.NoActivate(this, pass || enabled);
        }

        internal void FlyStep(Desk.XY pt, double dt, bool grabbed)
        {
            if (!Pet.Air.Active) return;
            var air = Pet.Air;
            // While the menu is open, keep flapping over the same spot.
            // Following menu entries could otherwise trigger a nuzzle.
            air.Step(dt, ScreenPoint(pt), grabbed || pass || OpenMenu);
            // The greeting still passes normal taps through to the desktop.
            FlightPass(air.Passing && !grabbed);
            var pos = air.Position;
            int x = (int)Math.Round(pos.X), y = (int)Math.Round(pos.Y);
            var old = HomeBox();
            if (x != old.L || y != old.T)
                Desk.Move(this, x, y);
        }

        FlightClicks flightClicks;

        bool MayRecall => !shut && !away && !hiddenByFullscreen && !pass && IsVisible
            && !OpenMenu && !homePress && Pet.Air.Following;

        void EndFlightClicks()
        {
            var listener = flightClicks;
            flightClicks = null;
            listener?.Stop();
        }

        // The OS sends a press on transparent hair gaps to whatever is
        // behind her. Listen for the return button only during a nearby
        // flight. Keep captured drags on the existing WPF path.
        internal void TrackFlightClicks(Desk.XY cursor)
        {
            if (!MayRecall || IsMouseCaptured)
            {
                EndFlightClicks();
                return;
            }
            var screen = HomeBox();
            if (screen.R <= screen.L || screen.B <= screen.T)
            {
                EndFlightClicks();
                return;
            }
            var box = new Rect(screen.L, screen.T, screen.R - screen.L, screen.B - screen.T);
            double arm = box.Height * (flightClicks == null ? .44 : .80);
            if (cursor.X < box.Left - arm || cursor.X > box.Right + arm ||
                cursor.Y < box.Top - arm || cursor.Y > box.Bottom + arm)
            {
                EndFlightClicks();
                return;
            }

            var target = new ReturnTarget(box, flightBounds, Config.Mirror,
                Pet.ReturnOutline, Environment.TickCount);
            if (flightClicks != null)
            {
                flightClicks.Update(target);
                return;
            }
            FlightClicks scope = null;
            scope = new FlightClicks(Desk.H(this), Dispatcher, delegate
            {
                if (scope == flightClicks && MayRecall) RightClickHome(false);
            }, target);
            flightClicks = scope;
            scope.Start();
        }

        void PrepareDock(Rect next)
        {
            Pet.Air.Reframe(next, DockBounds, Config.Mirror);
            FlightPass(Pet.Air.Passing);
            flightBounds = next;
        }

        internal void ReturnHome()
        {
            if (Pet.Air.Active)
            {
                EndFlightClicks();
                Pet.Air.GoHome();
                FlightPass(false);
            }
            else Recall();
        }
    }
}
