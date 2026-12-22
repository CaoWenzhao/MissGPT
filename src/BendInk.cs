using System;
using System.Windows;

namespace Lilac
{
    internal sealed partial class Puppet
    {
        // Continue the two woven edges round the outside of the elbow. Use
        // only the arc away from BOTH bones. A circular end cap on either
        // sleeve would leave a line across the cloth when the arm bends.
        void BendInk(Arm arm)
        {
            Vector upper = arm.Shoulder - arm.Elbow;
            Vector lower = arm.Wrist - arm.Elbow;
            if (upper.LengthSquared < 1 || lower.LengthSquared < 1)
                return;
            double span = lower.Length / unit;
            upper.Normalize();
            lower.Normalize();
            double amount = E((1 - joinedSleeves) / .75) * E((Vector.Multiply(upper, lower) + .985) / .75);
            if (amount < .001)
                return;
            double sx = sleeveBox.Width / loomW / unit, sy = sleeveBox.Height / loomH / unit;
            double cx = (arm.Elbow.X - sleeveBox.Left) / unit, cy = (arm.Elbow.Y - sleeveBox.Top) / unit;
            double reach = 42 * (.974 + .079 * arm.Cross);
            double aa = .61 * Math.Max(sx, sy);
            double crease = amount * (1 - E((arm.Cross - .12) / .56));
            int backPlane = (loomH + 2 * Gutter) * loomW;
            int left = Math.Max(0, (int)((cx - 59) / sx)), rightX = Math.Min(loomW, (int)((cx + 59) / sx) + 1);
            int first = Math.Max(0, (int)((cy - 59) / sy)), end = Math.Min(loomH, (int)((cy + 59) / sy) + 1);
            int start = (Gutter + plane * (loomH + 2 * Gutter)) * loomW;
            for (int row = first; row < end; row++)
            {
                double y = (row + .5) * sy - cy, x = (left + .5) * sx - cx;
                int index = start + row * loomW + left;
                for (int col = left; col < rightX; col++, x += sx, index++)
                {
                    double back = x * upper.X + y * upper.Y, front = x * lower.X + y * lower.Y;
                    double arc = E((19 - Math.Max(back, front)) / 26);
                    // The ink on the inside belongs to a cloth crease, not a
                    // second silhouette. Taper it while it lies on the upper
                    // sleeve. Leave air gaps, cuffs and crossing arms untouched.
                    if (crease > 0 && front > 0 && front < .68 * span && back > 6 && back < 77)
                    {
                        double along = Math.Abs(x * upper.Y - y * upper.X);
                        double rim = Math.Abs(x * lower.Y - y * lower.X);
                        if (along < 40 && rim > 29 && rim < 54 && (uint)sleevePixels[index - backPlane] > 0xec000000)
                        {
                            double join = E((40 - along) / 24) * E((front + 1) / 18) * E((.68 - front / span) / .26);
                            int soften = (int)(134 * crease * join * E((rim - 29) / 8));
                            if (soften > 0)
                                sleevePixels[index] = StrandRig.Mix(0, sleevePixels[index], 256 - soften);
                        }
                    }
                    if (arc <= 0)
                        continue;
                    double radius = Math.Sqrt(x * x + y * y);
                    if (radius > reach + 11)
                        continue;
                    // A little reflected lavender below the taut outer edge.
                    double ink = E((3.65 + aa - Math.Abs(radius - reach)) / (2 * aa));
                    double bounce = E((12 - Math.Abs(radius - reach + 9)) / 11);
                    int src = sleevePixels[index];
                    if (bounce > 0 && (uint)src >= 0xC0000000)
                        src = StrandRig.Mix(src, unchecked((int)0xffdccbeb), (int)(76 * bounce * amount * arc));
                    if (ink > 0)
                    {
                        int dark = StrandRig.Mix(0, unchecked((int)0xff715686), (int)((139 + 42 * arm.Cross) * arc * ink * amount));
                        src = Over(dark, src);
                    }
                    sleevePixels[index] = src;
                }
            }
        }
    }
}
