using System;
using System.Windows;
using System.Windows.Media;

namespace Lilac
{
    internal sealed partial class Puppet
    {
        // When a new stroke interrupts the return, remember the pose that
        // actually reached the desktop, including a partially unfolded wrist.
        // Blend the endpoints in world space. The solver for the next gesture
        // keeps advancing so there is no pause, rewind or duplicate drawing.
        struct Interruption
        {
            internal double Time;
            internal Posture Pose;
            internal Point FootL, FootR;
            internal double AngleL, AngleR;
            internal Arm Near, Far;
        }
        Interruption prior;
        // The standing seamstress draws in local garment coordinates. On
        // interruption transfer those two joints once, before a new pose is
        // computed. Hands leave the earring or cuff without returning to rest.
        double habitUntil;
        Arm looseL, looseR;
        bool LeavingHabit
        {
            get
            {
                return habitUntil > p.Age;
            }
        }
        static Arm InStage(Arm arm, Matrix map)
        {
            arm.Hand = map.Transform(arm.Hand);
            arm.Elbow = map.Transform(arm.Elbow);
            return arm;
        }
        internal void FromHabit(Puppet source, Matrix map, double time)
        {
            if (source == null || source.joinedSleeves > .999)
                return;
            looseL = InStage(source.armL, map);
            looseR = InStage(source.armR, map);
            habitUntil = time + .30;
            leftSilk = source.leftSilk;
            rightSilk = source.rightSilk;
        }
        void FinishHabit()
        {
            double t = 1 - (habitUntil - p.Age) / .30;
            armL = ReconnectArm(looseL, armL, t * 1.06);
            armR = ReconnectArm(looseR, armR, t);
        }
        double reconnect = 1;
        internal Point Position
        {
            get
            {
                return p.Eyes;
            }
        }
        internal void KeepPose(double time)
        {
            ReadyArms();
            prior = new Interruption
            {
                Time = time,
                Pose = p,
                FootL = footL,
                FootR = footR,
                AngleL = cuffLeft,
                AngleR = cuffRight,
                Near = armL,
                Far = armR
            };
        }
        // The shoulders leave the edge before the last fingers uncurl. Carry
        // the actual grip into the cuffs and drapes on the same clock as the
        // hand. Never feed it back into EdgeArms or restart a walking step.
        double RailGrip(bool right)
        {
            if (p.Edge > 0)
                return ReachEdge(p.Edge, right);
            if (reconnect >= 1 || prior.Pose.Edge <= 0)
                return 0;
            double u = right ? (reconnect - .053) / .947 : reconnect * 1.08;
            return ReachEdge(prior.Pose.Edge, right) * (1 - E(u));
        }
        void Reconnect(ref Posture next)
        {
            reconnect = prior.Time <= 0 ? 1 : Ink.Clamp((next.Age - prior.Time) / .458);
            if (reconnect >= 1)
                return;
            var before = prior.Pose;
            double core = E(reconnect * 1.26), look = E(reconnect * 3.15);
            next.Eyes = Move(before.Eyes, next.Eyes, core);
            next.Roll = L(before.Roll, next.Roll, core);
            next.Lean = L(before.Lean, next.Lean, core);
            next.Depth = L(before.Depth, next.Depth, core);
            next.AtWall = L(before.AtWall, next.AtWall, core);
            next.Bind = L(before.Bind, next.Bind, core);
            if (before.Edge > 0)
            {
                // Bind is a weight on three transforms. Retain the previous
                // coordinate frames as well as their weight across the cut.
                next.NormalHead = BlendMatrix(before.NormalHead, next.NormalHead, core);
                next.NormalLocks = BlendMatrix(before.NormalLocks, next.NormalLocks, core);
                next.NormalBody = BlendMatrix(before.NormalBody, next.NormalBody, core);
                next.Wonder = L(before.Wonder, next.Wonder, look);
                next.Wide = L(before.Wide, next.Wide, look);
            }
            next.Wobble = L(before.Wobble, next.Wobble, core);
            next.LoadTransfer = L(before.LoadTransfer, next.LoadTransfer, core);
            next.Compression = L(before.Compression, next.Compression, core);
            next.OpenL = L(before.OpenL, next.OpenL, look);
            next.OpenR = L(before.OpenR, next.OpenR, look);
            next.Look = L(before.Look, next.Look, look);
            next.Peek = L(before.Peek, next.Peek, look);
            next.Wet = L(before.Wet, next.Wet, look);
        }
        void ReplantFeet()
        {
            if (reconnect >= 1)
                return;
            if (prior.Pose.Edge > 0)
            {
                double phase = prior.Pose.Edge - reconnect * Math.Max(.64, prior.Pose.Edge);
                if (phase > 0)
                    EdgeFeet(phase, prior.Pose.LaunchX);
                return;
            }
            // Finish the step already in the air before taking weight off
            // the supporting foot. A new stroke can arrive on either heel.
            bool outsideFirst = prior.FootR.Y < prior.FootL.Y - .3;
            double first = E(reconnect / .502), second = E((reconnect - .498) / .502);
            double l = outsideFirst ? second : first, r = outsideFirst ? first : second;
            double dl = Math.Min(28, Math.Abs(footL.X - prior.FootL.X) * .28);
            double dr = Math.Min(23, Math.Abs(footR.X - prior.FootR.X) * .24);
            footL = Move(prior.FootL, footL, l) - new Vector(0, dl * Arch(l));
            footR = Move(prior.FootR, footR, r) - new Vector(0, dr * Arch(r));
            // Subtract only the common vertical travel. Both feet can leave
            // the ground together once she is already sitting on her skirt.
            double tuck = E((fold - .64) / .31);
            double free = Math.Max(0, floor - Math.Max(footL.Y, footR.Y) - 34 * tuck);
            footL.Y += free;
            footR.Y += free;
            double overlap = Math.Max(0, 120 * unit - (footR.X - footL.X));
            double correction = outsideFirst ? E(reconnect) : 1 - E(reconnect);
            footL.X -= overlap * correction;
            footR.X += overlap * (1 - correction);
            cuffLeft = L(prior.AngleL, cuffLeft, l);
            cuffRight = L(prior.AngleR, cuffRight, r);
            ankleX = .5 * (footL.X + footR.X);
        }
        // Interpolating the two wrists independently can collapse the gap
        // during a second sit. Carry their midpoint normally but rotate the
        // line between the palms. Once the hands are on their knees the
        // nearer palm passes underneath again. At both ends of the arc
        // the offset is zero.
        void ReconnectSleeves()
        {
            Vector from = prior.Near.Hand - prior.Far.Hand;
            Vector to = armL.Hand - armR.Hand;
            armL = ReconnectArm(prior.Near, armL, reconnect * 1.08);
            armR = ReconnectArm(prior.Far, armR, (reconnect - .053) / .947);
            if (prior.Pose.Depth < .23 || from.Length < 10 || to.Length < 10)
                return;
            double t = E(reconnect);
            double a = Math.Atan2(from.Y, from.X), b = Math.Atan2(to.Y, to.X);
            if (prior.Pose.Depth < .695 && a < -Math.PI / 2)
                a += 2 * Math.PI;
            if (b < -Math.PI / 2)
                b += 2 * Math.PI;
            double turn = b - a;
            double weight = E((Math.Abs(turn) - .45) / 1.37) * E((prior.Pose.Depth - .23) / .14);
            if (weight <= .001)
                return;
            Vector straight = armL.Hand - armR.Hand;
            double clearance = unit * 90 * Arch(t);
            double radius = Math.Sqrt(straight.LengthSquared + clearance * clearance);
            double angle = a + t * turn;
            Vector curve = (new Vector(Math.Cos(angle), Math.Sin(angle)) * radius - straight) * weight;
            armL.Hand += curve * .54;
            armR.Hand -= curve * .46;
            armL.Elbow += curve * .144;
            armR.Elbow -= curve * .122;
        }
        static Arm ReconnectArm(Arm from, Arm to, double progress)
        {
            double f = E(progress);
            // The bodice has already blended into the new pose. A second
            // interpolation of the shoulder here would detach it from the collar.
            to.Elbow = Move(from.Elbow, to.Elbow, f);
            to.Hand = Move(from.Hand, to.Hand, f);
            to.Palm = L(from.Palm, to.Palm, f);
            to.Cross = L(from.Cross, to.Cross, f);
            to.Pin = L(from.Pin, to.Pin, f);
            to.Gather = L(from.Gather, to.Gather, f);
            to.Support = L(from.Support, to.Support, f);
            to.Turn = L(from.Turn, to.Turn, f);
            return to;
        }
    }
}
