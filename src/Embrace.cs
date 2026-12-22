using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // Open little fingers curl over the supporting knee. In the same
        // interval the palm, wrist and elbow settle onto the raised fabric.
        void SupportKnee(bool right, ref Arm a, ref Point hand, ref Point elbow, double gather, double cross)
        {
            double s = right ? 1 : -1;
            double bend = E((fold - .21) / .31);
            double push = p.Back ? E((p.Unwind - .038) / .22) * E(p.InitialFold) : 0;
            double seat = E((fold - .50) / .26);
            double touch = gather * bend * (1 - E((cross - .018) / .355)) * (1 - .58 * seat * (1 - push));
            // Leave a lane for the far hand on the way in. The near palm
            // first gathers the lower fold and crosses underneath the wrist.
            if (!right)
            {
                double sweep = E((fold - .395) / .268) * (1 - E((fold - .705) / .185));
                if (Latched)
                {
                    // Stay below the far cuff until it has passed the centre
                    // pleat. Only then turn upwards to brace on the knee.
                    sweep = Math.Max(sweep, E(p.Unwind / .16)) * (1 - E((p.Unwind - .201) / .175));
                }
                touch *= 1 - sweep;
                hand.Y = L(hand.Y, kneesY + 166 * unit, sweep);
                hand.X -= 18 * unit * sweep * (1 - cross);
                elbow.Y += 17 * unit * sweep;
            }
            if (touch < .0001)
                return;
            var top = right ? kneeR : kneeL;
            // A palm can be touching the knee well before it takes weight.
            // Apply the same pressure envelope to palm, wrist and fabric.
            double load = push * Arch(E((p.Unwind - (right ? .353 : .29)) / (right ? .344 : .375)));
            a.Bearing = load * E(touch);
            var target = top + new Vector(s * (13 - 4 * load), 23 + 4 * load) * unit;
            var hinge = P(kneesX + s * unit * (179 - 10 * load), Math.Min(top.Y + unit * (121 - 14 * load), chestY + 237 * unit));
            hand = Move(hand, target, .94 * touch);
            elbow = Move(elbow, hinge, .85 * touch);
            a.Support = touch;
        }
        // A thin occlusion shadow falls on the fabric already under a hand
        // or a nearer forearm. Do not add ink or coverage to empty pixels.
        void ShadeFold(Point a, Point b, double radius, double lift, double weight)
        {
            if (weight < .001)
                return;
            double dx = sleeveBox.Width / loomW, dy = sleeveBox.Height / loomH;
            var shift = new Vector(-3 * unit, lift * unit);
            a += shift;
            b += shift;
            double r = radius * unit;
            double rr = r * r;
            Vector v = b - a;
            double inv = 1 / Math.Max(1, v.LengthSquared);
            int x0 = Math.Max(0, (int)((Math.Min(a.X, b.X) - r - sleeveBox.Left) / dx));
            int x1 = Math.Min(loomW, 1 + (int)((Math.Max(a.X, b.X) + r - sleeveBox.Left) / dx));
            int y0 = Math.Max(0, (int)((Math.Min(a.Y, b.Y) - r - sleeveBox.Top) / dy));
            int y1 = Math.Min(loomH, 1 + (int)((Math.Max(a.Y, b.Y) + r - sleeveBox.Top) / dy));
            int offset = Gutter + plane * (loomH + 2 * Gutter);
            for (int y = y0; y < y1; y++)
            {
                int k = (y + offset) * loomW + x0;
                double py = sleeveBox.Top + (y + .5) * dy - a.Y;
                double px = sleeveBox.Left + (x0 + .5) * dx - a.X;
                for (int x = x0; x < x1; x++, k++, px += dx)
                {
                    int c = sleevePixels[k];
                    if ((uint)c < 0x10000000)
                        continue;
                    double u = Ink.Clamp((px * v.X + py * v.Y) * inv);
                    double ex = px - v.X * u, ey = py - v.Y * u;
                    double d = (ex * ex + ey * ey) / rr;
                    if (d > 1)
                        continue;
                    double amount = weight * E((1 - d) / .78);
                    int red = (int)Math.Round(((c >> 16) & 255) * (1 - .147 * amount));
                    int green = (int)Math.Round(((c >> 8) & 255) * (1 - .179 * amount));
                    int blue = (int)Math.Round((c & 255) * (1 - .091 * amount));
                    sleevePixels[k] = (c & unchecked((int)0xff000000)) | (red << 16) | (green << 8) | blue;
                }
            }
        }
        void SleeveContact(Arm a, bool right)
        {
            if (contactKnee <= .001)
                return;
            double brace = E(a.Cross) * contactKnee;
            var bend = Move(a.Elbow, a.Wrist, .48);
            bend.Y += unit * (right ? 15 : 24) * brace;
            ShadeFold(a.Elbow, bend, 64, 13, .77 * brace);
            ShadeFold(bend, a.Wrist, 62, 15, .73 * brace);
            ShadeFold(a.Hand, a.Wrist, 55, 9, .96 * contactKnee * Math.Max(E(a.Support), E(a.Cross)));
        }
        static void PaintRestingPalm(DrawingContext d)
        {
            var shape = Ink.G("M-42,6 Q-49,-13 -31,-26 C-8,-44 28,-31 43,-9 Q52,6 48,19 Q45,30 34,23 C35,40 23,46 14,32 Q6,43 -4,28 Q-17,37 -21,23 L-25,13 Q-38,16 -42,6Z");
            d.DrawGeometry(complexion, Line("794E61", 6.6), shape);
            d.PushClip(shape);
            d.DrawEllipse(C("AEFFF3EB"), null, P(1, -11), 31, 18);
            Cord(d, P(34, 24), P(33, 20), P(32, 10), P(27, 4), C("C48F576B"), 4);
            Cord(d, P(14, 32), P(14, 22), P(11, 14), P(9, 9), C("C48F576B"), 4);
            Cord(d, P(-4, 28), P(-5, 21), P(-8, 16), P(-10, 11), C("C48F576B"), 4);
            d.Pop();
        }
        void RestingPalm(Arm a, bool right, double open)
        {
            var art = sprites.CuffCell(14, new Rect(-55, -47, 116, 100), PaintRestingPalm);
            double s = right ? -1 : 1;
            double pitch = L(KnuckleAngle(a, right) - 23, 6 - 5 * a.Bearing, open);
            Place(art, Pin(0, 0, s * unit * (.87 + .13 * open + .063 * a.Bearing),
                unit * (.88 + .08 * open - .058 * a.Bearing), s * pitch, a.Hand));
        }
        // The outside of the bent sleeve is visible behind the knee. The
        // armhole stays on the gown; the gathered puff turns round the shin.
        void HugPleat(Arm a, bool right)
        {
            double t = E((a.Cross - .27) / .64) * E((fold - .50) / .39);
            if (t < .001)
                return;
            double s = right ? -1 : 1;
            var art = sprites.CuffCell(12, new Rect(-64, -182, 204, 245), PaintHugPleat);
            double h = Ink.Clamp((a.Elbow.Y - kneesY) / unit / 167, .72, 1.12);
            Place(art, Pin(0, 0, s * unit, unit * h, 0, a.Elbow), t);
        }
        static void PaintHugPleat(DrawingContext d)
        {
            var puff = Ink.G("M-39,13 C-41,-59 -45,-129 12,-146 Q51,-158 99,-107 L121,-29 Q65,17 4,34 Q-24,38 -39,13Z");
            d.DrawGeometry(sleeveLight, Line("664D77", 7.1), puff);
            d.PushClip(puff);
            Cord(d, P(-57, -78), P(-49, -97), P(-10, -129), P(32, -107), C("A59578B0"), 6);
            Cord(d, P(-47, -76), P(-31, -97), P(-10, -107), P(37, -92), C("F5FFFFFF"), 13);
            Cord(d, P(-47, -64), P(-28, -81), P(-13, -96), P(36, -84), C("C58B71A6"), 6);
            Cord(d, P(-28, -59), P(-36, -24), P(-5, -5), P(-27, 16), C("5F9879AF"), 9);
            d.Pop();
        }
        static void PaintOuterBend(DrawingContext d)
        {
            var line = Ink.G("M42,0 A42,42 0 0 1 -42,0");
            d.DrawGeometry(null, Line("694D7B", 7.3), line);
        }
    }
}
