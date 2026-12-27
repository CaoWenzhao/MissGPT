using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;

namespace Lilac
{
    internal sealed partial class Stage
    {
        readonly DragonTail tail = new DragonTail();

        void BackDetails(DrawingContext d)
        {
            var mount = Shoulders;
            var left = PrepareWing(mount, false);
            var right = PrepareWing(mount, true);
            if (cfg.ShowTail) tail.Draw(d, mount, Air, edge, cfg.Pixels, left, right);
            if (Air.Held || Air.Following)
                ReturnOutline = new FlightOutline(EyeCenter, HeadRoll, mount, puppet, left, right,
                    puppet.Sole(false), puppet.Sole(true),
                    cfg.ShowTail ? tail.Curve(mount.Waist) : mount.Waist,
                    cfg.ShowTail ? tail.End(mount.Waist) : mount.Waist);
            left.Paint(d);
            right.Paint(d);
        }
    }

    internal sealed partial class Puppet
    {
        internal Point Sole(bool right) => right ? footR : footL;
    }

    // A chain along the spine carries a tapered surface. As she banks,
    // the base turns away into depth, followed by the curl a beat later.
    // Thus a change of side passes behind the dress without flipping a cel.
    internal sealed class DragonTail
    {
        const int Segments = 50, Across = 4;
        const double RestLength = 748;
        static readonly Rect Box = new Rect(-942, -483, 1884, 1071);
        readonly Point[] axis = new Point[Segments + 1];
        readonly Vector[] normal = new Vector[Segments + 1];
        readonly Vertex[] mesh = new Vertex[(Segments + 1) * (Across + 1)];
        WriteableBitmap frame, next;
        int[] pixels;
        double happy = -20, previous = -22;
        double noticed = -20;
        internal bool Waving(double now) => now - happy < 1.36 || now - noticed < 1.14 || rousing;

        bool rousing;
        internal void Notice(double now)
        {
            if (now - noticed > 2.1 && now - happy > 1.10) noticed = now;
        }
        internal void Wag(double now)
        {
            // A pat can be followed immediately by lift and contact. A
            // second impulse must not erase one travelling to the tip.
            if (now - happy < .68) return;
            previous = happy;
            happy = now;
        }

        // Angular springs are evaluated by the animation clock, never
        // during a paint. Each stores its velocity across pose changes.
        struct Joint
        {
            internal double Value;
            double speed;
            internal void Follow(double goal, double rate, double damping, double dt, double limit = 0)
            {
                double drag = 2 * damping * rate;
                double acceleration = rate * rate * (goal - Value);
                if (limit > 0)
                    acceleration = drag * limit * Math.Tanh(acceleration / (drag * limit));
                speed += (acceleration - drag * speed) * dt;
                Value += speed * dt;
            }
        }

        struct Bend
        {
            internal Joint Pitch, Yaw;
        }

        const int Last = 10;
        readonly Bend[] bends = new Bend[Last + 1];
        Joint stream, draft, chase, curlSpeed;
        Joint pelvis = new Joint { Value = -1 }, slide, swing, heave, lift;
        Point lastWaist;
        Vector leftSole, rightSole;
        bool started;
        double decision, current;
        double side = -1;

        static double Smooth(double x, double low, double high) => Ink.Smooth((x - low) / (high - low));

        double Course(Flight air, double dt)
        {
            // The torso responds at once. Only a committed change of course
            // pulls the free end through to the opposite side of the dress.
            bool home = !air.Active || (air.Returning && air.Alignment < .93);
            double request = side * (.92 * air.Bank + .08 * air.Facing);
            if (home || air.Held)
            {
                if (home) side = -1;
                decision = 0;
            }
            else
            {
                decision = Math.Max(0, decision + dt * Ink.Clamp((request - .275) / .27, -1.6, 1));
                if (decision >= .044)
                {
                    side = -side;
                    decision = 0;
                }
            }
            // Anticipate a turn a little, but let the tail's own mass
            // limit its speed when the pointer doubles back repeatedly.
            double steer = .56 * air.Bank + .44 * air.Facing;
            double aim = -Ink.Clamp(steer * 1.93, -1, 1);
            double curve = Smooth(Math.Abs(steer), .046, .56) * (1 - .92 * air.Carry);
            return Ink.Blend(side, aim, curve);
        }

        // Rest tangents, in degrees from the horizontal, along a fixed
        // length. The belly carries the weight. A bank opens the last
        // bend into a shallow countercurve rather than rotating the hook.
        static readonly double[] rest  = { 75, 65, 56, 51, 50, 44, 24, 2, -13, -29, -36 };
        static readonly double[] nest  = {  62,  54,  31,   9,   3,   4,   8,   6,  -6, -37, -70 };
        static readonly double[] floatPitch = { 73, 61, 50, 46, 52, 51, 36, 16, -4, -23, -38 };
        static readonly double[] glide = { 59, 48, 37, 36, 51, 59, 54, 32, 1, -23, -38 };

        internal void Step(Flight air, Puppet rig, WingMount mount, double now, double dt)
        {
            double aim = Course(air, dt);
            var waist = mount.Waist;
            var change = (started ? waist - lastWaist : new Vector()) / Math.Max(.001, dt);
            lastWaist = waist;
            leftSole = rig.Sole(false) - waist;
            rightSole = rig.Sole(true) - waist;
            double vx = -Math.Tanh(change.X * .0013);
            double vy = -Math.Tanh(change.Y * .0015);
            int steps = Math.Max(1, (int)Math.Ceiling(168 * dt));
            double h = dt / steps;
            for (int j = 0; j < steps; ++j)
            {
                pelvis.Follow(aim, 21, .94, h, 6.1);
                slide.Follow(vx, 17, .83, h);
                swing.Follow(slide.Value, 11.7, .68, h);
                heave.Follow(vy, 17, .8, h);
                lift.Follow(air.Weight, 21, .86, h);
                current += h * (2.8 + 1.26 * air.Load + .8 * Math.Abs(air.Climb));
                stream.Follow(air.Load, 13, .85, h);
                draft.Follow(stream.Value, 8.6, .72, h);
                chase.Follow(air.Climb, 10.6, .8, h);
                curlSpeed.Follow(air.Turn, 11, .66, h);
                Flex(air, mount, now - (steps - 1 - j) * h, h);
                started = true;
            }
        }

        static double Pulse(double t, double start, double peak, double end)
        {
            if (t <= start || t >= end) return 0;
            return t < peak ? Smooth(t, start, peak) : 1 - Smooth(t, peak, end);
        }

        static double Greeting(double t)
        {
            // Briefly let the curl down, then answer the pat with two
            // unequal flicks, finishing well after the second wingbeat.
            return -.21 * Pulse(t, 0, .062, .15)
                + 1.18 * Pulse(t, .05, .237, .453) - .24 * Pulse(t, .389, .46, .58)
                + .69 * Pulse(t, .46, .638, .936) - .15 * Pulse(t, .85, .978, 1.191);
        }

        void Flex(Flight air, WingMount mount, double t, double h)
        {
            double fly = air.Weight;
            double run = Smooth(air.Load, .105, .91) * (1 - .87 * air.Carry);
            double fold = mount.Tucked;
            double lean = Ink.Clamp(mount.Roll * 2.45, -1, 1) * (1 - fly);
            double rise = air.Climb + .35 * air.Kick - .32 * air.Flare;
            double reverse = air.Brake * pelvis.Value;
            double drift = t * 2.22 + .78 * Math.Sin(.922 * t);
            double idle = t - .74 + .124 * Math.Sin(1.17 * t);
            double cycle = (idle + 8.9) % 8.9;
            double mood = 1 - .78 * fold;
            double curlLimit = 65 - 15 * fly * (1 - run);
            double twist = .28 * fly + .073 * (1 - fly) * mount.Yaw * mount.Yaw;
            double decel = Math.Tanh((draft.Value - stream.Value) * 4.5);
            double pitchLag = Math.Tanh(2.7 * (air.Climb - chase.Value));
            double change = Math.Tanh(3 * (air.Turn - curlSpeed.Value)) * pelvis.Value;
            rousing = (cycle > 1.03 && cycle < 2.86) || (cycle > 4.98 && cycle < 7.45);
            for (int i = 0; i <= Last; ++i)
            {
                double u = i / (double)Last;
                double free = Smooth(u, .27, .89);
                double curl = Smooth(u, .692, .986);
                double crest = Smooth(u, .45, .72) * (1 - Smooth(u, .72, .97));
                double root = 1 - Smooth(u, .07, .417);
                double belly = Smooth(u, .22, .61) * (1 - Smooth(u, .61, .92));
                double lag = .129 * u;
                double joy = Greeting(t - happy - lag) + Greeting(t - previous - lag);
                double blink = t - noticed - lag;
                double perk = (.68 * Pulse(blink, .035, .252, .584)
                    - .24 * Pulse(blink, .456, .69, 1.04)) * Smooth(t - happy, .73, 1.22);
                // Alternate a curious twitch with a longer, quieter roll.
                // Each crests at the root before it arrives at the free end.
                double phase = cycle - .285 * u;
                double flick = .83 * Pulse(phase, 1.02, 1.33, 1.64)
                    - .39 * Pulse(phase, 1.52, 1.79, 2.13) + .51 * Pulse(phase, 1.79, 2.01, 2.49)
                    + .71 * Pulse(phase, 4.63, 5.66, 6.17) - .53 * Pulse(phase, 6.01, 6.27, 6.64)
                    + .33 * Pulse(phase, 6.39, 6.63, 7.61);
                double glance = flick * Smooth(t - happy, .87, 1.52) * Smooth(t - noticed, .6, 1.14);
                double turnOut = Math.Sin(drift - u * 5.15);
                double loose = Math.Sin(t * 3.34 - u * 5.71 + .72 * Math.Sin(1.07 * t));
                double breathe = Math.Sin(t * 1.36 - u * 2.88);
                double beat = Math.Sin(air.PhaseAngle - 3.96 * u);
                double alpha = Ink.Blend(Ink.Blend(rest[i], nest[i], fold),
                    Ink.Blend(floatPitch[i], glide[i], run), fly);

                double signal = mood * (joy + perk + (.91 - .51 * fly * run) * glance);
                double ripple = Math.Sin(.872 * drift + .79 - u * 7.65);
                alpha += (1.3 + 1.8 * free) * breathe;
                double flow = Math.Sin(current - 4.36 * u + .66 * breathe);
                alpha += mood * (7.5 * (free + .47 * crest) * turnOut + (16 + 6 * fly) * curl * loose);
                alpha += lean * (3.4 * belly - 11 * curl) + heave.Value * (1.9 + free * 9);
                alpha += mood * (9 * ripple * (crest + .95 * curl) + 2.9 * belly * loose);
                alpha += fly * (rise * (3.7 - 14 * curl) + reverse * (7 * belly + 8 * crest - 32 * curl)
                    + beat * (1.3 + 2.8 * free) + (3.3 * free - 5.5 * curl) * air.Sail);
                alpha += fly * ((pitchLag - .84 * decel) * (12 * free + 17 * curl - 6 * crest)
                    + (10.4 * crest - 18 * curl) * change + (6 * belly - 10 * crest - 12 * curl) * (air.Carry - air.Withdraw));
                alpha += (air.Drop - air.Lilt) * (6 * belly - 25 * curl);
                // A travelling bend below the skirt opens the tip into the
                // slipstream. The crest and curl lag behind the heavy part.
                alpha += fly * run * (-4 * belly + 15 * crest - 7 * curl);
                alpha += fly * (.64 + .22 * run) * (flow * (12 * crest + 16 * curl - 5 * belly)
                    + 5.5 * Math.Sin(6.9 * u - .83 * current) * (free + curl));
                // Keep a hint of the hook as air streams past the tip.
                alpha -= fly * curl * 19 * Smooth(alpha, -46, 12);
                alpha -= signal * (17 * free + 36 * curl - 5.3 * belly + 10 * crest);
                // Ease the base out from under the hair as the tip folds in.
                // The first joint stays aligned with her hips.
                double open = Smooth(u, .02, .28) * (1 - Smooth(u, .45, .72));
                alpha -= open * (1 - fold) * (1 - fly) * (2.3 + 6 * signal - 5.7 * lean);

                double reach = Ink.Blend(.93 + .227 * belly + .112 * free, .785 - .14 * root + .17 * curl, fold);
                reach = Ink.Blend(reach, 1.165 + .132 * run + .162 * curl, fly);
                reach += .113 * free * Math.Sin(.71 * drift - 3.95 * u);
                reach += .061 * breathe + .145 * signal + .06 * fly * decel;
                reach += .087 * mood * (free - .58 * belly) * flow;
                double course = Ink.Blend(pelvis.Value, -mount.Yaw, root * twist);
                double yaw = course * reach;
                if (alpha < -curlLimit)
                    alpha = -curlLimit - 24 * Math.Tanh((-curlLimit - alpha) / 24);
                double rate = Ink.Blend(31, 14.95, Smooth(u, .19, 1));
                double loss = .94 - .324 * free;
                if (!started)
                {
                    bends[i].Pitch.Value = alpha;
                    bends[i].Yaw.Value = yaw;
                }
                bends[i].Pitch.Follow(alpha, rate, loss, h);
                bends[i].Yaw.Follow(yaw, rate * 1.02, loss + .09, h);
            }
        }

        // Integrate a smooth field of tangents. The material coordinates
        // belong to the shared endpoints, the tangents to link midpoints.
        readonly struct Link
        {
            internal readonly double Distance, Radius, Ridge, Shadow, Bend, Root, Floor, Free;
            readonly int a, b, c, d;
            readonly double wa, wb, wc, wd;

            internal Link(int index)
            {
                double s = Distance = index / (double)Segments;
                Radius = TailScales.Radius(s);
                Ridge = -Radius - 14 - 38 * (1 - Smooth(s, .72, .86));
                Shadow = 1.18 * (1 - Smooth(s, .30, .68));
                // Give the wing room to pass without forcing the
                // very last link to point along the rest of the tail.
                Bend = Smooth(s, .32, .6) * (1 + .06 * Smooth(s, .48, .70)
                    - .41 * Smooth(s, .765, .985));
                Floor = Smooth(s, .06, .60);
                double u = Math.Max(0, (index - .5) / Segments);
                Root = 1 - Smooth(u, .03, .42);
                Free = Smooth(u, .28, .84);
                b = (int)(u * Last);
                a = Math.Max(0, b - 1);
                c = b + 1;
                d = Math.Min(Last, c + 1);
                double t = u * Last - b;
                wa = -.5 * t * (1 - t) * (1 - t);
                wb = 1 + t * t * (1.5 * t - 2.5);
                wc = t * (.5 + t * (2 - 1.5 * t));
                wd = -.5 * t * t * (1 - t);
            }

            internal void Tangent(Bend[] v, out double pitch, out double yaw)
            {
                pitch = wa * v[a].Pitch.Value + wb * v[b].Pitch.Value
                    + wc * v[c].Pitch.Value + wd * v[d].Pitch.Value;
                yaw = wa * v[a].Yaw.Value + wb * v[b].Yaw.Value
                    + wc * v[c].Yaw.Value + wd * v[d].Yaw.Value;
            }
        }

        static Link[] Skeleton()
        {
            var links = new Link[Segments + 1];
            for (int i = 0; i < links.Length; ++i)
                links[i] = new Link(i);
            return links;
        }
        static readonly Link[] links = Skeleton();

        void Pose(WingMount mount, Flight air, double rail, WingFrame leftWing, WingFrame rightWing)
        {
            double stride = RestLength * mount.Unit / .934 * (1 - .017 * mount.Tucked) / Segments;
            double x = 0, y = 0;
            double ground = 1 - Smooth(lift.Value, 0, .93);
            for (int i = 0; i <= Segments; ++i)
            {
                var link = links[i];
                link.Tangent(bends, out double pitch, out double yaw);
                // In the peeking pose the hip is turned out and the heaviest
                // arc is in the foreground, clear of the hanging locks.
                yaw *= 1 + .125 * rail * ground * (1 - link.Root);
                double roll = link.Root * mount.Roll;
                pitch -= rail * ground * (21.2 * link.Root + 7.4 * (1 - link.Free))
                    * Smooth(link.Distance, 0, .125);
                double c = Math.Cos(roll), s = Math.Sin(roll);
                double projection = Math.Sin(yaw);
                // During a reversal the arc turns into the screen and
                // travels behind the skirt before opening on the new side.
                double tuck = 1 - Smooth(Math.Abs(yaw), .036, .82);
                double q = Ink.Blend(pitch, 26 - 19 * link.Free, tuck) * Math.PI / 180;
                double sn = Math.Sin(q), cs = Math.Cos(q);
                double dx = cs * projection, dy = sn;
                if (i > 0)
                {
                    x += stride * (c * dx - s * dy);
                    y += stride * (s * dx + c * dy);
                }
                double lag = Ink.Blend(slide.Value, swing.Value, link.Free);
                axis[i] = new Point(x + 43 * lag * link.Floor, y);
                double face = projection / Math.Sqrt(projection * projection + .04);
                double fx = -sn * face, fy = cs * (1 - .53 * tuck);
                double k = 1 / Math.Max(.69, Math.Sqrt(fx * fx + fy * fy));
                normal[i] = new Vector((fx * c - fy * s) * k, (fx * s + fy * c) * k);
            }
            if (ground > 0) Plant(mount.Waist, ground);
            Limit(air, mount, leftWing, rightWing);
        }

        // Rest the heavy part on the same floor as the feet, leaving the
        // last few links free to answer a pat or a touchdown.
        void Plant(Point waist, double ground)
        {
            double baseY = 0;
            for (int i = Segments / 3; i < Segments * .8; ++i)
                baseY = Math.Max(baseY, axis[i].Y + Math.Abs(normal[i].Y) * links[i].Radius);
            double adjust = ground * (Stage.H - 49 - waist.Y - baseY);
            for (int i = 1; i <= Segments; ++i)
                axis[i].Y += adjust * links[i].Floor;
        }

        // At the most foreshortened part of a turn the tip can briefly
        // peek out under a kicking shoe. Round the free half of the arc
        // behind both soles, using a broad parabola for a soft approach.
        bool RoundHeels(double weight)
        {
            double rise = -36;
            for (int i = Segments / 3; i <= Segments; ++i)
            {
                var low = axis[i] + normal[i] * (links[i].Radius + 7);
                double Overlap(Vector shoe)
                {
                    double dx = low.X - shoe.X;
                    return low.Y - shoe.Y + 24 - dx * dx / 706;
                }
                rise = Math.Max(rise, Math.Max(Overlap(leftSole), Overlap(rightSole)));
            }
            if (rise <= -36) return false;
            rise = weight * (rise < 36 ? (rise + 36) * (rise + 36) / 144 : rise);
            // Only the part behind the heels has to rise. Let the last
            // bend swing free once it has passed the trailing foot.
            var outboard = axis[Segments].X < 0 ? Math.Min(leftSole.X, rightSole.X) : Math.Max(leftSole.X, rightSole.X);
            double swingFree = Smooth(Math.Abs(axis[Segments].X) - Math.Abs(outboard), 133, 253);
            for (int i = 1; i <= Segments; ++i)
            {
                double x = Math.Abs(axis[i].X) - Math.Abs(outboard);
                double free = Smooth(x, 115, 264) * Smooth(links[i].Distance, .55, .86);
                axis[i].Y -= rise * links[i].Floor * (1 - .75 * swingFree * free);
            }
            return true;
        }

        static double Fit(double span, double room)
        {
            // Ease into a limit instead of flattening a moving tip abruptly.
            double extra = span - room;
            if (extra < -39 || span <= 0) return 1;
            double clip = extra > 39 ? extra : (extra + 39) * (extra + 39) / 156;
            return Math.Max(.02, 1 - clip / span);
        }

        // Redirect the last part of the chain as a wingtip comes down.
        // Rotate each link about the previous joint, preserving link length
        // and the attachment at the waist. No feedback from last frame's
        // drawing: a second render at the same simulation time is identical.
        bool Deflect(Vector tip, double pressure, double power)
        {
            double room = Ink.Smooth((Math.Abs(tip.X) - 144) / 397);
            if (room * pressure < .05) return false;
            double reach = Math.Abs(tip.X - axis[Segments * 46 / 100].X);
            double arc = 1.08 * pressure / Math.Max(182, reach);
            double span = .17 + .22 * power;
            if (arc > .18) arc = .18 + span * (1 - Math.Exp((.18 - arc) / span));
            double bend = Math.Sign(tip.X) * room * arc;
            var before = axis[0];
            for (int i = 1; i <= Segments; ++i)
            {
                var link = axis[i] - before;
                before = axis[i];
                double theta = bend * links[i].Bend;
                double c = Math.Cos(theta), s = Math.Sin(theta);
                Vector Rotate(Vector v) => new Vector(c * v.X - s * v.Y, s * v.X + c * v.Y);
                axis[i] = axis[i - 1] + Rotate(link);
                normal[i] = Rotate(normal[i]);
            }
            return true;
        }

        Vector RoomAt(Point at)
        {
            double left = 0, right = 0, low = 0;
            for (int i = 0; i <= Segments; ++i)
            {
                double radius = links[i].Radius + 13;
                double span = Math.Abs(normal[i].X) * (radius + (links[i].Distance < .75 ? 48 : 0));
                low = Math.Max(low, axis[i].Y + Math.Abs(normal[i].Y) * radius);
                left = Math.Max(left, -axis[i].X + span);
                right = Math.Max(right, axis[i].X + span);
            }
            return new Vector(Math.Min(Fit(left, Math.Min(at.X - 15, 910)),
                    Fit(right, Math.Min(Stage.W - at.X - 15, 910))),
                Fit(low, Math.Min(Stage.H - at.Y - 36, 552)));
        }

        void Limit(Flight air, WingMount mount, WingFrame leftWing, WingFrame rightWing)
        {
            var at = mount.Waist;
            var fit = RoomAt(at);
            var tip = new Vector(axis[Segments].X * fit.X, axis[Segments].Y * fit.Y);
            var wing = tip.X < 0 ? leftWing : rightWing;
            // A passing wing may lower the tip, so check the floor again.
            var root = mount.Socket(tip.X > 0);
            double low = root.Y + mount.Unit * (242 + 15 * air.Weight
                + (195 + 53 * air.Weight) * Math.Sin(mount.Roll) * Math.Sign(tip.X));
            double reserve = 1 - Smooth(Math.Abs(tip.X), 703, 821);
            double clear = Math.Max(0, (low - at.Y - tip.Y + 53) / 106);
            double envelope = clear >= 1 ? low - at.Y - tip.Y : 53 * clear * clear;
            double slack = envelope * reserve;
            double pressure = wing.Visible ? Math.Max(slack, wing.Downwash(at + tip)) : 0;
            // Like the skirt, the long back hair veils the root. As the
            // curl comes up, give the free tip a small pocket of air below
            // the hair. Fade the constraint out through a turn into depth.
            double span = Math.Abs(tip.X);
            double bank = Smooth(Math.Abs(mount.Roll), .09, .33);
            double veil = Smooth(span, 261, 422) * Smooth(air.Weight, .32, .89);
            double fringe = Ink.Blend(355 - 11 * bank, 249 + 15 * bank, Smooth(span, 456, 606));
            double gap = fringe - tip.Y;
            double lower = gap < -30 ? 0 : gap > 30 ? gap : (gap + 30) * (gap + 30) / 120;
            bool moved = Deflect(tip, Math.Max(pressure, 1.07 * veil * lower), air.Power);
            // A bank lifts the trailing shoe. Keep that silhouette clear
            // even if the wing or the fringe just pushed the curl down.
            if (air.Weight > 0) moved |= RoundHeels(air.Weight);
            if (moved) fit = RoomAt(at);
            for (int i = 0; i <= Segments; ++i)
            {
                axis[i].X *= fit.X;
                axis[i].Y *= fit.Y;
                normal[i].X *= fit.X;
                normal[i].Y *= fit.Y;
            }
        }

        internal Point Curve(Point at) => at + (Vector)axis[Segments * 2 / 3];
        internal Point End(Point at) => at + (Vector)axis[Segments];

        internal void Draw(DrawingContext d, WingMount mount, Flight air, double rail,
            int level, WingFrame leftWing, WingFrame rightWing)
        {
            Pose(mount, air, rail, leftWing, rightWing);
            int w = level == 1 ? 306 : 406;
            int h = (int)Math.Round(w * Box.Height / Box.Width);
            if (frame == null || frame.PixelWidth != w)
            {
                frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                next = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                pixels = new int[w * h];
            }
            else Array.Clear(pixels, 0, pixels.Length);
            SpriteMask skin = TailScales.Skin;
            int[] pattern = TailScales.Pattern(level);
            int sw = skin.Tile.PixelWidth, sh = skin.Tile.PixelHeight;
            for (int i = 0; i <= Segments; ++i)
            {
                var link = links[i];
                for (int j = 0; j <= Across; j++)
                {
                    double v = Ink.Blend(link.Ridge, link.Radius + 14, j / (double)Across);
                    var point = axis[i] + v * normal[i];
                    mesh[i * (Across + 1) + j] = new Vertex
                    {
                        X = (point.X - Box.X) * w / Box.Width,
                        Y = (point.Y - Box.Y) * h / Box.Height,
                        U = link.Distance * sw, V = (v - skin.Bounds.Top) * sh / skin.Bounds.Height,
                        Shade = link.Shadow
                            + .26 * j / Across + .08 * (1 - Math.Abs(normal[i].Y))
                    };
                }
            }
            for (int i = 0; i < Segments; ++i)
                for (int j = 0; j < Across; ++j)
                {
                    int a = i * (Across + 1) + j, b = a + Across + 1;
                    StrandRig.Tri(mesh[a], mesh[b], mesh[a+1], pattern, pixels, w, h, sw, sh);
                    StrandRig.Tri(mesh[a+1], mesh[b], mesh[b+1], pattern, pixels, w, h, sw, sh);
                }
            var spare = next;
            next = frame;
            frame = spare;
            frame.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            var destination = Box;
            destination.Offset(mount.Waist.X, mount.Waist.Y);
            d.DrawImage(frame, destination);
        }
    }
}
