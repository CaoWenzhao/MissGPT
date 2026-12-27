using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;

namespace Lilac
{
    internal sealed partial class Stage
    {
        readonly WingStroke leftStroke = new WingStroke(), rightStroke = new WingStroke();

        // Outside the shoulder transform the wrist leads and the fingertips
        // lag behind. Keep the outline, ribs and membrane in the same surface.
        sealed class WingStroke
        {
            const int Across = 15, Down = 10;
            static readonly Rect box = new Rect(55, -155, 648, 515);
            readonly PaintedCells wingCells = new PaintedCells(Across, Down);
            readonly Vertex[] grid = new Vertex[(Across + 1) * (Down + 1)];
            WriteableBitmap active, pending;
            int[] pixels;
            SpriteMask source;

            internal void Fit(BitmapSource wing)
            {
                if (source == null || source.Tile != wing)
                {
                    source = new SpriteMask(wing, Sprites.WingBox);
                    int width = (int)Math.Ceiling(1.35 * wing.PixelWidth);
                    int height = (int)Math.Ceiling(1.35 * wing.PixelHeight);
                    if (active != null && active.PixelWidth == width && active.PixelHeight == height) return;
                    pixels = new int[width * height];
                    active = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
                    pending = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
                }
            }

            internal WingFrame Bend(BitmapSource wing, double intensity,
                double wave, double speed, double tuck, double accent, Matrix pose)
            {
                Fit(wing);
                int w = active.PixelWidth, h = active.PixelHeight;
                int sw = wing.PixelWidth, sh = wing.PixelHeight;
                var src = source.Pixels;
                var uv = source.Bounds;
                double sweep = intensity * (.41 * speed - .072 * wave);
                double flex = intensity * (8 * wave + 23 * speed);
                double recovery = intensity * tuck;
                double side = pose.M11 < 0 ? -1 : 1;
                double extent = 0;
                for (int col = 0; col <= Across; col++)
                {
                    double u = col / (double)Across;
                    double x = uv.Left + u * uv.Width;
                    double elbow = Ink.Smooth((x - 140) / 266);
                    double tip = Ink.Smooth((x - 309) / 245);
                    double angle = sweep * tip;
                    double pat = accent * Ink.Smooth((x - 323) / 290);
                    double sn = Math.Sin(angle), cs = Math.Cos(angle);
                    for (int row = 0; row <= Down; row++)
                    {
                        double v = row / (double)Down;
                        double y = uv.Top + v * uv.Height;
                        double sail = Ink.Smooth((y + 40) / 253);
                        // Fan the long bones through the pressure stroke.
                        // On recovery the membrane presents its narrow edge.
                        double chord = (y + 33) * (1 - recovery * (.14 * elbow + .18 * tip));
                        double px = 387 + cs * (x - 387) - sn * chord - .72 * pat
                            - recovery * (19 * elbow + 32 * tip);
                        double py = -33 + sn * (x - 387) + cs * chord + 2.68 * pat
                            - 34 * recovery * elbow * (1 - .69 * tip)
                            + sail * flex * elbow;
                        // At the end of a strong stroke the bent last rib
                        // reaches farther than its flat drawing. Project the
                        // outer grid in its final orientation before fitting.
                        if (x >= 410 && y >= -84 && y <= 269)
                            extent = Math.Max(extent, side * (pose.M11 * px + pose.M21 * py));
                        grid[row * (Across + 1) + col] = new Vertex
                        {
                            X = (px - box.X) * w / box.Width,
                            Y = (py - box.Y) * h / box.Height,
                            U = u * sw, V = v * sh,
                            Shade = .106 * recovery * sail * elbow
                        };
                    }
                }
                Array.Clear(pixels, 0, pixels.Length);
                foreach (int a in wingCells.Visible(grid, src, sw, sh))
                {
                    int b = a + Across + 1;
                    StrandRig.Tri(grid[a], grid[a+1], grid[b], src, pixels, w, h, sw, sh);
                    StrandRig.Tri(grid[b], grid[a+1], grid[b+1], src, pixels, w, h, sw, sh);
                }
                var old = active;
                active = pending;
                pending = old;
                active.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
                var root = pose.Transform(DragonWing.Base);
                extent -= side * (root.X - pose.OffsetX);
                double room = (side > 0 ? W - root.X : root.X) - 14;
                if (extent > room - 20 && extent > 1)
                {
                    double trim = extent > room + 20 ? extent - room :
                        (extent - room + 20) * (extent - room + 20) / 80;
                    double fit = Math.Max(.1, 1 - trim / extent);
                    pose.M11 *= fit;
                    pose.M21 *= fit;
                    pose.OffsetX += root.X - pose.Transform(DragonWing.Base).X;
                }
                // Locate each end on the two triangles of its own grid cell.
                Point Bone(Point joint)
                {
                    double c = (joint.X - uv.Left) * Across / uv.Width;
                    double r = (joint.Y - uv.Top) * Down / uv.Height;
                    int i = (int)c, j = (int)r;
                    double u = c - i, v = r - j;
                    int a = j * (Across + 1) + i;
                    int step = 1;
                    if (u + v > 1)
                    {
                        a += Across + 2;
                        step = -1;
                        u = 1 - u;
                        v = 1 - v;
                    }
                    var p = grid[a];
                    var h1 = grid[a + step];
                    var h2 = grid[a + step * (Across + 1)];
                    double px = p.X + u * (h1.X - p.X) + v * (h2.X - p.X);
                    double py = p.Y + u * (h1.Y - p.Y) + v * (h2.Y - p.Y);
                    return new Point(box.Left + px * box.Width / w, box.Top + py * box.Height / h);
                }
                return new WingFrame(active, box, pose, Bone(DragonWing.Tip),
                    Bone(DragonWing.Knuckle), Bone(DragonWing.Finger));
            }
        }
    }
}
