using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    // Motion in the side locks is local to the stroke. Each row supplies one
    // guide strand pinned at the hairline or behind the sleeve. The free end can
    // turn both into the screen and along the path swept by the contact surface.
    internal sealed partial class StrandRig
    {
        const int N = 6;
        struct Anchor
        {
            internal readonly double Y, Root, End, Strength;
            internal Anchor(int y, int root, int end, double strength)
            {
                Y = y;
                Root = root;
                End = end;
                Strength = strength;
            }
        }
        // The six movable guides run from the temple down to the pooled hair.
        // The first and last rows pin horns, feet and the bottom of the cape.
        static Anchor[] Pins(params int[] data)
        {
            var p = new Anchor[N + 2];
            for (int i = 0; i < p.Length; i++)
                p[i] = new Anchor(data[i * 4], data[i * 4 + 1], data[i * 4 + 2], data[i * 4 + 3] * .01);
            return p;
        }
        static readonly Anchor[] neutral = Pins(
            365, 283, 192, 0, 470, 305, 173, 81, 591, 309, 149, 100, 729, 337, 168, 96,
            927, 277, 80, 97, 1110, 216, 81, 83, 1242, 214, 163, 69, 1344, 204, 159, 0);
        static readonly Anchor[] half = Pins(
            352, 384, 299, 0, 457, 418, 264, 80, 553, 423, 246, 95, 681, 350, 88, 72,
            816, 239, 72, 80, 987, 180, 80, 67, 1141, 150, 106, 45, 1204, 144, 115, 0);
        static readonly Anchor[] stepping = Pins(
            350, 390, 308, 0, 470, 402, 253, 74, 550, 387, 218, 101, 675, 327, 86, 67,
            768, 150, 60, 44, 865, 96, 47, 59, 1046, 114, 82, 48, 1155, 121, 104, 0);
        static readonly Anchor[] step = Pins(
            346, 413, 305, 0, 471, 439, 282, 78, 556, 430, 238, 94, 670, 342, 81, 70,
            759, 164, 40, 54, 856, 89, 24, 63, 1029, 117, 63, 41, 1124, 133, 104, 0);
        static readonly Anchor[] catchSide = Pins(
            354, 493, 364, 0, 463, 489, 322, 80, 546, 488, 302, 95, 666, 408, 108, 76,
            796, 327, 48, 86, 910, 221, 30, 68, 1040, 143, 83, 51, 1176, 138, 106, 0);
        static readonly Anchor[] wall = Pins(
            363, 499, 436, 0, 474, 549, 395, 89, 583, 556, 367, 102, 722, 529, 264, 88,
            827, 433, 125, 82, 977, 313, 101, 81, 1118, 245, 138, 58, 1223, 203, 125, 0);
        static readonly Anchor[] squeezed = Pins(
            372, 484, 445, 0, 496, 546, 401, 90, 611, 549, 358, 102, 784, 505, 266, 96,
            936, 367, 155, 90, 1068, 281, 111, 88, 1170, 222, 127, 65, 1254, 195, 140, 0);
        static readonly Anchor[] bending = Pins(
            429, 510, 468, 0, 556, 574, 394, 78, 669, 567, 402, 99, 806, 484, 327, 94,
            971, 382, 206, 74, 1083, 245, 160, 68, 1242, 160, 81, 58, 1360, 105, 61, 0);
        static readonly Anchor[] sinking = Pins(
            429, 510, 468, 0, 555, 564, 411, 78, 666, 566, 390, 98, 831, 491, 297, 93,
            983, 323, 205, 73, 1087, 233, 170, 61, 1222, 151, 103, 57, 1329, 108, 79, 0);
        static readonly Anchor[] kneel = Pins(
            426, 496, 449, 0, 565, 551, 390, 77, 688, 544, 382, 96, 859, 481, 396, 84,
            980, 386, 264, 78, 1133, 247, 128, 74, 1281, 162, 40, 61, 1390, 136, 47, 0);
        static readonly Anchor[] curled = Pins(
            390, 535, 441, 0, 527, 591, 416, 84, 620, 574, 389, 99, 714, 478, 275, 97,
            856, 367, 147, 87, 980, 272, 39, 77, 1102, 209, 66, 66, 1186, 167, 106, 0);
        static readonly Anchor[] sitting = Pins(
            383, 483, 395, 0, 518, 501, 353, 84, 655, 496, 331, 93, 828, 435, 251, 91,
            997, 323, 151, 79, 1121, 231, 71, 83, 1277, 125, 37, 69, 1355, 109, 47, 0);
        static readonly Anchor[] standing = Pins(
            356, 448, 347, 0, 474, 484, 323, 80, 593, 482, 319, 92, 741, 467, 195, 88,
            887, 323, 180, 79, 1031, 202, 128, 70, 1168, 147, 92, 47, 1240, 135, 103, 0);
        static Anchor[] For(Pose pose)
        {
            switch (pose)
            {
                case Pose.Half:
                    return half;
                case Pose.Slide:
                case Pose.Skid:
                    return stepping;
                case Pose.Step:
                    return step;
                case Pose.Catch:
                    return catchSide;
                case Pose.Wall:
                    return wall;
                case Pose.Look:
                case Pose.Squeeze:
                    return squeezed;
                case Pose.Bend:
                    return bending;
                case Pose.Sink:
                    return sinking;
                case Pose.Kneel:
                    return kneel;
                case Pose.Curl:
                case Pose.Curious:
                case Pose.Tuck:
                    return curled;
                case Pose.Seat:
                    return sitting;
                case Pose.Settle:
                    return standing;
                default:
                    return neutral;
            }
        }
        Anchor[] pins;
        readonly double[] pressure = new double[N + 2], speed = new double[N + 2], drag = new double[N + 2], swing = new double[N + 2],
            load = new double[N + 2], linger = new double[N + 2], hold = new double[N + 2];
        static readonly double[] stiffness = { 0, 31, 34, 27, 22, 19, 16, 0 };
        double oldY, carry, weight;
        bool dirty;
        internal double Fold(int channel)
        {
            return pressure[channel];
        }
        internal double Drawn(int channel)
        {
            return drag[channel];
        }
        internal void Clear()
        {
            if (pins == null)
                return;
            pins = null;
            weight = carry = 0;
            for (int i = 1; i <= N; i++)
                pressure[i] = speed[i] = drag[i] = swing[i] = linger[i] = hold[i] = load[i] = 0;
        }
        internal void Step(double dt, Pose pose, Matrix frame, Elastic toy, bool inHand)
        {
            double v = pins == null ? 0 : Ink.Clamp((toy.Root.Y - oldY) / Math.Max(.001, dt) / 1030, -1, 1);
            oldY = toy.Root.Y;
            pins = For(pose);
            carry += (v - carry) * (1 - Math.Exp(-19 * dt));
            for (int i = 1; i <= N; i++)
            {
                Anchor p = pins[i];
                var tip = frame.Transform(new Point(p.End, p.Y));
                double amount = toy.PushAt(tip);
                if (amount > .11)
                {
                    linger[i] = .025 + .008 * i;
                    hold[i] = amount;
                }
                else if (linger[i] > 0)
                {
                    linger[i] -= dt;
                    amount = Math.Max(amount, hold[i] * .88);
                }
                load[i] = amount;
            }
            int steps = Math.Max(1, (int)Math.Ceiling(dt * 210));
            double h = dt / steps;
            for (int j = 0; j < steps; j++)
            {
                for (int i = 1; i <= N; i++)
                {
                    double q = stiffness[i];
                    double force = load[i] + .094 * (pressure[i - 1] + pressure[i + 1] - 2 * pressure[i]);
                    double damping = force > .13 ? 1.48 : .84;
                    speed[i] += ((force - pressure[i]) * q * q - damping * q * speed[i]) * h;
                    pressure[i] = Ink.Clamp(pressure[i] + h * speed[i], -.32, 1.06);
                    double along = load[i] * ((inHand ? carry : -.39) * .89 - .05);
                    double r = q * .93;
                    swing[i] += ((along - drag[i]) * r * r - 1.23 * r * swing[i]) * h;
                    drag[i] = Ink.Clamp(drag[i] + h * swing[i], -1, 1);
                }
            }
            weight = 0;
            for (int i = 1; i <= N; i++)
                weight = Math.Max(weight, Math.Abs(pressure[i]) + Math.Abs(drag[i]));
            dirty = true;
        }
    }
}
