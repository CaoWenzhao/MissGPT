using System;
using System.Windows;
namespace Lilac
{
    internal sealed partial class Elastic
    {
        // The broad face rotates toward the actor. The spectator sees the narrow
        // profile, with just enough of the upper surface to read the central groove.
        // Partial forward kinematics lets a free tip follow an already turned root.
        const int Rings = 10;
        static readonly double[] spreadFactor = Attenuation();
        static double[] Attenuation()
        {
            var fall = new double[Rings];
            fall[0] = 1;
            for (int j = 1; j < Rings; j++)
                fall[j] = fall[j - 1] * .79;
            return fall;
        }
        const double QuarterTurn = 1.335;
        readonly double[] twist = new double[Rings], angularSpeed = new double[Rings],
            forceAt = new double[Rings], desiredTwist = new double[Rings], sideView = new double[Last + 1];
        readonly double[] outerGuide = new double[Last + 1], pressedGuide = new double[Last + 1], maximumSpan = new double[Last + 1];
        bool retracting;
        internal double MaxRoll
        {
            get
            {
                double peak = 0;
                for (int i = 0; i < Rings; i++)
                    peak = Math.Max(peak, twist[i]);
                return peak * QuarterTurn * 180 / Math.PI;
            }
        }
        void ResetTwist()
        {
            Array.Clear(twist, 0, Rings);
            Array.Clear(angularSpeed, 0, Rings);
            for (int i = 0; i <= Last; i++)
                maximumSpan[i] = double.PositiveInfinity;
            retracting = false;
        }
        void Roll(double dt, bool released)
        {
            retracting = released;
            // Preserve orientation during withdrawal. Otherwise a narrowing
            // profile appears to inflate when the normal swings back into view.
            if (released)
                return;
            double length = Tip.Y - Root.Y;
            double lag = Sway(Tip);
            double response = Load * (1 - .81 * Peel);
            double peak = 0;
            for (int i = 0; i < Rings; i++)
            {
                double t = i / (double)(Rings - 1), y = Root.Y + t * length;
                double projected = SpineX(Tip, Radius, t, lag) + Radius * Breadth(t);
                double close = projected - edge.At(y);
                double local = Ink.Smooth((close + 216) / 270) * Ink.Smooth((y + 160) / 296);
                if (length < 70 || Drop < .43 || edge.Empty)
                    local = 0;
                forceAt[i] = local;
                peak = Math.Max(peak, local);
            }
            for (int i = 0; i < Rings; i++)
            {
                double influence = 0;
                for (int j = 0; j < Rings; j++)
                    influence = Math.Max(influence, forceAt[j] * spreadFactor[Math.Abs(j - i)]);
                double u = i / (double)(Rings - 1);
                double freedom = .43 + .57 * Ink.Smooth(u / .34);
                double align = .14 * peak + .86 * influence;
                double load = .35 + .65 * Ink.Smooth(response * 1.39);
                if (!Attached)
                    load *= 1 - Peel;
                desiredTwist[i] = freedom * align * load * (1 - .085 * Ink.Smooth((u - .86) / .14));
            }
            int n = Math.Max(1, (int)Math.Ceiling(dt * 170));
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < Rings; i++)
                {
                    double a = twist[Math.Max(0, i - 1)], b = twist[Math.Min(Rings - 1, i + 1)];
                    double torque = desiredTwist[i] - twist[i] + .64 * (a + b - 2 * twist[i]);
                    double stiffness = 21 - 6 * i / (Rings - 1.0);
                    angularSpeed[i] += (stiffness * stiffness * torque - 1.60 * stiffness * angularSpeed[i]) * dt / n;
                }
                for (int i = 0; i < Rings; i++)
                    twist[i] = Ink.Clamp(twist[i] + angularSpeed[i] * dt / n);
            }
        }
        double TurnAt(double t)
        {
            double u = Ink.Clamp(t) * (Rings - 1);
            int i = Math.Min((int)u, Rings - 2);
            return Ink.Blend(twist[i], twist[i + 1], u - i);
        }
        // Support function of the rotating elliptical section. Pin the contact
        // patch in world space; move the outside rim around it, not through it.
        static double Projection(double q)
        {
            double c = Math.Cos(QuarterTurn * q);
            double thin = .553 - .071 * q;
            return Math.Sqrt(c * c + thin * thin * (1 - c * c));
        }
        static double CreaseAt(double q)
        {
            double f = (.553 - .071 * q) * Math.Sin(QuarterTurn * q) / Projection(q);
            return .5 + .5 * f;
        }
        void ProjectSilhouette()
        {
            for (int i = 0; i <= Last; i++)
            {
                double t = i / (double)Last;
                double q = sideView[i] = TurnAt(t);
                double wide = Math.Max(0, right[i].X - left[i].X);
                double reduce = wide * (1 - Projection(q));
                // Rise along the free portion, roll around the near side when
                // pressed. Leave a small rounded pad at the terminal lobe.
                double pivot = .5 + .50 * Ink.Smooth((t + .02) / .24) * Ink.Smooth(.20 + Math.Max(Load, q) * 2.4);
                left[i].X += reduce * pivot;
                right[i].X -= reduce * (1 - pivot);
                midline[i] = Ink.Blend(midline[i], right[i].X, Math.Sqrt(q));
                outerGuide[i] = left[i].X;
                pressedGuide[i] = right[i].X;
            }
            for (int i = 1; i < Last; i++)
            {
                // Remove high-frequency changes of curvature around a tiny lock.
                // The inner contact stays local; the outer edge has a wider bend.
                double q = sideView[i];
                double sum = 0, inside = 0, weight = 0, iw = 0;
                int n = Math.Min(7, Math.Min(i, Last - i));
                for (int j = -n; j <= n; j++)
                {
                    double f = n + 1 - Math.Abs(j), g = Math.Max(0, 4 - Math.Abs(j));
                    sum += f * outerGuide[i + j];
                    weight += f;
                    inside += g * pressedGuide[i + j];
                    iw += g;
                }
                left[i].X = Ink.Blend(left[i].X, sum / weight, q * .94);
                right[i].X = Ink.Blend(right[i].X, inside / iw, q * .54);
            }
            // The last few sections form a rounded cap. Roll around the inside
            // rim only above it. Pivoting about a shrinking rim all the way down
            // leaves a sharp hook whenever the silhouette turns sideways.
            const int cap = Last - 8;
            double center = At(cap, .5).X, span = (right[cap].X - left[cap].X) * .5;
            double limit = (Tip.Y - Root.Y) / Last * .49;
            double slope = Ink.Clamp((center - At(cap - 3, .5).X) / 3, -limit, limit);
            for (int i = cap + 1; i <= Last; i++)
            {
                double u = (i - cap) / (double)(Last - cap);
                double amount = Ink.Smooth(u * 1.26);
                double round = center + slope * (Last - cap) * u * (1 - u * .5);
                double x = Ink.Blend(At(i, .5).X, round, amount);
                double r = Ink.Blend((right[i].X - left[i].X) * .5,
                    span * Math.Sqrt(Math.Max(0, 1 - u * u)), amount);
                left[i].X = x - r;
                right[i].X = x + r;
                midline[i] = Ink.Blend(midline[i], right[i].X, amount);
            }
            for (int i = 0; i <= Last; i++)
            {
                double wide = right[i].X - left[i].X;
                if (retracting && wide > maximumSpan[i])
                {
                    double half = (wide - maximumSpan[i]) * .5;
                    right[i].X -= half;
                    left[i].X += half;
                }
                maximumSpan[i] = Math.Max(0, right[i].X - left[i].X);
            }
            left[Last].X = right[Last].X = (left[Last].X + right[Last].X) * .5;
        }
    }
}
