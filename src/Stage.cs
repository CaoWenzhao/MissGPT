using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Lilac
{
    internal enum Beat
    {
        Watch, Curious, Soft, Horn, Surprise, Shrink, Peek, Wipe, Dew, Relief
    }
    internal sealed partial class Stage : FrameworkElement
    {
        public const double W = 1680, H = 1360;
        internal const double AX = W - 532, AY = 535;
        internal double BodyShift
        {
            get; private set;
        }
        double snug, alignLift, holdX, holdY;
        readonly Prefs cfg;
        readonly Elastic ribbon = new Elastic();
        readonly Sparks sparks = new Sparks();
        readonly Random rng = new Random(8623);
        internal Beat Frame
        {
            get; private set;
        }
        internal bool Pulling
        {
            get; private set;
        }
        internal bool Animating
        {
            get
            {
                return Air.Active || AtEase > 0 || Greeting || (cfg.ShowTail && tail.Waving(now)) || Pulling || release >= 0 || sparks.Count > 0 || startled || lid > 0 || petting || habit.Active || detailsMoving || changingGaze || now < touchUntil || snug > .02 || Math.Abs(hairAngle) > .2 || footLift > .5 || switching || (reveal > .025 && reveal < .96);
            }
        }
        public bool Near
        {
            get; private set;
        }
        internal double VisibleGrip
        {
            get
            {
                return reveal;
            }
        }
        internal double PeekDistance
        {
            get; private set;
        }
        internal int Encounters
        {
            get; private set;
        }
        internal int Pats
        {
            get; private set;
        }
        internal double Age
        {
            get
            {
                return now;
            }
        }
        internal double StrikeTime
        {
            get
            {
                return startled ? now - hit : -1;
            }
        }
        internal double ReleaseTime
        {
            get
            {
                return release < 0 ? -1 : now - release;
            }
        }
        Point target = new Point(-200, 1200), lastTarget = new Point(-200, 1200);
        internal Point Cheek
        {
            get
            {
                return new Point(AX - 72 + BodyShift, AY + 60 + alignLift);
            }
        }
        internal Point TopHair
        {
            get
            {
                return new Point(AX + BodyShift, AY - 181 + alignLift);
            }
        }
        internal Point Horn
        {
            get
            {
                return new Point(AX + BodyShift + (202 - 64 * EdgeTilt), AY - 310 + alignLift);
            }
        }
        Point Sight;
        double now, lastAttention, noHoverUntil, blinkAt = 6.8, lid, hit, release = -1, touchUntil, touchBegin,
            reveal, hover, nearBegin, grab, beatTime, tilt, lookX, lookY, lastPing = -1, signal;
        readonly Random blinkClock = new Random(48121);
        bool startled, petting, touchedHorn;
        double settledStroke;
        bool dabbed, comfort;
        int comfortStyle, lastComfort = -1;
        double nudgeEnd, turnSide = 1;
        ComfortCue cue;
        internal int Routine
        {
            get
            {
                return comfortStyle + 1;
            }
        }
        double tears, waterAtTouch;
        double SoftLids
        {
            get
            {
                if (Frame != Beat.Soft || touchedHorn || touchedCurl)
                    return 0;
                double t = now - (comfort ? touchBegin : lastDown);
                // A brief pat gets an open-eyed smile. With a longer hold the
                // eyes soften once, leaving the pupils in view throughout.
                double held = comfort ? (petting ? t : Math.Max(0, nudgeEnd - touchBegin)) : HoldTime;
                double depth = Ease((held - .42) / .27);
                return .30 * depth * Ease((t - .68) / .21) * (1 - Ease((t - 1.03) / .24));
            }
        }
        public Stage(Prefs prefs)
        {
            cfg = prefs;
            Focusable = false;
            ClipToBounds = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            Frame = Beat.Watch;
            Elastic.Warm();
            if (cfg.ShowWings) WarmFlightCode();
            StartPose();
        }
        internal bool OverGrip(Point p)
        {
            return !Air.Active && (!UsingSpace || (!Pulling && !startled && IconAmount > .70)) && reveal > .20 && (Handle - p).Length < 130;
        }
        static bool Inside(Point p, double x, double y, double u, double v)
        {
            double dx = (p.X - x) / u, dy = (p.Y - y) / v;
            return dx * dx + dy * dy <= 1;
        }
        internal void Pat(Point p, bool first)
        {
            if (startled && release < 0)
                return;
            if (startled && release >= 0 && (leftSurface < 0 || recoveryAge < .10 || Frame == Beat.Wipe))
            {
                queuePoint = p;
                queuePat = true;
                queueHeld = true;
                return;
            }
            bool horn = IsHorn(p);
            bool curl = !horn && (IsCurl(p) || (!first && petting && touchedCurl && (p - downCurl).Length < 85));
            bool change = horn != touchedHorn || curl != touchedCurl;
            bool newDown = first || !petting || change;
            // Keep the existing reaction when the same spot is patted again.
            // In particular, do not reset either the gaze or the moisture clock.
            bool join = (first || !petting) && !change && !startled && now < touchUntil && now - lastUp < .57;
            if (newDown)
            {
                if (!join)
                {
                    comfort = !horn && !curl && startled && release >= 0 && HasTears;
                    if (comfort)
                    {
                        if (lastComfort != 4 && rng.Next(6) == 0)
                            comfortStyle = 4;
                        else if (lastComfort == 1)
                            comfortStyle = 5;
                        else if (lastComfort == 5)
                            comfortStyle = 1;
                        else
                            comfortStyle = rng.Next(2) == 0 ? 1 : 5;
                        lastComfort = comfortStyle;
                    }
                    else
                        comfortStyle = 0;
                    turnSide = p.X > AX + BodyShift + 45 ? -1 : 1;
                    nudgeEnd = 0;
                    waterAtTouch = tears;
                    touchBegin = now;
                    release = -1;
                    startled = false;
                    pressSide = 0;
                }
                if (first || !petting)
                {
                    Pats++;
                    if (!horn && !curl)
                        Greet();
                    stayAtEdge = edge > .9 && !comfort;
                }
                lastDown = now;
                awayAt = -10;
                awaitReturn = !horn && !curl;
                if (curl)
                    downCurl = p;
                if (!comfort && !curl && (!join || now - lastPing > .41))
                {
                    sparks.Scatter(p, horn ? 4 : 2, horn ? 1 : 0);
                    lastPing = now;
                }
            }
            else if (!comfort && !curl && now - lastPing > .67 && (p - lastSpark).Length > 88)
            {
                sparks.Scatter(p, 1, horn ? 1 : 0);
                lastPing = now;
            }
            if (lastPing == now)
                lastSpark = p;
            holdX = p.X;
            holdY = p.Y;
            signal = Ink.Clamp((p.X - (AX + BodyShift)) / 270, -1, 1);
            petting = true;
            touchedHorn = horn;
            touchedCurl = curl;
            touchUntil = now + (horn ? .9 : 1.25);
            lastAttention = now;
        }
        internal void LetGo()
        {
            queueHeld = false;
            if (Pulling)
                DropHandle();
            if (petting)
            {
                lastUp = now;
                if (touchedHorn)
                    touchUntil = Math.Max(touchUntil, now + .76);
                else
                {
                    if (nudgeEnd == 0 || !comfort)
                        nudgeEnd = now;
                    double end = comfortStyle == 5 ? Math.Max(touchBegin + 2.53, now + 1.34) :
                        touchBegin + (comfort ? 2.20 : touchedCurl ? 1.12 : 1.42);
                    touchUntil = Math.Max(end, now + (comfort ? 1.02 : .94));
                }
            }
            petting = false;
        }
        static double Ease(double t)
        {
            return Ink.Smooth(t);
        }
        double EaseTo(double cur, double goal, double rate, double dt)
        {
            return cur + (goal - cur) * (1 - Math.Exp(-rate * dt));
        }
        double recoilTime
        {
            get
            {
                return Math.Max(hit + .32, (leftSurface >= 0 ? leftSurface : release) + RecoveryDelay);
            }
        }
        double recoveryAge
        {
            get
            {
                return now - recoilTime;
            }
        }
        double InHand
        {
            get
            {
                return !Pulling && release < 0 ? 0 : now - grab;
            }
        }
        internal void Advance(double dt, Point pointer, bool near)
        {
            now += dt;
            target = pointer;
            if (Air.Active || (near && (target - lastTarget).Length > 1))
                lastAttention = now;
            if (Pulling)
            {
                Pull(pointer);
                lastAttention = now;
            }
            if (near && !Near)
            {
                nearBegin = now;
                if (cfg.ShowTail && !Air.Active && !UsingSpace) tail.Notice(now);
            }
            Near = near;
            if (near)
                noHoverUntil = now + .34;
            if (petting)
            {
                lastAttention = now;
                touchUntil = now + .4;
            }
            lastTarget = target;
            bool present = !Air.Active && (UsingSpace || !cfg.HoverOnly || near || now < noHoverUntil);
            reveal = EaseTo(reveal, present ? 1 : 0, present ? 18 : 9, dt);
            if (!present && reveal < .015)
                reveal = 0;
            hover = EaseTo(hover, OverGrip(pointer) && !Pulling ? 1 : 0, 21, dt);
            sparks.Tick(dt);
            if (UsingSpace)
                Play(dt);
            if (queuePat && !Pulling && startled && leftSurface >= 0 && recoveryAge >= (dabbed ? 1.20 : .11))
            {
                queuePat = false;
                Frame = HasTears ? Beat.Dew : Beat.Relief;
                bool held = queueHeld;
                queueHeld = false;
                Pat(queuePoint, true);
                if (!held)
                    LetGo();
            }
            if (Pulling && startled && leftSurface >= 0 && recoveryAge > EndReaction)
                startled = false;
            if (!Pulling && release >= 0 && ReleaseTime >= .55 && (!startled || recoveryAge > EndReaction))
            {
                startled = false;
                release = -1;
            }
            var desired = Beat.Watch;
            PeekDistance = 0;
            if (startled)
            {
                double t = now - hit;
                if (Pulling && leftSurface < 0 || recoveryAge < 0)
                {
                    desired = t < .17 ? Beat.Surprise : t < .77 ? Beat.Shrink : Beat.Peek;
                    PeekDistance = (30 + 28 * ribbon.Load) * Ease((t - .04) / .38);
                }
                else
                {
                    double z = recoveryAge;
                    PeekDistance = 30 * (1 - Ease(z / 1.1));
                    if (z < .10)
                        desired = Beat.Peek;
                    else if (dabbed && z < 1.20)
                        desired = Beat.Wipe;
                    else if (HasTears && z < 3.95)
                        desired = Beat.Dew;
                    else
                        desired = Beat.Relief;
                }
            }
            else if (Pulling && InHand > .10)
                desired = Beat.Curious;
            else if (now < touchUntil)
                desired = touchedHorn ? Beat.Horn : Beat.Soft;
            if (Frame != desired)
            {
                Frame = desired;
                beatTime = now;
            }
            Arrival();
            // Idle blinks use their own clock. Never squeeze one in at the
            // end of a gesture, or let a queued blink interrupt eye contact.
            if (Frame != Beat.Watch || UsingSpace || petting)
                blinkAt = Math.Max(blinkAt, now + 3.6);
            if (now > blinkAt + .135)
                blinkAt = now + 6.5 + 3.5 * blinkClock.NextDouble();
            lid = now < blinkAt ? 0 : Math.Sin(Math.PI * Ink.Clamp((now - blinkAt) / .135));
            if (Frame == Beat.Soft)
            {
                double duration = now - touchBegin;
                if (comfortStyle == 5)
                {
                    double after = nudgeEnd <= 0 ? 0 : Math.Max(0, now - Math.Max(nudgeEnd, touchBegin + 1.21));
                    duration = Math.Min(1.21, duration) + after;
                }
                cue = ComfortCue.At(comfortStyle, duration);
            }
            else
                cue = new ComfortCue();
            PatResponse(dt);
            // A long motion collects water behind the closed lids. It is
            // already there when the first eye opens, even with the grip held.
            double pooled = moistSince < 0 ? 0 : Ease((now - moistSince) / .163) * (.86 + .08 * Ease((now - moistSince - .16) / .85));
            if (HasTears && (Frame == Beat.Wipe || Frame == Beat.Dew))
            {
                double begin = dabbed ? .88 : .10;
                double settle = dabbed ? 1.92 : 1.40;
                double level = pooled * (1 + .063 * Ease(fromWalk) * Ease((recoveryAge - begin) / .55));
                tears = level * (1 - Ease((recoveryAge - settle) / (3.85 - settle)));
            }
            else if (Frame == Beat.Soft && comfort)
            {
                tears = waterAtTouch * (1 - Ease((now - touchBegin - .143) / .554));
            }
            else if (startled && (Frame == Beat.Shrink || Frame == Beat.Peek || Frame == Beat.Surprise))
            {
                tears = pooled;
            }
            else
                tears = 0;
            IdleHands(dt);
            Attend(IdleSight(Observe(pointer, dt)), dt);
            double goal = 0;
            if (Frame == Beat.Curious)
                goal = Ease((now - grab - .1) / .51) * (-4.60 + 1.6 * lookY) * (1 - .91 * shy) + 2.35 * leanAway;
            else if (Pulling && startled)
                goal = -1.5 + 4.6 * ribbon.Stroke * ribbon.Load + 2 * lookX;
            else if (Frame == Beat.Soft)
                goal = turnSide * cue.Turn + (comfort ? signal * 1.4 : touchedCurl ? 0 : pressSide * (2.35 + 1.22 * pressLift));
            else if (Frame == Beat.Watch)
                goal = (near ? 1.28 * lookY : 0) + 1.32 * watchTurn + 2.57 * interest * focusSide + HabitTilt;
            else if (Frame == Beat.Dew)
                goal = -2.4;
            tilt = EaseTo(tilt, goal, 8, dt);
            snug = EaseTo(snug, desired == Beat.Soft ? 1 : 0, desired == Beat.Soft ? 8 : 11, dt);
            MoveBody(dt);
            art.Grid(cfg.Pixels);
            art.RestEyes(lookX, Ink.Blend(lookY, -1, eyeLift), dt, Frame == Beat.Watch && !UsingSpace);
            BalanceStep(dt);
            FlexDetails(dt);
            Respond(dt);
            if (Air.Contact) tail.Wag(now);
            tail.Step(Air, puppet, Shoulders, now, dt);
            if (UsingSpace && ribbon.Drop > .02)
                ribbon.Contour(Costume());
            InvalidateVisual();
        }
        internal void RenderScene(DrawingContext d, bool room = false, bool showTool = true)
        {
            RenderLayers(d, room, showTool, false);
        }
        void RenderLayers(DrawingContext d, bool room, bool showTool, bool layered)
        {
            if (cfg.Mirror)
                d.PushTransform(new ScaleTransform(-1, 1, W / 2, 0));
            d.PushClip(new RectangleGeometry(room ? new Rect(-Extra, -Sky, W + Extra, H + Sky) : new Rect(0, 0, W, H)));
            if (showTool)
                DrawToy(d, !layered, !layered || !RaisedButton);
            DrawCharacter(d);
            sparks.Draw(d);
            d.Pop();
            if (cfg.Mirror)
                d.Pop();
        }
        protected override void OnRender(DrawingContext d)
        {
            if (ActualWidth < 1 || ActualHeight < 1)
                return;
            d.PushTransform(new ScaleTransform(ActualWidth / W, ActualHeight / H));
            RenderLayers(d, false, true, UsingSpace && Expanded);
            ScheduleFlightArt();
            d.Pop();
        }
    }
}
