using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac
{
    internal sealed partial class Stage
    {
        // Leave a little room between the resting side lock and the monitor.
        // The fingertips still use the screen edge itself as their target.
        double RestShift => (cfg.IdleMode == 1 ? -39 : 32) - (cfg.ShowWings ? 124 : 0);

        double wingPat = -10;
        internal bool Greeting => now - wingPat < 1.14;

        void Greet()
        {
            if (!Greeting && (cfg.ShowWings || cfg.ShowTail))
            {
                wingPat = now;
                tail.Wag(now);
            }
        }

        static double Beats(double age)
        {
            // Two strokes, with a softer second downbeat. Let a tap finish
            // after button-up and never restart on each pointer move.
            return Bell(age, .109, .372) + .79 * Bell(age, .503, .416);
        }

        internal double WingBeat => Beats(now - wingPat);

        internal WingMount Shoulders
        {
            get
            {
                if (edgeBody || InCostume)
                    return puppet.Shoulders;
                const double scale = CostumeSurface.Ratio;
                var m = Matrix.Identity;
                m.RotateAt(shoulder, 526, 1246);
                m.Translate(0, -BodyLift);
                m.Scale(scale, scale);
                m.Translate(AX + centerShift - 486 * scale, H - 13 - 1439 * scale);
                return new WingMount(m.Transform(new Point(515, 727)), m.Transform(new Point(515, 883)),
                    scale, 0, 0);
            }
        }

        WingFrame PrepareWing(WingMount mount, bool right)
        {
            if (!cfg.ShowWings && !Air.Active) return default;
            double age = now - wingPat - (right ? .016 : 0);
            double breath = Math.Sin(now * 1.7 - .33 + (right ? .06 : 0));
            double beat = Beats(age);
            double lag = beat - Beats(age - .054);
            double settle = Bell(age, .045, .144) + .8 * Bell(age, .388, .187) + .64 * Bell(age, .836, .27);
            double stroke = 13.4 * beat - 1.85 * settle;
            double stretch = 0, depth = 0, intensity = 0, wave = 0, speed = 0, tuck = 0;
            // A press on her head is a pat until it becomes a lift. Finish
            // the current stroke through the pickup, including its tip lag.
            double accent = Ink.Clamp(19 * lag, -10, 10);
            if (Air.Active)
            {
                var cycle = new WingCycle(Air, right);
                double keep = 1 - Ink.Smooth(Air.WingSpread);
                stroke = stroke * keep + cycle.Angle;
                accent *= keep;
                wave = cycle.Height;
                speed = cycle.Rate;
                tuck = cycle.Recovery;
                intensity = cycle.Flex;
                stretch = cycle.Reach;
                depth = cycle.Depth;
            }
            // Both a greeting and a lift flex the same membrane. Switching
            // cels here would quantize the tip and paint a new WPF bitmap
            // during the very gesture that can turn into a pickup.
            bool mesh = Greeting || (Air.Active && Air.WingSpread > .01);
            var cel = art.Wing();
            var transform = mount.Pose(right, stroke, breath, Air.WingSpread, stretch, depth);
            if (mesh)
                return (right ? rightStroke : leftStroke).Bend(cel, intensity, wave, speed, tuck, accent, transform);
            return new WingFrame(cel, Sprites.WingBox, transform, DragonWing.Tip,
                DragonWing.Knuckle, DragonWing.Finger);
        }
    }

    internal sealed partial class Puppet
    {
        // These points include the shared planted pose during a hand-off.
        internal WingMount Shoulders
        {
            get
            {
                double air = p.Air == null ? 0 : p.Air.Weight;
                double facing = p.Air == null ? 0 : .77 * p.Air.Bank + .23 * p.Air.Facing;
                double edge = -.51 * p.Edge - .36 * wall * (1 - fold);
                return new WingMount(P(chestX, chestY), P(hipsX, hipsY), unit, fold, wall,
                    Ink.Blend(edge, facing, air), p.Edge * (1 - air));
            }
        }
    }

    // Keep the projected bone ends from the very same surface we paint.
    // Both sides are ready before the tail is posed, then the normal depth
    // order is tail, wings, hair and dress.
    internal readonly struct WingFrame
    {
        readonly BitmapSource image;
        readonly Rect bounds;
        readonly Matrix transform;
        readonly Point tip, knuckle, finger;

        internal WingFrame(BitmapSource image, Rect bounds, Matrix transform,
            Point tip, Point knuckle, Point finger)
        {
            this.image = image;
            this.bounds = bounds;
            this.transform = transform;
            this.tip = transform.Transform(tip);
            this.knuckle = transform.Transform(knuckle);
            this.finger = transform.Transform(finger);
        }

        static double Sweep(Point bone, Point curl)
        {
            // Leave a small channel of air near a passing scallop. Fade in
            // the bend over a larger distance than the actual outline gap.
            double x = Math.Abs(curl.X - bone.X);
            double near = 1 - Ink.Smooth((x - 12) / 108);
            double load = bone.Y + 29 - curl.Y;
            double push = load < -49 ? 0 : load > 49 ? load : (load + 49) * (load + 49) / 196;
            return near * push;
        }

        internal Point Crest => transform.Transform(DragonWing.Crest);
        internal Point End => tip;
        internal Point Fold => knuckle;
        internal bool Visible => image != null;

        internal double Downwash(Point curl) => !Visible ? 0 :
            Math.Max(Sweep(tip, curl), Math.Max(Sweep(knuckle, curl), Sweep(finger, curl)));

        internal void Paint(DrawingContext d)
        {
            if (image == null) return;
            d.PushTransform(new MatrixTransform(transform));
            d.DrawImage(image, bounds);
            d.Pop();
        }
    }

    // The two spars and the tail share the same two landmarks as the bodice.
    // Rigid attachment is expressed in her rib frame, before any flutter.
    internal readonly struct WingMount
    {
        internal readonly Point Waist;
        internal readonly double Roll, Yaw;
        internal double Tucked => curl;
        internal double Unit => scale;
        readonly Point hinge;
        readonly Vector across, down;
        readonly double scale, curl, brace, peek;

        internal WingMount(Point collar, Point waist, double unit, double fold, double wall, double facing = 0, double atEdge = 0)
        {
            Waist = waist;
            Vector spine = waist - collar;
            down = spine.LengthSquared > 1 ? spine / spine.Length : new Vector(0, 1);
            across = new Vector(down.Y, -down.X);
            Roll = Math.Atan2(across.Y, across.X);
            Yaw = Ink.Clamp(facing, -1, 1);
            hinge = collar + spine * .34 + across * ((17 - 12 * Yaw) * unit);
            scale = unit;
            curl = Ink.Smooth((fold - .10) / .74);
            brace = wall * (1 - curl);
            peek = atEdge * (1 - curl) * (1 - brace);
        }

        internal Point Socket(bool right)
        {
            double span = (right ? 1 : -1) * DragonWing.Base.X * (1 - .13 * Yaw * Yaw);
            return hinge + scale * (across * span + down * DragonWing.Base.Y);
        }

        internal Matrix Pose(bool right, double stroke, double breath, double spread = 0, double stretch = 0, double depth = 0)
        {
            double side = right ? 1 : -1;
            var root = Socket(right);
            double room = (right ? Stage.W - root.X : root.X) - 12;
            double tuck = Ink.Smooth((528 - room / scale) / 319);
            // When she peers around the bezel her outside wrist opens
            // over the lock of hair. The near wing stays against the wall.
            double open = right ? 0 : peek;
            double drop = 24 * curl + 3 * brace + 23 * tuck - 6.8 * open;
            double lift = (stroke + 1.18 * breath) * (1 - .81 * curl) * (1 - .84 * tuck);
            // The shoulder turns through the full bank. The wrist levels out
            // a little for support and the inside wing folds in perspective.
            double yaw = side * Yaw;
            double bank = Roll * (180 / Math.PI) * (1 - .48 * spread);
            double roll = side * bank + drop - lift + (right ? -.9 : 1.15);
            // At the top of a bank the wrist fans outwards, keeping the
            // leading edge clear of her hair without loosening the root.
            if (roll < -45)
                roll = -45 - 12 * (1 - Math.Exp((45 + roll) / 12));
            double reach = (right ? .994 : .982) * (1 - .476 * curl - .035 * brace)
                * (1 - .61 * tuck) * (1 - .084 * Math.Max(0, yaw) + .059 * Math.Max(0, -yaw) + .158 * open);
            var wing = Matrix.Identity;
            wing.Scale(reach * (1 + .286 * spread + stretch), 1 - .09 * curl + .139 * spread + depth);
            wing.Rotate(roll);
            wing.Scale(side * scale, scale);
            double width = side * (wing.M11 * (610 + spread * 54 - DragonWing.Base.X)
                + wing.M21 * (side * wing.M21 >= 0 ? 250 - DragonWing.Base.Y : -96 - DragonWing.Base.Y));
            if (width > room - 22 && width > 1)
            {
                double excess = width - room;
                double lost = excess >= 22 ? excess : (excess + 22) * (excess + 22) / 88;
                wing.Scale(Math.Max(.06, 1 - lost / width), 1);
            }
            var offset = root - wing.Transform(DragonWing.Base);
            wing.Translate(offset.X, offset.Y);
            return wing;
        }
    }

    internal sealed partial class Sprites
    {
        internal static readonly Rect WingBox = new Rect(84, -119, 539, 427);

        // Ink the membrane on the same texel grid as the gown and locks.
        // The wrist turns first. Distal bones and scallops trail it together.
        internal BitmapSource Wing()
        {
            return Cell("wing", WingBox, d =>
            {
                d.PushTransform(new TranslateTransform(-WingBox.X, -WingBox.Y));
                DragonWing.Paint(d);
                d.Pop();
            });
        }
    }

    internal static class DragonWing
    {
        // Shared between the painted vertices and the animated surface.
        internal static readonly Point Base = new Point(101, 57);
        internal static readonly Point Crest = new Point(404, -81);
        internal static readonly Point Tip = new Point(590, 233);
        internal static readonly Point Knuckle = new Point(464, 192);
        internal static readonly Point Finger = new Point(328, 216);

        static LinearGradientBrush Wash(string start, string middle, string end, double angle)
        {
            var b = new LinearGradientBrush(Ink.B(start).Color, Ink.B(end).Color, angle);
            b.GradientStops.Add(new GradientStop(Ink.B(middle).Color, .53));
            b.Freeze();
            return b;
        }

        static readonly Brush membrane = Wash("A387C3", "C1AFDE", "F7ECFF", 67);
        static readonly Brush pearl = Wash("BAA2DC", "FFFCFF", "F2DEFB", 23);

        internal static void Paint(DrawingContext d)
        {
            Point At(double x, double y) => new Point(x, y);

            // Cubic segments share their endpoints at the spars, including
            // in the two extremes of the wingbeat.
            StreamGeometry Shape(double x, double y, params double[] controls)
            {
                var path = new StreamGeometry();
                using (var g = path.Open())
                {
                    g.BeginFigure(At(x, y), true, true);
                    for (int i = 0; i < controls.Length; i += 6)
                        g.BezierTo(At(controls[i], controls[i + 1]), At(controls[i + 2], controls[i + 3]),
                            At(controls[i + 4], controls[i + 5]), true, false);
                }
                path.Freeze();
                return path;
            }

            var outline = Shape(101, 63,
                190, 16, 310, 13, 361, -48,
                378, -68, 387, -79, Crest.X, Crest.Y,
                405, -56, 419, -50, 441, -40,
                539, 3, 621, 126, Tip.X, Tip.Y,
                576, 141, 503, 92, Knuckle.X, Knuckle.Y,
                448, 118, 359, 143, Finger.X, Finger.Y,
                286, 170, 176, 175, 101, 248,
                112, 194, 103, 118, 101, 63);
            d.DrawGeometry(membrane, null, outline);
            d.PushClip(outline);
            // Alternating translucent facets soften the light at the wrist.
            d.DrawGeometry(Ink.B("887E65AA"), null, Shape(138, 67,
                247, 39, 362, -8, 394, -38,
                353, 33, 319, 108, 324, 214,
                295, 178, 177, 169, 138, 67));
            d.DrawGeometry(Ink.B("77FFFAFF"), null, Shape(394, -37,
                386, 23, 427, 126, Knuckle.X, Knuckle.Y,
                417, 126, 371, 147, Finger.X, Finger.Y,
                349, 115, 389, 32, 394, -37));
            d.DrawGeometry(Ink.B("56A688C4"), null, Shape(400, -38,
                461, 10, 562, 91, 595, 214,
                552, 132, 503, 109, 465, 184,
                461, 103, 441, 21, 400, -38));
            d.DrawGeometry(Ink.B("5AFEFAFF"), null, Shape(409, -22,
                475, 44, 541, 79, 581, 185,
                533, 114, 481, 79, 409, -22));
            d.DrawGeometry(Ink.B("79FFFAFF"), null, Shape(331, 192,
                365, 118, 416, 113, 460, 154,
                498, 80, 554, 115, 589, 199,
                551, 145, 497, 116, 461, 190,
                425, 120, 364, 163, 326, 216,
                330, 209, 329, 198, 331, 192));
            // Two tapered ribs fan out from a single joint.
            d.DrawGeometry(Ink.B("BB8768AA"), null, Shape(394, -42,
                372, 22, 329, 128, Finger.X, Finger.Y,
                318, 140, 346, 36, 394, -42));
            d.DrawGeometry(Ink.B("D5FFFAFF"), null, Shape(395, -42,
                388, 13, 335, 118, 329, 216,
                322, 122, 376, 11, 395, -42));
            d.DrawGeometry(Ink.B("BB75579D"), null, Shape(394, -45,
                451, 30, 471, 110, 464, 195,
                455, 102, 426, 21, 394, -45));
            d.DrawGeometry(Ink.B("E4FCF7FF"), null, Shape(395, -43,
                444, 41, 460, 107, 464, 195,
                444, 89, 425, 28, 395, -43));
            // The spar curls into a short horn, with a dark reflection below.
            d.DrawGeometry(Ink.B("738468AC"), null, Shape(138, 72,
                229, -18, 343, -42, 409, -66,
                566, -37, 635, 131, 592, 233,
                572, 95, 454, 39, 394, -19,
                332, 23, 232, 54, 138, 72));
            d.DrawGeometry(pearl, null, Shape(101, 40,
                227, -14, 372, -105, 412, -106,
                567, -27, 647, 118, Tip.X, Tip.Y,
                586, 75, 468, 34, 394, -35,
                338, 15, 226, 36, 101, 82,
                101, 74, 101, 56, 101, 40));
            d.DrawGeometry(Ink.B("C5AFDB"), null, Shape(393, -79,
                398, -68, 399, -55, 413, -50,
                406, -44, 396, -37, 376, -38,
                389, -46, 384, -66, 393, -79));
            d.Pop();
            d.DrawGeometry(null, Ink.P("584269", 10.5), outline);
        }
    }
}
