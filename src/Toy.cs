using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Stage
    {
        // The handle stays in a small play area next to the character. Negative Y is
        // real desktop space above her, so the entire drop is visible when lifted.
        internal const double Sky = 1740, Extra = 1130;
        internal double AvailableSky = Sky;
        internal bool UsingSpace
        {
            get
            {
                return Pulling || (release >= 0 && ReleaseTime < .55);
            }
        }
        internal Point DockPoint
        {
            get
            {
                return new Point(270, 507 + Math.Sin(now * 2.6) * 13);
            }
        }
        internal Point Handle
        {
            get
            {
                return UsingSpace ? gripAt : DockPoint;
            }
        }
        internal Point Toe
        {
            get
            {
                return ribbon.Tip;
            }
        }
        internal Point FreeEnd
        {
            get
            {
                return ribbon.FreeTip;
            }
        }
        internal Point Joint
        {
            get
            {
                return ribbon.Root;
            }
        }
        internal double StrokeLength
        {
            get
            {
                return ribbon.Distance;
            }
        }
        internal double Pressure
        {
            get
            {
                return ribbon.Load;
            }
        }
        internal double SurfaceWidth
        {
            get
            {
                return ribbon.Width;
            }
        }
        internal double LipDepth
        {
            get
            {
                return ribbon.Cap;
            }
        }
        internal double Peeling
        {
            get
            {
                return ribbon.Peel;
            }
        }
        internal bool OnSurface
        {
            get
            {
                return ribbon.Attached;
            }
        }
        internal int Landings
        {
            get
            {
                return ribbon.Contacts;
            }
        }
        Point gripAt, gripRequest, dropStart;
        Vector gripBias;
        double dropLength, returnBump;
        // The handle fades into the drag drawing. Drive the transition in
        // both directions from the same amount of visible extension so that
        // releasing early can reverse the fade without an empty interval.
        double IconAmount
        {
            get
            {
                return UsingSpace ? 1 - Ease((ribbon.Drop - .035) / .29) : 1;
            }
        }
        Point Pivot()
        {
            return gripAt + new Vector(0, 29);
        }
        internal Point HandleFor(Point aim)
        {
            return new Point(aim.X, aim.Y - Elastic.LengthFor(cfg.Tongue) - 29);
        }
        Point LimitGrip(Point drag)
        {
            return new Point(Ink.Clamp(drag.X, 141, W - 157), Ink.Clamp(drag.Y, -AvailableSky + 126, 800));
        }
        internal void Grab(Point p)
        {
            gripAt = Handle;
            gripBias = gripAt - p;
            if (gripBias.Length > 146)
                gripBias = new Vector();
            gripRequest = LimitGrip(p + gripBias);
            touchUntil = 0;
            petting = false;
            touchedCurl = false;
            stayAtEdge = false;
            awaitReturn = false;
            returning = 0;
            lastAttention = now;
            Pulling = true;
            bool continuing = startled && leftSurface >= 0 && (recoveryAge < 0 || Frame == Beat.Wipe);
            grab = now;
            release = -1;
            reveal = 1;
            target = p;
            queuePat = queueHeld = false;
            returnBump = 0;
            ribbon.Start(Pivot(), cfg.Tongue);
            settledStroke = 0;
            drive = 0;
            pressing = new PressPath();
            if (!continuing)
            {
                startled = false;
                locks.Clear();
                dabbed = false;
                leftSurface = -1;
                ResetBalance();
            }
        }
        internal void Pull(Point p)
        {
            if (!Pulling)
                return;
            target = p;
            gripRequest = LimitGrip(p + gripBias);
        }
        void DropHandle()
        {
            if (!Pulling)
                return;
            if ((gripRequest - gripAt).Length > 2)
                Play(.009);
            // A quick second click may cross the drag threshold and finish
            // before the first animation tick. In that case there is nothing
            // to retract. Do not hide the icon for the full return interval.
            if (!startled && ribbon.Drop < .04 && (now == grab || (gripAt - DockPoint).Length < 96))
            {
                gripAt = DockPoint;
                Pulling = false;
                release = -1;
                lastAttention = now;
                pressing = new PressPath();
                InvalidateVisual();
                return;
            }
            dropLength = ribbon.Drop;
            release = now;
            dropStart = gripAt;
            Pulling = false;
            lastAttention = now;
            pressing = new PressPath();
        }
        void Play(double dt)
        {
            double r = ReleaseTime, open;
            Point before = gripAt;
            if (Pulling)
            {
                gripAt = gripRequest;
                double age = now - grab;
                // The extension and the first rebound meet at zero speed.
                // There is no second kick when the spring takes over.
                open = Gentle(age / .254);
                double tail = Math.Max(0, age - .254);
                open += .073 * Ease(tail / .058) * Math.Sin(tail * 19.2) * Math.Exp(-7.5 * tail);
            }
            else
            {
                double hold = startled ? .132 : .035;
                double p = Ease((r - hold) / .335);
                double lift = (startled ? 116 : 32) * Ease(r / hold) * (1 - p);
                gripAt = dropStart + (DockPoint - dropStart) * p - new Vector(0, lift + Math.Sin(p * Math.PI) * 73);
                gripAt.Y = Math.Max(-AvailableSky + 92, gripAt.Y);
                open = dropLength * (1 - Ease((r - hold) / .248));
                double t = Math.Max(0, r - hold - .31);
                returnBump = t > 0 ? Math.Sin(t * 34) * Math.Exp(-18 * t) : 0;
            }
            var actor = Costume();
            ribbon.Step(Pivot(), open, dt, actor, Pulling, r);
            if (Pulling && ribbon.NewContact)
            {
                if (startled && leftSurface >= 0 && InCostume)
                    puppet.KeepPose(now);
                if (!startled || leftSurface >= 0 && recoveryAge >= 0)
                {
                    double previousMoisture = startled && tears > .8 ? moistSince : -1;
                    noticeCarry = !startled ? Ink.Clamp(BodyShift - centerShift, -26, 31) : 0;
                    hit = now;
                    startled = true;
                    Encounters++;
                    dabbed = false;
                    ResetBalance();
                    moistSince = previousMoisture;
                }
                else
                    ResumePose();
                leftSurface = -1;
                if (now - lastPing > .26)
                {
                    sparks.Scatter(ribbon.TouchPoint, 3, 2);
                    lastPing = now;
                }
            }
            if (startled && !ribbon.Attached)
                BeginRest();
            MeasureGesture(Pulling ? gripAt - before : new Vector(), dt);
            if (Pulling && ribbon.Attached)
            {
                if (ribbon.UpperContact || ribbon.TouchPoint.Y < AY + 211)
                    dabbed = true;
                if (now - lastPing > .38 && ribbon.Distance > settledStroke + 158)
                {
                    var sparkle = ribbon.TouchPoint + new Vector(-21, -12);
                    sparks.Scatter(sparkle, 2, 2);
                    settledStroke = ribbon.Distance;
                    lastPing = now;
                }
            }
        }
        void DrawToy(DrawingContext d, bool prop = true, bool button = true)
        {
            if (reveal < .012)
                return;
            double icon = IconAmount;
            d.PushOpacity(reveal);
            if (prop && UsingSpace && ribbon.Drop > .02)
                ribbon.Draw(d, Costume());
            if (button && icon > .001)
            {
                d.PushOpacity(icon);
                double k = (.65 + .35 * reveal) * (2.06 + .22 * hover + .45 * returnBump);
                Grip.Draw(d, Handle, k * (.44 + .56 * icon), Math.Sin(now * 2.4) * 4, now, hover);
                d.Pop();
            }
            d.Pop();
        }
    }
}
