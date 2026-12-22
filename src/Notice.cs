using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Elastic
    {
        // Aim just inside the distinguishable part of the ribbon at her height.
        // Both joints lag the pointer; looking straight at the handle would
        // make her stare above it, while the end often swings below the screen.
        internal Point Track(Point eyes, out double gap)
        {
            var a = Closest(Root, middle.P, eyes);
            var b = Closest(middle.P, Tip, eyes);
            double weight = Ink.Smooth(.5 + ((a - eyes).Length - (b - eyes).Length) / 181);
            Point front = a + (b - a) * weight;
            gap = (front - eyes).Length - Width;
            var lead = front + (Tip - front) * .37;
            if (Attached)
                lead += (TouchPoint - lead) * Ink.Smooth(Load);
            return lead;
        }
        static Point Closest(Point a, Point b, Point eyes)
        {
            Vector ab = b - a;
            double t = Vector.Multiply(eyes - a, ab) / Math.Max(1, ab.LengthSquared);
            return a + ab * Ink.Clamp(t);
        }
    }
    internal sealed partial class Stage
    {
        double attentionFlash, alertEyes, shy, leanAway;
        void Attend(Point cursor, double dt)
        {
            double gap = 10000;
            bool free = Pulling && !startled;
            // The eyes move, then the head and finally the shoulders. Measure
            // approach from the planted stance to avoid chasing her own retreat.
            var eyes = new Point(AX + centerShift, AY + alignLift);
            Sight = Pulling ? ribbon.Track(eyes, out gap) : cursor;
            double t = now - grab;
            double shown = free ? Ease((t - .034) / .123) : 0;
            double surprise = shown * (1 - Ease((t - .343) / .40));
            double near = shown * Ease((610 - gap) / 327);
            double side = Ink.Clamp((eyes.X - Sight.X) / 218, -1, 1);
            alertEyes = EaseTo(alertEyes, Math.Max(surprise, .55 * shown + .45 * near), free ? 26 : 16, dt);
            attentionFlash = EaseTo(attentionFlash, Math.Max(surprise, near * .70), free ? 30 : 21, dt);
            shy = EaseTo(shy, near, near > shy ? 12.8 : 7.6, dt);
            leanAway = EaseTo(leanAway, near * side, near > Math.Abs(leanAway) ? 14 : 9, dt);
            Vector g = Sight - EyeCenter;
            double norm = Math.Max(Pulling ? 269 : 370, g.Length);
            lookX = EaseTo(lookX, g.X / norm, free ? 19 : 13, dt);
            lookY = EaseTo(lookY, g.Y / norm, free ? 19 : 13, dt);
        }
    }
    internal sealed partial class Sprites
    {
        static readonly Brush lipLight = Ink.B("EFA39D"), lipEdge = Ink.B("A25D6E");
        internal void Wonder(DrawingContext d, double amount)
        {
            if (amount < .022)
                return;
            double a = Ink.Smooth(amount);
            var tile = Cell("wonder", new Rect(0, 0, 35, 42), delegate (DrawingContext c)
            {
                c.DrawEllipse(lipEdge, null, new Point(17.5, 21), 10.5, 14.7);
                c.DrawEllipse(lipLight, null, new Point(17.5, 23), 5.1, 8.5);
            });
            double w = 10 + 7.5 * a, h = 8 + 13 * a;
            d.PushOpacity(Math.Min(1, amount * 2.4));
            d.DrawImage(tile, new Rect(490 - w, 649 - h, 2 * w, 2 * h));
            d.Pop();
        }
    }
}
