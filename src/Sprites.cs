using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    // Draw animation cels on a fixed grid, independent of monitor resolution and window zoom.
    // Only the first pass integrates the source colors. The stage displays whole texels.
    internal sealed partial class Sprites
    {
        internal const double Width = 1052, Height = 1495, PeekW = 1086, PeekH = 1448;
        internal static readonly Rect Standing = new Rect(0, 0, Width, Height);
        internal static readonly Rect Nest = new Rect(0, 0, 1254, 1254);
        internal static readonly Rect Edge = new Rect(0, 0, PeekW, PeekH);
        internal static readonly Rect Dab = new Rect(0, 0, 1038, 1515);
        readonly Dictionary<string, BitmapSource> cells = new Dictionary<string, BitmapSource>();
        int level = -1;
        double pitch;
        internal void Grid(int setting)
        {
            if (setting == level)
                return;
            cells.Clear();
            readyCels = 0;
            irisL = null;
            irisR = null;
            settling = false;
            ResetClothes();
            level = setting;
            pitch = level == 0 ? 5 : 7;
        }
        BitmapSource Cell(string name, Rect rect, Action<DrawingContext> draw)
        {
            BitmapSource img;
            if (cells.TryGetValue(name, out img))
                return img;
            // The long flounce hangs at about a third of the source scale.
            // Prefilter its fine outline once, before it bends or lifts.
            double spacing = name == "rig-snow-ruffle" ? pitch * 2.18 :
                name.StartsWith("snow/slipper", StringComparison.Ordinal) ? pitch * .72 : pitch;
            int w = (int)Math.Round(rect.Width / spacing), h = (int)Math.Round(rect.Height / spacing);
            img = Ink.Render(w, h, delegate (DrawingContext d)
            {
                d.PushTransform(new ScaleTransform(w / rect.Width, h / rect.Height));
                draw(d);
                d.Pop();
            }, BitmapScalingMode.HighQuality);
            int stride = w * 4;
            byte[] pixels = new byte[stride * h];
            img.CopyPixels(pixels, stride, 0);
            // A layered Win32 window accepts input on even a nearly invisible texel.
            for (int i = 0; i < pixels.Length; i += 4)
            {
                if (pixels[i + 3] < 10)
                    pixels[i] = pixels[i + 1] = pixels[i + 2] = pixels[i + 3] = 0;
            }
            var tile = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
            tile.Freeze();
            cells.Add(name, tile);
            return tile;
        }
        internal BitmapSource Plate(string name, Rect rect)
        {
            BitmapSource image;
            if (!cells.TryGetValue(name, out image))
            {
                image = CelBank.Get(level, name);
                cells.Add(name, image);
            }
            return image;
        }
        // Restrict expressions to the inside of the face, keeping the same silhouette.
        internal BitmapSource Expression(string face)
        {
            string actor = "pix-snow";
            BitmapSource normal = Plate(actor, Standing);
            if (face == "open")
                return normal;
            if (face == "quiet" || face == "watery" || face == "joy" || face == "beam" || face == "tender" || face == "happy" || face == "lost" || face == "fluster" || face == "round")
                return Mood(face);
            var layer = Plate(face == "dew" ? "pix-soft" : "pix-smile", Standing);
            return Cell(actor + "/" + face, Standing, delegate (DrawingContext d)
            {
                d.DrawImage(normal, Standing);
                d.PushClip(Ink.G("M300,557 L356,515 373,461 397,412 443,444 493,453 522,404 602,420 641,473 678,523 658,549 638,596 603,619 638,638 598,671 532,688 436,686 376,657 389,636 342,618Z"));
                if (face == "dew")
                    d.DrawImage(layer, Standing);
                else
                {
                    // Match the closed-eye art to the idle plate before compositing.
                    d.DrawImage(layer, new Rect(-2, -7, 1052, 1490));
                    if (face == "blink" || face == "shy")
                    {
                        d.PushClip(new RectangleGeometry(new Rect(447, 616, 84, 58)));
                        d.DrawImage(normal, Standing);
                        d.Pop();
                    }
                }
                d.Pop();
            });
        }
        // Independent, rigid cels. The rear locks have their own complete drawing
        // behind the collar, so there is never a horizontal seam through the hair.
        // Trace the jaw, earring and two curls. A straight cut here leaves a
        // rectangular patch floating above the rear hair when she turns.
        static readonly Geometry fore = Ink.G("M0,0 H1052 V520 H918 L892,681 L836,673 Q815,643 814,577 L793,557 811,590 Q785,596 754,580 Q768,619 709,650 L710,659 735,695 702,741 691,740 662,697 683,653 677,646 Q656,670 634,672 Q603,694 561,703 L506,714 Q424,714 365,671 C381,697 410,778 330,774 Q374,750 308,682 L293,680 C292,752 201,813 140,733 L169,656 H0Z");
        // The standing sheets include the lining on each side of the socks.
        // Mask each shoe separately so only the foot rotates when heels rise.
        static readonly Geometry snowLeft = Ink.G("M418,1272 H515 L513,1330 535,1377 V1451 H396 V1346 L417,1331Z");
        static readonly Geometry snowRight = Ink.G("M551,1272 H649 L650,1330 674,1354 V1451 H534 V1371 L554,1331 558,1297Z");
        static Geometry ShoeMask(bool right)
        {
            return right ? snowRight : snowLeft;
        }
        internal BitmapSource ShoeLayer(bool right)
        {
            string key = "pix-snow";
            return Cell(key + (right ? "/rightShoe" : "/leftShoe"), Standing, delegate (DrawingContext d)
            {
                // Tuck the top of each sock behind the front hem. The bit exposed
                // on tiptoe is sampled on the same grid as the rest of the leg.
                double x = right ? 556 : 422;
                double w = right ? 87 : 88;
                var shade = new LinearGradientBrush(Ink.B("EAB1AC").Color,
                    Ink.B("F5C5BF").Color, 90);
                d.DrawRectangle(shade, Ink.P("4E3C61", 10), new Rect(x, 1182, w, 105));
                d.PushClip(ShoeMask(right));
                d.DrawImage(Plate(key, Standing), Standing);
                d.Pop();
            });
        }
        void StandingFoot(DrawingContext d, bool right, double lift, bool original)
        {
            double amount = Ink.Clamp(lift / 29);
            double pivot = right ? 653 : 421;
            var m = Matrix.Identity;
            if (!original && amount > 0)
                m.ScaleAt(1, 1 + .028 * amount, pivot, 1436);
            m.RotateAt((right ? 1 : -1) * amount * (original ? 9.2 : 4.82), pivot, 1436);
            d.PushTransform(new MatrixTransform(m));
            d.DrawImage(ShoeLayer(right), Standing);
            d.Pop();
        }
        internal void Upright(DrawingContext d, string face, double roll, double dx, double dy, double gazeX, double gazeY, double wide,
            double shoulder = 0, double lift = 0, double hairAngle = 0, double hairDown = 0, double blink = 0, double water = 1, double attention = 0, double wonder = 0, bool comforting = false, double ankleLead = 0)
        {
            BitmapSource current = ResponsePlate(face);
            BitmapSource locks = Plate("pix-back-locks", Standing);
            d.PushTransform(new TranslateTransform(0, -lift));
            d.PushTransform(new RotateTransform(shoulder, 526, 1246));
            // Hair follows the back of the head, then settles with its own inertia.
            d.PushTransform(new TranslateTransform(dx, dy + hairDown));
            d.PushTransform(new RotateTransform(roll + hairAngle, 498, 624));
            d.DrawImage(locks, new Rect(5, -5, 1050, 1493));
            d.Pop();
            d.Pop();
            d.DrawDrawing(Clothes(false));
            d.Pop();
            d.Pop();
            StandingFoot(d, false, lift + ankleLead, comforting);
            StandingFoot(d, true, lift - ankleLead, comforting);
            d.PushTransform(new TranslateTransform(0, -lift));
            d.PushTransform(new RotateTransform(shoulder, 526, 1246));
            if (usingHands)
                seamstress.HabitLayer(d, false);
            else
                d.DrawDrawing(Clothes(true));
            d.PushTransform(new TranslateTransform(dx, dy));
            d.PushTransform(new RotateTransform(roll, 495, 692));
            PortraitLayer(d, current);
            int opening = (int)Math.Round(Ink.Clamp(1 - blink) * Steps);
            if (opening < Steps)
                PetLids(d, current, opening, gazeX, gazeY, wide);
            else if (attention > 0)
            {
                // Match the last frame of the cuff, then lift both pupils a little.
                double y = Ink.Blend(1.5, -2.6 + 4 * Ink.Clamp(gazeY, -1, 1), attention);
                QuietGaze(d, current, gazeX, y, true, true);
            }
            else if (face == "open" || face == "happy" || face == "lost" || face == "fluster" || face == "round")
                Gaze(d, current, gazeX, gazeY, wide);
            if (face == "tender" || comforting && water > .002)
                Tears(d, water);
            if (face == "open")
                Wonder(d, wonder);
            d.Pop();
            d.Pop();
            if (usingHands)
                seamstress.HabitLayer(d, true);
            d.Pop();
            d.Pop();
        }
        static readonly Geometry leftEye = Ink.G("M357,581 Q376,539 422,554 Q440,565 433,602 Q423,625 386,615 Q361,605 357,581Z");
        static readonly Geometry rightEye = Ink.G("M532,548 Q560,512 628,536 Q638,583 593,596 Q529,614 532,548Z");
        static readonly Brush whites = EyeBrush();
        static Brush EyeBrush()
        {
            var b = new LinearGradientBrush(Ink.B("E8E2EF").Color, Ink.B("FFFDFC").Color, 90);
            b.GradientStops.Add(new GradientStop(Ink.B("FFFFFF").Color, .47));
            b.Freeze();
            return b;
        }
        void Pupil(DrawingContext d, BitmapSource plate, Geometry opening, double x, double y, double radius, double dx, double dy, double wide, bool track = false)
        {
            bool moving = track && FollowHand > .001 && wide < .001;
            if (moving && FollowHand >= .999)
            {
                FollowIris(d, plate, x > 480, dx, dy);
                return;
            }
            var center = new Point(x + dx, y + dy);
            if (wide > .02)
            {
                var g = opening.Clone();
                g.Transform = new ScaleTransform(1 + .03 * wide, 1 + .125 * wide, x, y - 21);
                opening = g;
            }
            d.PushClip(opening);
            d.DrawRectangle(whites, null, opening.Bounds);
            d.PushClip(new EllipseGeometry(center, radius, 42));
            Rect dest = Standing;
            dest.Offset(dx, dy);
            d.DrawImage(plate, dest);
            d.Pop();
            if (wide > .02)
            {
                d.PushOpacity(wide);
                d.DrawRectangle(Ink.B("FFFDFB"), null, new Rect(center.X - 10, center.Y - 20, 13, 12));
                d.DrawRectangle(Ink.B("FFF4FF"), null, new Rect(center.X + 8, center.Y + 13, 8, 8));
                d.Pop();
            }
            d.Pop();
            if (moving)
            {
                d.PushOpacity(FollowHand);
                FollowIris(d, plate, x > 480, dx, dy);
                d.Pop();
            }
        }
        internal double FollowHand;
        bool settling;
        double restX, restY;
        internal bool Settling
        {
            get
            {
                return settling && FollowHand < .999;
            }
        }
        static double SnapToCell(double value, double size)
        {
            return Math.Round(value / size) * size;
        }
        internal void RestEyes(double x, double y, double dt, bool free)
        {
            if (!free)
            {
                settling = false;
                return;
            }
            if (FollowHand >= .999)
            {
                restX = 15.4 * x + 3.65;
                restY = 10.3 * y;
                settling = true;
            }
            else if (settling)
            {
                // The returning gaze can cross a half-cell even after her head
                // has stopped. Ease out that last step on the simulation clock.
                double tx = SnapToCell(x * 14 + 4, pitch), ty = SnapToCell(y * 10, pitch);
                double t = 1 - Math.Exp(-8.7 * dt);
                restX += Ink.Clamp((tx - restX) * t, -42 * dt, 42 * dt);
                restY += Ink.Clamp((ty - restY) * t, -42 * dt, 42 * dt);
                if (FollowHand == 0 && Math.Abs(tx - restX) + Math.Abs(ty - restY) < .035)
                    settling = false;
            }
        }
        void SightOffset(double gx, double gy, double wide, out double dx, out double dy)
        {
            // Keep the resting gaze steady. When following a quick movement,
            // let the pupil travel continuously instead of jumping a whole cell.
            double t = Ink.Smooth(wide / .48);
            // The original texture keeps its texels. Move the pupil centre
            // independently, instead of snapping the gaze to a seven-unit cell.
            double u = Ink.Blend(settling ? restX : SnapToCell(gx * 14 + 4, pitch), 15.4 * gx + 3.65, FollowHand);
            double v = Ink.Blend(settling ? restY : SnapToCell(gy * 10, pitch), 10.3 * gy, FollowHand);
            dx = Ink.Blend(u, gx * 13 + 3, t);
            dy = Ink.Blend(v, gy * 11, t);
        }
        void Gaze(DrawingContext d, BitmapSource plate, double gx, double gy, double wide)
        {
            double dx, dy;
            SightOffset(gx, gy, wide, out dx, out dy);
            if (Math.Abs(dx) + Math.Abs(dy) < .01 && wide < .01 && FollowHand < .01)
                return;
            Pupil(d, plate, leftEye, 404, 581, 29, dx, dy, wide, true);
            Pupil(d, plate, rightEye, 568, 563, 34, dx, dy, wide, true);
        }
    }
}
