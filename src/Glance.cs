using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // All eyelid positions share the standing face's temples and nose.
        // A stationary iris is revealed from underneath the upper lid. There is
        // no independent scale or vertical interpolation of the eyes themselves.
        static readonly Geometry socketL = Ink.G("M298,558 L343,513 374,459 419,477 455,533 475,565 464,628 369,638 315,610Z");
        static readonly Geometry socketR = Ink.G("M504,474 L559,448 647,496 688,522 655,583 634,599 621,619 512,616Z");
        static readonly Rect eyesBox = new Rect(291, 440, 418, 235);
        const int Steps = 9;
        static Point Mix(double x, double y, double u, double v, double t)
        {
            return new Point(Ink.Blend(x, u, t), Ink.Blend(y, v, t));
        }
        // The lashes, pupil and water use the same opening at every blink step.
        sealed class LidShape
        {
            internal Geometry Window, Lash;
        }
        static readonly LidShape[,] windows = new LidShape[2, Steps];
        static LidShape OpenLid(bool right, int n)
        {
            int index = right ? 1 : 0;
            if (windows[index, n] != null)
                return windows[index, n];
            double t = Ink.Smooth(n / (double)Steps);
            Point tip = right ? Mix(637, 574, 655, 535, t) : Mix(343, 601, 330, 574, t);
            Point topA = right ? Mix(609, 555, 613, 510, t) : Mix(375, 576, 363, 527, t);
            Point topB = right ? Mix(560, 556, 554, 505, t) : Mix(408, 572, 416, 526, t);
            Point inner = right ? Mix(525, 584, 523, 549, t) : Mix(445, 590, 441, 560, t);
            Point lowA = right ? Mix(555, 569, 546, 624, t) : Mix(410, 580, 436, 643, t);
            Point lowB = right ? Mix(611, 559, 628, 617, t) : Mix(376, 581, 358, 628, t);
            var opening = new StreamGeometry();
            using (var g = opening.Open())
            {
                g.BeginFigure(tip, true, true);
                g.BezierTo(topA, topB, inner, true, true);
                g.BezierTo(lowA, lowB, tip, true, true);
            }
            var lash = new StreamGeometry();
            using (var g = lash.Open())
            {
                g.BeginFigure(tip + new Vector(right ? 15 : -16, -4), true, true);
                g.LineTo(tip - new Vector(0, 6), true, true);
                g.BezierTo(topA - new Vector(0, 10), topB - new Vector(0, 12), inner, true, true);
                g.BezierTo(topB + new Vector(0, 6), topA + new Vector(0, 8), tip + new Vector(0, 9), true, true);
                g.QuadraticBezierTo(tip, tip + new Vector(right ? 15 : -16, -4), true, true);
            }
            opening.Freeze();
            lash.Freeze();
            return windows[index, n] = new LidShape { Window = opening, Lash = lash };
        }
        static void Lid(DrawingContext d, BitmapSource shut, BitmapSource open, bool right, int n)
        {
            if (n >= Steps)
                return;
            var area = right ? socketR : socketL;
            d.PushClip(area);
            d.DrawImage(shut, Standing);
            if (n <= 0)
            {
                d.Pop();
                return;
            }
            var lid = OpenLid(right, n);
            d.DrawGeometry(Ink.B("FFE8DC"), null, Ink.G(right ?
                "M524,575 Q576,517 647,554 L650,589 621,608 535,611Z" :
                "M334,588 Q390,543 454,582 L445,615 364,620Z"));
            d.PushClip(lid.Window);
            d.DrawImage(open, Standing);
            d.Pop();
            d.DrawGeometry(Ink.B("2B172F"), Ink.P("321B37", 2.3), lid.Lash);
            d.Pop();
        }
        void Lids(DrawingContext d, int left, int right)
        {
            if (left < Steps || right < Steps)
            {
                var normal = Plate("pix-snow", Standing);
                var shut = Plate("pix-snow-squint", Standing);
                var layer = Cell("lids" + left + "/" + right, eyesBox, delegate (DrawingContext p)
                {
                    p.PushTransform(new TranslateTransform(-eyesBox.X, -eyesBox.Y));
                    Lid(p, shut, normal, false, left);
                    Lid(p, shut, normal, true, right);
                    p.Pop();
                });
                d.DrawImage(layer, eyesBox);
            }
        }
        // The right iris already sits a little to the left in the drawing.
        // The same offsets carry through the wipe, the upward look and the smile.
        void QuietGaze(DrawingContext d, BitmapSource plate, double gaze, double y, bool left, bool right)
        {
            double dx = Ink.Clamp(gaze, -1, 1);
            if (left)
                Pupil(d, plate, leftEye, 404, 581, 29, dx * 7, y, 0);
            if (right)
                Pupil(d, plate, rightEye, 568, 563, 34, 4 + dx * 6, y - .5, 0);
        }
        void WetLid(DrawingContext d, bool right, int n, double wet)
        {
            if (n <= 0 || wet <= .002)
                return;
            if (n < Steps)
                d.PushClip(OpenLid(right, n).Window);
            d.PushClip(right ? rightEye : leftEye);
            PaintWater(d, wet * Ink.Smooth(n / 4.2));
            d.Pop();
            if (n < Steps)
                d.Pop();
        }
        void EyeWater(DrawingContext d, int left, int right, double wet)
        {
            if (wet < .002)
                return;
            if (left == Steps && right == Steps)
            {
                Tears(d, wet);
                return;
            }
            WetLid(d, false, left, wet);
            WetLid(d, true, right, wet);
        }
        internal void Glance(DrawingContext d, double first, double second, double gaze, double rest, double wet, double startled = 1, double wide = 0, double sightX = 0, double sightY = 0, double attn = 0)
        {
            int left = (int)Math.Round(Ink.Clamp(first) * Steps), right = (int)Math.Round(Ink.Clamp(second) * Steps);
            var normal = Plate("pix-snow", Standing);
            Lids(d, left, right);
            if (attn > .003 && left == Steps && right == Steps)
            {
                double x, y;
                SightOffset(sightX, sightY, wide, out x, out y);
                double height = -1.5 + 3 * rest;
                Pupil(d, normal, leftEye, 404, 581, 29, Ink.Blend(gaze * 7, x, attn), Ink.Blend(height, y, attn), wide);
                Pupil(d, normal, rightEye, 568, 563, 34, Ink.Blend(4 + gaze * 6, x, attn), Ink.Blend(height - .5, y, attn), wide);
            }
            else
                QuietGaze(d, normal, gaze, -1.5 + 3 * rest, left == Steps, right == Steps);
            EyeWater(d, left, right, wet);
            if (startled < .001)
                return;
            d.PushOpacity(startled);
            d.DrawEllipse(Ink.B("FFE9DE"), null, new Point(491, 649), 19, 14);
            double pout = Ink.Smooth(wet / .75);
            var mouth = new StreamGeometry();
            using (var pen = mouth.Open())
            {
                pen.BeginFigure(Mix(472, 654, 476, 653, pout), false, false);
                pen.QuadraticBezierTo(Mix(476, 643, 480, 649, pout), Mix(484, 648, 485, 648, pout), true, true);
                pen.QuadraticBezierTo(Mix(490, 653, 489, 646, pout), Mix(496, 647, 494, 648, pout), true, true);
                pen.QuadraticBezierTo(Mix(503, 643, 500, 649, pout), Mix(508, 653, 502, 653, pout), true, true);
            }
            d.DrawGeometry(null, Ink.P("AB6770", 6.1), mouth);
            d.Pop();
        }
    }
}
