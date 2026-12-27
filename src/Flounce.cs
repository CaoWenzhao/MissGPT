using System;
using System.Windows;
using System.Windows.Media;
using Vertex = Lilac.StrandRig.Vertex;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // The band turns with the upper arm, the first fall is carried over
        // the elbow and the lower folds hang from it. Keep the painted silk
        // and all its hems continuous, even through an interrupted reach.
        const int FanCols = 6, FanRows = 28;
        readonly PaintedCells flounceL = new PaintedCells(FanCols, FanRows);
        readonly PaintedCells flounceR = new PaintedCells(FanCols, FanRows);
        readonly Vertex[] fan = new Vertex[(FanCols + 1) * (FanRows + 1)];
        int[] silkPixels;
        Point fallL, fallR;
        // Drive the loose edge with the motion of the bent arm relative to
        // the shoulder. This is integrated once per simulation tick, regardless
        // of how often the animated window happens to be painted.
        struct HemSwing
        {
            double x, y, vx, vy, age;
            Vector before;
            internal Vector Shift;
            internal void Advance(Arm a, double time, double dt)
            {
                var at = Move(a.Elbow, a.Wrist, .32) - a.Shoulder;
                if (age <= 0 || time - age > .135 || time <= age)
                {
                    before = at;
                    x = y = vx = vy = 0;
                }
                var speed = (at - before) / Math.Max(.004, dt);
                before = at;
                age = time;
                Damper(ref x, ref vx, Ink.Clamp(-speed.X * .059, -65, 65), 24, .73, dt);
                Damper(ref y, ref vy, Ink.Clamp(-speed.Y * .029, -25, 25), 26, .82, dt);
                Shift = new Vector(x, y);
            }
        }
        HemSwing leftSilk, rightSilk;
        static double Tension(Arm arm, double unit, double chestY)
        {
            double side = Math.Abs(arm.Elbow.X - arm.Shoulder.X) / unit;
            double folded = E((266 - (arm.Wrist.Y - chestY) / unit) / 141);
            double across = E((Math.Abs(arm.Wrist.X - arm.Shoulder.X) / unit - 78) / 120);
            return Math.Max(across, Math.Max(arm.Cross, Math.Max(E((side - 19) / 94), folded)));
        }
        void DrapeSurface(SpriteMask texture, Matrix m, Arm arm, bool right, double follow, double opacity)
        {
            double s = right ? 1 : -1;
            double cross = arm.Cross;
            Point root = m.Transform(P(496, 233));
            const double turn = 650;
            Point natural = m.Transform(P(496, turn));
            Vector down = natural - root;
            Vector upper = arm.Elbow - arm.Shoulder;
            double span = Math.Max(1, upper.Length);
            double tilt = Ink.Clamp(Math.Atan2(upper.X, Math.Max(22 * unit, upper.Y)), -1.08, 1.08);
            double rot = -tilt * .88;
            // A folded forearm draws the open selvage around the elbow,
            // leaving the suspended silk below the crook, outside the wrist.
            double raised = E(((arm.Elbow.Y - arm.Wrist.Y) / unit + 53) / 142);
            double towards = L(.31, .048, E(cross / .54)) * (1 - .68 * arm.Gather) * (1 - .21 * raised);
            Point carried = Move(arm.Elbow, arm.Wrist, towards);
            carried.X += s * L(-12 + 3 * raised, 2, cross) * unit;
            carried.Y = Ink.Clamp(carried.Y + unit * (1 + 5 * raised), root.Y + down.Y * .64, root.Y + down.Y * 1.33);
            double edgePull = RailGrip(right);
            if (edgePull > 0)
            {
                var joint = Move(arm.Shoulder, arm.Elbow, right ? .77 : .66);
                joint.X += s * (right ? 25 : -5) * unit;
                joint.Y = arm.Elbow.Y + unit * (right ? 38 : 27);
                carried = Move(carried, joint, edgePull);
            }
            Point mark = Move(natural, carried, follow);
            if (right && gesture.Kind == 1)
            {
                // The fold behind her wrist travels with the pinched edge.
                mark.X -= 13 * unit * gesture.Tug;
                mark.Y += 7 * unit * gesture.Tug;
            }
            if (right)
                fallR = mark;
            else
                fallL = mark;
            if (follow <= .001)
            {
                Place(texture, m, opacity);
                return;
            }
            Vector dragAtHem = (right ? rightSilk.Shift : leftSilk.Shift) * (follow * (1 - .62 * fold) * (1 - .86 * arm.Pin));
            // Cubic tangent at the cuff; the free tail gradually returns to
            // the vertical. The tangent length is tied to this arm's reach.
            Vector pull = upper * (Math.Min(1, down.Length * 1.13 / span));
            Vector v0 = down + (pull - down) * follow;
            Vector v1 = down;
            v1.X = L(down.X, .30 * down.X + (mark.X - root.X) * .135, follow);
            v1.Y = L(down.Y, Math.Min(down.Y * 1.04, (mark.Y - root.Y) * 1.21), follow);
            Vector dx = m.Transform(new Vector(1, 0));
            double cuffPitch = dx.Length;
            Vector band = new Vector(-s * cuffPitch * Math.Cos(rot), -s * cuffPitch * Math.Sin(rot));
            Rect bounds = texture.Bounds;
            double sx = loomW / sleeveBox.Width, sy = loomH / sleeveBox.Height;
            int stride = FanCols + 1;
            int w = texture.Tile.PixelWidth, h = texture.Tile.PixelHeight;
            int xMin = loomW, xMax = 0, yMin = loomH, yMax = 0;
            for (int j = 0; j <= FanRows; j++)
            {
                double t = (double)j / FanRows;
                double y = t * bounds.Height;
                double x = (y - 233) / (turn - 233);
                Point centerAt;
                if (x < 0)
                    centerAt = root + v0 * x;
                else if (x <= 1)
                {
                    double a = x * x * (3 - 2 * x), b = x * (1 - x);
                    centerAt = root + (mark - root) * a + b * ((1 - x) * v0 - x * v1);
                }
                else
                {
                    double drag = x - 1;
                    Vector tail = down;
                    tail.X *= 1 - .61 * follow;
                    tail.X += s * (14 * cross - 5 * raised) * unit;
                    tail.X += s * (right ? 4 : 32) * unit * edgePull;
                    double settle = Math.Min(1, drag * .49);
                    centerAt = mark + (v1 + (tail - v1) * settle) * drag;
                }
                centerAt += dragAtHem * E((x - .51) / 2.71);
                double turnBand = follow * (1 - E((x - .058) / 1.04));
                Vector lateral = dx + (band - dx) * turnBand;
                for (int i = 0; i <= FanCols; i++)
                {
                    double a = (double)i / FanCols;
                    double width = (a * bounds.Width - 496) * (1 - .095 * raised * follow * E((x - .1) / 1.19));
                    var at = centerAt + lateral * width;
                    var v = new Vertex();
                    v.X = (at.X - sleeveBox.Left) * sx;
                    v.Y = (at.Y - sleeveBox.Top) * sy;
                    v.U = a * w;
                    v.V = t * h;
                    v.Shade = follow * (.11 * Arch(x) + .20 * E((x - .67) / .31) * (1 - E((x - 1.03) / .38)));
                    fan[j * stride + i] = v;
                    xMin = Math.Min(xMin, (int)v.X - 1);
                    xMax = Math.Max(xMax, (int)v.X + 2);
                    yMin = Math.Min(yMin, (int)v.Y - 1);
                    yMax = Math.Max(yMax, (int)v.Y + 2);
                }
            }
            if (silkPixels == null || silkPixels.Length != loomW * loomH)
                silkPixels = new int[loomW * loomH];
            else
                Array.Clear(silkPixels, 0, silkPixels.Length);
            var cells = right ? flounceR : flounceL;
            foreach (int q in cells.Visible(fan, texture.Pixels, w, h))
            {
                StrandRig.Tri(fan[q], fan[q + 1], fan[q + stride], texture.Pixels, silkPixels, loomW, loomH, w, h);
                StrandRig.Tri(fan[q + 1], fan[q + stride + 1], fan[q + stride], texture.Pixels, silkPixels, loomW, loomH, w, h);
            }
            int k = (int)(256 * Ink.Clamp(opacity));
            xMin = Math.Max(0, xMin);
            xMax = Math.Min(loomW, xMax);
            yMin = Math.Max(0, yMin);
            yMax = Math.Min(loomH, yMax);
            int offset = Gutter * loomW;
            for (int j = yMin; j < yMax; j++)
                for (int i = j * loomW + xMin; i < j * loomW + xMax; i++)
                {
                    int color = silkPixels[i];
                    if (color == 0)
                        continue;
                    if (k < 256)
                        color = StrandRig.Mix(0, color, k);
                    sleevePixels[i + offset] = Over(color, sleevePixels[i + offset]);
                }
        }
    }
}
