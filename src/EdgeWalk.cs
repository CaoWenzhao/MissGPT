using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Stage
    {
        double edge, groundShift;
        bool edgeBody;
        double edgeRate, stepFinish = -1;
        // Four short transfers. An interrupted transfer finishes on the next
        // pair of planted feet. Only then can the other foot lead her back.
        void EdgeClock(bool towards, double dt)
        {
            double goal = towards ? 1 : 0;
            if (edge == goal && edgeRate == 0)
            {
                stepFinish = -1;
                return;
            }
            double cruise = Pulling ? 1.65 : 1.14;
            double accel = Pulling ? 24 : 14.8, brake = Pulling ? 22 : 13.6;
            int n = Math.Max(1, (int)Math.Ceiling(dt * 240));
            double h = dt / n;
            for (int k = 0; k < n; k++)
            {
                if (stepFinish >= 0 && edgeRate * (goal - edge) >= 0)
                    stepFinish = -1;
                if (stepFinish < 0 && edgeRate * (goal - edge) < 0)
                {
                    double sign = Math.Sign(edgeRate);
                    // Include the braking distance when the foot is about to
                    // land. This keeps the very last fraction of a step intact.
                    double ahead = edge + sign * Math.Max(0, edgeRate * edgeRate / (2 * brake) - .009);
                    stepFinish = Ink.Clamp((sign > 0 ? Math.Ceiling(4 * ahead) : Math.Floor(4 * ahead)) * .25);
                }
                double dest = stepFinish >= 0 ? stepFinish : goal;
                double remain = dest - edge;
                double wanted = Math.Sign(remain) * Math.Min(cruise, Math.Sqrt(2 * brake * Math.Abs(remain)));
                double rate = Math.Abs(wanted) > Math.Abs(edgeRate) ? accel : brake;
                double oldRate = edgeRate;
                edgeRate = Approach(edgeRate, wanted, rate * h);
                double advance = h * .5 * (edgeRate + oldRate);
                if (Math.Abs(remain) < 1e-7 || advance * remain > 0 && Math.Abs(advance) >= Math.Abs(remain))
                {
                    edge = dest;
                    edgeRate = 0;
                    if (stepFinish < 0)
                        break;
                    stepFinish = -1;
                }
                else
                    edge = Ink.Clamp(edge + advance);
            }
        }
        double StepBeat
        {
            get
            {
                return Math.Sin(4 * Math.PI * edge);
            }
        }
        double StepRoll
        {
            get
            {
                return turn + shoulder + (Air.Active ? AirIncline : 0) - 9.8 * EdgeTilt - .67 * StepBeat;
            }
        }

        double EdgeTilt
        {
            get
            {
                return edgeBody ? Ease((edge - .19) / .8) : 0;
            }
        }
        // One scalar path works in both directions, including when the cursor
        // returns before she has quite finished getting back to the edge.
        void PositionEdge(double dt)
        {
            edgeBody = edge > 0 || Air.Active;
            if (!edgeBody)
                return;
            double releaseGrip = Air.Active ? (1 - Air.Weight) * (1 - .37 * Air.Weight) : 1;
            double tiltIn = EdgeTilt * releaseGrip;
            // The crown rises over the supporting foot and dips when both
            // shoes come down. The weight shift is towards the planted side.
            double rock = StepBeat * releaseGrip;
            double bob = -5.3 * rock * rock + 2.6 * Math.Sin(Math.PI * edge) * releaseGrip;
            double baseX = AX + groundShift;
            double x = AX + centerShift + headX + 1.9 * turn + 10.98 * shoulder - 3.4 * rock;
            double y = 537.22 + headY - 9 * tiltIn + bob - .934 * BodyLift;
            double angle = turn + shoulder - 9.8 * tiltIn - .67 * rock;
            var body = Matrix.Identity;
            const double z = CostumeSurface.Ratio;
            // Bank about the ribs in flight, keeping the hand-off to the
            // planted pose continuous when her weight returns to the shoes.
            if (Air.Active)
            {
                body.RotateAt(AirIncline, 521, 825);
                body.Translate(6 * Air.Facing * Air.Weight,
                    Air.Weight * (-6 + (9 - 5 * Air.Sail) * Air.Beat + 14 * Air.Load - 7 * Air.Kick));
                angle += AirIncline;
            }
            body.RotateAt(shoulder, 526, 1246);
            body.Translate(0, -BodyLift);
            body.Scale(z, z);
            body.Translate(baseX - 486 * z + (centerShift - groundShift) - 3.4 * rock, H - 13 - 1439 * z + bob);
            var head = Matrix.Identity;
            head.RotateAt(turn, 495, 692);
            double neck = Air.Active ? -28 * Air.Weight * Air.Facing : 0;
            head.Translate(headX + neck, headY);
            head.Append(body);
            var hair = Matrix.Identity;
            hair.RotateAt(turn + hairAngle, 498, 624);
            hair.Translate(headX + neck, headY + hairDown);
            hair.Append(body);
            if (Air.Active)
            {
                var eyes = head.Transform(new Point(486, 572));
                x = Ink.Blend(x, eyes.X, Air.Weight);
                y = Ink.Blend(y, eyes.Y, Air.Weight);
            }
            // The turning pose uses one blink for both eyes. Store both lids:
            // an interrupted step resumes with independently animated eyes.
            double open = Frame == Beat.Watch ? 1 - lid : 1 - SoftLids;
            var pose = new Posture
            {
                Eyes = new Point(x, y),
                Age = now,
                Roll = angle,
                LaunchX = baseX,
                RestX = baseX,
                Edge = edge * releaseGrip,
                Air = Air.Active ? Air : null,
                AirOrigin = AX + centerShift,
                Wipe = -1,
                Wide = Math.Max(alertEyes, Air.Attention * .69),
                Wonder = Math.Max(attentionFlash, Air.Attention * .58),
                Look = lookX,
                LookY = Ink.Blend(lookY, -1, eyeLift),
                OpenL = open * (1 - .82 * Air.Nestle),
                OpenR = open * (1 - .82 * Air.Nestle),
                EdgeFace = Frame == Beat.Soft ? (cue.Eyes ?? "open") : "open",
                NormalBody = body,
                NormalLocks = hair,
                NormalHead = head,
                Bind = 1 - Ease(edge / .30) * (Air.Active ? 1 - Ease(Air.Weight * 1.33) : 1)
            };
            art.Grid(cfg.Pixels);
            puppet.SetPose(pose, dt, art, cfg, locks, ribbon, false);
            BodyShift = puppet.Position.X - AX;
            alignLift = puppet.Position.Y - AY - 2.22 * pose.Bind;
        }
    }
    internal sealed partial class Puppet
    {
        // Four short steps. Each flight has its own arc; the shoe bearing
        // weight stays at the same desktop coordinate until the next landing.
        static double StepHeight(double f)
        {
            double lift = Arch(f);
            return lift * (.71 + .29 * lift);
        }
        void EdgeFeet(double t, double origin)
        {
            double a = E((t - .005) / .239), b = E((t - .256) / .238);
            double c = E((t - .506) / .238), d = E((t - .756) / .239);
            double l = .50 * (b + d), r = .50 * (a + c);
            double stepL = StepHeight(b) + StepHeight(d), stepR = StepHeight(a) + StepHeight(c);
            // Use the original texel origins at the join with the stationary
            // shoes. Each sole stays put until the other foot has landed.
            // Keep the existing step order during an interruption. On each
            // shoe's final swing, aim for its new landing instead of taking
            // another step with the same foot and exposing the top of the shin.
            double baseL = PlantedX(origin, unit, false), baseR = PlantedX(origin, unit, true);
            footL.X = L(baseL, Stage.W - 211, l) + (footL.X - baseL) * (1 - b);
            footR.X = L(baseR, Stage.W - 87, r) + (footR.X - baseR) * (1 - a);
            ankleX = (footL.X + footR.X) * .5;
            footL.Y = L(footL.Y, floor, b) - 25 * stepL;
            footR.Y = L(footR.Y, floor, a) - 27 * stepR;
            cuffLeft = (1 - b) * cuffLeft + 6.1 * stepL;
            cuffRight = (1 - a) * cuffRight - 5.6 * stepR;
        }
        static double ReachEdge(double phase, bool right)
        {
            return right ? E((phase - .14) / .662) : E((phase - .355) / .572);
        }
        // The two painted grips keep their different finger directions and
        // align to the forearm even as the free hand rotates back inwards.
        static readonly Geometry highGrip = Ink.G("M820,621 Q818,573 854,577 Q879,584 872,637 Q867,653 850,664 Q826,660 820,621Z");
        static readonly Geometry lowGrip = Ink.G("M811,781 Q818,741 860,747 Q883,764 866,805 Q841,827 825,825 Q808,818 811,781Z");
        void EdgeGrip(Arm arm, bool right, double opacity = 1)
        {
            double reach = RailGrip(right);
            var m = Pin(right ? 846 : 841, right ? 618 : 786, unit * (1 + .40 * (1 - reach)), unit, (1 - reach) * (right ? -48 : 81), arm.Hand);
            Place(PaintedHand(right ? 8 : 9), m, opacity);
        }
        void EdgeArms(bool right, ref Point hand, ref Point elbow, ref double turn)
        {
            double reach = ReachEdge(p.Edge, right);
            double bend = Arch(reach);
            // Fingers come to rest on the border. The upper hand stays on
            // the edge a beat after the lower hand lets go.
            hand = Move(hand, P(Stage.W - (right ? 21 : 26), right ? 626 : 755), reach);
            elbow = Move(elbow, P(right ? 1589 : 1489, right ? 802 : 849), reach);
            hand.X += (right ? -56 : 7) * bend;
            hand.Y -= (right ? 41 : 28) * bend;
            elbow.X += (right ? 38 : -14) * bend;
            if (right)
                elbow.Y += 6 * bend;
            turn = L(turn, right ? -77 : -13, reach);
        }
    }
    internal sealed partial class Sprites
    {
        internal void EdgeExpression(DrawingContext d, Posture p)
        {
            var tile = ResponsePlate(p.EdgeFace);
            if (p.Air != null && p.Air.Weight > .01)
            {
                FlyingPortrait(d, tile, p);
                return;
            }
            PortraitLayer(d, tile);
            int open = (int)Math.Round(Ink.Clamp(p.OpenL) * Steps);
            if (open < Steps)
                PetLids(d, tile, open, p.Look, p.LookY, p.Wide);
            else if (p.EdgeFace == "open" || p.EdgeFace == "happy")
            {
                Gaze(d, tile, p.Look, p.LookY, p.Wide);
                Wonder(d, p.Wonder);
            }
        }
    }
}
