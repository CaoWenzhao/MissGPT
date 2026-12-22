using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // A single panel folds up from the front of the skirt. The medial
        // pleat is shallow until the knees come together, then runs down
        // between them. Each side takes its height from the supporting leg.
        static readonly Brush lapSilk = Silk("D0BFE7", "FFFBFF", "E8DCF6", 15);
        static void PaintLap(DrawingContext d)
        {
            var top = Ink.G("M-152,192 C-141,153 -155,108 -143,65 C-134,19 -102,0 -66,0 Q-21,-2 0,36 Q26,-3 65,0 C105,1 135,28 143,68 Q150,112 152,192 L152,222 H-152 Z");
            var fade = new LinearGradientBrush(C("FFFFFF").Color, Colors.Transparent, 90);
            fade.GradientStops.Add(new GradientStop(Colors.White, .50));
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(66, 255, 255, 255), .78));
            fade.GradientStops.Add(new GradientStop(Colors.Transparent, .91));
            d.PushOpacityMask(fade);
            d.DrawGeometry(lapSilk, Line("594168", 7.8), top);
            d.PushClip(top);
            // Soft valleys continue into the pleats on the lower skirt.
            d.DrawGeometry(C("628D76B4"), null, Ink.G("M-22,8 Q5,35 1,74 L-15,147 -8,217 6,217 Q-2,153 14,82 Q19,41 40,8 Q-1,45 -22,8Z"));
            Cord(d, P(1, 34), P(-12, 54), P(-9, 64), P(-11, 86), C("9B77538D"), 5);
            Cord(d, P(-7, 45), P(-14, 60), P(-14, 73), P(-17, 90), C("ACFFFFFF"), 6);
            for (int i = -1; i <= 1; i += 2)
            {
                d.DrawGeometry(C("4D9471B3"), null, Ink.G(i > 0 ?
                    "M95,0 Q127,33 134,69 L126,111 Q121,147 148,189 H178 V25 Z" :
                    "M-95,0 Q-127,33 -134,69 L-126,111 Q-121,147 -148,189 H-178 V25 Z"));
                Cord(d, P(99 * i, 24), P(77 * i, 80), P(123 * i, 115), P(91 * i, 200), C("529975B9"), 10);
                Cord(d, P(92 * i, 28), P(65 * i, 82), P(114 * i, 109), P(82 * i, 196), C("BFFFFFFF"), 11);
                Cord(d, P(43 * i, 23), P(26 * i, 32), P(25 * i, 79), P(36 * i, 92), C("85FFFFFF"), 12);
                Cord(d, P(58 * i, 87), P(63 * i, 128), P(53 * i, 163), P(35 * i, 202), C("408C6BB6"), 11);
                Cord(d, P(46 * i, 19), P(63 * i, 9), P(72 * i, 9), P(83 * i, 13), C("CAFFFFFF"), 8.5);
            }
            d.Pop();
            d.Pop();
        }
        double LapWidth
        {
            get
            {
                return L(.748, .935, E((fold - .21) / .575));
            }
        }
        double LapShear
        {
            get
            {
                var cx = L(hipsX, kneesX, E((fold - .18) / .365));
                return L(hipsX - cx, (hemX - cx) * .27, E((fold - .23) / .54));
            }
        }
        // The shin and the covering use one side seam. A crossed cuff
        // rests on the front, but the elbow stays outside that seam.
        void ClearLap(ref Arm a, bool right)
        {
            double weight = E((a.Cross - .41) / .50) * E((fold - .46) / .315);
            if (weight <= 0)
                return;
            double side = right ? 1 : -1;
            double t = E(((a.Elbow.Y - kneesY) / unit - 41) / 164);
            double width = 152 * LapWidth * (1 + .086 * t);
            double center = kneesX + LapShear * t;
            double span = side * (a.Elbow.X - center) / unit;
            double clearance = -SoftLimit(-span, -width - 10, 7);
            a.Elbow.X += side * weight * unit * (clearance - span);
        }
        void KneeFolds()
        {
            var t = contactKnee;
            var art = sprites.CuffCell(2, new Rect(-164, -10, 328, 244), PaintLap);
            // Move fabric over the knees before the belt falls behind them.
            // Near the end the chain stays on the skirt below the folded arms.
            double depth = E((fold - .21) / .575);
            double crest = L(kneeL.Y, kneeR.Y, .5);
            double cx = L(hipsX, kneesX, E((fold - .18) / .365));
            double side = LapShear;
            double width = LapWidth;
            double fall = L(.58, 1, depth);
            double tilt = (kneeR.Y - kneeL.Y) / unit;
            double pitch = sleeveBox.Width / loomW;
            double elev = sleeveBox.Height / loomH;
            int left = Math.Max(0, (int)((cx - 205 * unit - sleeveBox.Left) / pitch));
            int right = Math.Min(loomW, (int)((cx + 205 * unit - sleeveBox.Left) / pitch) + 1);
            int top = Math.Max(0, (int)((crest - sleeveBox.Top - 44 * unit) / elev));
            int bottom = Math.Min(loomH, (int)((crest - sleeveBox.Top + 237 * unit) / elev) + 1);
            int offset = (Gutter + plane * (loomH + 2 * Gutter)) * loomW;
            double kx = art.Tile.PixelWidth / art.Bounds.Width, ky = art.Tile.PixelHeight / art.Bounds.Height;
            double strength = E((t - .018) / .673);
            for (int y = top; y < bottom; y++)
            {
                double yy = (sleeveBox.Top + (y + .5) * elev - crest) / unit;
                double v = E((yy - 41) / 164);
                double start = (sleeveBox.Left - cx - side * v) / unit;
                double sx = width * (1 + .086 * v);
                for (int x = left; x < right; x++)
                {
                    double u = (start + (x + .5) * pitch / unit) / sx;
                    if (Math.Abs(u) >= 163)
                        continue;
                    double dy = L(-.5, .5, E((u + 78) / 156)) * tilt * (1 - v);
                    // Compress only the cloth under each braced hand. The
                    // centre pleat and the silhouette stay on the leg.
                    double bearing = u < 0 ? armL.Bearing : armR.Bearing;
                    double sag = 0;
                    if (bearing > .001 && yy < 102)
                    {
                        double mound = E(1 - Math.Abs(Math.Abs(u) - 77) / 70);
                        sag = 8.6 * bearing * mound * (1 - E((yy - 8) / 94));
                    }
                    double h = (yy - dy - sag) / fall;
                    if (h < -10 || h >= 232)
                        continue;
                    int p0 = StrandRig.Sample(art.Pixels, art.Tile.PixelWidth, art.Tile.PixelHeight,
                        (u + 164) * kx - .5, (h + 10) * ky - .5, 0);
                    if ((uint)p0 < 0x05000000)
                        continue;
                    if (strength < 1)
                        p0 = StrandRig.Mix(0, p0, (int)(strength * 256));
                    int pos = offset + x + y * loomW;
                    sleevePixels[pos] = Over(p0, sleevePixels[pos]);
                }
            }
        }
    }
}
