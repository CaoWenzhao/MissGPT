using System;

namespace Lilac
{
    // Both shoulders share a phase. On the upstroke the long finger bones
    // trail the wrist and the membrane narrows. It opens before driving down.
    internal readonly struct WingCycle
    {
        internal readonly double Angle, Reach, Depth, Flex;
        internal readonly double Height, Rate, Recovery;

        internal WingCycle(Flight air, bool right)
        {
            double side = right ? 1 : -1;
            double bank = side * air.Bank;
            double high = Ink.Smooth(-bank), low = Ink.Smooth(bank);
            double lag = (right ? .061 : 0) + .092 * bank;
            double phase = air.PhaseAngle - lag;
            Height = air.Wave(lag);
            Rate = Math.Cos(Flight.Stroke(phase));
            Recovery = Ink.Smooth(.5 + .5 * Math.Cos(phase - .24));

            // Cruise streamlines the legs and the hair. It never locks a
            // wing open. Keep enough travel even on the inside of a turn.
            double load = air.Power * Ink.Smooth(air.WingSpread * 3.5);
            double effort = air.Kick + .62 * Math.Max(0, air.Climb);
            double arc = 26.7 + 2.9 * effort - 2.1 * high - 1.4 * low
                - 2.9 * air.Sail + .82 * Math.Sin(air.Time * 3.23);
            double shoulder = 12.9 + 11.8 * high - 2.7 * low + 3.9 * air.Climb
                + 2.9 * air.Sail - 2.15 * side * air.Brake;
            // Her parting and the longer left lock are asymmetric. Roll
            // the windward shoulder clear of the stream of hair at the
            // bottom of its stroke, keeping the wing behind the strands.
            double clearance = right ? 2.8 - low : 9.6 * high;
            shoulder += clearance + 5.2 * air.Flare + 7.6 * (1 - high) * (1 - .13 * air.Load);
            arc -= .28 * clearance;
            Angle = load * (shoulder + arc * Height) + 4.2 * air.Drop + 2.3 * air.Lilt;
            Flex = load * (1 - .13 * air.Sail);
            Reach = load * (.171 * high - .113 * low + .032 * air.Sail + .028 * effort + .041 * air.Flare)
                - Flex * (.071 * Recovery + .018 * Height);
            Depth = load * (.071 * high - .041 * low)
                - Flex * (.087 * Recovery - .024 * Height);
        }
    }
}
