using System;
using System.Windows;

namespace Lilac
{
    internal sealed partial class Stage
    {
        // Built from the very same pose as the displayed frame. This does
        // not add a translucent panel to the desktop or change left clicks.
        internal FlightOutline ReturnOutline { get; private set; }
    }

    internal sealed partial class Puppet
    {
        // Reuse the CPU hair pixels after the normal paint job. During a
        // reversal the bottom locks can still be on the old side of the
        // dress long after the shoulders have turned.
        internal Rect HairBand(int band)
        {
            int top = rearH * (3 + band) / 9, bottom = rearH * (4 + band) / 9;
            int x0 = rearW, x1 = -1, y0 = rearH, y1 = -1;
            for (int y = top; y < bottom; y += 4)
            {
                int i = y * rearW, a = 0, b = rearW - 1;
                while (a <= b && ((uint)rearPixels[i + a] >> 24) < 64) ++a;
                if (a > b) continue;
                while (b > a && ((uint)rearPixels[i + b] >> 24) < 64) --b;
                x0 = Math.Min(x0, a);
                x1 = Math.Max(x1, b);
                y0 = Math.Min(y0, y);
                y1 = y;
            }
            if (x1 < x0) return Rect.Empty;
            double sx = rearBox.Width / rearW, sy = rearBox.Height / rearH;
            return new Rect(rearBox.X + x0 * sx, rearBox.Y + y0 * sy,
                (x1 - x0 + 1) * sx, (y1 - y0 + 1) * sy);
        }
    }

    internal readonly struct FlightOutline
    {
        readonly Point face, crown, waist, skirt, left, right, bend, end;
        readonly Point l0, l1, l2, r0, r1, r2, lc, rc;
        readonly Rect hair0, hair1, hair2, hair3, hair4, hair5;
        readonly bool ready;

        internal FlightOutline(Point eyes, double tilt, WingMount mount, Puppet rig,
            WingFrame port, WingFrame starboard, Point footL, Point footR,
            Point bend, Point end)
        {
            ready = true;
            face = eyes;
            double radians = tilt * Math.PI / 180;
            crown = eyes + 377 * new Vector(Math.Sin(radians), -Math.Cos(radians));
            waist = mount.Waist;
            rig.Prepare();
            hair0 = rig.HairBand(0);
            hair1 = rig.HairBand(1);
            hair2 = rig.HairBand(2);
            hair3 = rig.HairBand(3);
            hair4 = rig.HairBand(4);
            hair5 = rig.HairBand(5);
            skirt = waist + new Vector(-152 * Math.Sin(mount.Roll), 168);
            left = footL;
            right = footR;
            this.bend = bend;
            this.end = end;
            l0 = mount.Socket(false);
            r0 = mount.Socket(true);
            lc = port.Crest;
            rc = starboard.Crest;
            l1 = port.Fold;
            l2 = port.End;
            r1 = starboard.Fold;
            r2 = starboard.End;
        }

        static bool Oval(Point p, Point centre, double x, double y)
        {
            double u = (p.X - centre.X) / x, v = (p.Y - centre.Y) / y;
            return u * u + v * v <= 1;
        }

        static bool Near(Point p, Rect r, double pad)
        {
            if (r.IsEmpty) return false;
            double dx = Math.Max(0, Math.Max(r.Left - p.X, p.X - r.Right));
            double dy = Math.Max(0, Math.Max(r.Top - p.Y, p.Y - r.Bottom));
            return dx * dx + dy * dy <= pad * pad;
        }

        static bool Stroke(Point p, Point a, Point b, double radius)
        {
            Vector v = b - a, d = p - a;
            double t = Ink.Clamp(Vector.Multiply(v, d) / Math.Max(1, v.LengthSquared));
            return (d - t * v).LengthSquared <= radius * radius;
        }

        static bool Wing(Point p, Point baseOfWing, Point fold, Point end, Point crest, double pad)
        {
            return Stroke(p, baseOfWing, fold, 112 + pad) || Stroke(p, fold, end, 43 + pad)
                || Stroke(p, crest, end, 54 + pad) || Stroke(p, baseOfWing, crest, 20 + pad);
        }

        internal bool Hit(Point p, double pad)
        {
            if (!ready) return false;
            // The horns, the space between the locks and the dress, and
            // the gaps between the wing spars are all part of one target.
            return Oval(p, face - new Vector(0, 67), 332 + pad, 330 + pad)
                || Oval(p, crown, 287 + pad, 158 + pad)
                || Near(p, hair0, pad) || Near(p, hair1, pad) || Near(p, hair2, pad)
                || Near(p, hair3, pad) || Near(p, hair4, pad) || Near(p, hair5, pad)
                || Oval(p, skirt, 344 + pad, 238 + pad)
                || Stroke(p, left, right, 89 + pad)
                || Wing(p, l0, l1, l2, lc, pad)
                || Wing(p, r0, r1, r2, rc, pad)
                || Stroke(p, waist, bend, 81 + pad) || Stroke(p, bend, end, 43 + pad);
        }
    }

    // The compositor and the input system both use screen pixels. Keep
    // negative monitor origins and reflect in local coordinates only once.
    internal sealed class ReturnTarget
    {
        readonly Rect box, work;
        readonly FlightOutline outline;
        readonly bool mirror;
        readonly double pad;
        internal readonly int Tick;

        internal ReturnTarget(Rect box, Rect work, bool mirror, FlightOutline outline, int tick)
        {
            this.box = box;
            this.work = work;
            this.mirror = mirror;
            this.outline = outline;
            Tick = tick;
            pad = Math.Max(86, 11 * Stage.H / Math.Max(1, box.Height));
        }

        internal bool Hit(int x, int y)
        {
            if (box.IsEmpty || box.Width <= 0 || box.Height <= 0 ||
                x < work.Left || x >= work.Right || y < work.Top || y >= work.Bottom)
                return false;
            double u = (x - box.Left) * Stage.W / box.Width;
            double v = (y - box.Top) * Stage.H / box.Height;
            return outline.Hit(new Point(mirror ? Stage.W - u : u, v), pad);
        }
    }
}
