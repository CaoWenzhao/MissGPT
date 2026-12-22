using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal enum Pose
    {
        Still, Startle, Squint, Slide, Step, Catch, Wall, Squeeze, Look, Settle, Kneel, Seat, Curl, Curious, Skid, Half, Bend, Tuck, Ready, Sink
    }
    internal sealed partial class Stage
    {
        Pose balance;
        readonly StrandRig locks = new StrandRig();
        readonly Puppet puppet = new Puppet();
        double leftSurface = -1, drive, push, lastRub = -10, walkAt = -1, seatAt = -1, wallAt = -1;
        double shutUntil = -1, motionAge, motionSpan, restAt = -1, bracedPath, foldAfter, footSwing;
        int reversals, peekEyes = 2;
        Vector strokeVector;
        bool wallReached;
        readonly Random decisions = new Random(603);
        internal Pose BodyPose
        {
            get
            {
                return balance;
            }
        }
        internal Point EyeCenter
        {
            get
            {
                return new Point(AX + BodyShift, AY + alignLift);
            }
        }
        internal int Trips
        {
            get; private set;
        }
        internal int Braces
        {
            get; private set;
        }
        internal int Sits
        {
            get; private set;
        }
        internal int OpenEyes
        {
            get
            {
                return peekEyes;
            }
        }
        internal double MovementTime
        {
            get
            {
                return motionAge;
            }
        }
        internal double CurrentDrive
        {
            get
            {
                return drive;
            }
        }
        internal bool AtWall
        {
            get
            {
                return wallReached;
            }
        }
        const double BracedAt = .675, CurledAt = 1.176, BottomAt = 1.53;
        double stanceX, walkFrom, walkPart, foldPart, fromWalk, fromFold, pauseTime, unfoldTime, returnTime;
        double openA = 1, openB = 1, peekLift, braceLean;
        double motionForEyes, travelForEyes, moistSince = -1;
        bool queuePat, queueHeld;
        Point queuePoint;
        bool InCostume
        {
            get
            {
                return balance != Pose.Still || Frame == Beat.Wipe;
            }
        }
        internal bool Seated
        {
            get
            {
                return foldPart * BottomAt >= CurledAt;
            }
        }
        double RecoveryDelay
        {
            get
            {
                return pauseTime + unfoldTime + returnTime;
            }
        }
        void ResetBalance()
        {
            balance = Pose.Still;
            stanceX = AX + centerShift;
            moistSince = -1;
            pressing = new PressPath();
            lastRub = restAt = seatAt = walkAt = wallAt = shutUntil = -1;
            wallReached = false;
            peekEyes = 2;
            motionForEyes = travelForEyes = 0;
            push = motionAge = motionSpan = bracedPath = footSwing = walkPart = foldPart = 0;
            peekLift = braceLean = 0;
            openA = openB = 1;
            queuePat = queueHeld = false;
            pauseTime = .32;
            unfoldTime = 0;
            returnTime = .25;
            reversals = 0;
            strokeVector = new Vector();
            // A varying amount of sustained motion rather than a timeout.
            foldAfter = 1.48 + decisions.NextDouble() * .77;
        }
        void MeasureGesture(Vector delta, double dt)
        {
            // Only the hand can apply an impulse. Pendulum overshoot and vertical
            // contact on their own never rewind or trigger a trip.
            double toward = delta.X - Math.Abs(delta.Y) * .56;
            drive = Math.Max(0, drive * Math.Exp(-dt / .169) +
                Math.Max(0, toward - dt * 328) + Math.Min(0, delta.X) * .65);
            drive = Math.Min(404, drive);
            bool loaded = Pulling && ribbon.Attached && startled;
            if (!HasTears && pressing.Update(loaded, ribbon.Load, ribbon.ContactLength, delta, dt))
                moistSince = now;
            if (!loaded)
                return;
            if (walkAt < 0 && drive > 102 && ribbon.Load > .31 && ribbon.ContactLength >= 42 && gripAt.X > 705)
            {
                walkFrom = EyeCenter.X;
                walkAt = Math.Max(now, hit + .091);
                Trips++;
            }
            // Real hand travel and direction changes drive the eyelids, feet and
            // seated reaction. Jitter and the energy of the returning spring don't.
            bool moving = delta.Length > Math.Max(1.22, dt * 59) && ribbon.ContactLength > 0;
            if (!moving)
            {
                if (restAt < 0)
                    restAt = now;
                if (now - restAt > .64)
                {
                    motionAge = motionSpan = 0;
                    reversals = 0;
                    strokeVector = new Vector();
                }
                return;
            }
            // Count deliberate, sustained movement independently of the stance.
            // A first touch, a single step or coming to rest never shuts her eyes.
            if (now - lastRub > .22)
                motionForEyes = travelForEyes = 0;
            double tick = Math.Min(.059, Math.Max(dt, now - lastRub));
            lastRub = now;
            restAt = -1;
            double distance = Math.Min(delta.Length, tick * 1850);
            bracedPath += distance;
            double travel = Math.Min(Math.Abs(delta.Y) + .33 * Math.Abs(delta.X), distance);
            motionForEyes += Math.Min(dt, travel / 167);
            travelForEyes += travel;
            if (motionForEyes >= 1.02 && travelForEyes >= 260)
            {
                shutUntil = now + .195;
            }
            if (!wallReached || seatAt >= 0 || now - wallAt < .13 || ribbon.Load < .32)
                return;
            motionAge += Math.Min(tick, distance / 193);
            motionSpan += distance;
            Vector direction = delta;
            direction.Normalize();
            if (strokeVector.Length > 55 && Vector.Multiply(strokeVector, direction) < -.56 * strokeVector.Length)
            {
                reversals++;
                strokeVector = direction * distance;
            }
            else
                strokeVector += direction * distance;
            if (strokeVector.Length > 125)
                strokeVector *= 125 / strokeVector.Length;
            if (motionAge >= foldAfter && motionSpan >= 825 && reversals >= 2)
            {
                seatAt = now;
                Sits++;
            }
        }
        // Hand-off between the prop and the body. Preserve fractional progress,
        // even for a release inside a step, and reverse only the distance travelled.
        void BeginRest()
        {
            if (leftSurface >= 0 || !startled)
                return;
            leftSurface = now;
            fromWalk = walkPart;
            fromFold = foldPart;
            pauseTime = .30 + .16 * fromWalk + .26 * Ease(fromFold);
            unfoldTime = fromFold <= 0 ? 0 : .34 + 1.23 * Math.Sqrt(fromFold);
            returnTime = .245 + .605 * Math.Sqrt(fromWalk);
        }
        void ResumePose()
        {
            if (leftSurface < 0)
                return;
            if (walkPart > 0)
                walkAt = now - walkPart * BracedAt;
            else if (walkAt >= 0)
            {
                walkAt = -1;
                wallReached = false;
                wallAt = -1;
            }
            if (foldPart > 0)
                seatAt = now - foldPart * BottomAt;
            else
                seatAt = -1;
            if (walkPart < 1)
            {
                wallReached = false;
                wallAt = -1;
            }
            leftSurface = -1;
            motionForEyes = travelForEyes = 0;
            lastRub = now;
            restAt = -1;
        }
        static double Gentle(double t)
        {
            t = Ink.Clamp(t);
            return t * t * t * (10 + t * (-15 + 6 * t));
        }
        static double Approach(double x, double target, double distance)
        {
            return x + Ink.Clamp(target - x, -distance, distance);
        }
        void BalanceStep(double dt)
        {
            var react = startled && (Frame == Beat.Shrink || Frame == Beat.Surprise || Frame == Beat.Peek);
            double age = now - hit;
            bool leaving = leftSurface >= 0;
            double off = leaving ? now - leftSurface : 0;
            push = EaseTo(push, react && !leaving ? ribbon.Load : 0, leaving ? 6 : 15, dt);
            balance = Pose.Still;
            peekEyes = 2;
            if (!react && Frame != Beat.Wipe)
            {
                locks.Clear();
                openA = openB = 1;
                PositionEdge(dt);
                return;
            }
            if (edgeBody)
            {
                puppet.KeepPose(now);
                edgeBody = false;
                edge = 0;
                edgeRate = 0;
                stepFinish = -1;
                peeking = false;
                centerShift = groundShift;
                stanceX = AX + groundShift;
            }
            if (age > .145 && now < shutUntil)
                peekEyes = 0;
            else if (shutUntil > 0 && age > .145 && now - shutUntil < .248)
                peekEyes = 1;
            double walked = walkAt < 0 ? -1 : now - walkAt;
            if (walked >= BracedAt && !wallReached && !leaving)
            {
                Braces++;
                wallReached = true;
                wallAt = now;
                bracedPath = 0;
            }
            double wipe = Frame == Beat.Wipe ? Ink.Clamp((now - beatTime) / 1.10) : -1;
            double rise = 0, home = 0;
            if (leaving)
            {
                rise = unfoldTime <= 0 ? 1 : Ink.Clamp((off - pauseTime) / unfoldTime);
                home = Ink.Clamp((off - pauseTime - unfoldTime) / returnTime);
                // Ankles, hands and spine share one reversible motion parameter.
                // The depth itself is eased in the joints, not again per drawing.
                foldPart = fromFold * (1 - rise);
                walkPart = fromWalk * (1 - home);
            }
            else
            {
                walkPart = Ink.Clamp(walked / BracedAt);
                foldPart = seatAt < 0 ? 0 : Ink.Clamp((now - seatAt) / BottomAt);
            }
            double depth = foldPart * BottomAt;
            bool atRest = leaving && off >= pauseTime;
            if (depth >= CurledAt)
                balance = peekEyes == 2 ? Pose.Curious : Pose.Curl;
            else if (depth >= .92)
                balance = Pose.Tuck;
            else if (depth >= .64)
                balance = atRest ? Pose.Seat : Pose.Kneel;
            else if (depth >= .385)
                balance = Pose.Bend;
            else if (depth >= .16)
                balance = Pose.Sink;
            else if (wipe >= 0)
                balance = Pose.Still;
            else if (atRest)
                balance = Pose.Settle;
            else if (walkPart >= 1)
            {
                if (now - wallAt < .075)
                    balance = Pose.Wall;
                else
                    balance = peekEyes == 2 ? Pose.Look : Pose.Squeeze;
            }
            else if (walkPart > 0)
            {
                balance = walkPart < .12 ? Pose.Ready : walkPart < .26 ? Pose.Half : walkPart < .42 ? Pose.Slide :
                    walkPart < .58 ? Pose.Skid : walkPart < .78 ? Pose.Step : Pose.Catch;
            }
            else
                balance = peekEyes == 2 ? Pose.Startle : Pose.Squint;
            double shutSpeed = dt / .085, openSpeed = dt / .118;
            // A single eyelid follows the passing cuff. Keep the far eye visible.
            double dab = wipe < 0 ? 0 : Ease((wipe - .233) / .15) * (1 - Ease((wipe - .47) / .22));
            double soften = leaving ? 0 : .23 * Ease((motionForEyes - .34) / .33) * (1 - Ease((now - lastRub - .06) / .15));
            double left = peekEyes > 0 ? 1 - .54 * dab - soften : 0, right = peekEyes > 1 ? 1 - soften : 0;
            openA = Approach(openA, left, openA < left ? openSpeed : shutSpeed);
            openB = Approach(openB, right, openB < right ? openSpeed : shutSpeed);
            peekLift = EaseTo(peekLift, .57 * Ease(openA) + .43 * Ease(openB), 10, dt);
            double load = push * (1 - Ease((now - lastRub - .05) / .29));
            footSwing = EaseTo(footSwing, (.56 + .44 * Math.Sin(bracedPath * .0063)) * load, 15, dt);
            double step = Ease(walkPart), fold = Ease(foldPart);
            double rollOut = leaving ? 1 - Ease(home) : 1;
            double start = Ease((age - .007) / .27);
            double attention = start * rollOut;
            double carried = leaving ? 1 - Ease(off / .30) : 1;
            double stride = leaving ? fromWalk : walkPart;
            // The body yields on the first knee, catches on the other, then
            // settles. These beats are continuous at a mid-step release.
            double braceBend = Math.Sin(Math.PI * Ease(stride / .36)) * carried;
            double landBend = Math.Sin(Math.PI * Ease((stride - .31) / .44)) * carried;
            double stagger = Math.Sin(Math.PI * Ease(stride)) * carried;
            // Decelerate against the edge, then let the shoulders come up once.
            // Keep this pulse running even if she is released upon landing.
            double wall = wallReached && wallAt >= 0 ? now - wallAt : 0;
            double impulse = wall > 0 ? Ease(wall / .105) * (1 - Ease((wall - .105) / .30)) : 0;
            double compression = wall > 0 ? Ease(wall / .158) * (1 - Ease((wall - .158) / .40)) : 0;
            double flinch = Math.Sin(Math.PI * Ink.Clamp(age / .32));
            double focusX = AX + centerShift;
            double releaseTo = AX + (cfg.IdleMode == 1 ? -39 : 32) + 30;
            double initial = walkAt < 0 ? focusX + 5 * push + flinch * 7 + noticeCarry * (1 - Ease((age - .034) / .342)) : walkFrom;
            if (leaving)
                initial = Ink.Blend(initial, releaseTo, Ease(home));
            if (wipe >= 0)
                initial = focusX;
            // Move the centre of mass over the feet before pushing off.
            double lifting = leaving ? Ease(fromFold) : 0;
            double forward = Gentle((rise - .036) / .59) * lifting;
            double transfer = Math.Sin(Math.PI * Ink.Clamp((rise - .054) / .70)) * lifting;
            double landing = Math.Sin(Math.PI * Ink.Clamp((home - .23) / .71)) * fromWalk;
            double dip = leaving ? Math.Sin(Math.PI * Ink.Clamp((off - .095) / .55)) : 0;
            double x = Ink.Blend(initial, W - 271, step) + 4 * impulse - 34 * fold - 7 * peekLift * fold -
                74 * forward * step - 43 * transfer - 18 * landing;
            double y = 538 + 24 * attention + 12 * push + 9 * flinch + 8 * braceBend + 11 * landBend + 6 * impulse +
                318 * fold - 15 * fold * peekLift + 1.7 * Math.Sin(now * 3.4) +
                9 * dip + 28 * transfer - 13 * landing + 9 * Math.Sin(Math.PI * Ink.Clamp((home - .70) / .30));
            // The gaze comes back first. Her chin then settles into the
            // supporting sleeve while the feet and skirt stay planted.
            double tuck = Ease((fold - .55) / .45);
            double breath = Math.Sin((now - hit) * 3.65);
            y += tuck * (3.0 * breath + 3.4 * peekLift * (1 - peekLift));
            double level = Ease((age - .03) / .134);
            double crossing = leaving ? Ease((home - .71) / .27) : 0;
            double homeX = focusX + headX + 1.9 * turn + 10.98 * shoulder;
            if (!leaving && age < .18)
                homeX = Ink.Blend(stanceX + noticeCarry, homeX, Ease((age - .066) / .114));
            double homeY = 537.22 + headY;
            x = Ink.Blend(homeX, x, level * (1 - crossing));
            y = Ink.Blend(homeY, y, level * (1 - crossing));
            if (wipe >= 0)
            {
                double nod = Math.Sin(wipe * Math.PI);
                x = homeX - 10 * nod;
                y = homeY + 10 * nod;
            }
            BodyShift = x - AX;
            alignLift = y - AY;
            // Flex the wrists before the elbows, then gather the arms around
            // the knees. The back locks lag the skull by a damped joint.
            braceLean = EaseTo(braceLean, step, 14, dt);
            double glance = leaving ? lookX : Ink.Clamp((Sight.X - x) / 605, -1, 1);
            double lean = shoulder + turn * (1 - attention) + attention * (1.15 + 1.64 * push) +
                2.55 * stagger - 1.35 * impulse + 2.2 * fold - 2.4 * peekLift * fold;
            lean += 1.24 * dip - 6.1 * transfer + 2 * landing - 2.4 * peekLift * attention;
            lean += tuck * (.42 * breath - .86 * peekLift);
            lean = Ink.Blend(shoulder + turn, lean, level * (1 - crossing));
            if (wipe >= 0)
                lean = shoulder + turn - 4.6 * Math.Sin(wipe * Math.PI);
            double bind = 1 - Ease((age - .018) / .20);
            if (leaving)
                bind = Math.Max(bind, dabbed ? Ease((wipe - .71) / .27) : Ease((home - .64) / .36));
            const double zoom = CostumeSurface.Ratio;
            var root = Matrix.Identity;
            root.Scale(zoom, zoom);
            root.Translate(focusX - 486 * zoom, H - 13 - 1439 * zoom);
            var torso = Matrix.Identity;
            torso.RotateAt(shoulder, 526, 1246);
            torso.Translate(0, -BodyLift);
            torso.Append(root);
            var scalp = Matrix.Identity;
            scalp.RotateAt(turn, 495, 692);
            scalp.Translate(headX, headY);
            scalp.Append(torso);
            var mane = Matrix.Identity;
            mane.RotateAt(turn + hairAngle, 498, 624);
            mane.Translate(headX, headY + hairDown);
            mane.Append(torso);
            var pose = new Posture
            {
                Bind = bind,
                NormalHead = scalp,
                NormalLocks = mane,
                NormalBody = torso,
                Eyes = new Point(x, y),
                Roll = lean,
                AtWall = step,
                Lean = braceLean,
                Depth = fold,
                Wobble = .62 * stagger,
                Foot = footSwing,
                WalkCycle = bracedPath * .0079,
                Look = glance,
                FocusX = lookX,
                LookY = lookY,
                Wide = alertEyes,
                Wonder = attentionFlash,
                OpenL = openA,
                OpenR = openB,
                Age = now,
                Home = home,
                Wipe = wipe,
                Wet = tears,
                Back = leaving,
                Peek = peekLift,
                Beat = age,
                LoadTransfer = transfer,
                Released = off,
                Unwind = rise,
                InitialFold = leaving ? fromFold : 0,
                StepPhase = stride,
                Carry = carried,
                FromWall = leaving ? fromWalk : 0,
                LaunchX = stanceX,
                RestX = releaseTo - 30,
                Compression = compression,
                Dabbed = dabbed
            };
            art.Grid(cfg.Pixels);
            if (age < .00001)
                puppet.FromHabit(art.MovingSleeves, torso, now);
            puppet.SetPose(pose, dt, art, cfg, locks, ribbon, Pulling);
            BodyShift = puppet.Position.X - AX;
            alignLift = puppet.Position.Y - AY;
        }
        void DrawBalance(DrawingContext d)
        {
            puppet.Paint(d);
            if (wallReached && leftSurface < 0)
            {
                double t = Ink.Clamp((now - wallAt) / .39);
                if (t > 0 && t < 1)
                {
                    d.PushOpacity(.87 * Math.Sin(Math.PI * t));
                    var p = new Point(W - 32, 198 - 30 * t);
                    d.DrawLine(Ink.P("FFF3CD", 9), p, p - new Vector(35, 49));
                    d.DrawLine(Ink.P("FFFAF3", 8), p + new Vector(16, -4), p + new Vector(19, -60));
                    d.Pop();
                }
            }
        }
    }
}
