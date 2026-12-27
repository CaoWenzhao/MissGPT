using System;
using System.Windows;

namespace Lilac
{
    internal sealed partial class Stage
    {
        internal readonly Flight Air = new Flight();
        internal bool CanLift => cfg.ShowWings && !Pulling && !UsingSpace && !startled && !InCostume;

        internal void StartLift(Point down, Rect area, Rect home)
        {
            LetGo();
            stayAtEdge = false;
            touchUntil = 0;
            awaitReturn = false;
            if (!Air.Active)
                puppet.LiftFrom(edgeBody);
            Air.Take(down, area, home, cfg.Mirror, EyeCenter.X);
        }

        // Shift the shoulder axis between the wing tips for the full stroke.
        // Release both grips before the air pose takes over at the screen edge.
        double AirIncline => Air.Weight * ((17 - 3.9 * Air.Climb + 4.75 * Air.Sail + 1.8 * Air.Beat) * Air.Bank
            - 6.1 * Air.Brake + 1.2 * Math.Sin(Air.Time * 2.92) * (1 - Air.Load));

        void AirBody()
        {
            double a = Air.Weight;
            centerShift = Ink.Blend(centerShift, Flight.Centre - AX, Air.Alignment);
            // The original pose has a small leftward tilt. Unroll it while
            // travelling. Keep the horizon much steadier than the shoulders.
            turn += a * (1.46 * lookX + 5.8 * Air.Load + 7.1 * Air.Facing - 3.6 * Air.Nestle + 1.8 * Air.Withdraw * Air.Regard
                + 1.5 * Air.Climb * Air.Facing + .92 * Air.Beat * Air.Bank) - AirIncline;
            // Look down briefly as the foot seeks the floor.
            turn += 1.12 * Air.Flare - 1.63 * Air.Drop;
            if (Air.Contact)
            {
                double dx = cfg.Mirror ? Flight.PointerInset : -Flight.PointerInset;
                var brow = new Point(AX + centerShift + dx, Flight.Brow);
                // She is still drifting into the touch. Match the actual
                // pointer tip when close, including the rounding at small DPI.
                if ((target - brow).Length < 94) brow = target;
                sparks.BrowTouch(brow, cfg.Mirror);
            }
        }
    }

    internal sealed partial class Puppet
    {
        Point heldL, heldR;
        bool liftingFromRail;
        internal void LiftFrom(bool rail)
        {
            liftingFromRail = rail;
            heldL = footL;
            heldR = footR;
        }

        void FlyingFeet(Flight air)
        {
            double a = air.Feet;
            if (liftingFromRail && air.Time < .44)
            {
                // During a cancelled pickup the feet can already be bearing
                // weight again. Ease the original footholds into the live
                // edge step before they take the skirt and hips with them.
                double transfer = E((air.Time - .065) / .375);
                footL = Move(heldL, footL, transfer);
                footR = Move(heldR, footR, transfer);
            }
            // Both shoe centres start in the local skirt frame. Their heights
            // and angles are independent. A direction change trades the lifted
            // knee for the other without exchanging the two shoes.
            var hem = p.NormalBody.Transform(P(529, 1243));
            double q = air.Trail, wind = air.Wind;
            double kick = Math.Sin(air.Time * 3.01 - .83);
            double forward = q * q;
            double relax = air.Carry;
            double bob = Math.Sin(air.PhaseAngle - 1.54);
            double idle = 1 - E(Math.Abs(q));
            double swivel = Math.Sin(air.Time * 2.35 - 1.16);
            double curl = idle * (22 + 14 * swivel - 9 * kick);
            // The window is recentered already. Apply the remaining local
            // displacement just once, particularly on a lift out of a peek.
            double centre = hem.X + (Flight.Centre - p.AirOrigin)
                - 66 * q - 51 * wind - 15 * air.Bank
                + 29 * air.Brake - 8 * kick - .55 * curl - 17 * air.Regard;
            double split = unit * (60 + 8 * forward + 2 * kick);
            double height = 120 - 27 * forward - 13 * air.Climb + 6 * bob + 6 * relax
                - 18 * air.Kick - 18 * air.Sail - 17 * air.Nestle + 7 * air.Withdraw;
            double scissor = (39 - 15 * air.Sail - 7 * air.Climb) * q
                + (19 * kick - 17 - 9 * swivel + 11 * air.Withdraw) * (1 - .84 * forward);
            // Keep the foot nearest the landing point below its partner as
            // forward momentum dies away. Do not swap the supporting side.
            scissor = L(scissor, 24 + 10 * q, air.Flare);
            double rocker = (27 + 10 * air.Sail) * q + 10 * wind - 6 * air.Brake
                + 3.8 * kick + 4.8 * swivel * idle + 4.2 * air.Regard;
            double lift = a * (.85 + .15 * a);
            // The ankle approaches the floor progressively even on a fast
            // downward drag. Leave room for the heel throughout the landing.
            var left = P(centre - split, SoftLimit(hem.Y + height - scissor, floor - 26, 32));
            var right = P(centre + split, SoftLimit(hem.Y + height + scissor, floor - 26, 32));
            // The origin shifts towards the corner before the feet extend.
            // The near shoe takes the load while the other toe is still up.
            double align = (air.Alignment - a) * (Flight.Centre - p.LaunchX);
            footL = P(L(footL.X, left.X, a) + align - 18 * air.LastToe,
                L(footL.Y, left.Y, lift) - 44 * air.LastToe);
            footR = P(L(footR.X, right.X, a) + align, L(footR.Y, right.Y, a));
            cuffLeft = L(cuffLeft, rocker - 8 + 23 * forward - 2.2 * bob - 3.2 * swivel * idle, a) - 13 * air.LastToe;
            cuffRight = L(cuffRight, rocker + 11 - 24 * forward + 2.2 * bob + .32 * curl, a);
            ankleX = (footL.X + footR.X) * .5;
        }

        void FlyingCloth(Flight air)
        {
            double a = air.Weight;
            double q = air.Trail;
            double gust = Math.Sin(air.PhaseAngle - 1.27);
            double kick = Math.Sin(air.Time * 3.01 - .83);
            double knees = hemX + 19 * q + 12 * kick + 6 * (1 - E(Math.Abs(q)));
            double flex = 22 + 31 * q * q + 6 * gust - 7 * air.Climb;
            kneeL = Move(kneeL, P(knees - 60, kneesY - flex - 17 * q + 6 * kick), a);
            kneeR = Move(kneeR, P(knees + 60, kneesY - flex + 17 * q - 6 * kick), a);
            hemX += a * (-23 * q - 12 * air.Wind + 8 * kick);
            hemY += a * (-29 - 16 * q * q + 13 * air.Climb + 8 * gust - 9 * air.Nestle);
            if (air.Drop > 0)
            {
                // The toes are down. The collar dips with the knees but the
                // hem is delayed behind the little compression of the body.
                hemY -= 21 * air.Drop + 10 * air.Lilt;
                hemX += 3 * air.Lilt;
            }
        }

        void FlyingHands(bool right, Flight air, ref Arm arm, ref Point hand, ref Point elbow, ref double turn)
        {
            double a = air.ArmWeight(right);
            double side = right ? 1 : -1;
            double soft = air.Nestle;
            double beat = Math.Sin(air.PhaseAngle - (right ? 1.10 : .72));
            double q = Ink.Clamp(.92 * air.Bank + .08 * air.Facing, -1, 1);
            arm.Reach = side * q;
            arm.Floating = a;
            double lead = E(side * q);
            double trail = E(-side * q);
            double ease = Math.Sin(air.Time * 2.66 + side * .82);
            // The leading forearm comes up in front of her. The other elbow
            // opens behind the ribcage to balance. Gather softly on approach.
            double reach = 56 + 6 * ease + 29 * air.Carry - 8 * soft + 12 * beat
                + lead * (184 + 19 * beat) + trail * (229 - 21 * beat);
            double rise = 182 - 11 * beat - 28 * soft + 14 * side + 7 * ease
                - 33 * air.Carry + trail * (53 + 22 * air.Climb)
                - lead * (50 + 29 * air.Climb - 15 * beat);
            double sweep = 130 + 9 * beat + 7 * ease + 23 * air.Carry
                + 88 * trail + 42 * lead;
            reach += (17 * lead + 34 * trail) * air.Sail + 22 * air.Kick;
            rise += (17 * lead - 35 * trail) * air.Sail - 23 * air.Kick - 39 * Arch(lead);
            double greeting = air.Withdraw * E(.5 + side * air.Regard * .68);
            double offer = (1 - air.Nestle) * greeting;
            reach += offer * 98;
            rise -= offer * (79 + 9 * ease);
            sweep += offer * 36;
            // Balance with a pair of open palms. As the second shoe lands,
            // the elbows relax first, then the hands meet at her apron.
            double balance = air.Flare;
            double softHands = air.Palms;
            double pivot = Arch(a) * softHands;
            reach = L(reach, 194 - 13 * side + 11 * beat, balance);
            rise = L(rise, 152 + 12 * side - 8 * beat, balance);
            sweep = L(sweep, 162 + 6 * side, balance);
            var grip = P(chestX + unit * (side * reach + 5), chestY + unit * rise);
            var outwards = P(chestX + side * unit * sweep,
                chestY + unit * (228 - 8 * beat - 25 * lead - 12 * trail + 4 * side));
            hand = Move(hand, grip, a);
            elbow = Move(elbow, outwards, a);
            hand.X += side * unit * 40 * pivot;
            hand.Y += unit * (22 + 6 * side) * pivot;
            elbow.X += side * unit * 18 * pivot;
            elbow.Y -= unit * 14 * pivot;
            arm.Unfurl = a * E((Math.Abs(q) + offer + balance - .08) / .68);
            arm.Heading = side * (L(42, 128, E(.5 - .61 * side * q)) + 8 * beat - 14 * air.Climb);
            arm.Heading = L(arm.Heading, side * (11 + 9 * ease), offer);
            arm.Heading = L(arm.Heading, side * (107 + 8 * beat), balance);
            // The wrists turn out, down and then in before the fingers
            // overlap. Keep them open all the way through the first turn.
            arm.Close = E((1 - a + .036) / .70) * softHands;
            arm.Soft = softHands;
            arm.Unfurl = L(arm.Unfurl, 1, softHands);
            arm.Heading = L(arm.Heading, side * (112 + 105 * E((1 - a + .09) / .94)), softHands);
            turn = L(turn, -21 - 5 * beat - 9 * soft - 47 * lead - 44 * trail, a);
        }
    }
}
