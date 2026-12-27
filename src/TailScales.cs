using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac
{
    // Unrolled dorsal ridge, overlapping scales and the pale belly. This
    // small, immutable texture is shared across both corners and all poses.
    internal static class TailScales
    {
        const double Length = 1100;
        internal static readonly Rect UV = new Rect(-8, -184, 1116, 320);
        internal static readonly SpriteMask Skin = new SpriteMask(Paint(), UV);
        // Integrate the fine scale pattern once for each output density.
        // Premultiplied colors and the contour get the same two small taps.
        static readonly int[] soft = Filter(31), crisp = Filter(12);
        internal static int[] Pattern(int level) => level == 1 ? soft : crisp;
        static int[] Filter(int amount)
        {
            int w = Skin.Tile.PixelWidth, h = Skin.Tile.PixelHeight;
            int[] result = new int[w * h], temp = new int[w * h];
            const int pair = 0x00ff00ff;
            int Neighbours(int a, int b, int c)
            {
                unchecked
                {
                    int center = 256 - amount * 2;
                    return (((a & pair) + (c & pair)) * amount + (b & pair) * center + 0x800080) >> 8 & pair;
                }
            }
            int Blur(int a, int b, int c) => Neighbours(a, b, c) | (Neighbours(a >> 8, b >> 8, c >> 8) << 8);
            var src = Skin.Pixels;
            for (int j = 0; j < h; j++)
                for (int i = j * w; i < (j + 1) * w; i++)
                    temp[i] = Blur(i == j * w ? 0 : src[i-1], src[i], i + 1 == (j + 1) * w ? 0 : src[i+1]);
            for (int i = w; i < src.Length - w; i++)
                result[i] = Blur(temp[i-w], temp[i], temp[i+w]);
            return result;
        }

        internal static double Radius(double t) =>
            71 * Math.Pow(1 - Ink.Clamp(t), .762) * (1 + .094 * Math.Sin(Math.PI * t));

        static Point At(double u, double across, double dy = 0) =>
            new Point(u * Length, Radius(u) * across + dy);

        static BitmapSource Paint()
        {
            const int w = 336, h = 96;
            return Ink.Render(w, h, d =>
            {
                d.PushTransform(new ScaleTransform(w / UV.Width, h / UV.Height));
                d.PushTransform(new TranslateTransform(-UV.X, -UV.Y));
                var edge = Outline();
                var skin = new LinearGradientBrush(Ink.B("C9B5E7").Color, Ink.B("BCA6DE").Color, 90);
                skin.GradientStops.Add(new GradientStop(Ink.B("FBF5FF").Color, .24));
                skin.GradientStops.Add(new GradientStop(Ink.B("F3ECFF").Color, .45));
                skin.GradientStops.Add(new GradientStop(Ink.B("D2C0EB").Color, .67));
                d.DrawGeometry(skin, null, edge);
                d.PushClip(edge);
                // The light is a band around the tube, narrowing as the
                // tail tapers. A cool reflected rim separates it from the hem.
                Band(d, .34, 1.16, "C49178BA");
                Band(d, .47, .91, "76CDBAEB");
                Band(d, .695, .91, "90F3ECFF");
                Band(d, -.83, -.57, "6DE6D7F2");
                Band(d, -.64, -.11, "90FFF6FD");
                Scales(d);
                Band(d, -.94, -.82, "E8FFFCFF");
                Band(d, -.54, -.22, "51FFFFFF");
                Band(d, -.16, .03, "27FFFFFF");
                d.Pop();
                var outline = new Pen(Ink.B("503765"), 9.8) { LineJoin = PenLineJoin.Round };
                d.DrawGeometry(null, outline, edge);
                d.Pop();
                d.Pop();
            });
        }

        static Geometry Outline()
        {
            var shell = new StreamGeometry();
            using (var g = shell.Open())
            {
                g.BeginFigure(At(0, -1), true, true);
                // Short, swept-back scutes, tapering to an uninterrupted tip.
                foreach (double u in new[] { .206, .338, .462, .581, .686 })
                {
                    double h = 39 - 26 * u;
                    g.LineTo(At(u, -1), true, false);
                    g.BezierTo(At(u + .034, -1, -h * .08), At(u + .048, -1, -h * .83),
                        At(u + .081, -1, -h), true, false);
                    g.QuadraticBezierTo(At(u + .054, -1, -h * .24),
                        At(u + .078, -1, 0), true, false);
                }
                for (int j = 39; j <= 50; ++j)
                    g.LineTo(At(j * .02, -1), true, true);
                for (int j = 49; j >= 0; --j)
                    g.LineTo(At(j * .02, 1), true, true);
            }
            shell.Freeze();
            return shell;
        }

        static void Band(DrawingContext d, double a, double b, string color)
        {
            var strip = new StreamGeometry();
            using (var g = strip.Open())
            {
                g.BeginFigure(At(0, a), true, true);
                for (int j = 1; j <= 40; j++) g.LineTo(At(j / 40.0, a), true, true);
                for (int j = 40; j >= 0; j--) g.LineTo(At(j / 40.0, b), true, true);
            }
            d.DrawGeometry(Ink.B(color), null, strip);
        }

        static void Scales(DrawingContext d)
        {
            // Offset the tips of overlapping plates. Fewer and smaller
            // marks toward the end keep the little curl legible at 20%.
            var shade = new Pen(Ink.B("A37B61AA"), 5.1) { LineJoin = PenLineJoin.Round };
            var frost = new Pen(Ink.B("C8FFFCFF"), 4.8);
            var tint = Ink.B("519579C0");
            var pearl = Ink.B("ADFFFFFF");
            double u = .193;
            for (int plate = 0; u < .883; ++plate)
            {
                double width = .154 - .075 * u;
                for (int row = -1; row <= 1; ++row)
                {
                    double y = row * .52 - .12;
                    double x = u + (row & 1) * width * .49;
                    if (x > .832) continue;
                    Point P(double a, double b) => At(x + width * a, y + b);
                    // Round at the leading edge, with a small point at
                    // the overlap. Use the crease as the plate's shadow.
                    var bevel = new StreamGeometry();
                    using (var g = bevel.Open())
                    {
                        g.BeginFigure(P(-.03, -.48), true, true);
                        g.QuadraticBezierTo(P(.40, -.34), P(.57, .078), true, true);
                        g.QuadraticBezierTo(P(.41, .438), P(-.025, .55), true, true);
                        g.QuadraticBezierTo(P(.22, .385), P(.348, .065), true, true);
                        g.QuadraticBezierTo(P(.197, -.266), P(-.03, -.48), true, true);
                    }
                    d.DrawGeometry(tint, null, bevel);
                    var seam = new StreamGeometry();
                    using (var g = seam.Open())
                    {
                        g.BeginFigure(P(.535, .036), false, false);
                        g.QuadraticBezierTo(P(.385, .40), P(.01, .51), true, true);
                    }
                    d.DrawGeometry(null, shade, seam);
                    if ((plate + row) % 3 != 1)
                        d.DrawLine(frost, P(.10, -.34), P(.343, -.08));
                    if (row != 1 && (plate + 2 * row) % 4 == 0)
                    {
                        var facet = new StreamGeometry();
                        using (var g = facet.Open())
                        {
                            g.BeginFigure(P(.05, -.34), true, true);
                            g.LineTo(P(.30, -.02), true, false);
                            g.LineTo(P(.098, .236), true, false);
                            g.LineTo(P(-.188, -.03), true, false);
                        }
                        d.DrawGeometry(pearl, null, facet);
                    }
                }
                u += width;
            }
        }
    }
}
