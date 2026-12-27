using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Stage
    {
        readonly Sprites art = new Sprites();
        const double PeepShift = 243;
        bool peeking, switching;
        double centerShift, headX, headY, turn, recover, eyeLift, retreat;
        double shoulder, footLift, hairAngle, hairRate, hairDown, fallRate, prevAngle;
        double kneeFlex, ankleLead;
        double BodyLift
        {
            get
            {
                return footLift - kneeFlex;
            }
        }
        internal double OnToes
        {
            get
            {
                return footLift;
            }
        }
        internal double HairLag
        {
            get
            {
                return hairAngle;
            }
        }
        internal bool AtEdge
        {
            get
            {
                return peeking;
            }
        }
        internal void StartPose()
        {
            peeking = cfg.IdleMode != 1;
            edge = peeking ? 1 : 0;
            groundShift = RestShift;
            centerShift = BodyShift = peeking ? PeepShift : groundShift;
            PositionEdge(1.0 / 60);
        }
        internal void MoveBody(double dt)
        {
            double age = now - beatTime;
            double quiet = now - lastAttention;
            double cycle = (now + 5.7) % 24;
            bool waiting = (now < 3.3 && (!Near || now - nearBegin < .38)) || (quiet > 9 && cycle < 4.3);
            bool wantsEdge = (cfg.IdleMode == 2 || (cfg.IdleMode == 0 && waiting)) &&
                Frame == Beat.Watch && !habit.Active && !Pulling && release < 0 && snug < .01;
            if (stayAtEdge && !Pulling && !startled && now < touchUntil + .16)
                wantsEdge = true;
            EdgeClock(wantsEdge && !Air.Active, dt);
            peeking = edge > .81;
            double resting = RestShift;
            retreat = EaseTo(retreat, (Frame == Beat.Shrink || Frame == Beat.Peek) ? 1 : 0, 10, dt);
            recover = EaseTo(recover, Frame == Beat.Dew ? 1 : 0, 6, dt);
            eyeLift = EaseTo(eyeLift, Frame == Beat.Horn || Frame == Beat.Soft && touchedCurl ? 1 : 0, 12, dt);
            double aim = resting + PeekDistance - 6 * recover;
            double follow = Ink.Clamp(holdX - AX - resting, -125, 151);
            groundShift = EaseTo(groundShift, aim, 10, dt);
            if (Math.Abs(groundShift - aim) < .9)
                groundShift = aim;
            centerShift = Ink.Blend(groundShift, PeepShift, .53 * edge + .47 * Ease(edge));
            switching = Math.Abs(groundShift - aim) > 2 || (edge > 0 && edge < 1);
            double raise = Ink.Clamp(holdY - (AY - 155), -62, 40);
            double bob = 3.4 * Math.Sin(now * 1.7);
            double side = snug * follow * (comfort ? .017 : .009) + retreat * 2 + 5.6 * leanAway
                + pressLift * pressSide * 8.4 + focusSide * lookCloser * 8;
            double up = snug * (.026 * raise - 1.3) - 3 * eyeLift + retreat * 8 - 3 * recover - 6 * attentionFlash + 10 * shy
                + 5 * tapLean - 6 * pressLift - 7 * lookCloser - 11 * returning + (habit.Kind == 1 ? 13 : 5) * habit.Attention;
            // The forehead approaches the hand by leaning through the shoulders.
            // Her centre does not slide horizontally on every pat.
            double lean = snug * ((comfort ? .0067 * follow : .52 * pressSide) + .012 * cue.Lean * turnSide);
            if (Air.Active)
            {
                double a = Air.Weight;
                side += (7 * lookX + 10 * Air.Facing) * a;
                up += a * (2 * Air.Bob - 8.5 * Air.Nestle - 6 * Air.Climb - 4 * Air.Withdraw) + 7.5 * Air.Drop + 8 * Air.Flare;
            }
            shoulder = EaseTo(shoulder, lean + .19 * tilt + 1.75 * leanAway, 13, dt);
            double beforeLift = BodyLift, previousToes = footLift;
            double tip = (1 - Ease(edge)) * snug * Ink.Clamp(-1.15 * cue.Rise, 0, 30);
            footLift = EaseTo(footLift, tip, tip > footLift ? 17 : 15, dt);
            if (footLift < .045)
                footLift = 0;
            // Load the knees briefly before rising, then absorb the last part
            // of the descent. A tap, a hair flick or a wall lean stays grounded.
            bool reaching = Frame == Beat.Soft && !comfort && !touchedCurl && !stayAtEdge;
            double bend = 0, lead = 0;
            if (reaching)
            {
                double prepare = Bell(now - lastDown, .14, .376) * Ease((HoldTime - .135) / .144);
                double settle = petting ? 0 : Bell(now - lastUp, .455, .407) * Ease((HoldTime - .462) / .37);
                bend = (1 - Ease(edge)) * (3.9 * prepare + 4.25 * settle);
                // The ankle on the reaching side rolls first. Never let the
                // trailing shoe turn the other way when the lift is very small.
                double rate = (footLift - previousToes) / Math.Max(.001, dt);
                lead = turnSide * Ink.Clamp(.037 * rate, -2.34, 2.34);
            }
            if (Air.Active)
                bend += 42 * Air.Drop + 9 * Bell(Air.Time, 0, .24);
            kneeFlex = EaseTo(kneeFlex, bend, 34, dt);
            if (kneeFlex < .003)
                kneeFlex = 0;
            ankleLead = EaseTo(ankleLead, lead, 26, dt);
            ankleLead = Ink.Clamp(ankleLead, -.66 * footLift, .66 * footLift);
            headX = EaseTo(headX, side, 19, dt);
            headY = EaseTo(headY, up + bob - 7.8 * AtEase, 16, dt);
            turn = tilt * (.84 - .31 * snug) + 2.2 * retreat;
            if (Frame == Beat.Wipe)
                turn = EaseTo(prevAngle - shoulder, 1.1 * Math.Sin(age * 12), 16, dt);
            if (Air.Active)
                AirBody();
            double angle = turn + shoulder + (Air.Active ? AirIncline : 0);
            // Keep the impulse independent of the number of rendered frames.
            hairAngle -= .67 * (angle - prevAngle);
            hairDown += .72 * (BodyLift - beforeLift);
            hairRate += (beforeLift - BodyLift) * 1.62;
            prevAngle = angle;
            int steps = Math.Max(1, (int)Math.Ceiling(dt * 150));
            for (int j = 0; j < steps; j++)
            {
                double h = dt / steps;
                hairRate += (-143 * hairAngle - 8.3 * hairRate) * h;
                hairAngle = Ink.Clamp(hairAngle + hairRate * h, -4.2, 4.2);
                fallRate += (-190 * hairDown - 10 * fallRate) * h;
                hairDown = Ink.Clamp(hairDown + fallRate * h, -13, 13);
            }
            BodyShift = centerShift + headX + 1.9 * turn + 10.98 * shoulder;
            alignLift = headY - .934 * BodyLift;
        }
        internal void DrawCharacter(DrawingContext d)
        {
            art.Grid(cfg.Pixels);
            BackDetails(d);
            double elapsed = now - beatTime;
            double boost = Frame == Beat.Horn ? 1 : Math.Max(alertEyes, .35 * lookCloser + .39 * returning);
            double ax = AX + centerShift;
            double gy = Ink.Blend(lookY, -1, eyeLift);
            if (InCostume)
            {
                DrawBalance(d);
                return;
            }
            else if (edgeBody)
            {
                puppet.Paint(d);
            }
            else
            {
                const double size = .934;
                string face = Frame == Beat.Soft ? (cue.Eyes ?? "open") : Frame == Beat.Dew ? "tender" :
                    "open";
                d.PushTransform(new TranslateTransform(ax - 486 * size, H - 13 - 1439 * size));
                d.PushTransform(new ScaleTransform(size, size));
                art.Upright(d, face, turn, headX, headY, lookX, gy, boost, shoulder, BodyLift, hairAngle, hairDown, Frame == Beat.Watch ? lid : SoftLids, tears,
                    Frame == Beat.Dew ? recover : Frame == Beat.Soft && comfort ? 1 : 0, attentionFlash, Frame == Beat.Soft && comfort, ankleLead);
                d.Pop();
                d.Pop();
            }
            if (Frame == Beat.Soft)
                cue.Accents(d, AX + BodyShift, AY + alignLift);
            if (Frame == Beat.Horn)
            {
                double t0 = Ink.Clamp(elapsed / .85);
                d.PushOpacity(1 - t0);
                Ink.Star(d, new Point(AX + BodyShift - 205, AY - 260 - 115 * t0), 33 - 8 * t0, "FFBC47", elapsed * 54);
                Ink.Star(d, new Point(AX + BodyShift + 179, AY - 305 - 85 * t0), 24 - 9 * t0, "FFE198", elapsed * 55);
                d.Pop();
            }

        }
    }
}
