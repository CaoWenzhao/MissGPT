using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // Make the painted folds and hand cutouts once. Their local colour
        // samples are allowed to be denser than the final garment grid.
        readonly SpriteMask[] cuffs = new SpriteMask[23];
        internal SpriteMask CuffCell(int index, Rect region, Action<DrawingContext> draw)
        {
            if (cuffs[index] != null)
                return cuffs[index];
            double pitch0 = pitch * .47;
            int w = (int)Math.Ceiling(region.Width / pitch0), h = (int)Math.Ceiling(region.Height / pitch0);
            var tile = Ink.Render(w, h, delegate (DrawingContext d)
            {
                d.PushTransform(new ScaleTransform(w / region.Width, h / region.Height));
                d.PushTransform(new TranslateTransform(-region.X, -region.Y));
                draw(d);
                d.Pop();
                d.Pop();
            }, BitmapScalingMode.Linear);
            return cuffs[index] = new SpriteMask(tile, region);
        }
    }
    internal sealed partial class Puppet
    {
        // Two depth planes on the same sub-pixel grid as the dress. The only
        // transfer on the animation path is a write to a recycled WPF bitmap.
        const int Gutter = 3;
        int loomW, loomH, plane;
        Rect sleeveBox;
        int[] sleevePixels;
        WriteableBitmap sleeveImage, sleeveSpare;
        static int Over(int src, int dst)
        {
            unchecked
            {
                int k = 256 - (int)((uint)src >> 24);
                if (k <= 1 || dst == 0)
                    return src;
                const int rb = 0xff00ff;
                int lo = (((dst & rb) * k) >> 8) & rb;
                int hi = (((dst >> 8) & rb) * k) & ~rb;
                return src + (lo | hi);
            }
        }
        static Matrix Pin(double x, double y, double sx, double sy, double degrees, Point anchor)
        {
            var m = Matrix.Identity;
            m.Translate(-x, -y);
            m.Scale(sx, sy);
            m.Rotate(degrees);
            m.Translate(anchor.X, anchor.Y);
            return m;
        }
        // Stretch only the tube between the two joint centres. The cap beyond
        // the elbow and the cuff beyond the wrist keep their round profiles.
        void Place(SpriteMask source, Matrix m, double opacity = 1, double span = 0, double original = 0, double unroll = 1, double bow = 0, bool elbowOnly = false, double drop = 1, double gather = 0,
                   SpriteMask other = null, Vector shift = default(Vector), double mix = 0)
        {
            if (opacity <= .002)
                return;
            Rect box = source.Bounds, rect = box;
            if (original > 0)
                rect.Height += span - original;
            if (original < 0)
            {
                rect.Y -= span + original;
                rect.Height += span + original;
            }
            if (bow != 0 || gather > 0)
                rect.Inflate(Math.Abs(bow) + gather * 16, 0);
            m.Translate(-sleeveBox.Left, -sleeveBox.Top);
            m.Scale(loomW / sleeveBox.Width, loomH / sleeveBox.Height);
            rect.Transform(m);
            int left = Math.Max(0, (int)rect.X), right = Math.Min(loomW - 1, (int)rect.Right);
            int top = Math.Max(0, (int)rect.Y), bottom = Math.Min(loomH - 1, (int)rect.Bottom);
            if (right < left || bottom < top || !m.HasInverse)
                return;
            m.Invert();
            int[] src = source.Pixels;
            int sw = source.Tile.PixelWidth, sh = source.Tile.PixelHeight;
            double kx = sw / box.Width, ky = sh / box.Height;
            int k = (int)Math.Round(256 * Ink.Clamp(opacity));
            int ow = 0, oh = 0, weight = (int)Math.Round(256 * mix);
            double ox = 0, oy = 0;
            if (other != null)
            {
                ow = other.Tile.PixelWidth;
                oh = other.Tile.PixelHeight;
                ox = ow / other.Bounds.Width;
                oy = oh / other.Bounds.Height;
                shift -= new Vector(other.Bounds.X, other.Bounds.Y);
            }
            double scale = original == 0 ? 1 : Math.Abs(original) / Math.Max(1, span);
            // Preserve the width of the embroidered cuff as the forearm turns
            // from foreshortening to a reach across the lap.
            double trim = original < 0 ? Math.Min(65, Math.Max(0, span + original) * .91) : 0;
            double shaft = trim > 0 ? (-original - trim) / (span - trim) : scale;
            double radius = 134 * (1 - Math.Pow(1 - unroll, 3)), ry = 250 * unroll + radius * .53;
            int off = Gutter + plane * (loomH + 2 * Gutter);
            for (int y = top; y <= bottom; y++)
            {
                int index = (y + off) * loomW + left;
                double x0 = m.M11 * (left + .5) + m.M21 * (y + .5) + m.OffsetX;
                double y0 = m.M12 * (left + .5) + m.M22 * (y + .5) + m.OffsetY;
                for (int x = left; x <= right; x++, index++, x0 += m.M11, y0 += m.M12)
                {
                    double v = y0;
                    // Let the hanging lip tuck back into the cuff. The rolled
                    // rim above it keeps its thickness as the hand rotates.
                    if (drop < 1 && v > 21)
                        v = 21 + (v - 21) / drop;
                    if (original != 0)
                    {
                        if (original > 0 && v > 0)
                            v = v > span ? v - span + original : v * scale;
                        else if (original < 0 && v < 0)
                            v = v < trim - span ? v + span + original : v * shaft;
                    }
                    if (elbowOnly && v < 88)
                        continue;
                    double sway = 0, local = x0;
                    if (bow != 0)
                    {
                        double f = original < 0 ? -y0 / span : v / original;
                        if (f > 0 && f < 1)
                        {
                            double arch = 4 * f * (1 - f);
                            sway = bow * arch * arch;
                            if (gather > 0)
                            {
                                // As the arm goes across the knees, the underside
                                // of the sleeve drops and the upper edge stays taut.
                                double slack = gather * arch * (.47 + .76 * f);
                                sway += slack * (6 + bow * (1 - arch));
                                local = sway + (x0 - sway) / (1 + .162 * slack);
                            }
                        }
                    }
                    double a = (local - sway - box.X) * kx, b = (v - box.Y) * ky;
                    if (a < 0 || a >= sw || b < 0 || b >= sh)
                        continue;
                    if (unroll < .999)
                    {
                        double px = (x0 - 350) / radius, py = (y0 - 662 - 136 * unroll) / ry;
                        if (px * px + py * py > 1)
                            continue;
                    }
                    int color = StrandRig.Sample(src, sw, sh, a - .5, b - .5, 0);
                    if (other != null)
                    {
                        // Premultiplied colours mix before the single over pass.
                        // Drawing two translucent hands would expose the cuff.
                        int alt = StrandRig.Sample(other.Pixels, ow, oh, (local + shift.X) * ox - .5, (v + shift.Y) * oy - .5, 0);
                        color = StrandRig.Mix(color, alt, weight);
                    }
                    if ((uint)color < 0x05000000)
                        continue;
                    int fader = elbowOnly && v < 159 ? (int)(k * E((v - 88) / 71)) : k;
                    if (fader < 256)
                        color = StrandRig.Mix(0, color, fader);
                    sleevePixels[index] = Over(color, sleevePixels[index]);
                }
            }
        }
        void FitSleeves(int level)
        {
            loomW = level == 1 ? 171 : 237;
            loomH = level == 1 ? 138 : 191;
            int height = (loomH + 2 * Gutter) * 2;
            if (sleeveImage == null || sleeveImage.PixelWidth != loomW)
            {
                sleeveImage = new WriteableBitmap(loomW, height, 96, 96, PixelFormats.Pbgra32, null);
                sleeveSpare = new WriteableBitmap(loomW, height, 96, 96, PixelFormats.Pbgra32, null);
                sleevePixels = new int[loomW * height];
            }
        }
        void Weave()
        {
            FitSleeves(cfg.Pixels);
            int height = sleeveImage.PixelHeight;
            Array.Clear(sleevePixels, 0, sleevePixels.Length);
            sleeveBox = new Rect(chestX - 570 * unit, chestY - 240 * unit, 1140 * unit, 916 * unit);
            plane = 0;
            Upper(true);
            Upper(false);
            HugPleat(armR, true);
            HugPleat(armL, false);
            WhiteDrape(armR, true);
            WhiteDrape(armL, false);
            Upper(true, true);
            Upper(false, true);
            plane = 1;
            if (contactKnee > .001)
                KneeFolds();
            DrawGestures();
            var temp = sleeveImage;
            sleeveImage = sleeveSpare;
            sleeveSpare = temp;
            sleeveImage.WritePixels(new Int32Rect(0, 0, loomW, height), sleevePixels, loomW * 4, 0);
        }
        bool PaintedThread(Point q)
        {
            double x = q.X - sleeveBox.Left, y = q.Y - sleeveBox.Top;
            if (x < 0 || y < 0 || x >= sleeveBox.Width || y >= sleeveBox.Height || sleevePixels == null)
                return false;
            int i = (int)(x * loomW / sleeveBox.Width) + (Gutter + (int)(y * loomH / sleeveBox.Height)) * loomW;
            return ((uint)sleevePixels[i] >> 24) >= 94 || ((uint)sleevePixels[i + (loomH + 2 * Gutter) * loomW] >> 24) >= 94;
        }
        void SleevePlane(DrawingContext d, int layer)
        {
            double top = sleeveBox.Top - (Gutter + layer * (loomH + 2 * Gutter)) * sleeveBox.Height / loomH;
            d.PushClip(new RectangleGeometry(sleeveBox));
            d.DrawImage(sleeveImage, new Rect(sleeveBox.X, top, sleeveBox.Width, sleeveImage.PixelHeight * sleeveBox.Height / loomH));
            d.Pop();
        }
    }
}
