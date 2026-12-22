using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // Follow a nearby hand inside the painted socket. Sample only the tiny
        // eye region on the same grid as the face, keeping lids and skin fixed.
        // A partial cell of travel blends its two neighbours on that grid.
        sealed class IrisStrip
        {
            readonly BitmapSource face;
            readonly WriteableBitmap tile;
            readonly Rect dest;
            readonly int w, h;
            readonly double sx, sy;
            readonly byte[] source, result;
            readonly bool[] inside;
            double lastX = double.NaN, lastY;
            internal bool Matches(BitmapSource input)
            {
                return input == face;
            }
            internal IrisStrip(BitmapSource input, bool right)
            {
                face = input;
                sx = Width / face.PixelWidth;
                sy = Height / face.PixelHeight;
                int x0 = (int)Math.Floor((right ? 504 : 329) / sx), y0 = (int)Math.Floor((right ? 503 : 530) / sy);
                w = (int)Math.Ceiling((right ? 665 : 467) / sx) - x0;
                h = (int)Math.Ceiling((right ? 624 : 638) / sy) - y0;
                dest = new Rect(sx * x0, sy * y0, sx * w, sy * h);
                tile = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                source = new byte[4 * w * h];
                result = new byte[source.Length];
                inside = new bool[w * h];
                face.CopyPixels(new Int32Rect(x0, y0, w, h), source, w * 4, 0);
                // A full, aligned patch also hides the last fixed outline
                // during the brief handoff to and from the resting gaze.
                Buffer.BlockCopy(source, 0, result, 0, source.Length);
                for (int v = 0; v < h; v++)
                {
                    double y = (y0 + v + .5) * sy;
                    for (int u = 0; u < w; u++)
                    {
                        int i = v * w + u, k = i * 4;
                        double x = (x0 + u + .5) * sx;
                        int r = source[k + 2], g = source[k + 1], b = source[k];
                        bool cool = b + 3 >= r && b >= g && (r >= 46 || b - r >= 8 && b >= 36);
                        bool socket = right ? x > 528 && x < 632 && y > 523 && y < 601 : x > 354 && x < 434 && y > 551 && y < 617;
                        bool inEye = socket && cool && ((right ? rightEye : leftEye).FillContains(new Point(x, y)) ||
                            (b >= r + 8 && b >= g + 14 && b >= 36));
                        inside[i] = inEye;
                        if (inEye)
                        {
                            result[k + 3] = 255;
                            continue;
                        }
                        // Continue the shaded white of the eye behind the iris.
                        // Pulling the eye sideways must never sample cheek or lash.
                        double l = Ink.Smooth((y - (right ? 534 : 556)) / 29);
                        source[k] = (byte)(208 + 42 * l);
                        source[k + 1] = (byte)(188 + 61 * l);
                        source[k + 2] = (byte)(199 + 50 * l);
                    }
                }
            }
            // A cubic filter keeps the single bright fleck visible as it
            // crosses a cell boundary. Clamp any ringing to the colour range.
            static double Sample(double l, double p, double q, double r, double t)
            {
                return p + .5 * t * (q - l + t * (2 * l - 5 * p + 4 * q - r + t * (3 * (p - q) + r - l)));
            }
            double Across(int i, double t)
            {
                return Sample(source[i - 4], source[i], source[i + 4], source[i + 8], t);
            }
            internal void Draw(DrawingContext d, double dx, double dy)
            {
                if (Math.Abs(dx - lastX) + Math.Abs(dy - lastY) < .004)
                {
                    d.DrawImage(tile, dest);
                    return;
                }
                lastX = dx;
                lastY = dy;
                double a = -dx / sx, b = -dy / sy;
                int x = (int)Math.Floor(a), y = (int)Math.Floor(b);
                a -= x;
                b -= y;
                int stride = w * 4;
                for (int v = 0; v < h; v++)
                {
                    int row = Math.Min(h - 3, Math.Max(1, v + y)) * w;
                    for (int u = 0; u < w; u++)
                    {
                        int k = v * w + u;
                        if (!inside[k])
                            continue;
                        int ix = 4 * (row + Math.Min(w - 3, Math.Max(1, u + x)));
                        for (int c = 0; c < 3; c++, ix++)
                        {
                            double val = Sample(Across(ix - stride, a), Across(ix, a), Across(ix + stride, a), Across(ix + 2 * stride, a), b);
                            result[k * 4 + c] = (byte)Ink.Clamp(val + .5, 0, 255);
                        }
                    }
                }
                tile.WritePixels(new Int32Rect(0, 0, w, h), result, w * 4, 0);
                d.DrawImage(tile, dest);
            }
        }
        IrisStrip irisL, irisR;
        void FollowIris(DrawingContext d, BitmapSource plate, bool right, double dx, double dy)
        {
            var strip = right ? irisR : irisL;
            if (strip == null || !strip.Matches(plate))
            {
                strip = new IrisStrip(plate, right);
                if (right)
                    irisR = strip;
                else
                    irisL = strip;
            }
            strip.Draw(d, dx, dy);
        }
    }
}
