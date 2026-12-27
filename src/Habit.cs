using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    // These small idle gestures use the same shoulders, painted fingers,
    // double bell sleeves and hanging folds as the rest of the wardrobe.
    internal struct Habit
    {
        internal int Kind;
        internal double Time, Gain;
        internal Point Jewel;
        internal bool Active
        {
            get
            {
                return Kind != 0;
            }
        }
        internal double Exit;
        double Window(double on, double peak, double release, double end)
        {
            return Ink.Smooth((Time - on) / (peak - on)) * (1 - Ink.Smooth((Time - release) / (end - release)));
        }
        internal double Gate(double on, double peak, double release, double end)
        {
            return Gain * Window(on, peak, release, end);
        }
        internal double Hands(bool support, double on, double peak, double release, double end)
        {
            // First free the fingers that are actually touching the ornament
            // or the seam. Let the supporting elbow unfold a little later.
            double start = support ? .158 : .048, finish = support ? .998 : .926;
            return Window(on, peak, release, end) * (1 - Ink.Smooth((Exit - start) / (finish - start)));
        }
        internal double Pinch
        {
            get
            {
                return Kind == 1 ? Window(1.00, 1.23, 1.815, 2.08) * (1 - Ink.Smooth((Exit - .024) / .255)) : 0;
            }
        }
        internal double Tug
        {
            get
            {
                return Kind == 1 ? Gate(1.17, 1.625, 1.78, 2.16) : 0;
            }
        }
        internal double Attention
        {
            get
            {
                return Gate(.072, .49, 2.02, 2.78);
            }
        }
        internal double AttendEyes
        {
            get
            {
                return Window(0, .30, 1.92, 2.55) * (1 - Ink.Smooth(Exit / .27));
            }
        }
        internal double Stud
        {
            get
            {
                return Kind == 2 ? Window(1.05, 1.35, 1.60, 1.79) * (1 - Ink.Smooth(Exit / .255)) : 0;
            }
        }
        internal double Lower
        {
            get
            {
                return Math.Max(Ink.Smooth((Time - 1.67) / .36), Ink.Smooth(Exit / .32));
            }
        }
    }
    internal sealed partial class Stage
    {
        readonly Random quietClock = new Random(37041);
        double nextHabit = 12.37, stopHabit = -1;
        int lastHabit;
        Habit habit;
        // A gesture borrows both hands. Do not start in the middle of a step
        // or when the next automatic edge walk is already due.
        void IdleHands(double dt)
        {
            bool free = !Air.Active && Frame == Beat.Watch && !UsingSpace && !petting && !Near && cfg.IdleMode != 2;
            if (!habit.Active)
            {
                if (!free || now < nextHabit || now - lastAttention < 10 || edge > 0 || switching || snug > .01)
                    return;
                double cycle = (now + 5.7) % 24;
                if (cfg.IdleMode == 0 && (cycle < 5.65 || cycle > 20.62))
                    return;
                lastHabit = lastHabit == 1 ? 2 : 1;
                habit = new Habit { Kind = lastHabit, Gain = 1 };
                nextHabit = now + 35 + 17 * quietClock.NextDouble();
                stopHabit = -1;
            }
            if (!free && stopHabit < 0)
                stopHabit = now;
            if (stopHabit >= 0)
            {
                // Integrate remaining travel. A later mouse-down may shorten
                // the recovery but cannot teleport it part way down the arc.
                habit.Exit = Ink.Clamp(habit.Exit + dt / (UsingSpace ? .27 : petting ? .637 : .777));
                habit.Time += dt * (1 - Ease(habit.Exit / .26));
                habit.Gain = 1 - Ease(habit.Exit);
            }
            else
                habit.Time += dt;
            if (habit.Time > 3.13 || habit.Exit >= 1)
            {
                habit = new Habit();
                stopHabit = -1;
            }
        }
        double HabitTilt
        {
            get
            {
                return habit.Attention * (habit.Kind == 1 ? 2.8 : -3.8);
            }
        }
        Point IdleSight(Point cursor)
        {
            if (!habit.Active)
                return cursor;
            Vector incoming = cursor - EyeCenter;
            incoming *= Math.Min(1, 400 / Math.Max(1, incoming.Length));
            Vector goal = habit.Kind == 1 ? new Vector(35, 414) : new Vector(296, 162);
            return EyeCenter + incoming + (goal - incoming) * habit.AttendEyes;
        }
    }
    internal sealed partial class Sprites
    {
        Puppet seamstress;
        internal Puppet MovingSleeves
        {
            get
            {
                return usingHands ? seamstress : null;
            }
        }
        bool usingHands;
        internal void PoseHands(Habit pose, Prefs prefs, double age, double dt, double roll, double tx, double ty, double swing)
        {
            usingHands = pose.Active;
            if (!usingHands)
                return;
            if (seamstress == null)
                seamstress = new Puppet();
            var m = Matrix.Identity;
            m.RotateAt(swing, 697, 643);
            m.RotateAt(roll, 495, 692);
            m.Translate(tx, ty);
            pose.Jewel = m.Transform(new Point(697, 733));
            seamstress.HabitPose(this, prefs, pose, age, dt);
        }
    }
    internal sealed partial class Puppet
    {
        Habit gesture;
        internal void HabitPose(Sprites art, Prefs prefs, Habit pose, double age, double dt)
        {
            gesture = pose;
            floor = 1439;
            unit = 1;
            sprites = art;
            cfg = prefs;
            rootX = 486;
            rootY = 572;
            p = new Posture { LaunchX = rootX, RestX = rootX, Wipe = -1, Age = age };
            Joints(true);
            ReadyArms();
            leftSilk.Advance(armL, age, dt);
            rightSilk.Advance(armR, age, dt);
        }
        internal void HabitLayer(DrawingContext d, bool overHead)
        {
            if (overHead)
                SleevePlane(d, 1);
            else
                CostumeLayers(d, false);
        }
        void AdjustCuff(bool right, ref Point hand, ref Point elbow, ref double turn)
        {
            double show = gesture.Hands(true, .19, .97, 1.96, 2.77);
            double take = gesture.Hands(false, .52, 1.17, 1.81, 2.5);
            double smooth = gesture.Gate(1.16, 1.59, 1.77, 2.29);
            if (right)
            {
                // Raise the far cuff with its opening turned towards her.
                hand = Move(hand, P(chestX - 14 - 17 * smooth, chestY + 146 + 13 * smooth), show);
                elbow = Move(elbow, P(chestX + 126 - 3 * smooth, chestY + 208 + 11 * smooth), show);
                hand.X += (5 - 14 * gesture.Lower) * Arch(show);
                hand.Y -= 14 * Arch(show);
                turn = L(turn, -31 + 6 * smooth, show);
            }
            else
            {
                // Pinch on the seam. Move along the fabric instead of passing
                // through the other palm as the wrist comes back down.
                hand = Move(hand, P(chestX + 81 - 56 * smooth, chestY + 214 + 8 * smooth), take);
                elbow = Move(elbow, P(chestX - 109 - 12 * smooth, chestY + 238 + 7 * smooth), take);
                hand.X -= (39 - 14 * gesture.Lower) * Arch(take);
                hand.Y += (14 + 10 * gesture.Lower) * Arch(take);
                turn = L(turn, -27 + 3 * smooth, take);
            }
        }
        // Follow the real wrist after solving the supporting arm. Contact
        // starts beside the seam and moves toward the cuff as it gathers.
        void FingerOnSeam()
        {
            double hold = gesture.Pinch;
            if (hold <= .0001)
                return;
            Vector seam = armR.Elbow - armR.Wrist;
            var edge = new Vector(-seam.Y, seam.X) / Math.Max(1, seam.Length);
            double draw = gesture.Tug;
            var aim = armR.Wrist + seam * (.605 - .31 * draw) + edge * unit * (29 + 5 * draw);
            var pull = (aim - armL.Hand) * hold;
            armL.Hand += pull;
            armL.Elbow += pull * .23;
        }
        void AdjustStud(bool right, ref Point hand, ref Point elbow, ref double turn)
        {
            double reach = gesture.Hands(false, .235, 1.13, 1.77, 2.73);
            if (!right)
            {
                double clear = gesture.Hands(true, .27, .91, 1.93, 2.80);
                hand.X -= 36 * clear;
                hand.Y -= 12 * clear;
                elbow.X -= 15 * clear;
                turn -= 10 * clear;
                return;
            }
            // First clear the bodice. Then approach the bottom of the diamond.
            // The target is transformed with the moving ear rather than pinned
            // to a guessed screen position.
            double sweep = Arch(reach);
            Point grip = gesture.Jewel + new Vector(-4 + 5 * gesture.Stud, 16 - 14 * gesture.Stud);
            hand = Move(hand, grip, reach);
            hand.X -= (19 + 10 * gesture.Lower) * sweep;
            hand.Y += (-4 + 10 * gesture.Lower) * sweep;
            elbow = Move(elbow, P(chestX + 164, chestY + 147), reach);
            elbow.X += (71 - 11 * gesture.Lower) * sweep;
            elbow.Y -= (16 - 9 * gesture.Lower) * sweep;
            turn = L(turn, -83 + 7 * gesture.Stud, reach);
        }
    }
}
