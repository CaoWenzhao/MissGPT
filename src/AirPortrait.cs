using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vertex = Lilac.StrandRig.Vertex;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // The planes have different depths. The cheek and fringe lead the
        // crown, and the near eye opens in perspective. In particular, the
        // diamond and flower never change sides on crossing the cursor.
        static readonly double[] Latitude = { 0, 58, 105, 150, 209, 248, 297, 344, 395, 454, 503, 565, 626, 650, 700, 743, 810 };
        static readonly double[] Meridian = { 0, 111, 191, 255, 311, 396, 470, 491, 505, 571, 667, 728, 802, 915, 1052 };
        static readonly double[] ToLeft = { 0, -10, -18, -25, -35, -49, -61, -62, -62, -61, -59, -46, -26, -11, 0 };
        static readonly double[] ToRight = { 0, 8, 21, 34, 58, 73, 85, 86, 85, 70, 51, 35, 20, 9, 0 };
        readonly PaintedCells portraitCells = new PaintedCells(Meridian.Length - 1, Latitude.Length - 1);
        readonly Vertex[] faceGrid = new Vertex[Latitude.Length * Meridian.Length];
        WriteableBitmap portrait, portraitNext;
        BitmapSource lastPortrait;
        int[] portraitPixels, portraitSource, faceCoverage;
        static readonly Rect frameBounds = new Rect(53, 0, 953, 817);

        static double Offset(double x, double yaw)
        {
            var shifts = yaw < 0 ? ToLeft : ToRight;
            int i = 1;
            while (i < Meridian.Length - 1 && x > Meridian[i]) i++;
            return Math.Abs(yaw) * Ink.Blend(shifts[i-1], shifts[i],
                (x - Meridian[i-1]) / (Meridian[i] - Meridian[i-1]));
        }

        void PreparePortrait(BitmapSource tile)
        {
            if (lastPortrait == tile) return;
            if (bareHead == null)
            {
                bareHead = new CombinedGeometry(GeometryCombineMode.Exclude, fore, pendantMask);
                bareHead.Freeze();
            }
            int w = tile.PixelWidth, h = tile.PixelHeight;
            int width = (int)Math.Round(frameBounds.Width * 1.20 / pitch);
            int height = (int)Math.Round(frameBounds.Height * 1.20 / pitch);
            if (portrait == null || portrait.PixelWidth != width)
            {
                portrait = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
                portraitNext = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
                portraitPixels = new int[width * height];
                portraitSource = new int[w * h];
            }
            // The outline is shared by the entire smile. Mask new expressions
            // in memory rather than redrawing the full head into another cell.
            if (faceCoverage == null || faceCoverage.Length != w * h)
            {
                var alpha = Cell("flight/coverage", Standing,
                    d => d.DrawGeometry(Brushes.White, null, bareHead));
                faceCoverage = new int[w * h];
                alpha.CopyPixels(faceCoverage, w * 4, 0);
            }
            tile.CopyPixels(portraitSource, w * 4, 0);
            for (int i = 0; i < portraitSource.Length; i++)
            {
                uint opacity = (uint)faceCoverage[i] >> 24;
                if (opacity != 255)
                    portraitSource[i] = opacity == 0 ? 0 : StrandRig.Mix(0, portraitSource[i], (int)opacity);
            }
            lastPortrait = tile;
        }

        static double FaceDepth(double x, double y)
        {
            double front = Ink.Smooth((y - 195) / 308);
            double temple = Ink.Smooth((Math.Abs(x - 499) - 140) / 109);
            double lower = Ink.Smooth((y - 646) / 147);
            return (.34 + .66 * front) * (1 - .49 * lower - .18 * temple * (1 - front));
        }

        void FlyingPortrait(DrawingContext d, BitmapSource tile, Posture p)
        {
            Flight air = p.Air;
            PreparePortrait(tile);
            int w = portrait.PixelWidth, h = portrait.PixelHeight;
            int sw = tile.PixelWidth, sh = tile.PixelHeight;
            double yaw = air.Facing * air.Weight;
            double drag = air.Wind * air.Weight;
            int stride = Meridian.Length;
            Array.Clear(portraitPixels, 0, portraitPixels.Length);
            for (int i = 0; i < stride; i++)
            {
                double x = Meridian[i];
                double shift = Offset(x, yaw);
                for (int j = 0; j < Latitude.Length; j++)
                {
                    double y = Latitude[j];
                    double dx = shift * FaceDepth(x, y);
                    double dy = 0;
                    // A soft flick at the crest and at the temple flyaways.
                    double curl = Ink.Smooth((252 - y) / 173) * Ink.Smooth((x - 333) / 63)
                        * Ink.Smooth((672 - x) / 91);
                    double free = Ink.Smooth((Math.Abs(x - 497) - 212) / 147) * Ink.Smooth((y - 391) / 306);
                    dx -= 56 * drag * curl + 72 * drag * free;
                    dy += (strandTip * 36 + strandRoot * 13 + drag * 11) * curl * Ink.Smooth((x - 373) / 167);
                    dy -= (16 * drag * drag + air.Weight * 7 * air.Beat) * free;
                    faceGrid[j * stride + i] = new Vertex
                    {
                        X = (x + dx - frameBounds.X) * w / frameBounds.Width,
                        Y = (y + dy) * h / frameBounds.Height,
                        U = x * sw / Width,
                        V = y * sh / Height
                    };
                }
            }
            foreach (int a in portraitCells.Visible(faceGrid, faceCoverage, sw, sh))
            {
                int b = a + stride;
                StrandRig.Tri(faceGrid[a], faceGrid[a+1], faceGrid[b], portraitSource, portraitPixels, w, h, sw, sh);
                StrandRig.Tri(faceGrid[b], faceGrid[a+1], faceGrid[b+1], portraitSource, portraitPixels, w, h, sw, sh);
            }
            var temp = portrait;
            portrait = portraitNext;
            portraitNext = temp;
            portrait.WritePixels(new Int32Rect(0, 0, w, h), portraitPixels, w * 4, 0);
            d.DrawImage(portrait, frameBounds);

            // The earlobe moves with the temple. Gravity keeps the diamond
            // below it even when the whole head banks.
            double drop = Offset(697, yaw);
            d.PushTransform(new TranslateTransform(drop, 0));
            d.PushTransform(new RotateTransform(pendant + air.Weight * (11 * air.Wind - 3 * air.Brake), 697, 643));
            d.PushClip(pendantMask);
            d.DrawImage(tile, Standing);
            d.Pop();
            d.Pop();
            d.Pop();

            int open = (int)Math.Round(Ink.Clamp(p.OpenL) * Steps);
            if (open == Steps && p.EdgeFace != "open" && p.EdgeFace != "happy") return;
            double old = FollowHand;
            FollowHand = Ink.Blend(old, 1, Ink.Smooth(air.Weight * 3));
            for (int i = 0; i < 2; i++)
            {
                bool right = i != 0;
                double left = right ? 505 : 311, end = right ? 667 : 470;
                double u = Offset(left, yaw), v = Offset(end, yaw);
                d.PushTransform(new TranslateTransform(u, 0));
                d.PushTransform(new ScaleTransform(1 + (v - u) / (end - left), 1, left, 0));
                if (open < Steps)
                {
                    d.PushClip(right ? socketR : socketL);
                    PetLids(d, tile, open, p.Look, p.LookY, p.Wide);
                    d.Pop();
                }
                else
                {
                    SightOffset(p.Look, p.LookY, p.Wide, out double gx, out double gy);
                    Pupil(d, tile, right ? rightEye : leftEye, right ? 568 : 404, right ? 563 : 581,
                        right ? 34 : 29, gx * .72, gy * .88, p.Wide, true);
                }
                d.Pop();
                d.Pop();
            }
            FollowHand = old;
            if (open == Steps && p.Wonder > .02)
            {
                d.PushTransform(new TranslateTransform(Offset(490, yaw), 0));
                Wonder(d, p.Wonder);
                d.Pop();
            }
        }
    }
}
