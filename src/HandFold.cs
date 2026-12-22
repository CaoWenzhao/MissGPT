using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // The folded hands on the standing drawing are one painted shape.
        // Lift its two halves with the fingers for the first few pixels,
        // keeping the long cuffs behind them while they part.
        static readonly Geometry foldedBack = Ink.G("M447,1048 Q453,1011 492,997 Q508,994 524,1008 L504,1042 481,1094 Q460,1070 447,1048Z");
        static readonly Geometry foldedFront = Ink.G("M478,1070 Q497,1029 518,1008 Q540,989 561,1003 Q585,1011 590,1035 L578,1061 Q559,1097 526,1122 Q502,1127 478,1080Z");
        SpriteMask PartingFingers(bool right)
        {
            return sprites.CuffCell(right ? 20 : 19, right ? new Rect(468, 980, 132, 151) : new Rect(438, 988, 96, 112),
                delegate (DrawingContext d)
                {
                    Art(d, sprites.Expression("open"), Sprites.Standing, right ? foldedFront : foldedBack);
                });
        }
        void RelaxHands()
        {
            if (joinedSleeves <= .0001)
                return;
            var seal = Pin(517, 727, unit, unit, 0, P(chestX, chestY));
            if (joinedSleeves >= .9999)
            {
                Place(PaintedHand(6), seal);
                return;
            }
            double open = 1 - joinedSleeves;
            double pair = E(open / .23);
            double keep = 1 - E((open - .56) / .255);
            double lift = E(open / .55);
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                Point at = right ? armR.Hand : armL.Hand;
                Point home = P(chestX + (right ? 30 : -18) * unit, chestY + (right ? 347 : 357) * unit);
                var layer = seal;
                var drift = (at - home) * lift;
                layer.Translate(drift.X, drift.Y);
                Place(PartingFingers(right), layer, keep * E(pair / .70));
            }
            Place(PaintedHand(6), seal, 1 - E((pair - .43) / .57));
        }
    }
}
