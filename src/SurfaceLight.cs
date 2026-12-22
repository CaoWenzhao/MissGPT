using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    // The prop has a continuous material in its own (across, length) coordinates.
    // Bake the two rounded halves, central valley and small relief once. Each frame
    // the scan lines follow the actual contact contour, keeping the grain anchored.
    internal sealed partial class Elastic
    {
        const int U = 287, V = 576, RasterW = 320, RasterH = 492, Angles = 26;
        // Publish each finished slice independently. Opening the toy during
        // startup must never block the UI on the remaining lighting samples.
        static readonly int[] atlas = new int[U * V * (Angles + 1)];
        static readonly int[] bakeOrder = { 0, 26, 13, 6, 20, 3, 9, 16, 23, 1, 4, 7, 11, 15, 18, 21, 24, 2, 5, 8, 10, 12, 14, 17, 19, 22, 25 };
        static readonly Lazy<int[]> pigment = new Lazy<int[]>(Shade, true);
        static volatile int published;
        const int Complete = (1 << (Angles + 1)) - 1;
        static int queued;
        WriteableBitmap skin, skinNext;
        int[] colors;
        static double Sq(double x)
        {
            return x * x;
        }
        static double Gaussian(double z)
        {
            return Math.Exp(-z * z);
        }
        static int Rgb(double v)
        {
            return Math.Max(0, Math.Min(255, (int)(v + .5)));
        }
        static double SoftRamp(double value, double start, double stop)
        {
            return Ink.Smooth((value - start) / (stop - start));
        }
        internal static void Warm()
        {
            if (Interlocked.Exchange(ref queued, 1) == 0)
                ThreadPool.QueueUserWorkItem(delegate
                {
                    var unused = pigment.Value;
                });
        }
        static int[] Shade()
        {
            var surface = atlas;
            var grain = new float[U * V];
            var relief = new float[U * V];
            var rng = new Random(38139);
            for (int i = 0; i < 3380; i++)
            {
                double x = rng.NextDouble() * (U - 10) + 5, y = rng.NextDouble() * (V - 10) + 5;
                double r = 1 + rng.NextDouble() * 2.24 + (i % 41 == 0 ? 1.4 : 0);
                double a = (rng.NextDouble() - .54) * 21;
                for (int j = (int)(y - r); j <= (int)(y + r); j++)
                {
                    for (int k = (int)(x - r); k <= (int)(x + r); k++)
                    {
                        double rad = Sq((k - x) / r) + 1.12 * Sq((j - y) / r);
                        if (rad >= 1)
                            continue;
                        double w = Sq(1 - rad);
                        grain[j * U + k] += (float)(a * w);
                        relief[j * U + k] += (float)(w * (2.1 + 4 * rng.NextDouble()) * (.75 * (k - x) - 1.08 * (j - y)));
                    }
                }
            }
            foreach (int slice in bakeOrder)
            {
                double turn = (double)slice / Angles, theta = turn * QuarterTurn;
                double A = Math.Cos(theta), B = Math.Sin(theta), aspect = .553 - .071 * turn;
                double projected = Projection(turn);
                double angleX = A / projected, angleY = B * aspect / projected;
                for (int j = 0; j < V; j++)
                {
                    double t = j / (double)(V - 1);
                    double v = t * 1.09 - .078;
                    double cap = Ink.Clamp((v - .77) / .241);
                    double taper = Math.Sqrt(Math.Max(.04, 1 - cap * cap));
                    double groove = .066 * Math.Sin(4.73 * v) + .012 * Math.Sin(15 * v) + .0024 * Math.Sin(62 * v);
                    double width = .030 + .024 * SoftRamp(v, .07, .41) - .022 * SoftRamp(v, .48, .91);
                    double crease = (1 - SoftRamp(v, .51, .85)) * (.35 + .65 * SoftRamp(v, -.05, .18));
                    double root = 1 - SoftRamp(v, -.055, .24);
                    double tip = SoftRamp(v, .45, .9);
                    double glint = Gaussian((v - .63) / .26) + .6 * Gaussian((v - .155) / .084);
                    for (int i = 0; i < U; i++)
                    {
                        double front = 2.0 * i / (U - 1) - 1;
                        double face = Math.Sqrt(Math.Max(0, 1 - front * front));
                        double x = angleX * front - angleY * face;
                        double upper = angleY * front + angleX * face;
                        double underside = 1 - Ink.Smooth((upper + .30) / .60);
                        double g = (x - groove) / width;
                        double a = Gaussian(g) * crease * (1 - underside);
                        double hollow = Gaussian((x - groove) / .17) * crease * (1 - underside);
                        double height = face * taper;
                        // Normal of a grooved, rounded cross section, with broad fill
                        // and a key light above and just to the right of the camera.
                        double normalX = x * taper - .75 * g * a - .113 * (x - groove) * hollow / .17;
                        double normalZ = upper * taper / (1 - (1 - aspect) * turn);
                        double nx = A * normalX + B * normalZ;
                        double ny = cap * .95 - .23 * root + .079 * Math.Sin(v * 8.1);
                        double nz = Math.Max(.03, A * normalZ - B * normalX);
                        double norm = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz);
                        double key = Ink.Clamp((.46 * nx - .31 * ny + .822 * nz) * norm);
                        double warm = Ink.Clamp((-.65 * nx + .14 * ny + .65 * nz) * norm);
                        double side = SmoothStep(.64, 1, -front);
                        double rise = SmoothStep(.66, .98, front);
                        double grainStrength = .39 + .56 * height;
                        int material = j * U + Desk.Mid((int)((x * .5 + .5) * (U - 1) + .5), 0, U - 1);
                        double detail = (grain[material] + relief[material] + (rng.NextDouble() - .5) * 4.2) * grainStrength * (1 - .43 * underside);
                        double pattern = 2.7 * Math.Sin(x * 13 + v * 18) * Math.Sin(v * 9.1 - x * 16) +
                            1.48 * Math.Sin(v * 68 + x * 12) * Math.Cos(x * 33 + v * 47);
                        double diffuse = .33 * height + .55 * key + .12 * warm;
                        double valley = 32 * a + 13 * hollow;
                        double inner = .69 + .31 * height;
                        double rim = Gaussian((front - .895) / .038) * 14 + Gaussian((front + .925) / .055) * 12;
                        double gl = Gaussian((front - .621 + .31 * turn - .055 * Math.Sin(v * 11)) / .142) * glint;
                        double halo = Gaussian((front + .625) / .207) * Gaussian((v - .77) / .22);
                        double glow = 22 * gl + 15 * halo + rim + 8 * Gaussian((x - groove - .071) / .050) * crease;
                        double ridge = turn * Gaussian((upper - .06) / .094) * 12;
                        double shade = detail + pattern - valley + glow - 26 * side - 13 * rise - 19 * underside + ridge;
                        double red = 189 + 77 * diffuse + 6 * tip - 32 * root + shade * .67;
                        double green = 54 + 58 * diffuse + 22 * tip - 24 * root + shade * inner;
                        double blue = 89 + 44 * diffuse + 19 * tip - 16 * root + shade * .83;
                        surface[(slice * V + j) * U + i] = unchecked((int)0xff000000) | (Rgb(red) << 16) | (Rgb(green) << 8) | Rgb(blue);
                    }
                }
                published = published | (1 << slice);
            }
            return surface;
        }
        static double SmoothStep(double a, double b, double x)
        {
            return Ink.Smooth((x - a) / (b - a));
        }
        void Material(DrawingContext d)
        {
            if (skin == null)
            {
                colors = new int[RasterW * RasterH];
                skin = new WriteableBitmap(RasterW, RasterH, 96, 96, PixelFormats.Pbgra32, null);
                skinNext = new WriteableBitmap(RasterW, RasterH, 96, 96, PixelFormats.Pbgra32, null);
            }
            int ready = published;
            int[] data = atlas;
            double length = Math.Max(8, Tip.Y - Root.Y), min = Root.X, max = Root.X;
            for (int i = 0; i <= Last; i++)
            {
                min = Math.Min(min, left[i].X);
                max = Math.Max(max, right[i].X);
            }
            min -= 7;
            max += 7;
            double dx = (max - min) / RasterW;
            double height = length * 1.10, top = Root.Y - .084 * length;
            if (ready == 0)
            {
                // Only possible on the first few ticks of a cold start.
                d.DrawRectangle(new LinearGradientBrush(Ink.B("C14C6B").Color, Ink.B("FF92A1").Color, 24),
                    null, new Rect(min, top, max - min, height));
                return;
            }
            for (int row = 0; row < RasterH; row++)
            {
                double t = (row + .5) * 1.10 / RasterH - .084;
                double k = Ink.Clamp(t, 0, .99998) * Last;
                int a = (int)k;
                double l = Ink.Blend(left[a].X, left[a + 1].X, k - a), r = Ink.Blend(right[a].X, right[a + 1].X, k - a);
                double broad = Ink.Blend(midline[a], midline[a + 1], k - a);
                double span = Math.Max(4, r - l);
                double core = l + .5 * span + Ink.Clamp((broad - r) * .41, -.145 * span, .145 * span);
                double squish = Ink.Smooth((t - .52) * 2) * Load;
                double shift = .026 * Stroke * squish;
                double factorL = (U * .5 - .5) / Math.Max(1, core - l);
                double factorR = (U * .5 - .5) / Math.Max(1, r - core);
                double roll = Ink.Blend(sideView[a], sideView[a + 1], k - a);
                int slice = Desk.Mid((int)(roll * Angles), 0, Angles - 1);
                int above = slice + 1;
                if (ready != Complete)
                {
                    while (slice > 0 && (ready & (1 << slice)) == 0)
                        slice--;
                    while (above < Angles && (ready & (1 << above)) == 0)
                        above++;
                    if ((ready & (1 << above)) == 0)
                        above = slice;
                }
                int stride = (above - slice) * V * U;
                int fraction = stride == 0 ? 0 : Desk.Mid((int)((roll * Angles - slice) * 256 / (above - slice)), 0, 256);
                int offset = (slice * V + Desk.Mid((int)((t + .078) * (V - 1) / 1.09), 0, V - 1)) * U;
                int begin = Desk.Mid((int)((l - min) / dx) - 10, 0, RasterW - 1);
                int end = Desk.Mid((int)((r - min) / dx) + 10, begin, RasterW - 1);
                // Sampling the whole strip also fills the small overhangs of the
                // quadratic silhouette. The outline clip supplies antialiasing.
                int b = row * RasterW;
                int c0 = StrandRig.Mix(data[offset], data[offset + stride], fraction);
                int c1 = StrandRig.Mix(data[offset + U - 1], data[offset + stride + U - 1], fraction);
                for (int j = 0; j < begin; j++)
                    colors[b + j] = c0;
                double at = min + (begin + .5) * dx - core;
                for (int j = begin; j <= end; j++, at += dx)
                {
                    // Subpixel travel should not snap the groove or highlights
                    // to another sample column each time the outer edge moves.
                    double u = (U - 1) * .5 + U * shift + at * (at < 0 ? factorL : factorR);
                    if (u <= 0)
                    {
                        colors[b + j] = c0;
                        continue;
                    }
                    if (u >= U - 1)
                    {
                        colors[b + j] = c1;
                        continue;
                    }
                    int column = (int)u, texel = offset + column, amount = (int)((u - column) * 256 + .5);
                    int shade = StrandRig.Mix(data[texel], data[texel + 1], amount);
                    if (fraction > 0)
                    {
                        texel += stride;
                        shade = StrandRig.Mix(shade, StrandRig.Mix(data[texel], data[texel + 1], amount), fraction);
                    }
                    colors[b + j] = shade;
                }
                for (int j = end + 1; j < RasterW; j++)
                    colors[b + j] = c1;
            }
            var prev = skin;
            skin = skinNext;
            skinNext = prev;
            skin.WritePixels(new Int32Rect(0, 0, RasterW, RasterH), colors, RasterW * 4, 0);
            d.DrawImage(skin, new Rect(min, top, max - min, height));
        }
    }
}
