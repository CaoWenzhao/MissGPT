using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // The stocking, strap and sole are painted on one unbroken strip.
        // Its local origin is at the centre of the sole in the standing cel.
        internal static readonly Rect BootUV = new Rect(-84, -336, 168, 364);
        const int SlipperViews = 5;
        internal const int LastSlipper = SlipperViews - 1;
        readonly SpriteMask[] slippers = new SpriteMask[SlipperViews];
        internal SpriteMask AirShoe(int view)
        {
            BitmapSource tile = Cell("snow/slipper" + view, BootUV, d => PaintSlipper(d, view / (double)LastSlipper));
            if (slippers[view] == null || slippers[view].Tile != tile)
                slippers[view] = new SpriteMask(tile, BootUV);
            return slippers[view];
        }

        // A rounded toe, raised heel, satin strap and a little diamond.
        // These are actual changes of outline in profile, not a rotated
        // front-view shoe. All five views share the same cuff registration.
        static void PaintSlipper(DrawingContext d, double profile)
        {
            Point Mark(double x, double y, double u, double v) =>
                new Point(Ink.Blend(x, u, profile), Ink.Blend(y, v, profile));
            Geometry Shape(Point start, params Point[] control)
            {
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(start, true, true);
                    for (int i = 0; i < control.Length; i += 2)
                        ctx.QuadraticBezierTo(control[i], control[i + 1], true, true);
                }
                return g;
            }
            d.PushTransform(new TranslateTransform(-BootUV.X, -BootUV.Y));
            var shade = new LinearGradientBrush(Ink.B("DDCEE9").Color, Ink.B("CDBCDC").Color, 0);
            shade.GradientStops.Add(new GradientStop(Ink.B("FFFBFF").Color, .51));
            var toe = new LinearGradientBrush(Ink.B("EFE7F3").Color, Ink.B("DBCDE8").Color, 86);
            toe.GradientStops.Add(new GradientStop(Ink.B("FFFCFF").Color, .42));
            var ink = Ink.P("503B67", 10.4);
            d.DrawGeometry(Ink.B("F6CBC4"), ink, Ink.G("M-43,-350 H43 L37,-159 H-37Z"));
            d.DrawGeometry(shade, ink, Ink.G("M-42,-207 Q-1,-194 42,-207 L36,-119 Q34,-96 43,-73 L-43,-73 Q-35,-99 -37,-118Z"));
            d.DrawGeometry(Ink.B("FBF6FF"), Ink.P("9C82B6", 5),
                Ink.G("M-41,-204 Q0,-191 41,-204 L40,-186 Q0,-174 -40,-186Z"));
            d.DrawGeometry(Ink.B("C1A9D6"), ink, Shape(Mark(-52,-45,-47,-65),
                Mark(-57,-8,-53,-28), Mark(-41,-4,-38,-25),
                Mark(0,5,-7,-15), Mark(39,-4,20,-6),
                Mark(56,-7,71,8), Mark(54,-41,75,-29),
                Mark(11,-83,46,-77), Mark(-52,-45,-47,-65)));
            d.DrawGeometry(toe, ink, Shape(Mark(-39,-96,-40,-103),
                Mark(-10,-108,-15,-75), Mark(38,-96,34,-98),
                Mark(53,-82,43,-75), Mark(55,-42,62,-67),
                Mark(58,-13,86,-43), Mark(4,-14,70,-23),
                Mark(-56,-11,57,-11), Mark(-55,-42,-30,-40),
                Mark(-52,-72,-61,-49), Mark(-39,-96,-40,-103)));
            d.DrawGeometry(Ink.B("FFF8FF"), Ink.P("775A96", 7),
                Shape(Mark(-48,-79,-37,-94), Mark(-6,-107,-18,-103), Mark(46,-80,28,-100),
                    Mark(50,-73,34,-98), Mark(52,-62,36,-83),
                    Mark(0,-85,-9,-85), Mark(-52,-62,-41,-77),
                    Mark(-51,-70,-43,-84), Mark(-48,-79,-37,-94)));
            Point gem = Mark(0,-82,-28,-85);
            d.PushTransform(new TranslateTransform(gem.X, gem.Y));
            d.DrawGeometry(Ink.B("FAF6FF"), Ink.P("8A6DA5", 5.3), Ink.G("M-12,0 L0,-12 12,0 0,12Z"));
            d.Pop();
            d.DrawEllipse(Ink.B("FFFFFFFF"), null, Mark(-18,-43,37,-47), 16, 8);
            d.Pop();
        }
    }
    internal sealed partial class Puppet
    {
        readonly Slipper shoeL = new Slipper(), shoeR = new Slipper();

        // Separate bends at the knee, instep and toes. The bands on the
        // stocking follow the calf. The strap and sole turn around the ankle.
        sealed class Slipper
        {
            const int Cols = 6, Rows = 32;
            readonly Vertex[] grid = new Vertex[(Cols + 1) * (Rows + 1)];
            WriteableBitmap frame, next;
            int[] pixels;
            int[] match;
            SpriteMask source;
            int[] blended;

            Rect local;
            // Copy the planted shoe at its exact native texel positions.
            // Only the calf and toe change shape within this grid. The rigid
            // ankle rotation happens once, at composition time, on both sides
            // of touchdown. This avoids a soft frame followed by a crisp one.
            internal void Fit(Sprites sprite, bool right)
            {
                var flight = sprite.AirShoe(0);
                if (source == flight) return;
                source = flight;
                var standing = sprite.RigidPart(right ? 4 : 3);
                double center = ShoeCentre(right);
                int sw = standing.Tile.PixelWidth, sh = standing.Tile.PixelHeight;
                double dx = Sprites.Width / sw, dy = Sprites.Height / sh;
                int x = (int)Math.Floor((center - 320) / dx);
                int y = (int)Math.Floor((1439 - 376) / dy);
                int w = (int)Math.Ceiling(640 / dx);
                int h = (int)Math.Ceiling(535 / dy);
                local = new Rect(dx * x - center, dy * y - 1439, w * dx, h * dy);
                match = new int[w * h];
                for (int j = 0; j < h && j + y < sh; ++j)
                    Array.Copy(standing.Pixels, (j + y) * sw + x, match, j * w, w);
                blended = new int[flight.Pixels.Length];
                pixels = new int[w * h];
                frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                next = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
            }

            internal void Draw(DrawingContext d, Puppet rig, bool right, Point sole, double roll)
            {
                var air = rig.p.Air;
                var sprite = rig.sprites;
                Fit(sprite, right);
                double s = right ? 1 : -1;
                double a = air.Feet;
                double speed = air.Trail;
                double front = E(s * speed);
                double back = E(-s * speed);
                double yaw = a * (.86 * speed + .14 * air.Bank);
                double size = rig.unit * (1 - a * (.017 + .026 * front));
                double point = (roll + a * s * (4 - 6 * back + 7 * front)) * Math.PI / 180;
                double sn = Math.Sin(point), cs = Math.Cos(point);
                var ankle = new Point(sole.X + size * (50 - 19 * a) * sn,
                    sole.Y - size * (87 - 10 * a * back - 50 * (1 - cs) * (1 - a)));
                Point pin = right ? rig.kneeR : rig.kneeL;
                Vector calf = ankle - pin;
                double bend = Math.Atan2(-calf.X, Math.Max(52, calf.Y));
                bend = L(point, Ink.Clamp(bend, -1.18, 1.18), E(a));
                double depth = (.012 + .14 * front) * a;

                // One local pixel grid per ankle. No axis-aligned crop at
                // the cuff when the heels draw up behind the skirt.
                int w = frame.PixelWidth, h = frame.PixelHeight;
                Array.Clear(pixels, 0, pixels.Length);
                int sw = source.Tile.PixelWidth, sh = source.Tile.PixelHeight;
                double view = Ink.Clamp(Math.Abs(yaw)) * Sprites.LastSlipper;
                int near = (int)view;
                int[] src = sprite.AirShoe(near).Pixels;
                double flip = yaw < 0 ? -1 : 1;
                if (near < Sprites.LastSlipper)
                {
                    int shade = (int)Math.Round((view - near) * 256);
                    int[] far = sprite.AirShoe(Math.Min(near + 1, Sprites.LastSlipper)).Pixels;
                    for (int i = 0; i < src.Length; i++)
                    {
                        int col = i % sw;
                        int j = flip < 0 ? i - col + sw - 1 - col : i;
                        blended[i] = StrandRig.Mix(src[near == 0 ? i : j], far[j], shade);
                    }
                    src = blended;
                    flip = 1;
                }
                Rect uv = source.Bounds;
                for (int row = 0; row <= Rows; row++)
                {
                    double t = row / (double)Rows;
                    double v = uv.Top + t * uv.Height;
                    double l = v + 87;
                    double joint = E((l + 49) / 71);
                    double twist = (bend - point) * (1 - joint);
                    double si = Math.Sin(twist), co = Math.Cos(twist);
                    double length = l * (1 - .144 * front * a);
                    double x = -si * length, y = co * length;
                    for (int c = 0; c <= Cols; c++)
                    {
                        double u = c / (double)Cols;
                        double dx = (uv.X + u * uv.Width);
                        double px = x + co * dx;
                        double py = y + si * dx;
                        grid[row * (Cols + 1) + c] = new Vertex
                        {
                            X = (px - local.X) * w / local.Width,
                            Y = (py - 87 - local.Y) * h / local.Height,
                            U = (flip < 0 ? 1 - u : u) * sw, V = t * sh,
                            Shade = depth + .16 * a * (1 - E((v + 210) / 106))
                        };
                    }
                }
                for (int j = 0; j < Rows; j++)
                    for (int i = 0; i < Cols; i++)
                    {
                        int k = j * (Cols + 1) + i, b = k + Cols + 1;
                        StrandRig.Tri(grid[k], grid[k + 1], grid[b], src, pixels, w, h, sw, sh);
                        StrandRig.Tri(grid[b], grid[k + 1], grid[b + 1], src, pixels, w, h, sw, sh);
                    }
                if (a < .72)
                {
                    int fade = (int)Math.Round(256 * E(a / .72));
                    for (int i = 0; i < pixels.Length; ++i)
                        pixels[i] = StrandRig.Mix(match[i], pixels[i], fade);
                }
                var temp = next;
                next = frame;
                frame = temp;
                frame.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
                var m = new Matrix(size * cs, size * sn, -size * sn, size * cs,
                    ankle.X - 87 * size * sn, ankle.Y + 87 * size * cs);
                d.PushTransform(new MatrixTransform(m));
                d.DrawImage(frame, local);
                d.Pop();
            }
        }
    }
}
