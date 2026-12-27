using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Lilac;

internal static partial class Checks
{
    static void PatToLift()
    {
        // The same press can switch from a greeting to flight at the
        // highest point of the first wingbeat. Check the actual shoulder.
        var s = new Stage(new Prefs { IdleMode = 1, ShowTail = false });
        const double dt = 1.0 / 60;
        var away = new Point(-450, -150);
        for (int i = 0; i < 90; i++) s.Advance(dt, away, false);
        var group = new DrawingGroup();
        double Angle()
        {
            using (var d = group.Open()) s.DrawCharacter(d);
            var wing = ((DrawingGroup)group.Children[0]).Transform.Value;
            return Math.Atan2(wing.M12, -wing.M11) * 180 / Math.PI;
        }
        var p = s.TopHair;
        s.Pat(p, true);
        for (int i = 0; i < 17; ++i) s.Advance(dt, p, true);
        double before = Angle();
        if (s.WingBeat < .93) throw new Exception("Missing takeoff greeting");
        var dock = new Rect(1193, 700, 247, 200);
        var down = dock.TopLeft + new Vector(p.X * 247 / Stage.W, p.Y * 200 / Stage.H);
        s.StartLift(down, new Rect(0, 0, 1440, 900), dock);
        s.Air.Step(dt, down - new Vector(0, 48));
        s.Advance(dt, p, true);
        Require(s.Air.Held && Math.Abs(Angle() - before) < 2, "lift preserves the current pat stroke");
    }

    static void LiftDuringLanding()
    {
        const double dt = 1.0 / 60;
        var work = new Rect(0, 0, 1920, 1080);
        foreach (bool mirror in new[] { false, true })
        foreach (int delay in new[] { -1, 0, 6, 15 })
        foreach (bool putBack in new[] { false, true })
        {
            var dock = new Rect(mirror ? 0 : 1525, 760, 395, 320);
            var grip = dock.TopLeft + new Vector(200, 182);
            var cursor = new Point(945, 408);
            var f = new Flight();
            f.Take(grip, work, dock, mirror);
            for (int i = 0; i < 40; i++) f.Step(dt, cursor);
            f.Release(cursor);
            f.GoHome();
            for (int i = 0; i < 335 && f.Phase == FlightPhase.Return; i++)
            {
                f.Step(dt, cursor);
                if (delay < 0 && f.LastToe > .37) break;
            }
            for (int i = 0; i < delay; ++i) f.Step(dt, cursor);
            if (!f.Returning || f.WingSpread < .05) throw new Exception("Missed the landing for re-lift");
            var at = f.Position + new Vector(mirror ? 155 : 240, 151);
            double wing = f.WingSpread, l = f.ArmWeight(false), r = f.ArmWeight(true);
            f.Take(at, work, dock, mirror, 984);
            if (putBack)
            {
                f.GoHome();
                f.Step(dt, at);
                if (Math.Abs(f.WingSpread - wing) > .05)
                    throw new Exception("Immediate put-down lost the wings");
            }
            else
            {
                for (int i = 0; i < 37; i++)
                {
                    f.Step(dt, at + new Vector((mirror ? 1 : -1) * i * 4, -6 * i));
                    if (f.WingSpread < wing || f.ArmWeight(false) < l || f.ArmWeight(true) < r)
                        throw new Exception("Re-lift folded the limbs");
                    wing = f.WingSpread;
                    l = f.ArmWeight(false);
                    r = f.ArmWeight(true);
                }
                if (wing < .99 || f.Feet < .99) throw new Exception("Incomplete re-lift");
                f.GoHome();
            }
            for (int i = 0; i < 360 && f.Active; ++i) f.Step(dt, cursor);
            if (f.Active || f.Position != dock.TopLeft) throw new Exception("Re-lift moved the home corner");
        }
        Require(true, "interrupted flare, first sole, knee bend and fold keep both arms and wings");
    }

    static void WingRhythm()
    {
        PatToLift();
        LiftDuringLanding();
        // Hold the heading long enough for the trailing wing to tuck, then
        // also sample the nuzzle, the wait, the homeward flight and braking.
        foreach (int hz in new[] { 24, 60, 144 })
        foreach (bool mirrored in new[] { true, false })
        {
            var work = new Rect(-500, -240, 2980, 1150);
            var dock = new Rect(mirrored ? work.Left : work.Right - 247, work.Bottom - 200, 247, 200);
            Point start = dock.TopLeft + new Vector(114, 100);
            Point lift = start - new Vector(0, 352);
            var pointer = new Point(mirrored ? work.Right - 262 : work.Left + 262, work.Top + 352);
            var flight = new Flight();
            double dt = 1.0 / hz;
            flight.Take(start, work, dock, mirrored);
            for (int j = 0; j < hz; ++j) flight.Step(dt, lift);
            flight.Release(lift);
            var left = new List<double>();
            var right = new List<double>();
            int span = (int)Math.Ceiling(hz * .59);
            int firstContact = -1;
            bool absorbed = false, gathered = false;
            for (int i = 0; i < hz * 18 && flight.Active; ++i)
            {
                if (i == 12 * hz) flight.GoHome();
                double prev = flight.PhaseAngle;
                flight.Step(dt, pointer);
                if (!flight.Active) break;
                double step = Math.IEEERemainder(flight.PhaseAngle - prev, Math.PI * 2) * hz;
                if (step < 6.1 || step > 19)
                    throw new Exception($"Discontinuous wingbeat at {i}/{hz}: {step:F2}");
                if (flight.Phase != FlightPhase.Settle)
                {
                    left.Add(new WingCycle(flight, false).Angle);
                    right.Add(new WingCycle(flight, true).Angle);
                    if (left.Count >= span)
                    {
                        double Range(List<double> values)
                        {
                            double lo = double.MaxValue, hi = double.MinValue;
                            for (int n = values.Count - span; n < values.Count; ++n)
                            {
                                lo = Math.Min(lo, values[n]);
                                hi = Math.Max(hi, values[n]);
                            }
                            return hi - lo;
                        }
                        if (Math.Min(Range(left), Range(right)) < 24)
                            throw new Exception($"Stationary wing at {i}/{hz}");
                    }
                    continue;
                }
                if (flight.Position != dock.TopLeft || flight.Feet != 0)
                    throw new Exception("Sole slipped at touchdown");
                if (firstContact < 0)
                {
                    firstContact = i;
                    if (flight.LastToe < .63 || flight.WingSpread < .85 || flight.ArmWeight(false) < .89)
                        throw new Exception("Landing finished before the ground");
                }
                if (flight.SinceLanding < 0 ||
                    (flight.SinceLanding < .08 && flight.Aim.Y < dock.Top + .68 * dock.Height) ||
                    (flight.SinceLanding > .39 && flight.Aim.Y > dock.Top + .49 * dock.Height))
                    throw new Exception("Switched gaze before the weight transfer or failed to look back");
                if (flight.Drop > .8 && flight.LastToe < .7) absorbed = true;
                if (absorbed && flight.LastToe < .01 && flight.Drop < .1 &&
                    flight.ArmWeight(false) < .05 && flight.WingSpread < .01)
                    gathered = true;
            }
            if (flight.Active || firstContact < 12 * hz || !absorbed || !gathered)
                throw new Exception("Incomplete landing");
        }
        Require(true, "continuous wingbeats, staggered touchdown, bend and gather");
    }
}
