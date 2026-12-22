using System;
using System.Windows;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // Constrain the long hair at the nape in skull coordinates. The ends
        // lag the shoulders, clear the edge and pool just above the floor.
        const int HairCols = 14, HairRows = 23;
        readonly Vertex[] strands = new Vertex[(HairCols + 1) * (HairRows + 1)];
        WriteableBitmap rearImage, rearNext;
        Task rasterHair;
        int[] rearPixels;
        void DrawRear(DrawingContext d)
        {
            SpriteMask texture = sprites.RigidPart(2);
            int w = cfg.Pixels == 1 ? 229 : 297, h = cfg.Pixels == 1 ? 218 : 280;
            rearW = w;
            rearH = h;
            int sw = texture.Tile.PixelWidth, sh = texture.Tile.PixelHeight;
            if (rearImage == null || rearImage.PixelWidth != w)
            {
                rearImage = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                rearNext = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                rearPixels = new int[w * h];
            }
            Array.Clear(rearPixels, 0, rearPixels.Length);
            double bx = rootX - 741, by = rootY - 235;
            var box = rearBox = new Rect(bx, by, 1363, 1137);
            // The tips finish their fall after the last foot lands. The hair
            // at the temple and the locks against the wall stay constrained.
            double freeEnds = (1 - fold) * wall;
            double left = L(rootX - 404 + trail * .64, Stage.W - 854, wall) + 118 * fold +
                (26 + trail * .44 - 6 * p.Compression) * freeEnds;
            double right = L(rootX + 480 + trail * .61, Stage.W + 35 - 26 * fold, wall);
            double lag = Ink.Clamp(sway * .4 + spin * 1.8, -39, 33);
            double drape = floor - 80 + 48 * fold + 6 * freeEnds * p.Compression;
            for (int row = 0; row <= HairRows; row++)
            {
                double t = (double)row / HairRows;
                // The source is transparent above the temple.
                double v = 342 + t * (1495 - 342);
                double attach = E((v - 560) / 434);
                double gravity = E((v - 645) / 657);
                double fall = (v - 570) / 789;
                double rotation = lag * Arch((v - 563) / 892);
                for (int k = 0; k <= HairCols; k++)
                {
                    double u = k / (double)HairCols;
                    double side = u * 2 - 1;
                    double origin = 1052 * u;
                    Point at = skull.Transform(P(5 + 1050 * u, v - 5));
                    double hairline = L(left, right, (origin - 48) / 950);
                    double layer = (.32 + .68 * Math.Abs(side)) * Arch((v - 548) / 806);
                    double motion = (trail * .24 + lag) * layer;
                    double pointY = L(rootY, drape, fall) + Math.Sin(u * 18.5) * .085 * motion;
                    // Bend the individual outer tresses along the direction of
                    // contact, whilst their roots and tips take different paths.
                    double influence = E((.46 - u) / .38) * E((v - 570) / 355);
                    double r = Ink.Clamp((v - 720) / 194, 0, 2.999);
                    int low = 3 + (int)r;
                    double pressure = L(hair.Fold(low), hair.Fold(low + 1), r - (int)r);
                    double drag = L(hair.Drawn(low), hair.Drawn(low + 1), r - (int)r);
                    double x = L(at.X, hairline, attach) + rotation * .43 + motion * (1 - .84 * wall);
                    double y = L(at.Y, pointY, gravity);
                    x += pressure * influence * (53 - 40 * wall);
                    y += drag * influence * 31;
                    double volume = layer * Math.Cos(6 * Math.PI * u);
                    x += volume * spin * 1.3;
                    if (p.Bind > 0)
                    {
                        var atRest = p.NormalLocks.Transform(P(5 + 1050 * u, v - 5));
                        x = L(x, atRest.X, p.Bind);
                        y = L(y, atRest.Y, p.Bind);
                    }
                    y = Math.Min(floor - 1, y);
                    strands[row * (HairCols + 1) + k] = new Vertex
                    {
                        X = (x - bx) * w / box.Width,
                        Y = (y - by) * h / box.Height,
                        U = u * sw,
                        V = v * sh / 1495,
                        Shade = .18 * influence * Math.Abs(pressure) + .013 * volume
                    };
                }
            }
            // Only the private integer buffers and completed mesh cross threads.
            // The WPF image stays on the dispatcher and is ready before commit.
            int[] src = texture.Pixels;
            if (Environment.ProcessorCount >= 4)
                rasterHair = Task.Run(delegate
                {
                    RasterHair(src, w, h, sw, sh);
                });
            else
                RasterHair(src, w, h, sw, sh);
            var prev = rearImage;
            rearImage = rearNext;
            rearNext = prev;
            d.DrawImage(rearImage, box);
        }
        void RasterHair(int[] src, int w, int h, int sw, int sh)
        {
            int stride = HairCols + 1;
            for (int row = 0; row < HairRows; row++)
                for (int i = 0; i < HairCols; i++)
                {
                    int a = row * stride + i, b = a + stride;
                    StrandRig.Tri(strands[a], strands[a + 1], strands[b], src, rearPixels, w, h, sw, sh);
                    StrandRig.Tri(strands[b], strands[a + 1], strands[b + 1], src, rearPixels, w, h, sw, sh);
                }
        }
        void FinishHair()
        {
            if (rasterHair != null)
            {
                rasterHair.GetAwaiter().GetResult();
                rasterHair = null;
            }
            int w = rearW, h = rearH;
            rearImage.WritePixels(new Int32Rect(0, 0, w, h), rearPixels, w * 4, 0);
        }
    }
}
