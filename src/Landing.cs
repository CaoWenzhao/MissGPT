using System;
using System.Windows;

namespace Lilac
{
    internal sealed partial class Flight
    {
        const double SettleTime = .54;
        double startPhase, tempo = 1.71, startHz, cruiseHz, upTime, downTime;
        const double FinalHz = 1.64;

        // Integral of smoothstep, with zero velocity and acceleration at
        // either end of a journey. The straight part of a long trip does not
        // have to get twice as fast to make up for a slow start and finish.
        static double Ramp(double u) => u * u * u * (1 - .5 * u);
        static double Travel(double t, double total)
        {
            double a = Math.Min(.64, total * .31);
            double b = Math.Min(1.17, total * .54);
            double route = total - .5 * (a + b);
            if (t < a) return a * Ramp(t / a) / route;
            if (t < total - b) return (t - .5 * a) / route;
            return 1 - b * Ramp(Ink.Clamp((total - t) / b)) / route;
        }

        // Aim the final downstroke through first contact. Integrate the two
        // tempo ramps analytically. A short pickup need not land on the beat.
        void PlanReturn(double distance)
        {
            double trip = Ink.Clamp(.89 + distance / Math.Max(1.83 * H, .249 * area.Width), .9, 4.43);
            duration = Ink.Blend(.30 + .18 * weight + .212 * approach, trip, returnArc);
            startPhase = phase;
            startHz = tempo;
            double nominal = Ink.Blend(1.71, 1.97, approach);
            double a = Math.Min(.26, .25 * duration), b = Math.Min(.46, .42 * duration);
            double beats = nominal * duration + .5 * (a * (startHz - nominal) + b * (FinalHz - nominal));
            double missing = (3.26 - startPhase) / Tau - beats;
            double shift = (missing - Math.Round(missing)) * approach * Ease((duration - .39) / .29);
            duration = Math.Min(4.47, duration + .58 * shift / nominal);
            upTime = Math.Min(.26, .25 * duration);
            downTime = Math.Min(.46, .42 * duration);
            cruiseHz = (beats + shift - .5 * (startHz * upTime + FinalHz * downTime))
                / (duration - .5 * (upTime + downTime));
        }

        void LandingBeat()
        {
            double t = Math.Min(age, duration);
            double a = Ink.Clamp(t / upTime), b = Ink.Clamp((t - duration + downTime) / downTime);
            tempo = cruiseHz + (startHz - cruiseHz) * (1 - Ease(a)) + (FinalHz - cruiseHz) * Ease(b);
            double count = cruiseHz * t + (startHz - cruiseHz) * upTime * (a - Ramp(a))
                + (FinalHz - cruiseHz) * downTime * Ramp(b);
            phase = (startPhase + Tau * count) % Tau;
        }

        double FromTouch => Phase == FlightPhase.Settle ? age : age - duration;
        internal double SinceLanding => Phase == FlightPhase.Settle && approach > .47 ? age : -1;
        void Approach(double dt)
        {
            var before = Position;
            double u = Ink.Clamp(age / duration);
            double route = Travel(age, duration - .086 * returnArc);
            var path = start + (home.TopLeft - start) * route;
            // Dissipate the incoming drag in real time. Otherwise a fast
            // release can send her several body lengths past the corner.
            path += startSpeed * (age * Math.Exp(-age / .142) * (1 - Ease(u / .60)));
            double above = Ink.Clamp((home.Top - start.Y) / (1.70 * H));
            double rise = Ease(age / Math.Min(.61, .46 * duration));
            double descent = Ink.Clamp((duration - age) / .436);
            double arc = Math.Sin(Math.PI * route);
            path.Y -= H * returnArc * (.119 * rise * descent * (2 - descent)
                + (.195 - .162 * above) * arc * arc);
            Position = Bound(path);
            velocity = (Position - before) / dt;
            weight = Ink.Blend(startWeight, LandingWeight, Ease(u / .22)) *
                (1 - Ease(1 + FromTouch / Math.Min(.539, duration)));
            if (age >= duration)
            {
                LandingBeat();
                Phase = FlightPhase.Settle;
                Position = home.TopLeft;
                velocity = default;
                age -= duration;
                weight = 0;
            }
        }

        struct PoseWeights
        {
            internal double Align, Feet, Wings, Left, Right;
            internal double Balance, Toe, Sink, Bounce, Fold;

            internal static PoseWeights Free(double a)
            {
                double arms = a * Ease((a - .056) / .44);
                return new PoseWeights { Align = a, Wings = a, Feet = a, Left = arms, Right = arms };
            }
            internal void Mix(PoseWeights previous, double t)
            {
                Align = Ink.Blend(Align, previous.Align, t);
                Feet = Ink.Blend(Feet, previous.Feet, t);
                Wings = Ink.Blend(Wings, previous.Wings, t);
                Left = Ink.Blend(Left, previous.Left, t);
                Right = Ink.Blend(Right, previous.Right, t);
                Balance = Ink.Blend(Balance, previous.Balance, t);
                Toe = Ink.Blend(Toe, previous.Toe, t);
                Fold = Ink.Blend(Fold, previous.Fold, t);
                Sink = Ink.Blend(Sink, previous.Sink, t);
                Bounce = Ink.Blend(Bounce, previous.Bounce, t);
            }
        }

        PoseWeights body, caught;
        double catchTime;
        const double CatchDuration = .185;
        void CatchPose()
        {
            caught = body;
            catchTime = CatchDuration;
        }
        internal double Alignment => body.Align;
        internal double Feet => body.Feet;
        internal double WingSpread => body.Wings;
        internal double ArmWeight(bool right) => right ? body.Right : body.Left;
        internal double Flare => body.Balance;
        internal double Palms => body.Fold;
        internal double Drop => body.Sink;
        internal double LastToe => body.Toe;
        internal double Lilt => body.Bounce;

        void BalanceLanding(double dt)
        {
            var previous = body;
            body = PoseWeights.Free(weight);
            if (Returning)
            {
                // The return path can take anywhere from a few tenths to
                // several seconds. Time the joints relative to the floor,
                // never as a fraction of the whole crossing.
                double t = FromTouch;
                double k = approach * Ease((t + duration) / Math.Min(.30, .37 * duration));
                body.Align = Ink.Blend(weight, 1 - Ease((t + .93) / .86), k);
                body.Feet = Ink.Blend(weight, 1 - Ease((t + .462) / .433), k);
                body.Wings = Ink.Blend(weight, 1 - Ease((t + .02) / .368), k);
                body.Right = Ink.Blend(body.Right, 1 - Ease((t + .085) / .46), k);
                body.Left = Ink.Blend(body.Left, 1 - Ease((t + .013) / .479), k);
                body.Balance = k * (.57 + .43 * returnArc) * Ease((t + .777) / .465) * (1 - Ease((t + .061) / .349));
                body.Fold = k * Ease((t + .317) / .165) * (1 - Ease((t - .383) / .142));
                body.Toe = k * (.57 + .43 * returnArc) * Ease((t + .35) / .338) * (1 - Ease((t + .014) / .183));
                if (t >= 0)
                {
                    double d = Ink.Clamp(t / .125);
                    double strength = LandingWeight * (.19 + .26 * approach + .55 * returnArc);
                    body.Sink = strength * d * (2 - d) * (1 - Ease((t - .125) / .316));
                    body.Bounce = body.Sink * Math.Sin(t * Tau / .423);
                }
            }
            if (catchTime > 0)
            {
                // Picking her up during the flare should preserve the current
                // wrist and ankle positions, even on an immediate re-release.
                catchTime = Math.Max(0, catchTime - dt);
                body.Mix(caught, Ease(catchTime / CatchDuration));
            }
            if (!Returning)
            {
                // Her hands and wings are still out when the shoes reach
                // the floor. A second lift can open them farther. It should
                // never close them first just because the legs straightened.
                body.Wings = Math.Max(previous.Wings, body.Wings);
                body.Left = Math.Max(previous.Left, body.Left);
                body.Right = Math.Max(previous.Right, body.Right);
            }
        }
    }
}
