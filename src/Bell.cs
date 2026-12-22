using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // As the near wrist reaches across the dress the bell opens towards
        // the viewer. Its return is inside the opening, behind the forearm.
        // The longer cascades are anchored to the upper arm in Flounce.cs.
        static readonly Brush bellLit = Silk("F4EAFD", "FFFBFE", "E7DBF6", 16);
        static readonly Brush bellFold = Silk("9879B0", "CAB2DD", "E9DFF9", 56);
        static void PaintBellLining(DrawingContext d)
        {
            var underside = Ink.G("M-130,19 C-83,30 -48,15 3,5 Q34,34 17,58 C-1,90 -41,77 -65,111 C-78,129 -107,112 -111,84 Q-112,46 -130,19Z");
            d.DrawGeometry(bellFold, Line("886B9C", 6.7), underside);
            d.PushClip(underside);
            Cord(d, P(-73, 114), P(-63, 77), P(12, 74), P(12, 32), C("70FFFFFF"), 14);
            Cord(d, P(-112, 67), P(-73, 78), P(-32, 55), P(-27, 26), C("598964A9"), 15);
            d.Pop();
        }
        static void PaintBellTurn(DrawingContext d)
        {
            const string top = "M-136,-24 C-99,-44 -67,-47 -33,-44 C-52,-3 -14,22 -40,54 C-55,73 -98,77 -83,102 Q-79,111 -64,108";
            const string edge = " C-87,129 -111,111 -111,91 Q-111,54 -138,36";
            var front = Ink.G(top + edge + " Q-156,9 -136,-24Z");
            d.DrawGeometry(bellLit, null, front);
            d.PushClip(front);
            Cord(d, P(-73, -43), P(-110, -17), P(-71, 16), P(-120, 57), C("709D81B8"), 11);
            Cord(d, P(-65, -42), P(-99, -8), P(-70, 18), P(-107, 57), C("C7FFFFFF"), 13);
            Cord(d, P(-89, 44), P(-72, 50), P(-45, 19), P(-47, 1), C("68B096C4"), 10);
            Cord(d, P(-113, 65), P(-92, 79), P(-116, 119), P(-76, 114), C("94A588C5"), 15);
            d.Pop();
            // The inner line ends in a soft crease before the crook.
            d.DrawGeometry(null, Line("69517F", 6.6), Ink.G("M-112,-34 Q-67,-48 -33,-44 C-52,-3 -14,22 -40,54 C-55,73 -98,77 -83,102 Q-79,111 -64,108" + edge));
            Cord(d, P(-141, 25), P(-149, 6), P(-141, -25), P(-111, -35), C("988367A1"), 5.6);
        }
        // Far cuff turned upwards. The outer fold rolls over the back of
        // the wrist. Its outline stays round even in a foreshortened view.
        static void PaintRaisedCuff(DrawingContext d)
        {
            var cuff = Ink.G("M-30,-138 C-58,-106 -41,-81 -60,-36 C-66,-21 -54,6 -47,21 Q-43,29 -34,28 C-37,-26 29,-32 36,-77 Q41,-110 34,-125 Q7,-139 -30,-138Z");
            d.DrawGeometry(bellLit, null, cuff);
            d.PushClip(cuff);
            Cord(d, P(-35, -141), P(-44, -94), P(-20, -97), P(-33, -35), C("80A68AC2"), 8);
            Cord(d, P(-39, -141), P(-42, -98), P(-11, -85), P(-24, -53), C("DAFFFFFF"), 11);
            Cord(d, P(-21, -148), P(-21, -111), P(7, -81), P(29, -75), C("AE86689F"), 8.1);
            Cord(d, P(0, -144), P(-5, -123), P(26, -112), P(43, -105), C("B18C6EAB"), 6);
            Cord(d, P(-60, -33), P(-37, -64), P(-41, -77), P(-46, -96), C("75DDCDEE"), 10);
            d.Pop();
            d.DrawGeometry(null, Line("604976", 7.4), Ink.G("M-27,-139 C-58,-106 -41,-81 -60,-36 C-66,-21 -54,6 -47,21 Q-43,29 -34,28"));
            d.DrawGeometry(null, Line("9477AB", 6.8), Ink.G("M-34,28 C-37,-26 29,-32 36,-77"));
        }
        void TurnedBell(Arm a, bool right, bool front)
        {
            double reach = RailGrip(right);
            double pressure = E((reach - .082) / .756);
            if (pressure < .001)
                return;
            Vector axis = a.Wrist - a.Elbow;
            double len = axis.Length;
            if (len < 1)
                return;
            if (right)
            {
                if (!front)
                    return;
                var raised = sprites.CuffCell(17, new Rect(-81, -159, 143, 220), PaintRaisedCuff);
                double angle = Math.Atan2(axis.X, -axis.Y) * 180 / Math.PI;
                double face = pressure * E((len / unit - 56) / 70);
                var m = Pin(0, 0, unit * (.66 + .34 * face), unit, angle, a.Elbow);
                Place(raised, m, E(face / .60), len / unit, -147);
                return;
            }
            axis /= len;
            Vector normal = new Vector(-axis.Y, axis.X);
            Vector thread = axis * Ink.Clamp(len / (unit * 158), .57, 1.05);
            Vector lower = (.33 * normal + new Vector(-.09, .68));
            var origin = a.Wrist - axis * 6 * unit;
            var transform = new Matrix(thread.X * unit, thread.Y * unit, lower.X * unit, lower.Y * unit, origin.X, origin.Y);
            var tile = front ? sprites.CuffCell(15, new Rect(-151, -53, 133, 205), PaintBellTurn) :
                sprites.CuffCell(16, new Rect(-111, -7, 162, 155), PaintBellLining);
            Place(tile, transform, E(pressure / .54), 0, 0, 1, 0, false, .22 + .78 * pressure);
        }
    }
}
