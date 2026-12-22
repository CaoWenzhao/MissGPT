using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // Two spring coordinates bend only the free length of the crown lock.
        // Resample the small top rectangle on the current costume's texel grid.
        // The roots, horns, eyes and rest of the bitmap are left untouched.
        double strandRoot, strandTip, pendant;
        BitmapSource curlOriginal;
        WriteableBitmap curlSurface;
        int[] crownSource, crownPixels;
        int cutX, cutY, crownWidth, crownHeight;
        double pixX, pixY;
        internal void Details(double root, double tip, double angle)
        {
            strandRoot = Ink.Clamp(root, -.25, 1.05);
            strandTip = Ink.Clamp(tip, -.34, 1.04);
            pendant = Ink.Clamp(angle, -13, 15);
        }
        void CutCrown(BitmapSource face)
        {
            int w = face.PixelWidth, h = face.PixelHeight;
            pixX = Width / w;
            pixY = Height / h;
            cutX = (int)(369 / pixX);
            cutY = (int)(12 / pixY);
            crownWidth = (int)Math.Ceiling(626 / pixX) - cutX;
            crownHeight = (int)Math.Ceiling(241 / pixY) - cutY;
            crownSource = new int[w * h];
            crownPixels = new int[crownWidth * crownHeight];
            face.CopyPixels(crownSource, w * 4, 0);
            curlSurface = new WriteableBitmap(face);
            curlOriginal = face;
        }
        BitmapSource Crown(BitmapSource face)
        {
            if (Math.Abs(strandRoot) + Math.Abs(strandTip) < .006)
                return face;
            if (curlOriginal != face)
                CutCrown(face);
            int w = face.PixelWidth, h = face.PixelHeight;
            for (int x = 0; x < crownWidth; x++)
            {
                double px = (cutX + x + .5) * pixX;
                double flex = Ink.Smooth((px - 437) / 147);
                double room = Ink.Smooth((px - 373) / 20) * (1 - Ink.Smooth((px - 607) / 17));
                double lower = room * (25 * strandRoot + 57 * strandTip * flex);
                double drift = room * (4 * strandRoot + 10 * strandTip * flex);
                for (int y = 0; y < crownHeight; y++)
                {
                    double py = (cutY + y + .5) * pixY;
                    double root = 224 + 10 * flex;
                    double a = Ink.Clamp((root - py) / (root - 117 - lower));
                    double u = cutX + x - drift * a / pixX;
                    double v = cutY + y - lower * a / pixY;
                    crownPixels[y * crownWidth + x] = StrandRig.Sample(crownSource, w, h, u, v, 0);
                }
            }
            curlSurface.WritePixels(new Int32Rect(cutX, cutY, crownWidth, crownHeight), crownPixels, crownWidth * 4, 0);
            return curlSurface;
        }
        // The pin stays in the earlobe. Rotate only the diamond below it,
        // with the underlying back lock visible through the opening.
        static readonly Geometry pendantMask = Ink.G("M681,649 L711,649 711,657 737,695 703,744 690,744 659,697 681,656Z");
        static Geometry bareHead;
        void PortraitLayer(DrawingContext d, BitmapSource tile)
        {
            var face = Crown(tile);
            if (Math.Abs(pendant) < .22)
            {
                d.PushClip(fore);
                d.DrawImage(face, Standing);
                d.Pop();
                return;
            }
            if (bareHead == null)
            {
                bareHead = new CombinedGeometry(GeometryCombineMode.Exclude, fore, pendantMask);
                bareHead.Freeze();
            }
            d.PushClip(bareHead);
            d.DrawImage(face, Standing);
            d.Pop();
            d.PushTransform(new RotateTransform(pendant, 697, 643));
            d.PushClip(pendantMask);
            d.DrawImage(tile, Standing);
            d.Pop();
            d.Pop();
        }
    }
}
