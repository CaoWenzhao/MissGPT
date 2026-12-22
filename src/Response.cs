using System;
using System.Windows;
namespace Lilac
{
    internal sealed partial class Stage
    {
        // Input path, in stage coordinates. A direction is counted once, at
        // the far end of a deliberate stroke. A stationary press, spring travel
        // and repeated landings cannot make the counter run.
        struct PressPath
        {
            const double Leg = 82, MinimumTravel = 492, MinimumMoving = 1.16;
            struct Pass
            {
                // Track two signed components independently. A sideways push
                // commonly leads into vertical movement without a pause.
                internal int Legs;
                internal double Travel;
                double offset, peak;
                int sign;
                internal void Add(double move)
                {
                    offset += move;
                    if (sign == 0)
                    {
                        if (Math.Abs(offset) < Leg)
                            return;
                        sign = Math.Sign(offset);
                        peak = Travel = Math.Abs(offset);
                        Legs = 1;
                    }
                    else
                    {
                        double here = offset * sign;
                        if (here > peak)
                        {
                            Travel += here - peak;
                            peak = here;
                        }
                        else if (peak - here >= Leg)
                        {
                            Legs++;
                            Travel += peak - here;
                            sign = -sign;
                            peak = -here;
                        }
                    }
                }
                internal bool Ready
                {
                    get
                    {
                        return Legs >= 5 && Travel >= MinimumTravel;
                    }
                }
            }
            Pass along, across;
            internal int Legs
            {
                get
                {
                    return Math.Max(along.Legs, across.Legs);
                }
            }
            internal double Travel
            {
                get
                {
                    return Math.Max(along.Travel, across.Travel);
                }
            }
            internal double Moving;
            internal bool Loaded;
            double quiet;
            internal bool Update(bool attached, double pressure, double extent, Vector d, double dt)
            {
                double elapsed = Math.Max(.001, Math.Min(dt, .075));
                quiet += dt;
                if (!attached)
                {
                    this = new PressPath();
                    return false;
                }
                // Hysteresis avoids splitting one pass when a curl lets go.
                if (pressure < (Loaded ? .55 : .71) || extent < (Loaded ? 88 : 142))
                {
                    Loaded = false;
                    if (quiet > .145)
                        this = new PressPath();
                    return false;
                }
                if (quiet > .38)
                    this = new PressPath();
                Loaded = true;
                var move = new Vector(d.X * .72, d.Y);
                double length = move.Length;
                if (length < Math.Max(.35, elapsed * 47))
                    return false;
                double amount = Math.Min(length, elapsed * 1670);
                move *= amount / length;
                // Use the displacement of the hand, never the bouncing end.
                Moving += Math.Min(Math.Min(.052, quiet), amount / 167);
                quiet = 0;
                along.Add(move.Y);
                across.Add(move.X);
                return Moving >= MinimumMoving && (along.Ready || across.Ready);
            }
        }
        PressPath pressing;
        double noticeCarry;
        bool HasTears
        {
            get
            {
                return moistSince >= 0;
            }
        }
        // A quiet dry touch still gets a sleeve dab when appropriate. Its
        // shorter recovery never summons either tears or a consolation routine.
        double EndReaction
        {
            get
            {
                return HasTears ? 4.66 : dabbed ? 1.88 : .86;
            }
        }
    }
}
