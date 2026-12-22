using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    // One continuous profile drives both the collision samples and the drawing.
    // Coordinates are in the pet's own frame. Mirroring applies to the whole stage.
    internal sealed partial class Elastic
    {
        const int Last = 56;
        readonly Point[] left = new Point[Last + 1], right = new Point[Last + 1], line = new Point[Last + 1];
        readonly double[] bend = new double[Last + 1], smoothed = new double[Last + 1], inset = new double[Last + 1], midline = new double[Last + 1];
        static double Breadth(double t)
        {
            double neck = .694 + .203 * Ink.Smooth(t / .141) - .071 * Ink.Smooth((t - .146) / .255);
            double pad = .203 * Ink.Smooth((t - .33) / .425);
            double a = Ink.Clamp((t - .778) / .222);
            return (neck + pad) * Math.Sqrt(Math.Max(0, 1 - a * a));
        }
        double Sway(Point end)
        {
            double dy = Math.Max(1, end.Y - Root.Y);
            double lag = middle.P.X - Ink.Blend(Root.X, end.X, .445);
            return Ink.Clamp(lag, -.21 * dy, .21 * dy);
        }
        double SpineX(Point end, double radius, double t, double lag)
        {
            double t2 = t * t * (3 - 2 * t);
            return Ink.Blend(Root.X, end.X, .55 * t + .45 * t2) +
                lag * Math.Sin(Math.PI * t) * (.87 - .46 * t) + radius * (.136 * Math.Sin(2 * Math.PI * t) +
                .055 * Ink.Smooth((t - .68) / .32));
        }
        // Local load on a single lock before the soft prop yields to it. Measuring
        // the free contour avoids cancelling a push as soon as a curl folds back.
        internal double PushAt(Point tuft)
        {
            if (!Attached || Radius < 2 || Load < .015 || Tip.Y <= Root.Y + 6)
                return 0;
            double z = Ink.Clamp((tuft.Y - Root.Y) / (Tip.Y - Root.Y));
            double a = Ink.Smooth((Tip.Y + 46 - tuft.Y) / 112) * Ink.Smooth((tuft.Y - Root.Y + 45) / 115);
            if (a <= 0)
                return 0;
            double margin = SpineX(Tip, Radius, z, Sway(Tip)) + Width * Breadth(z) - tuft.X;
            return a * Ink.Smooth((margin + 23) / (Radius * .67 + 32)) * (.14 + Load * .86) * (1 - .67 * Peel);
        }
        BrushHit Sweep(Point end, double r)
        {
            var hit = new BrushHit { Spot = end };
            if (edge.Empty || end.Y < 0 || end.Y < Root.Y + 7 || r < 2)
                return hit;
            double lag = Sway(end), sum = 0, x = 0, y = 0, max = 0;
            const int count = 38;
            for (int i = 1; i < count; i++)
            {
                double t = i / (double)count;
                double yy = Ink.Blend(Root.Y, end.Y, t);
                if (!edge.Touches(yy))
                    continue;
                double xx = SpineX(end, r, t, lag) + r * Breadth(t);
                double boundary = edge.At(yy);
                double into = xx - boundary;
                if (into <= 0)
                    continue;
                double weight = Ink.Clamp(into / (r * .85)) * Math.Min(1, t * 8);
                max = Math.Max(max, weight);
                x += boundary * weight;
                y += yy * weight;
                sum += weight;
                if (yy < Stage.AY + 185 && into > 15)
                    hit.High = true;
                hit.Extent += (end.Y - Root.Y) / count;
            }
            if (sum > 0)
            {
                hit.Spot = new Point(x / sum, y / sum);
                hit.Amount = Ink.Clamp(.74 * max + .26 * Math.Min(1, sum / 6));
            }
            return hit;
        }
        bool projected;
        double stepSeconds;
        internal void Contour(CostumeSurface actor)
        {
            if (projected || Tip.Y - Root.Y < 10 || Radius < 4)
                return;
            projected = true;
            edge.Fit(actor);
            edge.PrepareRim(stepSeconds);
            double length = Math.Max(1, Tip.Y - Root.Y), lag = Sway(Tip);
            double r = Math.Min(Radius, length * .56), width = r / Math.Max(1, Radius) * Width;
            for (int i = 0; i <= Last; i++)
            {
                double t = i / (double)Last;
                double y = Root.Y + t * length;
                double mid = SpineX(Tip, r, t, lag);
                double w = width * Breadth(t);
                double outer = mid + w;
                // A broad under-surface yields to the silhouette like a soft cushion.
                // A small underlap removes seams but the drawing is behind the actor.
                double near = edge.Rim(y) + 7 + Load * 13;
                double away = Math.Max(0, outer - near);
                double spread = 1 + .057 * Load * (1 - Peel) * Math.Sin(t * Math.PI);
                bend[i] = away;
                left[i] = new Point(outer - 2 * w * spread, y);
                right[i] = new Point(outer, y);
            }
            // The outside of the toy follows the major curves, without imitating
            // every lock of hair. The free tip can trail the hand on reversal.
            double limit = length / Last * .79;
            for (int i = 1; i <= Last; i++)
                bend[i] = Math.Max(bend[i], bend[i - 1] - limit);
            for (int i = Last - 1; i >= 0; i--)
                bend[i] = Math.Max(bend[i], bend[i + 1] - limit);
            // A round terminal lobe stays round even against a deep hem fold.
            for (int i = 42; i <= Last; i++)
                bend[i] = Math.Max(bend[i], bend[41] - limit * .07 * (i - 41));
            for (int i = 0; i <= Last; i++)
            {
                double s = 0, w = 0;
                for (int j = i - 10; j <= i + 10; j++)
                {
                    double a = 11 - Math.Abs(i - j);
                    s += bend[Desk.Mid(j, 0, Last)] * a;
                    w += a;
                }
                smoothed[i] = s / w;
            }
            for (int i = 0; i <= Last; i++)
            {
                double u = i / (double)Last;
                double deflect = smoothed[i];
                double page = deflect * .53 + bend[i] * .47;
                if (Load > 0)
                {
                    double y = right[i].Y;
                    double gap = edge.Rim(y) + 15 - right[i].X + page;
                    if (gap > 0)
                        page -= Math.Min(63, gap * .79) * Load * edge.Support(y) * Ink.Smooth(u * 8) * Ink.Smooth((1 - u) * 9);
                }
                double offset = Ink.Blend(smoothed[0], smoothed[48], Ink.Smooth((u - .028) / .86));
                double outer = Ink.Blend(offset, deflect, .37);
                double tip = Ink.Smooth((u - .72) / .275);
                inset[i] = Ink.Blend(page, deflect, tip);
                midline[i] = right[i].X - deflect;
                left[i].X -= Ink.Blend(outer, deflect, tip) + Math.Sin(u * Math.PI) * Load * r * .026 * Stroke;
            }
            for (int i = 0; i <= Last; i++)
            {
                int m = Math.Max(0, i - 1), p = Math.Min(Last, i + 1);
                right[i].X -= .52 * inset[i] + .24 * (inset[m] + inset[p]);
                midline[i] = Ink.Clamp(midline[i], right[i].X - 90, right[i].X + 90);
            }
            ProjectSilhouette();
        }
        static void Curve(StreamGeometryContext g, Point[] pts, int start, int end)
        {
            int step = start < end ? 1 : -1;
            for (int i = start + step; i != end; i += step)
                g.QuadraticBezierTo(pts[i], pts[i] + (pts[i + step] - pts[i]) * .5, true, true);
            g.LineTo(pts[end], true, true);
        }
        Point At(int index, double f)
        {
            return left[index] + (right[index] - left[index]) * f;
        }
        StreamGeometry Body()
        {
            var shape = new StreamGeometry();
            double lip = Math.Min(Travel * .076, Radius * .38);
            using (var g = shape.Open())
            {
                g.BeginFigure(left[0], true, true);
                g.BezierTo(At(0, .17) - new Vector(0, lip * .67), At(0, .74) - new Vector(0, lip), right[0], true, true);
                Curve(g, right, 0, Last - 1);
                Point end = At(Last, .5);
                double z = (Tip.Y - Root.Y) / Last;
                double half = (right[Last - 1].X - left[Last - 1].X) * .5;
                // Horizontal common tangent at the lowest point, including on recoil.
                g.BezierTo(At(Last - 1, .85) + new Vector(0, z * .63), end + new Vector(half * .38, 0), end, true, true);
                g.BezierTo(end - new Vector(half * .38, 0), At(Last - 1, .15) + new Vector(0, z * .63), left[Last - 1], true, true);
                Curve(g, left, Last - 1, 0);
            }
            return shape;
        }
        StreamGeometry Band(int start, int end, double a, double b, double bulge)
        {
            var shape = new StreamGeometry();
            for (int i = start; i <= end; i++)
            {
                double t = (i - start) / (double)(end - start);
                double u = Ink.Blend(a, b, t) + bulge * Math.Sin(Math.PI * t);
                if (u < .90 && u > .10)
                    u = Ink.Blend(u, u > .5 ? .684 : .315, sideView[i]);
                line[i] = At(i, u);
                if (u > .5 && u < .89)
                    line[i].X += (midline[i] - right[i].X) * .54;
            }
            using (var g = shape.Open())
            {
                g.BeginFigure(line[start], false, false);
                Curve(g, line, start, end);
            }
            return shape;
        }
        void Detail(DrawingContext d, double k)
        {
            // Narrow highlights travel along the material with the bend.
            d.DrawGeometry(null, Ink.P("4CC63259", 18 * k), Band(1, 54, .028, .045, -.002));
            d.DrawGeometry(null, Ink.P("59FFF0E5", 9 * k), Band(6, 11, .823, .837, .007));
            d.DrawGeometry(null, Ink.P("85FFE6DF", 12 * k), Band(32, 39, .806, .80, .023));
            d.DrawGeometry(null, Ink.P("87FFDBD7", 7 * k), Band(44, 49, .842, .830, .002));
            d.DrawGeometry(null, Ink.P("6BFFDED8", 8 * k), Band(37, 41, .154, .165, -.022));
            d.DrawEllipse(Ink.B("DDFFF1E5"), null, At(41, .796 - .146 * sideView[41]), 7 * k, 10 * k);
            d.DrawEllipse(Ink.B("BEFFF5ED"), null, At(42, .758 - .146 * sideView[42]), 4 * k, 5 * k);
            d.DrawEllipse(Ink.B("B6FFF2E2"), null, At(14, .824 - .14 * sideView[14]), 4 * k, 7 * k);
            if (Load > .03)
            {
                d.PushOpacity(Ink.Clamp(Load));
                d.DrawGeometry(null, Ink.P("72B83258", 26 * k), Band(5, Last - 1, .996, .993, .004));
                d.DrawGeometry(null, Ink.P("60FFD2CA", 11 * k), Band(15, Last - 5, .917, .912, .004));
                d.Pop();
            }
        }
        internal void Draw(DrawingContext d, CostumeSurface actor)
        {
            if (Travel < 14 || Radius < 4 || Tip.Y - Root.Y < 10)
                return;
            Contour(actor);
            double k = Ink.Clamp(Math.Min(Radius, (Tip.Y - Root.Y) * .45) / 240, .10, 1.36);
            var body = Body();
            d.PushClip(body);
            Material(d);
            Detail(d, k);
            d.Pop();
            d.DrawGeometry(null, Ink.P("662D49", 6.8 * Math.Min(1.16, k + .34)), body);
            if (Peel > .24)
            {
                d.PushOpacity(Ink.Clamp(Peel * .88));
                Ink.Star(d, At(48, .95), 17, "FFF3DB", Peel * 54);
                d.Pop();
            }
        }
    }
}
