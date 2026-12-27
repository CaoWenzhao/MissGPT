using System;
using System.Windows;

namespace Lilac
{
    internal enum FlightPhase { Ground, Lift, Follow, Return, Settle }

    // One clock drives the flight path, wing strokes and the secondary motion.
    // Position is the upper left of the small native window in desktop pixels.
    // Nothing in here reads the OS, so a recording can use the same controller.
    internal sealed partial class Flight
    {
        internal const double Centre = 804;
        // Leave room for the whole arrow below the contact point. At the
        // default 20% height its tail can reach an eye from the lower bangs.
        internal const double Brow = 281, PointerInset = 42;
        const double Tau = Math.PI * 2;
        Rect area, home;
        Vector handOffset, velocity, startSpeed;
        Point lastHand, stillAt, touchedAt, start, dropAt, contact, perch;
        double shiftAtLift, returnArc, approach;
        double LandingWeight => Ink.Blend(startWeight, 1, returnArc);
        bool resting, passing;
        double age, time, phase, quiet, touchAge, duration, side, sign;
        double power, weight, startWeight, airSpeed, climb, carry, warmth, attention;
        bool armed, fresh, touched;

        internal FlightPhase Phase { get; private set; }
        internal Point Position { get; private set; }
        internal bool Active => Phase != FlightPhase.Ground;
        internal bool Held => Phase == FlightPhase.Lift;
        internal bool Following => Phase == FlightPhase.Follow;
        internal bool Returning => Phase == FlightPhase.Return || Phase == FlightPhase.Settle;
        internal bool Passing => Following && passing;
        internal bool Contact { get; private set; }
        internal double Weight => weight;
        internal double Power => power;
        internal double Turn => sign * airSpeed;
        internal double Climb => climb;
        internal double PhaseAngle => phase;
        internal double Time => time;
        internal double Carry => carry;
        internal double Nestle => warmth;
        internal double Attention => attention;
        internal double Bob => .68 * Math.Cos(phase - .49) + .32 * Math.Sin(time * 3.19);
        // Ease the wrist through the middle of the stroke, without a
        // perceptible hold at either extremum.
        internal static double Stroke(double angle) =>
            angle + .107 * Math.Cos(angle) - .071 * Math.Sin(2 * angle);
        internal double Wave(double lag) => Math.Sin(Stroke(phase - lag));
        // Watch the landing spot, then look back to the hand while rising.
        // Limit the gaze vector first so a distant cursor cannot pull the
        // eyes across the whole face on the first frame of the transition.
        internal Point Aim
        {
            get
            {
                if (!Returning) return lastHand;
                Point floor = home.TopLeft + new Vector(home.Width * .5, H * .70);
                if (SinceLanding < 0) return floor;
                var face = home.TopLeft + new Vector(home.Width * (.5 + .096 * sign), H * .40);
                Vector gaze = lastHand - face;
                gaze *= Math.Min(1, .34 * H / Math.Max(1, gaze.Length));
                return floor + (face + gaze - floor) * Ease((age - .082) / .279);
            }
        }

        // The target, rib cage, knees and free ends do not all reverse in
        // one frame. Integrate on the same substeps as the native flight path.
        struct Follower
        {
            internal double Value;
            double rate;

            internal void To(double x, double hz, double damping, double dt)
            {
                rate += dt * (hz * hz * (x - Value) - 2 * damping * hz * rate);
                Value += dt * rate;
            }
        }

        Follower neck, bank, legs, silk;
        double steering;
        internal double Facing => Ink.Clamp(neck.Value, -1, 1);
        internal double Bank => Ink.Clamp(bank.Value, -1.06, 1.06);
        internal double Trail => Ink.Clamp(legs.Value, -1.10, 1.10);
        internal double Wind => Ink.Clamp(silk.Value, -1.11, 1.11);
        internal double Brake => Math.Tanh(2.21 * (Trail - Bank));
        internal double Load => Math.Abs(Bank);
        internal double Beat => Math.Sin(phase - 1.12);

        // A brisk push after release. The legs streamline in cruise, while
        // the wingbeat continues independently on a single unbroken clock.
        double run, sail, kick, retreat, regard;
        internal double Withdraw => retreat;
        internal double Regard => regard;
        internal double Sail => sail;
        internal double Kick => kick;
        void Rhythm(double rush, double dt)
        {
            double lift = Following ? Ease(age / .122) * (1 - Ease((age - .21) / .42)) : 0;
            kick = To(kick, lift, 19, dt);
            double calm = Following && touchAge < 0 && !resting ? Ease((rush - .44) / .44) * Ease((age - .33) / .51)
                * (1 - Ease((climb - .06) / .69)) * (1 - Ease(Math.Abs(Bank - Trail) * 2)) : 0;
            run = Math.Max(0, run + dt * (calm - (1 - calm) * 2.3));
            double arc = .5 - .5 * Math.Cos(run * 3.1);
            sail = To(sail, calm * Ease((arc - .21) / .77), 7.3, dt);
            if (Phase == FlightPhase.Return)
            {
                LandingBeat();
                return;
            }
            // Finish the last drive before the small recovery and fold.
            if (Phase == FlightPhase.Settle)
            {
                phase = (phase + Tau * Math.Min(age, dt) * FinalHz) % Tau;
                return;
            }
            tempo = 1.71 + .32 * rush + .084 * Math.Sin(time * 2.36)
                + .043 * Math.Sin(time * 3.61 + 1.5) + .28 * Math.Max(0, climb)
                + .32 * kick + .15 * Math.Abs(Brake) - .18 * carry - .082 * sail;
            phase = (phase + Tau * dt * tempo) % Tau;
        }

        void Articulate(double dt)
        {
            double vx = sign * Ink.Clamp(velocity.X / (1.39 * H), -1, 1);
            // The drag moves the window to make room for the wings on pickup.
            // Do not let that correction turn her away from the hand.
            double aim = Following ? sign * steering : vx;
            double watch = Following && (resting || touchAge >= 0) ? 1 : 0;
            double toward = Ink.Clamp(sign * (lastHand.X - Position.X - BrowX) / (.58 * H), -1, 1);
            double withdraw = touchAge < 0 ? 0 : Ease((touchAge - .42) / .37) * (1 - Ease((touchAge - 1.11) / .54));
            retreat = To(retreat, withdraw, 11, dt);
            regard = To(regard, watch * toward, 6.8, dt);
            // She backs out of the nuzzle while still looking at the pointer.
            // Otherwise the retreat looks like an immediate second chase.
            double free = (1 - .80 * carry) * (1 - warmth);
            double pace = (vx * .73 + aim * .27) * free * (1 - .76 * watch);
            double turn = (.71 * aim + .29 * vx) * (1 - watch) + .39 * regard;
            if (Returning)
            {
                double level = 1 - .94 * Flare;
                pace *= level;
                turn *= level;
            }
            neck.To(turn * free, 19, .90, dt);
            bank.To(pace, 12.9, .82, dt);
            // Let momentum carry the feet a little past the centre as she
            // checks her speed. The train and long hair settle last.
            legs.To(Bank * 1.16 - pace * .16, 10.1, .65, dt);
            silk.To(.44 * Bank + .56 * Trail, 8.6, .68, dt);
        }

        static double Ease(double u) => Ink.Smooth(u);
        static double To(double a, double b, double hz, double dt) => Ink.Blend(a, b, 1 - Math.Exp(-hz * dt));
        double H => home.Height;
        double BrowX => home.Width * (sign < 0 ? 1 - Centre / Stage.W : Centre / Stage.W);
        Point Bound(Point pos, double gap = 0)
        {
            return new Point(Ink.Clamp(pos.X, area.Left, Math.Max(area.Left, area.Right - home.Width)),
                Ink.Clamp(pos.Y, area.Top, Math.Max(area.Top, area.Bottom - H - gap)));
        }
        void Reset()
        {
            Phase = FlightPhase.Ground;
            Position = home.TopLeft;
            velocity = default;
            neck = bank = legs = silk = default;
            run = sail = kick = retreat = regard = 0;
            steering = catchTime = 0;
            body = caught = default;
            tempo = 1.71;
            age = time = phase = power = weight = airSpeed = climb = carry = warmth = attention = 0;
            touchAge = -1;
            passing = Contact = false;
        }

        // Keep the same hovering spot when zooming on the current display.
        // A deliberate change of monitor or home corner resets the flight.
        internal void Reframe(Rect work, Rect dock, bool mirror)
        {
            if (!Active || (area == work && home == dock)) return;
            Point centre = Position + new Vector(BrowX, H * .45);
            bool resized = Following && area == work && sign == (mirror ? -1 : 1);
            area = work;
            home = dock;
            if (!resized)
            {
                Reset();
                return;
            }
            Position = Bound(centre - new Vector(BrowX, H * .45), H * .05);
            perch = Position;
            touchedAt = lastHand;
            resting = true;
            touchAge = -1;
            velocity = default;
            passing = Contact = false;
        }

        // The drag threshold is cumulative from mouse-down. Horizontal skirt
        // drags and short vertical strokes over the head keep their old meaning.
        internal static bool LiftGesture(Vector movement, double height, bool onHead)
        {
            return -movement.Y >= Math.Max(14, height * (onHead ? .225 : .104)) &&
                -movement.Y > Math.Abs(movement.X) * (onHead ? 1.08 : .70);
        }

        internal void Take(Point hand, Rect work, Rect dock, bool mirror, double sourceX = Centre)
        {
            fresh = !Active;
            if (fresh)
            {
                area = work;
                home = dock;
                sign = mirror ? -1 : 1;
                side = sign;
                Reset();
            }
            // At touchdown the portrait has already moved back towards the
            // corner. Guide it back under the same grip during a re-lift.
            shiftAtLift = fresh || Returning ? sign * (sourceX - Centre) * home.Width / Stage.W : 0;
            if (Returning) CatchPose();
            Phase = FlightPhase.Lift;
            startWeight = weight;
            handOffset = Position - hand;
            resting = false;
            dropAt = lastHand = hand;
            age = 0;
            velocity = default;
            touchAge = -1;
            passing = Contact = false;
        }

        internal void Release(Point hand, bool allowLanding = true)
        {
            if (!Held) return;
            Point released = hand + handOffset;
            bool putBack = fresh && hand.Y > dropAt.Y - .045 * H;
            bool feetDown = released.Y + H >= area.Bottom - H * .10 && hand.Y - dropAt.Y > .055 * H;
            if (allowLanding && (putBack || (!fresh && (hand.Y >= area.Bottom - H * .06 || feetDown))))
            {
                GoHome();
                return;
            }
            Phase = FlightPhase.Follow;
            stillAt = lastHand = hand;
            armed = true;
            age = quiet = 0;
            touchAge = -1;
            velocity *= .24;
            side = hand.X > area.Right - H * 1.28 ? -1 :
                hand.X < area.Left + H * 1.28 ? 1 : sign;
        }

        internal void GoHome()
        {
            if (!Active || Returning) return;
            start = Position;
            double distance = (start - home.TopLeft).Length;
            if (Held && fresh && weight < .004 && distance < .005 * H)
            {
                Reset();
                return;
            }
            // When a short pickup is cancelled she is still over her shoes.
            // No second takeoff, rearward loop or full landing bounce.
            returnArc = Ease((distance / H - .21) / .61);
            // Lowering an already flying dragon just above the dock still
            // deserves a landing. Reserve the small put-down for a fresh grab.
            approach = Held && fresh ? returnArc : Math.Max(returnArc, Ease((weight - .69) / .31));
            startSpeed = velocity * returnArc;
            if (startSpeed.Length > H * 1.5)
                startSpeed *= 1.5 * H / startSpeed.Length;
            if (catchTime > 0 || WingSpread > weight + .001) CatchPose();
            PlanReturn(distance);
            Phase = FlightPhase.Return;
            age = 0;
            touchAge = -1;
            passing = Contact = false;
            startWeight = weight;
        }

        // Aim for her forehead first. Only after contact does she coast off
        // to one side. Choosing the exit from her approach direction avoids
        // backtracking if the cursor crosses to the opposite side of the desk.
        Point Target(Point hand, double dt)
        {
            if ((hand - stillAt).Length > .021 * H)
            {
                stillAt = hand;
                quiet = 0;
            }
            else quiet += dt;
            passing = false;
            // She waits to be picked up when the pointer approaches her,
            // instead of turning every attempt at a pat into another chase.
            if (resting)
            {
                var chest = perch + new Vector(BrowX, H * .45);
                if ((hand - chest).Length < H * .90 && (hand - touchedAt).Length < H * 1.12)
                    return perch;
                resting = false;
                armed = true;
            }
            // A standard Windows arrow points up and left even when the
            // character is mirrored. Let the tail fall between her eyes.
            var brow = new Point(hand.X - BrowX + PointerInset * H / Stage.H,
                hand.Y - Brow * H / Stage.H);
            var aim = Bound(brow, .036 * H);
            var gap = aim - Position;
            double distance = gap.Length / H;
            if (touchAge < 0 && Math.Abs(gap.X) > .28 * H)
                side = -Math.Sign(gap.X);
            if (hand.X > area.Right - H * 1.23 && hand.X > area.Left + area.Width * .5) side = -1;
            else if (hand.X < area.Left + H * 1.23 && hand.X < area.Left + area.Width * .5) side = 1;
            var rest = Bound(new Point(hand.X - BrowX + side * .66 * H, hand.Y - .143 * H), .12 * H);

            if (touchAge >= 0)
            {
                touchAge += dt;
                if ((hand - touchedAt).Length > .124 * H)
                    touchAge = -1;
                else
                {
                    if (!touched && touchAge >= .15)
                        Contact = touched = true;
                    if (touchAge > 1.77)
                    {
                        resting = true;
                        touchAge = -1;
                        return perch;
                    }
                    passing = true;
                    return contact + (perch - contact) * Ease((touchAge - .41) / 1.04);
                }
            }
            if (!armed && (hand - touchedAt).Length > .31 * H)
                armed = true;
            bool reachable = (brow - aim).Length < .045 * H;
            if (!reachable || !armed)
            {
                // The cursor may rest at an edge where she cannot fit above
                // it. Stay within reach there as well, without a false touch.
                if (quiet > .55 && (rest - Position).Length < .095 * H)
                {
                    resting = true;
                    touchedAt = hand;
                    perch = rest;
                }
                return rest;
            }
            double approach = Ease((quiet - .08) / .37);
            passing = quiet > .15 && distance < .71;
            if (age > .53 && quiet > .35 && distance < .055 && velocity.Length < .29 * H)
            {
                armed = touched = false;
                touchedAt = hand;
                touchAge = 0;
                contact = aim;
                perch = rest;
                return aim;
            }
            // Follow in a shallow arc. Look towards the cursor as the body
            // lags, then progressively take out the offset as it slows down.
            double trail = (1 - approach) * .32;
            double arch = Ease((distance - .16) / 1.26) * Ease(Math.Abs(gap.X) / (.75 * H));
            aim.X -= H * trail * Ink.Clamp(gap.X / H, -1, 1);
            aim.Y += H * (.40 * trail - .19 * arch);
            return Bound(aim);
        }

        void Glide(Point target, double dt)
        {
            Vector next = target - Position;
            double cap = Math.Max(1.51 * H, .19 * area.Width);
            double remaining = next.Length;
            if (remaining > .0001)
            {
                // A smooth speed cap preserves direction at arbitrary DPI.
                double speed = cap * Math.Tanh(remaining * 3.52 / cap);
                next *= speed / remaining;
            }
            steering = Ink.Clamp(next.X / (1.29 * H), -1, 1);
            velocity += (next - velocity) * (1 - Math.Exp(-7.15 * dt));
            Move(dt);
        }

        void Steer(Point target, double responsiveness, double speed, double dt)
        {
            var delta = target - Position;
            // Critically damped at the target, speed limited on long crossings.
            var desired = delta * (.5 * responsiveness);
            if (desired.Length > speed) desired *= speed / desired.Length;
            velocity += (desired - velocity) * (1 - Math.Exp(-2 * responsiveness * dt));
            Move(dt);
        }

        void Move(double dt)
        {
            var next = Position + velocity * dt;
            Position = Bound(next);
            if (Position.X != next.X) velocity.X = 0;
            if (Position.Y != next.Y) velocity.Y = 0;
        }

        internal void Step(double elapsed, Point hand, bool paused = false)
        {
            Contact = false;
            if (!Active || elapsed <= 0) return;
            int steps = Math.Max(1, (int)Math.Ceiling(elapsed * 180));
            Point prev = lastHand;
            for (int n = 1; n <= steps && Active; ++n)
                Integrate(elapsed / steps, prev + (hand - prev) * (n / (double)steps), paused);
            lastHand = hand;
        }

        void Integrate(double dt, Point hand, bool paused)
        {
            steering = 0;
            time += dt;
            age += dt;
            if (Held)
            {
                weight = Ink.Blend(startWeight, 1, Ease(age / .29));
                var lifted = hand + handOffset + new Vector(shiftAtLift * Ease(age / .29), 0);
                if (fresh && Math.Abs(shiftAtLift) > .30 * H)
                {
                    // Keep the cut edge against the bezel until she lets go.
                    // Feed the accumulated drag back into the target gradually,
                    // so there is no jump on the first unpinned frame.
                    double leave = Ease((weight - .43) / .57);
                    lifted.X = Ink.Blend(home.Left, lifted.X, leave);
                }
                Steer(lifted, 72, H * 14, dt);
            }
            else if (Following)
            {
                weight = Math.Max(weight, Ease((fresh ? time : age) / .30));
                if (paused)
                {
                    touchAge = -1;
                    passing = false;
                    velocity = default;
                    quiet = 0;
                    stillAt = hand;
                }
                else
                {
                    var target = Target(hand, dt);
                    double drift = .029 * Math.Sin(2.20 * time) + .013 * Bob;
                    target.Y += H * drift * (passing ? .15 : 1);
                    Glide(target, dt);
                }
            }
            else if (Phase == FlightPhase.Return)
                Approach(dt);
            else if (age >= SettleTime) { Reset(); return; }

            BalanceLanding(dt);
            double rush = Ink.Clamp(velocity.Length / (H * 1.5));
            double press = Held ? .66 : Following ? 1 : Ink.Blend(.66, 1, approach);
            double wing = press * Ease(WingSpread * 1.71);
            power = To(power, wing, 14, dt);
            carry = To(carry, Held ? 1 : 0, 10, dt);
            airSpeed = To(airSpeed, Ink.Clamp(velocity.X / (H * 1.42), -1, 1), 5.4, dt);
            climb = To(climb, Ink.Clamp(-velocity.Y / (H * 1.39), -1, 1), 5.9, dt);
            Rhythm(rush, dt);
            double cuddle = touchAge < 0 ? 0 : Ease(touchAge / .18) * (1 - Ease((touchAge - .43) / .42));
            warmth = To(warmth, cuddle, 18, dt);
            attention = To(attention, (Held || Following && age < .29) ? 1 : 0, 9, dt);
            Articulate(dt);
        }
    }
}
