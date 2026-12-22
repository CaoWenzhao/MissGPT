using System;
using System.Windows;
namespace Lilac
{
    internal sealed partial class Stage
    {
        double lastDown = -10, lastUp = -10, pressSide, pressLift, tapLean;
        bool touchedCurl, stayAtEdge;
        internal void SlideHead(Point p)
        {
            if (IsHead(p))
                Pat(p, false);
            else if (petting && (p - new Point(holdX, holdY)).Length > 47)
                LetGo();
        }
        Point downCurl, lastSpark;
        double HoldTime
        {
            get
            {
                return Math.Max(0, (petting ? now : lastUp) - lastDown);
            }
        }
        double HeadRoll
        {
            get
            {
                return StepRoll;
            }
        }
        Point HeadLocal(Point p)
        {
            Vector v = p - EyeCenter;
            double a = -HeadRoll * Math.PI / 180;
            return new Point(486 + (v.X * Math.Cos(a) - v.Y * Math.Sin(a)) / .934,
                             572 + (v.Y * Math.Cos(a) + v.X * Math.Sin(a)) / .934);
        }
        internal bool IsHorn(Point p)
        {
            var u = HeadLocal(p);
            // Keep the central lock separate from the two curved horns.
            if (u.X < 377 && u.Y > 102 && u.Y < 374)
            {
                return Math.Abs(u.X - (342 - 65 * Ease((u.Y - 151) / 165))) < 40 + 23 * Ease((u.Y - 142) / 134);
            }
            return u.X > 622 && u.Y > 57 && u.Y < 369 &&
                Math.Abs(u.X - (669 + 62 * Ease((u.Y - 126) / 142))) < 43 + 30 * Ease((u.Y - 106) / 105);
        }
        internal bool IsCurl(Point p)
        {
            var u = HeadLocal(p);
            if (u.X < 377 || u.X > 611 || u.Y < 47 || u.Y > 259)
                return false;
            double dy = 25 * curlBase + 57 * curlTip * Ease((u.X - 403) / 130);
            return u.Y <= 197 + dy || u.X < 475 && u.Y < 246;
        }
        internal bool IsHead(Point p)
        {
            return IsHorn(p) || IsCurl(p) || Inside(HeadLocal(p), 486, 470, 308, 245);
        }
        static double Bell(double age, double start, double length)
        {
            double wave = Math.Sin(Math.PI * Ink.Clamp((age - start) / length));
            return wave * wave;
        }
        void PatResponse(double dt)
        {
            bool active = Frame == Beat.Soft && !comfort && !touchedCurl;
            double age = now - lastDown;
            double releaseWeight = petting ? 1 : 1 - Ease((now - lastUp - .105) / .50);
            double follow = active ? Ease((HoldTime - .31) / .55) * releaseWeight : 0;
            pressLift = EaseTo(pressLift, follow, follow > pressLift ? 16 : 12, dt);
            // Measure lateral motion from the planted pose. If the origin
            // follows her head too, she will push against her own movement.
            double position = Ink.Clamp((holdX - AX - centerShift) / 245, -.76, .76);
            double touch = Ease((HoldTime - .04) / .19) * releaseWeight;
            pressSide = EaseTo(pressSide, active ? position * (.09 + .91 * touch) : 0, 13, dt);
            tapLean = EaseTo(tapLean, active ? Bell(age, .025, .56) * (1 - pressLift) : 0, 22, dt);
            if (Frame != Beat.Soft)
                return;
            if (comfort)
            {
                // Let the mouth soften while there is still water in both eyes.
                cue.Eyes = now - touchBegin < .24 ? "tender" : "happy";
                return;
            }
            cue = new ComfortCue { Eyes = "open" };
            if (touchedCurl)
            {
                cue.Turn = -1.6 * Bell(age, 0, .65) + 1.75 * Bell(age, .39, .81);
                return;
            }
            cue.Eyes = now - touchBegin > .18 ? "happy" : "open";
            cue.Turn = 1.19 * tapLean - .42 * pressLift * Bell(age, .52, .82);
            cue.Rise = -pressLift * (18.5 + 2.3 * Math.Sin(age * 3.7 - 2.2));
            cue.Lean = -5 * tapLean;
        }
        // Stable at the 15 Hz quiet rate and at high refresh rates.
        static void ElasticDetail(ref double x, ref double speed, double goal, double omega, double damping, double dt)
        {
            int n = Math.Max(1, (int)Math.Ceiling(dt * 200));
            for (int i = 0; i < n; i++)
            {
                double h = dt / n;
                speed += ((goal - x) * omega * omega - speed * 2 * damping * omega) * h;
                x += speed * h;
            }
            if (Math.Abs(x - goal) < .0004 && Math.Abs(speed) < .002)
            {
                x = goal;
                speed = 0;
            }
        }
        double curlBase, curlBaseRate, curlTip, curlTipRate;
        double earSwing, earRate, previousRoll;
        bool detailsMoving
        {
            get
            {
                return Math.Abs(curlBase) + Math.Abs(curlTip) > .012 || Math.Abs(earRate) > 2;
            }
        }
        void FlexDetails(double dt)
        {
            bool touch = petting && touchedCurl && !Pulling;
            double want = touch ? 1 : !petting && touchedCurl && now - lastUp < .092 && !Pulling ? .67 : 0;
            ElasticDetail(ref curlBase, ref curlBaseRate, want, 28, touch ? .86 : .53, dt);
            ElasticDetail(ref curlTip, ref curlTipRate, curlBase, 23, touch ? .75 : .35, dt);
            double roll = HeadRoll;
            earSwing -= .79 * (roll - previousRoll);
            previousRoll = roll;
            // The pin constrains the diamond while it is held. As her fingers
            // open, restore the free pendulum with the existing angular speed.
            double pinch = habit.Stud;
            double target = -.85 * roll + 2.6 * hairAngle - 4 * tapLean - 14.65 * pinch;
            ElasticDetail(ref earSwing, ref earRate, target, 13 + 8.3 * pinch, .34 + .56 * pinch, dt);
            art.Details(curlBase, curlTip, earSwing);
            art.PoseHands(habit, cfg, now, dt, turn, headX, headY, Ink.Clamp(earSwing, -13, 15));
        }
    }
}
