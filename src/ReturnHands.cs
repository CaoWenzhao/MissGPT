using System;
using System.Windows;
using System.Windows.Media;

namespace Lilac
{
    internal sealed partial class Puppet
    {
        // The palm passes through a loose fan and a tucked thumb before
        // the two painted hands meet. Each drawing has the same wrist mark.
        SpriteMask ReturnHand(bool closed) => sprites.CuffCell(closed ? 22 : 21,
            new Rect(-59, -64, 120, 119), d => PaintReturnHand(d, closed));

        static void PaintReturnHand(DrawingContext d, bool closed)
        {
            var shape = Ink.G(closed
                ? "M-27,26 Q-34,14 -34,-3 L-32,-29 Q-30,-42 -21,-37 C-21,-48 -13,-52 -6,-45 C0,-53 10,-48 12,-40 Q25,-43 27,-25 L29,-8 C40,-19 48,-9 41,3 Q37,13 23,27 Q-4,44 -27,26Z"
                : "M-28,27 Q-37,16 -38,0 L-40,-23 C-40,-31 -33,-34 -28,-26 L-27,-35 C-27,-47 -13,-49 -11,-34 L-9,-29 L-8,-42 C-7,-52 9,-53 10,-39 L11,-27 L14,-33 C18,-42 30,-39 29,-22 L27,-7 C41,-20 52,-10 43,3 Q30,19 23,27 Q-4,44 -28,27Z");
            d.DrawGeometry(complexion, Line("765063", 6.8), shape);
            d.PushClip(shape);
            d.DrawEllipse(C("78FFF9F1"), null, P(-2, -6), 28, 27);
            var stroke = C("BCDC9C9C");
            Cord(d, P(-26, 10), P(-18, 24), P(-12, 25), P(5, 22), C("64E5ABB0"), 7);
            Cord(d, P(9, 16), P(13, 8), P(18, 0), P(29, -7), C("92D498A3"), 4.5);
            if (closed)
            {
                Cord(d, P(-21, -37), P(-20, -29), P(-20, -25), P(-19, -21), stroke, 4.5);
                Cord(d, P(-6, -45), P(-6, -36), P(-5, -28), P(-5, -23), stroke, 4.5);
                Cord(d, P(12, -40), P(12, -33), P(12, -28), P(11, -22), stroke, 4.5);
            }
            d.Pop();
        }

        // The folded-hand plate uses the fingertips as its anchors, while
        // the flying drawing uses palm centres. Bring those anchors together
        // before handing over, so the fingers never double up on the sleeve.
        Point TurnPalm(Arm arm, bool right)
        {
            double ease = arm.Soft * E((.41 - Math.Max(armL.Floating, armR.Floating)) / .36);
            double x = right ? 18 : -31;
            double y = right ? 330 : 318;
            return Move(arm.Hand, P(chestX + unit * x, chestY + unit * y), ease);
        }

        void ClosePalms()
        {
            var plate = Pin(517, 727, unit, unit, 0, P(chestX, chestY));
            double joined = E((joinedSleeves - .38) / .56);
            if (joined >= .999)
            {
                Place(PaintedHand(6), plate);
                return;
            }
            // Draw the two palms into the same small region first. A single
            // premultiplied blend preserves the silhouette and the cuff ink.
            int x = (int)(loomW * .35);
            int width = loomW - 2 * x;
            int row = (int)(loomH * .53);
            int rows = (int)(loomH * .26);
            int start = (3 * Gutter + loomH + row) * loomW + x;
            if (palmPixels == null || palmPixels.Length < width * rows * 2)
                palmPixels = new int[width * rows * 2];
            for (int j = 0; j < rows; ++j)
                Array.Copy(sleevePixels, start + j * loomW, palmPixels, j * width, width);
            Cuff(armL, false);
            Cuff(armR, true);
            if (joined <= .001) return;
            for (int j = 0; j < rows; ++j)
            {
                Array.Copy(sleevePixels, start + j * loomW, palmPixels, (j + rows) * width, width);
                Array.Copy(palmPixels, j * width, sleevePixels, start + j * loomW, width);
            }
            Place(PaintedHand(6), plate);
            int f = (int)Math.Round(joined * 256);
            for (int j = 0; j < rows; ++j)
                for (int i = 0; i < width; ++i)
                {
                    int slot = start + j * loomW + i;
                    sleevePixels[slot] = StrandRig.Mix(palmPixels[(j + rows) * width + i], sleevePixels[slot], f);
                }
        }

        int[] palmPixels;

        void FoldPalm(Arm arm, bool right, double size, double opacity)
        {
            double s = right ? -1 : 1;
            double facing = arm.Heading;
            if (arm.Unfurl < 1)
            {
                double start = KnuckleAngle(arm, right) * s;
                double delta = Math.IEEERemainder(facing - start, 360);
                facing = start + delta * arm.Unfurl;
            }
            var m = Pin(0, 0, s * size * (.84 + .118 * arm.Close), size, facing, TurnPalm(arm, right));
            if (arm.Close < .5)
                Place(PaintedHand(11), m, opacity, other: ReturnHand(false), mix: 2 * arm.Close);
            else
                Place(ReturnHand(false), m, opacity, other: ReturnHand(true), mix: 2 * arm.Close - 1);
        }
    }
}
