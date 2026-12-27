using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        Point Armhole(bool right)
        {
            return Bodice(right ? 175 : -175, 340);
        }
        void WhiteDrape(Arm arm, bool right)
        {
            double s = right ? 1 : -1;
            double hang = arm.Cross;
            double span = Math.Max(1, (arm.Shoulder - arm.Elbow).Length / unit);
            double follow = Tension(arm, unit, chestY) * (1 - E(arm.Pin));
            double seam = Math.Min(span * .089, 21) + follow * span * (.117 + .085 * hang);
            var at = Move(arm.Shoulder, arm.Elbow, seam / span);
            double inward = E((-s * (arm.Elbow.X - arm.Shoulder.X) / unit - 14) / 109);
            at.X += s * unit * (8 + 6 * hang - 7 * inward);
            at.Y += unit * (1 - 6 * hang);
            at = Move(at, arm.Elbow + new Vector(s * 4, -57) * unit, E((hang - .18) / .72));
            double heading = Math.Atan2(arm.Shoulder.X - arm.Elbow.X, Math.Max(40, arm.Elbow.Y - arm.Shoulder.Y)) * 180 / Math.PI;
            double sweep = Ink.Clamp(.22 * heading, -10, 10) - s * (2.3 + 5 * inward + 2 * fling + 3 * wall * (1 - fold) - 1.9 * hang) +
                spin * .58 + 2.6 * lean + Ink.Clamp(-trail * .109, -6.6, 7.2) + p.LoadTransfer * 5.8;
            sweep = L(sweep, right ? -4 : 11, RailGrip(right));
            if (p.Air != null)
                sweep += p.Air.Weight * (16 * p.Air.Wind + 8 * p.Air.Bank + 2.1 * p.Air.Beat);
            double length = Math.Max(154, Math.Min((454 + 11 * fling - 55 * fold) * unit, floor - at.Y - 56 + 24 * fold));
            double width = .364 * unit * (1 - .141 * fold);
            if (!right)
            {
                // The lifted end is already part of the painted dab. Shorten
                // and tuck the hanging part behind it as the hand rises.
                double lifted = E(arm.Pin);
                double gathered = Ink.Clamp((arm.Hand.Y - at.Y) + 295 * unit, 95, length);
                width *= 1 - .26 * lifted;
                length = L(length, gathered, lifted);
                at.X = L(at.X, arm.Hand.X + 15 * unit, lifted);
                sweep = L(sweep, 1.8 * dab - 3, lifted);
            }
            var fabric = sprites.DrapePanel();
            var m = Matrix.Identity;
            m.Translate(-496, -233);
            m.Scale(-s * width, length / 1440);
            m.Rotate(sweep);
            m.Translate(at.X, at.Y);
            DrapeSurface(fabric, m, arm, right, follow, 1 - E((arm.Pin - .29) / .68));
        }
        // Both portions are a continuous tube of silk. Each has an open join
        // at the elbow. Only the outer silhouette and the cuff have a dark edge.
        static readonly Brush sleeveLight = Silk("C7B7DE", "FFFBFF", "EBE3F6", 11);
        static readonly Brush sleeveShade = Silk("DECEEF", "FDFBFF", "E9E0F5", 18);
        static void Pleat(DrawingContext d, double y, double r, double tilt, bool bold)
        {
            Cord(d, P(-r, y + tilt), P(-.4 * r, y - 17), P(.5 * r, y - 15), P(r, y - tilt), C(bold ? "B09074B2" : "80A28BBE"), bold ? 6 : 4.4);
            Cord(d, P(-r, y + tilt + 6), P(-.4 * r, y - 11), P(.5 * r, y - 9), P(r, y - tilt + 6), C("CDFFFCFF"), 5.8);
        }
        void Upper(bool right, bool over = false)
        {
            Arm a = right ? armR : armL;
            Point root = a.Shoulder, e = a.Elbow;
            double len = Math.Max(18, (root - e).Length / unit);
            double angle = Math.Atan2(root.X - e.X, e.Y - root.Y) * 180 / Math.PI;
            double sx = (right ? -1 : 1) * unit * (.974 + .079 * a.Cross);
            var art = sprites.CuffCell(0, new Rect(-62, -43, 124, 286), PaintUpper);
            double reveal = over ? E((e.Y - a.Wrist.Y + unit * 82) / (176 * unit)) : 1;
            Place(art, Pin(0, 0, sx, unit, angle, root), reveal, len, 184, 1, -3.5, over);
        }
        static void PaintUpper(DrawingContext d)
        {
            const double len = 184, r = 42, bulge = 38;
            var contour = new StreamGeometry();
            using (var c = contour.Open())
            {
                c.BeginFigure(P(-r, len), true, true);
                c.BezierTo(P(-bulge - 4, .76 * len), P(-bulge - 2, .20 * len), P(-25, -2), true, true);
                c.QuadraticBezierTo(P(-8, -29), P(25, -6), true, true);
                c.BezierTo(P(31, .33 * len), P(bulge, .72 * len), P(r, len), true, true);
                c.ArcTo(P(-r, len), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
            }
            // The silk continues from the sloped shoulder into the flounce.
            // Soften the seam at the neckline while keeping an inked outer edge.
            var edge = new LinearGradientBrush(C("604576").Color, C("A888B5").Color, 0);
            edge.GradientStops.Add(new GradientStop(C("70567C").Color, .17));
            edge.GradientStops.Add(new GradientStop(C("DDCCE8").Color, .57));
            d.DrawGeometry(sleeveLight, new Pen(edge, 6.7), contour);
            d.PushClip(contour);
            const double band = 58;
            Cord(d, P(-44, len), P(-21, len * .85), P(-39, len * .62), P(-15, band * .84), C("61AC92C6"), 14);
            Cord(d, P(14, band), P(5, band + 36), P(31, len * .75), P(32, len + 11), C("8DBEADD9"), 12);
            Cord(d, P(-35, band + 18), P(-26, band + 26), P(-24, len - 23), P(-10, len - 8), C("52A58CBD"), 8.4);
            d.Pop();
        }
        void LiningToCuff(Arm a, bool right)
        {
            Point w = a.Wrist, e = a.Elbow;
            double span = Math.Max(12, (w - e).Length / unit);
            double theta = Math.Atan2(w.X - e.X, e.Y - w.Y) * 180 / Math.PI;
            var art = sprites.CuffCell(1, new Rect(-61, -180, 122, 237), PaintLining);
            var sx = (right ? -1 : 1) * unit * (.974 + .079 * a.Cross);
            var transform = Pin(0, 0, sx, unit, theta, e);
            double round = E((a.Cross - .10) / .65);
            if (round > 0)
            {
                var edge = sprites.CuffCell(13, new Rect(-53, -10, 106, 66), PaintOuterBend);
                Place(edge, transform, round * .31);
            }
            double rounding = right ? -4 : L(-4, 8, RailGrip(false));
            double slack = E((a.Cross - .18) / .76) * (right ? .48 : .83);
            double bend = E(1 - joinedSleeves) * (1 - E(a.Cross)) * (1 - E(a.Pin));
            double grasp = right ? gesture.Tug : 0;
            double bow = L(rounding, right ? 6 : 13, E(a.Cross)) + bend * 6 + grasp * 8;
            double billow = slack + .20 * bend + .27 * grasp;
            Place(art, transform, 1, span, -147, 1, bow, false, 1, billow);
            BendInk(a);
            if (slack > .002)
            {
                var silk = sprites.CuffCell(18, new Rect(-50, -164, 100, 211), PaintGatheredSilk);
                Place(silk, transform, slack, span, -147, 1, bow, false, 1, slack);
            }
        }
        static void PaintGatheredSilk(DrawingContext d)
        {
            // Folds lead from the inside of the cuff to the lowest point in
            // the loose silk. Keep the upper lip of the wrist band visible.
            var fold = Ink.G("M-37,-125 Q-31,-97 -8,-69 C4,-53 23,-28 32,-12 C38,-49 38,-71 36,-98 Q-2,-116 -37,-125Z");
            d.DrawGeometry(Silk("D9C9EB", "FFFCFF", "EDE4F7", 32), null, fold);
            d.PushClip(fold);
            Cord(d, P(-25, -117), P(-4, -97), P(7, -61), P(37, -45), C("6CBEAED6"), 10);
            Cord(d, P(-22, -125), P(-7, -111), P(21, -76), P(36, -69), C("B9FFFFFF"), 10);
            d.Pop();
            Cord(d, P(-37, -125), P(-27, -93), P(17, -48), P(26, -20), C("858668A5"), 5.2);
            Cord(d, P(32, -18), P(30, -47), P(35, -84), P(15, -108), C("72B49CCB"), 8.5);
        }
        static void PaintLining(DrawingContext d)
        {
            const double r = 42, edge = 36, flare = 4, span = 147;
            var cloth = new StreamGeometry();
            using (var c = cloth.Open())
            {
                c.BeginFigure(P(-r, 0), true, true);
                c.BezierTo(P(-r - flare, -span * .27), P(-edge - 4, -span * .74), P(-edge, -span), true, true);
                c.QuadraticBezierTo(P(-5, -span - 24), P(edge, -span), true, true);
                c.BezierTo(P(edge + 7, -span * .67), P(r + flare, -span * .19), P(r, 0), true, true);
                // Only the two long edges are inked. The upper sleeve
                // already carries the outside arc of this elbow.
                c.ArcTo(P(-r, 0), new Size(r, r), 0, false, SweepDirection.Clockwise, false, true);
            }
            d.DrawGeometry(sleeveShade, Line("594067", 7.8), cloth);
            d.PushClip(cloth);
            Cord(d, P(-r, 6), P(-22, -span * .24), P(-16, -span * .12), P(-6, -span * .62), C("4B9677BC"), 10);
            Cord(d, P(44, -span * .91), P(11, -span * .76), P(44, -span * .33), P(-20, 29), C("4EAE91D1"), 12);
            Cord(d, P(-r * .78, 13), P(-13, 14), P(7, -span * .35), P(18, -span * .43), C("AFFDFBFF"), 12);
            Pleat(d, 28 - span, 43, 1, true);
            Pleat(d, 54 - span, 47, -1, true);
            d.Pop();
        }
    }
}
