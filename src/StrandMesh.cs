using System;
using System.Windows;
using System.Runtime.CompilerServices;
using System.Windows.Media;
namespace Lilac
{
    // An orthographic strip mesh for the outer locks. The length of a hair section
    // is retained in 3D. Turning away from the viewer foreshortens its projected
    // span, with a softer counter-rotation at the tip. All other texels are copied
    // exactly, including the eye area, cuffs, feet and the fine outline of the hem.
    internal sealed partial class StrandRig
    {
        const int Cols = 11, Rows = 5;
        internal struct Vertex
        {
            internal double X, Y, U, V, Shade;
        }
        readonly Vertex[] mesh = new Vertex[Cols * ((N + 1) * Rows + 1)];
        SpriteMask source, moving;
        internal SpriteMask Surface(SpriteMask tile)
        {
            if (pins == null || weight < .007)
                return tile;
            if (source != tile)
            {
                source = tile;
                if (moving == null || moving.Tile.PixelWidth != tile.Tile.PixelWidth || moving.Tile.PixelHeight != tile.Tile.PixelHeight ||
                    moving.Bounds != tile.Bounds)
                    moving = new SpriteMask(tile);
                dirty = true;
            }
            if (dirty)
            {
                Project(tile.Tile.PixelWidth / tile.Bounds.Width, tile.Tile.PixelHeight / tile.Bounds.Height);
                Raster(tile.Tile.PixelWidth, tile.Tile.PixelHeight);
                dirty = false;
            }
            return moving;
        }
        void Project(double fx, double fy)
        {
            for (int row = 0; row <= (N + 1) * Rows; row++)
            {
                int a = Math.Min(N, row / Rows), b = a + 1;
                double t = (row - a * Rows) / (double)Rows;
                double f = Ink.Smooth(t);
                double y = Ink.Blend(pins[a].Y, pins[b].Y, t);
                double root = Ink.Blend(pins[a].Root, pins[b].Root, t);
                double end = Ink.Blend(pins[a].End, pins[b].End, t);
                double force = Ink.Blend(pressure[a] * pins[a].Strength, pressure[b] * pins[b].Strength, f);
                double pull = Ink.Blend(drag[a] * pins[a].Strength, drag[b] * pins[b].Strength, f);
                double span = Math.Max(20, root - end);
                // Four articulated groups. The inner one stays aligned with the
                // scalp. The two middle ones turn back, then the curl flares.
                double x = root, v = y, u = root;
                double rest = .42, restCos = Math.Cos(rest);
                for (int c = 0; c < Cols; c++)
                {
                    double alpha = c <= 1 ? .26 : c < 4 ? .72 : c < 8 ? .805 : c == 8 ? .60 : .36;
                    double yaw = Ink.Clamp(rest + alpha * force, .08, 1.285);
                    double pitch = (.205 * pull + .043 * force) * (c <= 1 ? .22 : c < 5 ? .83 : 1.05);
                    double radius = span / 9.0;
                    if (c > 0)
                    {
                        double prev = u;
                        u = c == Cols - 1 ? -3 : root - radius * c;
                        double length = (prev - u) / restCos;
                        if (c == Cols - 1)
                        {
                            x -= prev - u;
                        }
                        else
                        {
                            x -= length * Math.Cos(yaw) * Math.Cos(pitch);
                            v += length * Math.Sin(pitch);
                        }
                    }
                    double glow = (Math.Sin(yaw) - Math.Sin(rest)) * Math.Sin(Math.Min(9, c) * Math.PI / 10);
                    var p = new Vertex { U = u * fx, V = y * fy, X = x * fx, Y = v * fy, Shade = c == 0 ? 0 : glow };
                    mesh[row * Cols + c] = p;
                }
            }
        }
        void Raster(int w, int h)
        {
            int[] dest = moving.Pixels, src = source.Pixels;
            Array.Copy(src, dest, src.Length);
            // Empty only the old side of the guide. Each row runs from the pinned
            // scalp past the free ends, so the rigid unpainted side stays intact.
            for (int j = 0; j < (N + 1) * Rows; j++)
            {
                var a = mesh[j * Cols];
                var b = mesh[(j + 1) * Cols];
                for (int y = (int)Math.Ceiling(a.Y - .5); y < b.Y - .5 && y < h; y++)
                {
                    double r = Ink.Blend(a.X, b.X, (y + .5 - a.Y) / (b.Y - a.Y));
                    Array.Clear(dest, y * w, Math.Min(w, (int)Math.Ceiling(r - .5)));
                }
            }
            for (int row = 0; row < (N + 1) * Rows; row++)
            {
                int k = row * Cols;
                for (int c = 0; c < Cols - 1; c++, k++)
                {
                    Tri(mesh[k], mesh[k + 1], mesh[k + Cols], src, dest, w, h);
                    Tri(mesh[k + Cols], mesh[k + 1], mesh[k + Cols + 1], src, dest, w, h);
                }
            }
            moving.Changed();
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Texel(int[] data, int w, int h, int x, int y)
        {
            return x < 0 || y < 0 || x >= w || y >= h ? 0 : data[y * w + x];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Mix(int a, int b, int k)
        {
            unchecked
            {
                const int mask = 0x00ff00ff;
                int j = 256 - k;
                int lo = (((a & mask) * j + (b & mask) * k) >> 8) & mask;
                int hi = (((a >> 8) & mask) * j + ((b >> 8) & mask) * k) & ~255;
                return lo | (hi & ~mask);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Sample(int[] data, int w, int h, double u, double v, double shade)
        {
            // Mesh UVs can extend just past an edge, including into the
            // negative half-texel. Round down in both quadrants.
            int x = (int)u, y = (int)v;
            if (u < x)
                x--;
            if (v < y)
                y--;
            int lt, rt, lb, rb;
            if ((uint)x < (uint)(w - 1) && (uint)y < (uint)(h - 1))
            {
                int start = y * w + x;
                lt = data[start];
                rt = data[start + 1];
                lb = data[start + w];
                rb = data[start + w + 1];
            }
            else
            {
                lt = Texel(data, w, h, x, y);
                rt = Texel(data, w, h, x + 1, y);
                lb = Texel(data, w, h, x, y + 1);
                rb = Texel(data, w, h, x + 1, y + 1);
            }
            int p = lt;
            if ((lt ^ rt | lb ^ rb | lt ^ lb) != 0)
            {
                int k = (int)((u - x) * 256 + .5), q = (int)((v - y) * 256 + .5);
                p = Mix(Mix(lt, rt, k), Mix(lb, rb, k), q);
            }
            if (shade < .035 || p == 0)
                return p;
            return ShadePixel(p, shade);
        }
        static int ShadePixel(int p, double shade)
        {
            int alpha = (int)((uint)p >> 24);
            int d = (int)(shade * alpha * .091);
            return (p & unchecked((int)0xff000000)) | (Math.Max(0, ((p >> 16) & 255) - d) << 16) |
                (Math.Max(0, ((p >> 8) & 255) - d - d / 4) << 8) | Math.Max(0, (p & 255) - d / 3);
        }
        internal static void Tri(Vertex a, Vertex b, Vertex c, int[] src, int[] dst, int w, int h, int sourceW = 0, int sourceH = 0, double coverage = 0)
        {
            bool over = sourceW > 0;
            if (!over)
            {
                sourceW = w;
                sourceH = h;
            }
            double x1 = b.X - a.X, x2 = c.X - a.X, y1 = b.Y - a.Y, y2 = c.Y - a.Y;
            double det = x1 * y2 - y1 * x2;
            if (Math.Abs(det) < .0001)
                return;
            int l = Math.Max(0, (int)Math.Ceiling(Math.Min(a.X, Math.Min(b.X, c.X)) - .50001));
            int r = Math.Min(w - 1, (int)Math.Floor(Math.Max(a.X, Math.Max(b.X, c.X)) - .49999));
            int top = Math.Max(0, (int)Math.Ceiling(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - .50001));
            int bottom = Math.Min(h - 1, (int)Math.Floor(Math.Max(a.Y, Math.Max(b.Y, c.Y)) - .49999));
            double du = y2 / det, dv = -y1 / det;
            // Thin chains and pleats can be vertically foreshortened to less
            // than a screen texel. Integrate the projected pixel footprint,
            // with bounded support even when a triangle turns edge-on.
            double u1 = 0, v1 = 0, u2 = 0, v2 = 0;
            bool filtered = false;
            if (coverage > .001)
            {
                double ux = (b.U - a.U) * du + (c.U - a.U) * dv, uy = ((c.U - a.U) * x1 - (b.U - a.U) * x2) / det;
                double vx = (b.V - a.V) * du + (c.V - a.V) * dv, vy = ((c.V - a.V) * x1 - (b.V - a.V) * x2) / det;
                double span = Math.Max(ux * ux + vx * vx, uy * uy + vy * vy);
                double tap = coverage * Ink.Smooth((span - 1) / 2.2);
                filtered = tap > .001;
                u1 = Ink.Clamp((ux + uy) * tap, -1.1, 1.1);
                v1 = Ink.Clamp((vx + vy) * tap, -1.1, 1.1);
                u2 = Ink.Clamp((ux - uy) * tap, -1.1, 1.1);
                v2 = Ink.Clamp((vx - vy) * tap, -1.1, 1.1);
            }
            for (int y = top; y <= bottom; y++)
            {
                double i = ((l + .5 - a.X) * y2 - (y + .5 - a.Y) * x2) / det;
                double j = ((y + .5 - a.Y) * x1 - (l + .5 - a.X) * y1) / det;
                for (int x = l; x <= r; x++, i += du, j += dv)
                {
                    if (i < -.000001 || j < -.000001 || i + j > 1.000001)
                        continue;
                    double f = 1 - i - j;
                    double u = a.U * f + b.U * i + c.U * j - .5;
                    double v = a.V * f + b.V * i + c.V * j - .5;
                    double shade = a.Shade * f + b.Shade * i + c.Shade * j;
                    int color;
                    if (filtered)
                    {
                        int p1 = Mix(Sample(src, sourceW, sourceH, u + u1, v + v1, 0), Sample(src, sourceW, sourceH, u - u1, v - v1, 0), 128);
                        int p2 = Mix(Sample(src, sourceW, sourceH, u + u2, v + v2, 0), Sample(src, sourceW, sourceH, u - u2, v - v2, 0), 128);
                        color = Mix(p1, p2, 128);
                        if (shade >= .035 && color != 0)
                            color = ShadePixel(color, shade);
                    }
                    else
                        color = Sample(src, sourceW, sourceH, u, v, shade);
                    if (!over || (uint)color >= 0x18000000)
                        dst[y * w + x] = color;
                }
            }
        }
    }
}
