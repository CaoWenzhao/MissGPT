using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        struct Arm
        {
            internal Point Shoulder, Elbow, Hand, Wrist;
            internal double Palm, Turn, Cross, Gather, Pin, Support, Bearing;
            internal double Unfurl, Heading, Reach, Floating, Soft, Close;
        }
        Arm armL, armR;
        double joinedSleeves, cradling;
        void ReadyArms()
        {
            // The other hand gathers the far cuff before the wipe, then
            // releases it a little after the near hand has left the cheek.
            cradling = p.Back && p.Dabbed ? E((p.Home - .144) / .72) * (1 - E((p.Wipe - .704) / .284)) : 0;
            FitBodice();
            armL = SolveArm(false);
            armR = SolveArm(true);
            // The higher hand clears the returning lower wrist. Its forearm
            // stays behind the same sleeve for the entire movement.
            double liftGrip = Arch(E((armL.Cross - .05) / .87)) * E((armR.Cross - .40) / .48);
            armR.Hand.Y -= unit * 10 * liftGrip;
            HoldFold();
            if (reconnect < 1)
                ReconnectSleeves();
            else if (LeavingHabit)
                FinishHabit();
            ClearKnuckles();
            // Picking and drawing use one wrist, also on interrupted poses.
            FitElbow(ref armR, true);
            FingerOnSeam();
            FitElbow(ref armL, false);
            var a = P(chestX + 6 * unit, chestY + 352 * unit);
            double gap = Math.Max((armL.Hand - a).Length, (armR.Hand - a).Length) / unit;
            joinedSleeves = 1 - E((gap - 25) / 27);
            if (p.Air != null && p.Air.Palms > 0)
                joinedSleeves = L(joinedSleeves, 1 - E((gap - 25) / 44), p.Air.Palms);
            if (gesture.Active || p.Edge > 0 || LeavingHabit)
            {
                double near = (armL.Hand - P(chestX - 18 * unit, chestY + 357 * unit)).Length;
                double far = (armR.Hand - P(chestX + 30 * unit, chestY + 347 * unit)).Length;
                joinedSleeves = 1 - E((Math.Max(near, far) / unit - 2.5) / 34);
            }
        }
        Matrix LiftedFold()
        {
            double u = armL.Pin;
            return Pin(350, 662, unit, unit * (.85 + .15 * u), 3.5 * dab - 2 + 13 * (1 - u), armL.Hand);
        }
        double supportFold;
        void HoldFold()
        {
            supportFold = cradling * E((p.Wipe - .141) / .234) * (1 - E((p.Wipe - .573) / .212));
            if (supportFold <= 0)
                return;
            // Her free fingers catch the lower turn of the lifted sleeve.
            // The target follows its rotation, even as the upper hand dabs.
            var edge = LiftedFold().Transform(P(390, 898));
            var hold = edge + new Vector(19, 5) * unit;
            Vector pull = (hold - armR.Hand) * supportFold;
            armR.Hand += pull;
            armR.Elbow += pull * .32;
            armR.Turn = L(armR.Turn, -12, supportFold);
        }
        // The near hand releases the other sleeve first. Her far palm then
        // supports her weight on the knee. Each wrist follows a curved path over
        // the hem, so a return step cannot replay the arms flung out on a trip.
        // Keep the lower wrist below the other one on the return as well.
        // A partial sit reverses from the current grip, without swapping sides.
        bool Latched
        {
            get
            {
                return p.Back && E(p.InitialFold) >= .88;
            }
        }
        Arm SolveArm(bool right)
        {
            double s = right ? 1 : -1, u = s * unit;
            var a = new Arm();
            double catchUp = E((p.Beat - (right ? .065 : .028)) / (right ? .302 : .253));
            double settle = p.Back ? E((p.Released - .064) / (right ? .393 : .277)) : 0;
            double release = p.Back ? E((p.Unwind - (right ? .058 : .018)) / (right ? .343 : .347)) : 0;
            double rise = p.Back ? E((p.Unwind - (right ? .58 : .29)) / (right ? .317 : .419)) : 0;
            double calm = p.Back ? E((p.Home - (right ? .04 : .19)) / (right ? .84 : .68)) : 0;
            double start = catchUp * (1 - calm);
            double foot = wall * (1 - fold);
            double flex = foot * (p.Foot + .42 * p.Compression);
            // One palm braces before the other. Keep both elbows flexed through
            // the catch and bring the hands back towards the collar separately.
            double take = E((p.StepPhase - (right ? .007 : .228)) / (right ? .405 : .418));
            double ease = E((p.StepPhase - (right ? .395 : .616)) / (right ? .516 : .382));
            double knock = take * (1 - ease) * p.Carry;
            double splay = E((p.StepPhase - (right ? .028 : .226)) / .372) * (1 - settle);
            a.Shoulder = Armhole(right);
            var rest = P(chestX + (s * 24 + 6) * unit, chestY + 352 * unit - s * 5);
            var flinch = P(chestX + (s * 73 - 3) * unit, chestY + (184 + s * 8) * unit);
            var stop = P(chestX + (s * 78 - 16) * unit - 6 * flex, chestY + (118 - s * 12) * unit + (right ? 3 : 9) * flex);
            var hand = Move(rest, Move(flinch, stop, splay), start);
            var elbow = Move(P(chestX + 92 * u, chestY + 226 * unit), P(chestX + 139 * u, chestY + 201 * unit), start);
            elbow = Move(elbow, P(chestX + (s * 127 - 30) * unit, chestY + (212 + s * 3) * unit + 6 * flex), splay);
            var guard = right ? P(chestX + 143 * unit, chestY + 76 * unit) : P(chestX - 161 * unit, chestY + 127 * unit);
            hand = Move(hand, guard, knock);
            elbow = Move(elbow, P(chestX + (right ? 159 : -183) * unit, chestY + (right ? 189 : 226) * unit), knock);
            // Yield a little at the leading shoulder. The trailing sleeve
            // follows the load instead of moving as a mirror of the first one.
            double tension = foot * (1 - settle) * splay;
            double soften = tension * (p.Compression + Math.Sin(p.Age * 3.4 + (right ? 0 : 1.2)) * .32);
            hand.Y -= unit * ((right ? 14 : 9) * Arch(take) * p.Carry + (right ? 10 : 4) * soften);
            elbow.Y += unit * (right ? 5 : 11) * soften;
            elbow.X += u * 4.8 * soften;
            hand.X -= s * unit * 9 * Arch(ease) * p.Carry;
            // Raise one wrist a little ahead of the other, then part the elbows.
            double free = Arch(catchUp) * (1 - settle);
            hand.X += u * 23 * free;
            hand.Y -= unit * 14 * free;
            elbow.X += u * 27 * free;
            elbow.Y += unit * 19 * free;
            double gather = E((fold - (right ? .062 : .034)) / (right ? .395 : .354));
            double cross = E((fold - (right ? .444 : .588)) / (right ? .391 : .395));
            if (p.Back)
            {
                double init = E(p.InitialFold);
                // Hold the original grip through the pause even when released
                // partway through gathering the skirt.
                if (Latched)
                    cross = E((init - (right ? .444 : .588)) / (right ? .391 : .395)) * (1 - release);
                gather = Math.Max(gather, E((init - .06) / .32) * (1 - rise));
            }
            double draw = E((fold - .18) / .50);
            double heel = Arch(gather);
            double axis = L(chestX - 19 * unit, kneesX, draw);
            // The hands travel around the outside before crossing the front.
            // Both elbows remain beyond the lateral seams of the folded skirt.
            double edgeY = L(chestY + 246 * unit, Math.Min(kneesY + 62 * unit, chestY + 278 * unit), draw);
            var onKnee = P(axis + u * (121 - 19 * draw), edgeY - unit * s * 5);
            var brace = P(axis + u * (155 + 6 * draw), L(chestY + 212 * unit, Math.Min(kneesY + 153 * unit, chestY + 244 * unit), draw));
            if (p.Back)
            {
                // Centre of mass comes forward, near hand already loose,
                // other hand planted. Keep the elbows down on the way home.
                var atWaist = P(chestX + (right ? 27 : -82) * unit, chestY + (right ? 275 : 214) * unit);
                var atSide = P(chestX + (right ? 85 : -152) * unit, chestY + (right ? 216 : 215) * unit);
                double restWeight = settle * (1 - calm);
                hand = Move(hand, atWaist, restWeight);
                elbow = Move(elbow, atSide, restWeight);
                double early = E(p.InitialFold) * E((p.Unwind - .19) / .33);
                if (!right)
                {
                    onKnee.X += 9 * early;
                    onKnee.Y -= 14 * early;
                    brace.X -= 5 * early;
                }
                else
                {
                    onKnee.X -= 7 * early;
                    onKnee.Y -= 5 * early;
                }
            }
            hand = Move(hand, onKnee, gather);
            elbow = Move(elbow, brace, gather);
            hand.X += u * 15 * heel;
            elbow.X += 14 * u * heel;
            // Far wrist slides in first. The near forearm travels below it
            // before it comes back up over the other sleeve.
            double squeeze = E((fold - .79) / .20) * (1 - .21 * p.Peek);
            Point wrap = P(kneesX - 123 * u + 3 * squeeze * u, kneesY + ((right ? 77 : 126) - 5 * squeeze) * unit);
            hand = Move(hand, wrap, cross);
            hand.Y += unit * (right ? -18 : 47) * Arch(cross);
            hand.X += u * (4 * Arch(cross) + 1.5 * cross * p.Peek);
            elbow = Move(elbow, P(kneesX + u * (155 - 2 * squeeze), kneesY + ((right ? 120 : 171) - 6 * squeeze) * unit), cross);
            elbow.X += 5 * u * Arch(cross);
            elbow.Y += 6 * unit * Arch(cross);
            SupportKnee(right, ref a, ref hand, ref elbow, gather, cross);
            double palm = splay * (1 - E((fold - .022) / .156));
            a.Palm = palm;
            a.Gather = gather;
            a.Cross = cross;
            double turn = L(58, 9, start);
            turn = L(turn, -66, palm);
            turn = L(turn, -4, gather);
            turn = L(turn, right ? -4 : -16, cross);
            turn = L(turn, 14, s == 1 ? knock * .15 : knock * .57);
            if (!right)
            {
                double arc = p.Wipe < 0 ? 0 : Arch(wipe);
                if (p.Back && p.Dabbed)
                {
                    double bundle = E((p.Home - .235) / .64) * (1 - E((p.Wipe - .21) / .46));
                    hand = Move(hand, P(chestX - 76 * unit, chestY + 198 * unit), bundle);
                    elbow = Move(elbow, P(chestX - 134 * unit, chestY + 232 * unit), bundle);
                    turn = L(turn, 1, bundle);
                }
                hand = Move(hand, P(rootX - 134 + 9 * dab, rootY + 83 - 11 * dab), wipe);
                elbow = Move(elbow, P(rootX - 137 + 6 * dab, rootY + 296 - 3 * dab), wipe);
                hand.X -= 13 * arc;
                hand.Y -= 8 * arc;
                elbow.X -= 32 * arc;
                turn = L(turn, -71, wipe);
                a.Pin = E((wipe - .19) / .70);
            }
            else if (cradling > 0)
            {
                double cup = E(wipe);
                hand = Move(hand, P(chestX + (-28 - 69 * cup + 4 * dab) * unit, chestY + (280 - 17 * cup - 4 * dab) * unit), cradling);
                elbow = Move(elbow, P(chestX + (106 + 8 * cup) * unit, chestY + (211 + 24 * cup) * unit), cradling);
                turn = L(turn, 11 - 16 * cup, cradling);
            }
            if (gesture.Kind == 1)
                AdjustCuff(right, ref hand, ref elbow, ref turn);
            if (gesture.Kind == 2)
                AdjustStud(right, ref hand, ref elbow, ref turn);
            if (p.Edge > 0)
                EdgeArms(right, ref hand, ref elbow, ref turn);
            if (p.Air != null)
                FlyingHands(right, p.Air, ref a, ref hand, ref elbow, ref turn);
            a.Elbow = elbow;
            a.Hand = hand;
            a.Turn = turn;
            return a;
        }
        static readonly Geometry restSnow = Ink.G("M454,1043 Q458,1004 497,996 Q508,995 517,1008 Q537,994 557,1001 Q584,1008 587,1037 L576,1055 Q565,1092 522,1125 Q488,1133 455,1065Z");
        static readonly Geometry palmLeft = Ink.G("M638,862 C632,844 642,830 654,839 Q645,813 661,810 L675,816 Q679,789 702,799 Q711,801 713,816 Q737,790 732,832 L727,843 C756,825 750,859 733,869 L707,891 Q676,910 651,885Z");
        static readonly Geometry whiteDab = Ink.G("M314,659 Q321,623 354,623 C394,625 424,651 429,692 L451,744 Q439,756 430,756 Q465,827 391,860 L396,920 Q389,941 342,962 Q318,973 286,955 Q244,938 270,896 Q231,843 265,798 Q255,731 311,696Z");
        static readonly Geometry closedFingers = Ink.G("M405,956 Q406,920 430,910 C460,895 488,918 492,930 Q496,941 487,945 Q490,959 478,962 Q478,973 467,974 Q461,985 448,977 L437,972 C423,983 402,978 405,956Z");
        static readonly Geometry holding = Ink.G("M858,751 Q891,728 918,730 Q952,732 946,756 Q960,766 949,779 Q954,797 936,800 Q934,821 905,807 L860,815 Q874,771 858,751Z");
        static double FistHeading(Arm a, bool right)
        {
            Vector v = a.Hand - a.Elbow;
            double forward = (right ? -1 : 1) * v.X;
            double aim = Math.Atan2(v.Y, Math.Max(16, forward)) * 180 / Math.PI;
            double weight = .55 * E((v.Length - 28) / 64) * E((forward + 24) / 48) * (1 - a.Floating);
            return L(a.Turn, Ink.Clamp(aim, -56, 66), weight);
        }
        static double OpenFingers(Arm a)
        {
            return E((a.Palm - .115) / .77);
        }
        // The wrist turns up underneath the curled fingers. Changing the
        // hand drawing must never change the point the cuff is sewn to.
        static double KnuckleAngle(Arm arm, bool right)
        {
            return L(FistHeading(arm, right), -59, E(arm.Palm / .61));
        }
        double PalmAngle(bool right)
        {
            return -4 - (right ? 5 : 11) * fling - 4 * p.Foot;
        }
        Point Join(Arm a, bool right)
        {
            double s = right ? -1 : 1;
            double angle = KnuckleAngle(a, right) * Math.PI / 180;
            var fist = a.Hand - new Vector(s * Math.Cos(angle), Math.Sin(angle)) * (30 * unit);
            var wrist = Move(fist, a.Hand + new Vector(-16, 55) * unit, a.Pin);
            double touch = E((RailGrip(right) - .50) / .43);
            if (a.Support > .001)
                wrist = Move(wrist, a.Hand + new Vector(-s * 34, -1) * unit, E(a.Support));
            if (a.Cross > .01)
                wrist = Move(wrist, a.Hand + new Vector(-s * 48, 14) * unit, E(a.Cross));
            wrist = Move(wrist, a.Hand + new Vector(-s * 7, 28) * unit, OpenFingers(a));
            if (a.Unfurl > .001)
            {
                // Swing the wrist around the hand on an arc. A straight
                // interpolation can pass through the centre of the palm.
                Vector folded = (wrist - a.Hand) / unit;
                double start = Math.Atan2(s * folded.X, folded.Y);
                double finish = -s * a.Heading * Math.PI / 180;
                if (a.Soft > 0 && finish - start > Math.PI)
                    start += Math.PI * 2;
                double theta = L(start, finish, a.Unfurl);
                wrist = a.Hand + new Vector(s * Math.Sin(theta), Math.Cos(theta))
                    * (L(folded.Length, 29, a.Unfurl) * unit);
            }
            return Move(wrist, a.Hand + (right ? new Vector(-13, 30) : new Vector(-24, 16)) * unit, touch);
        }
        SpriteMask PaintedHand(int id)
        {
            switch (id)
            {
                case 3:
                    return sprites.CuffCell(id, new Rect(626, 787, 137, 126), delegate (DrawingContext d)
                    {
                        Art(d, sprites.PoseMask(Pose.Squeeze).Tile, Sprites.Standing, palmLeft);
                    });
                case 4:
                    return sprites.CuffCell(id, new Rect(850, 719, 121, 109), delegate (DrawingContext d)
                    {
                        Art(d, sprites.PoseMask(Pose.Curl).Tile, Sprites.Nest, holding);
                    });
                case 5:
                    return sprites.CuffCell(id, new Rect(395, 893, 109, 100), delegate (DrawingContext d)
                    {
                        Art(d, sprites.PoseMask(Pose.Squint).Tile, Sprites.Standing, closedFingers);
                    });
                case 6:
                    return sprites.CuffCell(id, new Rect(443, 984, 151, 154), delegate (DrawingContext d)
                    {
                        Art(d, sprites.Expression("open"), Sprites.Standing, restSnow);
                    });
                case 7:
                    return sprites.CuffCell(id, new Rect(226, 610, 250, 370), delegate (DrawingContext d)
                    {
                        Art(d, sprites.Plate("pix-snow-wipe", Sprites.Dab), Sprites.Dab, whiteDab);
                    });
                case 8:
                    return sprites.CuffCell(id, new Rect(806, 565, 84, 116), delegate (DrawingContext d)
                    {
                        Art(d, sprites.Plate("pix-peek", Sprites.Edge), Sprites.Edge, highGrip);
                    });
                case 9:
                    return sprites.CuffCell(id, new Rect(797, 731, 101, 108), delegate (DrawingContext d)
                    {
                        Art(d, sprites.Plate("pix-peek", Sprites.Edge), Sprites.Edge, lowGrip);
                    });
                case 11:
                    return sprites.CuffCell(id, new Rect(-59, -64, 120, 119), LooseHand);
                default:
                    throw new ArgumentOutOfRangeException("id");
            }
        }
        // A short half-open drawing between the painted fist and palm.
        // The fingertips uncurl above a wrist that has already turned over.
        static void LooseHand(DrawingContext d)
        {
            var shape = Ink.G("M-28,27 Q-39,15 -40,0 Q-48,-24 -39,-25 Q-34,-26 -28,-17 L-30,-33 C-31,-47 -15,-47 -12,-37 L-9,-27 L-8,-42 C-6,-54 9,-52 9,-40 L10,-24 L15,-33 C21,-44 33,-36 29,-24 L25,-8 Q41,-23 48,-12 Q53,-5 39,6 Q30,15 23,27 Q-4,44 -28,27Z");
            d.DrawGeometry(complexion, Line("765063", 6.8), shape);
            d.PushClip(shape);
            d.DrawEllipse(C("77FFFBF4"), null, P(-2, -7), 28, 27);
            Cord(d, P(9, 16), P(9, 8), P(17, -1), P(28, -7), C("72D7949E"), 4.4);
            Cord(d, P(-27, 10), P(-19, 22), P(-12, 25), P(3, 21), C("68E9ABB0"), 7);
            d.Pop();
        }
        void Cuff(Arm arm, bool right, double reveal = 1)
        {
            double reach = RailGrip(right);
            double holding = E((reach - .653) / .205);
            if (holding >= .999)
            {
                EdgeGrip(arm, right);
                return;
            }
            if (arm.Pin > .43)
                return;
            bool spread = arm.Palm > .65;
            double s = right ? -1 : 1;
            double opening = Arch(OpenFingers(arm));
            double grip = E((arm.Cross - .52) / .35);
            double side = E((reach - .48) / .38);
            double size = unit * (1 - .066 * opening - .13 * side);
            if (arm.Unfurl > .001)
            {
                // The wrist stays stitched to the cuff while the thumb opens.
                // Composite both finger poses in one pass at the same pin.
                if (arm.Close > .001)
                {
                    FoldPalm(arm, right, size, reveal);
                    return;
                }
                double curl = 1 - arm.Unfurl;
                double facing = L(KnuckleAngle(arm, right) * s, arm.Heading, arm.Unfurl);
                var axis = Pin(0, 0, s * size * (.84 + .16 * curl), size, facing, arm.Hand);
                Place(PaintedHand(11), axis, reveal, other: PaintedHand(5),
                    shift: new Vector(448, 942), mix: curl);
                return;
            }
            if (arm.Palm > .265 && !spread)
            {
                double release = E((arm.Palm - .265) / .385);
                double tilt = L(-21, PalmAngle(right), release);
                Place(PaintedHand(11), Pin(0, 0, s * size, size * (.87 + .18 * release), tilt * s, arm.Hand));
                return;
            }
            if (arm.Support > .045)
            {
                RestingPalm(arm, right, E((arm.Support - .046) / .72));
                return;
            }
            int part = spread ? 3 : grip > .001 ? 4 : 5;
            double angle = spread ? PalmAngle(right) : L(KnuckleAngle(arm, right), 5 - 13 * arm.Cross, grip);
            var m = Matrix.Identity;
            m.Translate(spread ? -692 : part == 4 ? -905 : -448, spread ? -854 : part == 4 ? -771 : -942);
            m.Rotate(angle);
            m.Scale(size * s, size * (1 - .08 * opening));
            double pairWeight = E((joinedSleeves - .05) / .38);
            m.Translate(arm.Hand.X + (right ? -2 : -4) * unit * pairWeight, arm.Hand.Y - (right ? 7 : 16) * unit * pairWeight);
            double apart = E((1 - joinedSleeves - .43) / .246);
            // Rotate the knuckles continuously and sample both finger shapes
            // at the same wrist. The larger grip cell contains the entire fist.
            double opacity = apart * (1 - holding) * reveal;
            if (part == 4 && grip < .999)
                Place(PaintedHand(4), m, opacity, other: PaintedHand(5),
                    shift: new Vector(448 - 905, 942 - 771), mix: 1 - grip);
            else
                Place(PaintedHand(part), m, opacity);
            if (holding > .001)
                EdgeGrip(arm, right, holding);
        }
        void DrawGestures()
        {
            SleeveContact(armR, true);
            TurnedBell(armR, true, false);
            LiningToCuff(armR, true);
            TurnedBell(armR, true, true);
            // Each cuff and palm is composited once. A second translucent
            // pass here used to cut straight through the other sleeve.
            bool pair = p.Air != null && p.Air.Palms > .75 && joinedSleeves > 0;
            bool separate = !pair && joinedSleeves < .57;
            if (separate)
                Cuff(armR, true);
            SleeveContact(armL, false);
            TurnedBell(armL, false, false);
            LiningToCuff(armL, false);
            TurnedBell(armL, false, true);
            if (separate)
                Cuff(armL, false);
            if (pair)
                ClosePalms();
            else
                RelaxHands();
            if (armL.Pin > .001)
            {
                double u = armL.Pin;
                Place(PaintedHand(7), LiftedFold(), 1, 0, 0, u);
                if (supportFold > .001)
                {
                    ShadeFold(armR.Hand, armR.Wrist, 48, 10, .81 * supportFold);
                    Cuff(armR, true, supportFold);
                }
            }
        }
    }
}
