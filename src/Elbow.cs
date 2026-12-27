using System;
using System.Windows;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // The hand owns the contact. The authored elbow supplies a preferred
        // direction, not permission to lengthen the arm. All distances here
        // are on the character's local grid, including during a seated turn.
        static double SoftLimit(double value, double maximum, double feather)
        {
            double gap = value - maximum;
            if (gap <= -feather)
                return value;
            if (gap >= feather)
                return maximum;
            double t = (gap + feather) / (2 * feather);
            return value - feather * t * t;
        }
        static Vector InsideReach(Vector v, double maximum, double feather)
        {
            double d = v.Length;
            return d < maximum - feather ? v : v * (SoftLimit(d, maximum, feather) / d);
        }
        // Two hands can reach the centre of the lap together if the pose
        // reverses before the overlap. Split the last bit of clearance between
        // them along the current approach. Neither palm changes lanes.
        void ClearKnuckles()
        {
            if (fold < .24)
                return;
            var delta = (armL.Hand - armR.Hand) / unit;
            double length = delta.Length;
            if (length >= 127 || length < 1)
                return;
            double space = -SoftLimit(-length, -91, 36) - length;
            var release = delta * (E((fold - .24) / .25) * unit * space / length);
            armL.Hand += release * .55;
            armR.Hand -= release * .45;
        }
        // A planar two-link solve can change which side of the wrist the
        // elbow occupies when the forearm turns towards the viewer. Carry
        // the crease around the wrist on an authored arc through that turn.
        static Vector AirCrease(Arm a, bool right, Vector wrist, Vector guide)
        {
            double side = right ? 1 : -1;
            double lead = E(a.Reach), trail = E(-a.Reach);
            double outwards = 76 - 151 * lead - 159 * trail + 32 * Arch(trail);
            double bend = 23 + 52 * lead + 32 * Arch(lead)
                - 86 * trail - 34 * Arch(trail);
            var lifted = wrist + new Vector(side * outwards, bend);
            double free = E((a.Floating - .16) / .59);
            return guide + (lifted - guide) * free;
        }
        void FitElbow(ref Arm a, bool right)
        {
            double side = right ? 1 : -1;
            var guide = (a.Elbow - a.Shoulder) / unit;
            var raised = E((a.Palm - .03) / .71);
            double across = E(a.Cross);
            // As a wrist comes toward the viewer, the elbow clears it on
            // the outside. The same construction works on the way down.
            double upper = 185 + 5 * across;
            double lower = 181 + 53 * across;
            double weight = E(reconnect * 2.5);
            Point saved = a.Elbow;
            for (int i = 0; i < 3; i++)
            {
                Vector wrist = (Join(a, right) - a.Shoulder) / unit;
                Vector joint = InsideReach(guide, upper, 20);
                if (a.Floating > .001)
                {
                    joint = AirCrease(a, right, wrist, joint);
                    // Allow foreshortening while still enforcing both maximum
                    // bone lengths. There is no division by a vanishing span.
                    for (int n = 0; n < 3; n++)
                    {
                        joint = InsideReach(joint, upper, n == 0 ? 16 : 1);
                        joint = wrist + InsideReach(joint - wrist, lower, n == 0 ? 16 : 1);
                    }
                    a.Elbow = Move(saved, a.Shoulder + joint * unit, weight);
                    continue;
                }
                // Keep the relaxed crease exactly where the source plate puts it.
                double opening = E((103 - (joint - wrist).Length) / 81);
                double reachBack = E((wrist.Y - 22) / 96);
                joint.X += side * opening * (29 + 14 * reachBack) * (1 - .6 * across);
                joint.Y += opening * (11 - 24 * E((wrist.Y - 98) / 114));
                joint.X += side * raised * (right ? 23 : 16);
                Vector toElbow = joint - wrist;
                double projected = toElbow.Length;
                if (projected < .25)
                {
                    toElbow = new Vector(side, 0);
                    projected = 1;
                }
                double far = 80 - 11 * across;
                double len = -SoftLimit(-projected, -far, 20);
                joint = wrist + toElbow * (len / projected);
                for (int k = 0; k < 3; k++)
                {
                    joint = InsideReach(joint, upper, k == 0 ? 10 : 1);
                    joint = wrist + InsideReach(joint - wrist, lower, k == 0 ? 11 : 1);
                }
                a.Elbow = Move(saved, a.Shoulder + joint * unit, weight);
            }
            ClearLap(ref a, right);
            a.Wrist = Join(a, right);
        }
    }
}
