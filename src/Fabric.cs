using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // A single material runs from the standing collar to the hem. Coordinates
        // mark the waist seam, lapel and skirt panels on each garment. The back
        // follows the pelvis; the front panel clears each knee independently.
        const int ClothCols = 36, ClothRows = 24;
        const int BodiceRows = 10;
        readonly PaintedCells bodiceCells = new PaintedCells(ClothCols, BodiceRows, true);
        readonly PaintedCells skirtCells = new PaintedCells(ClothCols, ClothRows - BodiceRows, true);
        readonly Vertex[] cloth = new Vertex[(ClothRows + 1) * (ClothCols + 1)];
        SpriteMask pattern;
        WriteableBitmap clothFrame, clothNext;
        int[] clothPixels;
        Rect clothBox;
        double contactKnee, skirtFront, skirtSeam;
        static readonly Rect snowPattern = new Rect(0, 0, 1117, 1408);

        // All bodice vertices, including the two sleeve anchors, are
        // projected from the same fabric coordinates in this frame.
        double standingCloth, torsoSlope, snCloth, csCloth, waistBend;
        const double belt = 559, center = 558, widthAtBelt = 81, seamWidth = 152;
        void FitBodice()
        {
            double stand = 1 - E((fold - .045) / .385);
            double angle = Ink.Clamp((chestX - hipsX) / Math.Max(110, hipsY - chestY), -.42, .45);
            double yaw = L(-(lean * .25 + fling * .14) * (1 - fold), -.45 * angle - .035 * fling, stand);
            if (p.Air != null)
                yaw -= .27 * p.Air.Weight * p.Air.Facing;
            standingCloth = stand;
            torsoSlope = Ink.Clamp(.37 * angle + .04 * fling, -.122, .156) * stand;
            snCloth = Math.Sin(yaw);
            csCloth = Math.Cos(yaw);
            waistBend = stand * Ink.Clamp((chestX - hipsX) * .17, -13, 13);
        }
        double BodiceSlope(double y)
        {
            return L(.094 * lean * (1 - fold), torsoSlope * L(1, .67, y), standingCloth);
        }
        Point Bodice(double dx, double srcY)
        {
            double y = Ink.Clamp((srcY - 116) / (belt - 116));
            // A taller collar and sloping shoulders, easing back into the
            // original belt. The seated neckline has less vertical room.
            double mandarin = 1 - .249 * (1 - E((y - .083) / .249));
            double taper = mandarin * (1 - .071 * E(y / .32) * (1 - E((y - .47) / .53)));
            double length = dx * L(.548, widthAtBelt / seamWidth, y) * unit * taper;
            double slope = BodiceSlope(y);
            double drop = (1 - .74 * fold) * (12 * (1 - y) + 11 * Arch(y));
            double y0 = L(rootY + 106 * unit, hipsY - unit, y) + (drop + Math.Min(0, srcY - 116) * .45) * unit;
            double reach = RailGrip(false) * Arch(y);
            double turn = reach * (33 * unit - .192 * length);
            return P(L(chestX, hipsX, y) + (.58 * waistBend + 13 * snCloth) * Arch(y) + csCloth * length + turn,
                y0 + length * slope - reach * 14 * unit);
        }

        void FitGown(int level)
        {
            int w = level == 1 ? 202 : 260, h = level == 1 ? 171 : 220;
            gownW = w;
            gownH = h;
            if (clothFrame == null || clothFrame.PixelWidth != w)
            {
                clothFrame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                clothNext = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                clothPixels = new int[w * h];
            }
        }
        void Fabric(DrawingContext d)
        {
            var bounds = snowPattern;
            var tile = sprites.Plate("rig-snow-gown", bounds);
            if (pattern == null || pattern.Tile != tile)
                pattern = new SpriteMask(tile, bounds);
            var texture = pattern;
            FitGown(cfg.Pixels);
            int w = gownW, h = gownH;
            Array.Clear(clothPixels, 0, clothPixels.Length);
            double mid = p.Air == null ? rootX - 106 : L(rootX - 106, .80 * hemX + .20 * chestX, p.Air.Weight);
            clothBox = new Rect(mid - 518, rootY + 5, 1036, 836);
            double xScale = texture.Tile.PixelWidth / bounds.Width, yScale = texture.Tile.PixelHeight / bounds.Height;
            double stand = standingCloth, fall = Ink.Clamp(capeLag * .0012, -.048, .048) * stand;
            double gather = contactKnee;
            double releaseSeam = E((fold - .50) / .30);
            double tuck = E((fold - .33) / .52);
            double waistY = Math.Min(skirtSeam, skirtFront);
            double halfDrape = 216 + fold * 90;
            int count = ClothCols + 1;
            double coverage = .236 * E((fold - .13) / .42);
            // Only one textured skirt. The top edge moves in front of the
            // belt as the knees come up; the chain and both rosettes are never
            // drawn again underneath it. Adjacent panels share their seam.
            for (int pass = 0; pass < 2; pass++)
            {
                bool upper = pass == 0;
                int rows = upper ? BodiceRows : ClothRows - BodiceRows;
                for (int row = 0; row <= rows; row++)
                {
                    double v = row / (double)rows;
                    double srcY = upper ? belt * v : L(belt, bounds.Height, v);
                    double t = upper ? 0 : (srcY - belt) / (1254 - belt);
                    double span = L(seamWidth, 465, t), weight = Arch(t);
                    // Before the knees obscure the waist, both panels share
                    // its exact projection. The free hem can move independently.
                    double loose = L(releaseSeam, 1, E(t / .31));
                    double waistX = L(hipsX, kneesX, gather * loose);
                    double scale = L(L(widthAtBelt, 140, gather * loose), halfDrape, t) / span;
                    double band = tuck * E((t - .036) / .197) * (1 - E((t - .512) / .438));
                    double x0 = L(waistX, hemX, t) - .47 * waistBend * weight;
                    double y0 = L(waistY, hemY + 5 * unit, t);
                    double slope = L(.138 * lean * (1 - fold) + .051 * fling, L(.67 * torsoSlope, .28 * torsoSlope - fall, E(t)), stand);
                    if (p.Air != null)
                        slope += p.Air.Weight * E(t) * (.142 * p.Air.Trail + .048 * p.Air.Beat * p.Air.Bank);
                    // Keep the first row on the same tilted belt as the torso.
                    // Carry that tangent just into the pleats, then let go.
                    if (!upper && stand < 1 && t < .29)
                        slope = L(BodiceSlope(1), slope, L(releaseSeam, 1, E(t / .29)));
                    for (int col = 0; col <= ClothCols; col++)
                    {
                        double srcX = col * bounds.Width / ClothCols;
                        double dx = srcX - center;
                        double side = Ink.Clamp(dx / span, -1, 1);
                        var a = new Vertex();
                        Point at;
                        if (upper)
                        {
                            at = Bodice(dx, srcY);
                            a.Shade = .03 * Math.Abs(side);
                        }
                        else
                        {
                            double wing = Ink.Smooth((Math.Abs(dx) - .88 * span) / 206);
                            // Draw the twin rosettes inward with the front pleats.
                            // The outer gores still spread to the resting hem.
                            double length = dx * L(scale, .539, band) * unit;
                            double pleat = Math.Cos(12.56 * side + .11);
                            double volume = gather * loose * (1 - t);
                            double z = 17 * weight * pleat + 83 * volume * (1 - .43 * side * side);
                            double x = x0 + csCloth * length + snCloth * z + weight * (hemX - hipsX) * .088 + capeLag * wing * (.45 + v);
                            double height = y0 + length * slope + 22 * unit * band;
                            double stride = L(kneeL.Y, kneeR.Y, .5 + .5 * side) - kneesY;
                            height += stride * loose * (L(.25, .27 * E(t), stand) + .5 * weight);
                            height += unit * (9 * fold * pleat * t + weight * 10 * side * side + 21 * volume * (1.45 * side * side - 1));
                            height = Math.Min(floor - 4 + Math.Min(0, height - hemY - 5 * unit) * .02, height);
                            at = P(x, height);
                            a.Shade = .21 * weight * (.6 - .4 * pleat) + .17 * Math.Abs(snCloth * side);
                        }
                        a.X = (at.X - clothBox.Left) * w / clothBox.Width;
                        a.Y = (at.Y - clothBox.Top) * h / clothBox.Height;
                        a.U = srcX * xScale;
                        a.V = srcY * yScale;
                        cloth[row * count + col] = a;
                    }
                }
                var cells = upper ? bodiceCells : skirtCells;
                foreach (int a in cells.Visible(cloth, texture.Pixels, tile.PixelWidth, tile.PixelHeight))
                {
                    StrandRig.Tri(cloth[a], cloth[a + 1], cloth[a + count], texture.Pixels, clothPixels, w, h, tile.PixelWidth, tile.PixelHeight, coverage);
                    StrandRig.Tri(cloth[a + 1], cloth[a + 1 + count], cloth[a + count], texture.Pixels, clothPixels, w, h, tile.PixelWidth, tile.PixelHeight, coverage);
                }
            }
            var prev = clothFrame;
            clothFrame = clothNext;
            clothNext = prev;
            clothFrame.WritePixels(new Int32Rect(0, 0, w, h), clothPixels, w * 4, 0);
            d.DrawImage(clothFrame, clothBox);

        }
    }
}
