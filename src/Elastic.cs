using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    // A heavy pendulum and a lighter mid-link follow the moving handle. Projection after
    // each integration step preserves length, including while the handle reverses.
    internal sealed partial class Elastic
    {
        struct Weight
        {
            internal Point P;
            internal Vector V;
            internal void Reset(Point p)
            {
                P = p;
                V = new Vector();
            }
            internal void Advance(Point pivot, double reach, double gravity, double damping, double h)
            {
                if (reach < 2)
                {
                    Reset(pivot + new Vector(0, reach));
                    return;
                }
                var old = P;
                V *= Math.Exp(-damping * h);
                V.Y += gravity * h;
                var dir = P + V * h - pivot;
                dir.Y = Math.Max(reach * .16, dir.Y);
                double a = Ink.Clamp(Math.Atan2(dir.X, dir.Y), -1.04, 1.04);
                P = pivot + new Vector(Math.Sin(a), Math.Cos(a)) * reach;
                V = (P - old) / h;
                if (V.Length > 6600)
                    V *= 6600 / V.Length;
            }
        }
        Weight middle, bob;
        internal Point Root
        {
            get; private set;
        }
        internal Point Tip
        {
            get; private set;
        }
        internal Point FreeTip
        {
            get
            {
                return bob.P;
            }
        }
        internal Point TouchPoint
        {
            get; private set;
        }
        internal bool Attached
        {
            get; private set;
        }
        internal bool NewContact
        {
            get; private set;
        }
        internal double Load
        {
            get; private set;
        }
        internal double Peel
        {
            get; private set;
        }
        internal double Stroke
        {
            get; private set;
        }
        internal double Distance
        {
            get; private set;
        }
        internal double Radius
        {
            get; private set;
        }
        internal double Drop
        {
            get; private set;
        }
        internal double Travel
        {
            get; private set;
        }
        internal int Contacts
        {
            get; private set;
        }
        internal double Width
        {
            get
            {
                return Radius * (1 + Load * .13 - Peel * .08);
            }
        }
        internal double Cap
        {
            get
            {
                return Math.Min(Radius * .98, Travel * .225) * (1 - .44 * Load);
            }
        }
        internal bool UpperContact
        {
            get; private set;
        }
        internal double ContactLength
        {
            get; private set;
        }
        readonly SideProfile edge = new SideProfile();
        double scale, depth, stretch, speed, stickAge, cooldown, offTime, kick, kickV;
        Point held, lastActor, lastRoot, reboundPoint;
        Vector actorOffset;
        double separation, clampTime;
        bool active, peelAway, waitForMotion;
        Point quietAt;
        double stationary;
        Point liftAt;
        double air;
        internal static double LengthFor(int size)
        {
            return size <= 100 ? 1140 + (size - 100) * 9.5 : 1140 + (size - 100) * 5.8;
        }
        static double Smooth(double x, double goal, double k, double h)
        {
            return Ink.Blend(x, goal, 1 - Math.Exp(-k * h));
        }
        internal void Start(Point mouth, int size)
        {
            ResetTwist();
            projected = false;
            edge.ResetRim();
            quietAt = mouth;
            stationary = 0;
            waitForMotion = false;
            scale = size * .01;
            depth = LengthFor(size);
            lastRoot = Root = Tip = TouchPoint = held = reboundPoint = mouth;
            middle.Reset(mouth);
            bob.Reset(mouth);
            Load = Peel = Drop = Stroke = Distance = Radius = Travel = stretch = speed = 0;
            stickAge = cooldown = offTime = kick = kickV = clampTime = ContactLength = 0;
            separation = 1;
            Contacts = 0;
            Attached = NewContact = active = peelAway = false;
            air = 0;
            UpperContact = false;
            actorOffset = new Vector();
        }
        void Latch(BrushHit hit)
        {
            Attached = true;
            NewContact = true;
            Contacts++;
            held = bob.P;
            TouchPoint = hit.Spot;
            offTime = stickAge = clampTime = 0;
            separation = 1;
            Load = Math.Max(Load, .12);
        }
        void Unstick()
        {
            if (!Attached)
                return;
            Attached = false;
            cooldown = .13;
            separation = 0;
            reboundPoint = held;
            kick = Ink.Clamp((held - bob.P).Length * .25 + 8, 7, 52);
            kickV = 0;
            offTime = stickAge = clampTime = 0;
        }
        void Pressure(double r, bool allow, double release, double h)
        {
            // A resting handle can graze a moving edge. Once that edge has
            // withdrawn, idle motion alone should not start the same stroke
            // over and over. Use net travel so even a slow drag re-arms it.
            if ((Root - quietAt).LengthSquared > 16)
            {
                quietAt = Root;
                stationary = 0;
                waitForMotion = false;
            }
            else
                stationary += h;
            var sample = Sweep(bob.P, r);
            cooldown = Math.Max(0, cooldown - h);
            // A single lift must not keep catching the same strand or horn as the
            // character steps back. A new downstroke or a real air gap rearms it.
            if (peelAway)
            {
                liftAt.Y = Math.Min(liftAt.Y, Root.Y);
                air = sample.Amount < .04 ? air + h : 0;
                if (air > .046 || Root.Y > liftAt.Y + 55 || Math.Abs(Root.X - liftAt.X) > 165)
                    peelAway = false;
            }
            if (!Attached && !waitForMotion && !peelAway && allow && cooldown <= 0 && sample.Amount >= .135)
                Latch(sample);
            double force = 0, peel = 0, move = 0;
            if (Attached)
            {
                Point before = held;
                held += actorOffset;
                var diff = bob.P - held;
                // Static friction holds on a reversal. After the shear exceeds the soft
                // threshold, the pad slips along the surface but trails the handle.
                double give = Math.Max(15, r * .50);
                double shear = Ink.Clamp(diff.X, -give, give);
                double pull = Math.Max(0, -diff.Y);
                bool lift = !allow || sample.Amount < .075;
                if (lift && pull > 35)
                    stickAge += h;
                else
                    stickAge = Math.Max(0, stickAge - 3 * h);
                if (!allow && release >= 0)
                    clampTime += h;
                double rise = lift ? Math.Max(pull / 185, stickAge / .20) : 0;
                if (!allow)
                    rise = Math.Max(rise, clampTime / .138);
                peel = Ink.Smooth(rise);
                held.X += (diff.X - shear) * (1 - Math.Exp(-36 * h)) + shear * (1 - Math.Exp(-2.65 * h));
                double tangential = Ink.Clamp(diff.Y, -53, 53);
                if (lift && diff.Y < 0)
                    held.Y += diff.Y * (1 - Math.Exp(-.64 * h));
                else
                    held.Y += (diff.Y - tangential) * (1 - Math.Exp(-25 * h)) + tangential * (1 - Math.Exp(-3.2 * h));
                held.Y = Ink.Clamp(held.Y, Root.Y + 10, Stage.H - 9);
                var current = Sweep(held, r);
                if (sample.Amount < .026 && current.Amount < .035)
                    offTime += h;
                else
                    offTime = 0;
                double contactStrength = Math.Max(current.Amount, sample.Amount * .75);
                if (current.Amount > .026)
                {
                    TouchPoint += (current.Spot - TouchPoint) * (1 - Math.Exp(-44 * h));
                    UpperContact |= current.High;
                    ContactLength = current.Extent;
                }
                force = (.24 + .76 * Ink.Smooth(contactStrength * 1.42)) * (1 - .68 * peel);
                move = Ink.Clamp((diff.X + .35 * diff.Y) / give, -1, 1);
                Distance += Math.Min(48, (held - before - actorOffset).Length);
                if (rise >= 1 || offTime > .107 || diff.X < -r * 2.75 || Drop < .25)
                {
                    if (rise >= 1)
                    {
                        peelAway = true;
                        liftAt = Root;
                        air = 0;
                    }
                    if (allow && offTime > .107 && stationary > .37)
                    {
                        quietAt = Root;
                        waitForMotion = true;
                    }
                    Unstick();
                    force = 0;
                }
            }
            if (!Attached)
            {
                separation = Math.Min(1, separation + h / .115);
                if (separation < 1)
                {
                    kickV -= kick * 940 * h;
                    kickV *= Math.Exp(-17 * h);
                    kick += kickV * h;
                }
            }
            Load = Smooth(Load, force, force > Load ? 27 : 20, h);
            Peel = Smooth(Peel, peel, peel > Peel ? 30 : 15, h);
            Stroke = Smooth(Stroke, move, 21, h);
            double blend = Ink.Smooth(separation);
            Tip = Attached ? held : reboundPoint + (bob.P - reboundPoint) * blend - new Vector(0, kick * Math.Sin(Math.PI * blend));
            if (!Attached && separation >= 1)
                Tip = bob.P;
            if (Drop < .19)
                Tip = bob.P;
            Tip = new Point(Tip.X, Ink.Clamp(Tip.Y, Root.Y, Stage.H - 9));
        }
        internal void Step(Point mouth, double deploy, double seconds, CostumeSurface actor, bool heldDown, double release)
        {
            NewContact = false;
            UpperContact = false;
            ContactLength = 0;
            edge.Fit(actor);
            double dt = Ink.Clamp(seconds, .001, .125);
            int steps = Math.Max((int)Math.Ceiling(dt * 180), (int)Math.Ceiling((mouth - lastRoot).Length / 29));
            steps = Desk.Mid(steps, 1, 110);
            if (!active)
            {
                lastActor = actor.Origin;
                active = true;
            }
            actorOffset = actor.Origin - lastActor;
            if (actorOffset.Length > 22)
                actorOffset *= 22 / actorOffset.Length;
            actorOffset *= .44 / steps;
            double h = dt / steps, prior = Drop;
            for (int j = 1; j <= steps; j++)
            {
                double f = j / (double)steps;
                var p = lastRoot + (mouth - lastRoot) * f;
                double up = p.Y - Root.Y;
                Root = p;
                Drop = Ink.Blend(prior, deploy, f);
                double reach = depth * Drop;
                stretch -= up * .52 * Ink.Smooth(Drop * 2);
                speed += (-260 * stretch - 15 * speed) * h;
                stretch = Ink.Clamp(stretch + speed * h, -reach * .105, reach * .135);
                reach = Math.Min(reach + stretch, Math.Max(55, Stage.H - Root.Y - 15));
                middle.Advance(Root, reach * .445, depth * 55.7, 8.4, h);
                bob.Advance(Root, reach, depth * 62.5, 5.1, h);
                Radius = Math.Min(244 * (.16 + .84 * scale) * Ink.Smooth(Drop * 1.6), reach * .395);
                Pressure(Radius, heldDown && Drop > .50, release, h);
                Travel = (Tip - Root).Length;
            }
            lastRoot = mouth;
            lastActor = actor.Origin;
            Roll(dt, !heldDown);
            stepSeconds = dt;
            projected = false;
        }
    }
}
