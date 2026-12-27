using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal struct Posture
    {
        internal Point Eyes;
        internal Flight Air;
        internal double AirOrigin;
        internal double Edge, LookY, FocusX, Wide, Wonder;
        internal string EdgeFace;
        internal double Roll, AtWall, Lean, Depth, Wobble, Foot, WalkCycle,
            Look, OpenL, OpenR, Age, Home, Wipe, Peek, Beat, Wet;
        internal bool Back, Dabbed;
        internal double LaunchX, RestX, Bind, Compression;
        internal Matrix NormalHead, NormalLocks, NormalBody;
        internal double InitialFold, FromWall, Released, Unwind, LoadTransfer, StepPhase, Carry;
    }
    // One articulated actor spans the entire reaction. The same cloth panels,
    // ornaments, limbs, and locks are rendered at every depth, in both directions.
    // Coordinates refer to the desktop plane, with perspective along the shin.
    internal sealed partial class Puppet
    {
        double floor = Stage.H - 13;
        readonly DrawingGroup actor = new DrawingGroup();

        Posture p;
        StrandRig hair;
        Sprites sprites;
        Prefs cfg;
        RigidSurface bangs;
        Rect rearBox;
        double unit, headScale, faceScale, skullX, skullY, fold, wall, lean, fling;
        double rootX, rootY, hipsX, hipsY, ankleX, chestX, chestY, hemX, hemY, kneesX, kneesY;
        double sway, swingVelocity, trail, trailV, oldEye, oldTime, oldHead, spin, spinV;
        double cuffLeft, cuffRight, bobL, bobR, capeLag;
        double wipe, dab, home;
        Point footL, footR, kneeL, kneeR;
        Matrix skull;
        bool dirty;
        internal int Revision
        {
            get; private set;
        }

        static double L(double a, double b, double t)
        {
            return Ink.Blend(a, b, t);
        }
        static double E(double x)
        {
            return Ink.Smooth(x);
        }
        static double Arch(double x)
        {
            return Math.Sin(Math.PI * Ink.Clamp(x));
        }
        static Point P(double x, double y)
        {
            return new Point(x, y);
        }
        static Point Move(Point a, Point b, double t)
        {
            return a + (b - a) * t;
        }
        static SolidColorBrush C(string s)
        {
            return Ink.B(s);
        }
        static Pen Line(string s, double n)
        {
            return Ink.P(s, n);
        }
        static void Art(DrawingContext d, BitmapSource tile, Rect rect, Geometry clip)
        {
            d.PushClip(clip);
            d.DrawImage(tile, rect);
            d.Pop();
        }
        static void Damper(ref double x, ref double v, double goal, double hz, double damping, double dt)
        {
            int count = Math.Max(1, (int)Math.Ceiling(dt * 155));
            double step = dt / count;
            for (int i = 0; i < count; i++)
            {
                v += ((goal - x) * hz * hz - 2 * hz * damping * v) * step;
                x += v * step;
            }
        }
        static Matrix BlendMatrix(Matrix a, Matrix b, double weight)
        {
            if (weight <= 0)
                return a;
            if (weight >= 1)
                return b;
            return new Matrix(L(a.M11, b.M11, weight), L(a.M12, b.M12, weight),
                L(a.M21, b.M21, weight), L(a.M22, b.M22, weight),
                L(a.OffsetX, b.OffsetX, weight), L(a.OffsetY, b.OffsetY, weight));
        }
        void Follow(double dt)
        {
            if (oldTime <= 0 || p.Age - oldTime > .17)
            {
                oldEye = p.Eyes.X;
                oldHead = p.Roll;
                sway = swingVelocity = trail = trailV = spin = spinV = 0;
            }
            double dx = Ink.Clamp((p.Eyes.X - oldEye) / Math.Max(.003, dt), -960, 960);
            double da = Ink.Clamp((p.Roll - oldHead) / Math.Max(.003, dt), -65, 65);
            oldTime = p.Age;
            oldHead = p.Roll;
            oldEye = p.Eyes.X;
            Damper(ref sway, ref swingVelocity, -dx * .084, 15, .58, dt);
            Damper(ref trail, ref trailV, -dx * .135, 11, .63, dt);
            Damper(ref spin, ref spinV, -da * .090, 13, .57, dt);
        }
        internal void SetPose(Posture posture, double dt, Sprites art, Prefs prefs, StrandRig locks, Elastic prop, bool active)
        {
            Reconnect(ref posture);
            p = posture;
            sprites = art;
            cfg = prefs;
            hair = locks;
            dirty = true;
            Revision++;
            Follow(dt);
            wall = p.AtWall;
            lean = p.Lean;
            fold = p.Depth;
            unit = .934 - .165 * fold;
            headScale = .934 - .110 * fold;
            faceScale = headScale * (1 - .03 * wall);
            rootX = p.Eyes.X;
            rootY = p.Eyes.Y;
            wipe = p.Wipe < 0 ? 0 : E(p.Wipe / .351) * (1 - E((p.Wipe - .563) / .417));
            dab = p.Wipe < 0 ? 0 : Math.Sin(p.Wipe * 4.3 * Math.PI) * wipe;
            home = p.Back ? E(p.Home) : 0;
            fling = p.Wobble;
            capeLag = Ink.Clamp(trail * .46 + spin, -58, 55);
            skullX = rootX - 486 * faceScale;
            skullY = rootY - 572 * headScale;
            skull = Matrix.Identity;
            skull.Scale(faceScale, headScale);
            skull.Translate(skullX, skullY);
            skull.RotateAt(p.Roll, rootX, rootY);
            skull = BlendMatrix(skull, p.NormalHead, p.Bind);
            hair.Step(dt, Pose.Still, skull, prop, active);
            Joints();
            ReadyArms();
            leftSilk.Advance(armL, p.Age, dt);
            rightSilk.Advance(armR, p.Age, dt);
        }
        void Joints(bool pattern = false)
        {
            // The wall-side foot catches the weight. The trailing foot follows
            // only after the first is planted, including on the way back.
            double stepX = p.StepPhase;
            double brace = wall * (1 - fold);
            double catchFoot = E((stepX - .045) / .425);
            double followFoot = E((stepX - .535) / .425);
            double a = Arch(followFoot) * p.Carry, b = Arch(catchFoot) * p.Carry;
            double lift = Arch((fold - .13) / .66);
            double heel = p.Foot * brace * E((stepX - .52) / .32) * (1 - a) * (1 - E(fold / .22)) * (1 - E(p.Released / .21));
            double homeL = PlantedX(p.RestX, unit, false), homeR = PlantedX(p.RestX, unit, true);
            double left = L(PlantedX(p.LaunchX, unit, false), 1210, followFoot);
            double right = L(PlantedX(p.LaunchX, unit, true), 1380, catchFoot);
            double backLeft = E((p.Home - .046) / .417);
            double backRight = E((p.Home - .53) / .427);
            double ax = L(left, homeL, backLeft);
            double bx = L(right, homeR, backRight);
            // The unscaled dress pattern has its own two hem pins. It is
            // composed without shoes, so recalibrating a shoe cannot move the
            // collar, lace or sleeves on the standing and idle drawings.
            if (pattern)
            {
                ax = 467;
                bx = 591;
            }
            // Each shoe owns a separate plant and push-off. Bring the feet
            // together underneath the skirt without using the head as a pivot.
            double leftStep = E((fold - .058) / .246), rightStep = E((fold - .323) / .247);
            double rollLeft = Arch(leftStep), rollRight = Arch(rightStep);
            double tuckLeft = E((fold - .592) / .291), tuckRight = E((fold - .706) / .242);
            double stanceCenter = (ax + bx) * .5;
            ax += 21 * leftStep + 21 * tuckLeft;
            bx += -15 * rightStep + 3 * tuckRight;
            ankleX = (ax + bx) * .5;
            double stepL = Arch(backLeft) * Ink.Clamp(Math.Abs(left - homeL) / 68);
            double stepR = Arch(backRight) * Ink.Clamp(Math.Abs(right - homeR) / 84);
            bobL = 23 * a + 3 * heel + 12 * rollLeft + 20 * stepL + 36 * tuckLeft;
            bobR = 33 * b + 10 * rollRight + 25 * stepR + 32 * tuckRight;
            footL = P(ax, floor - bobL);
            footR = P(bx, floor - bobR);
            cuffLeft = 8 * a + 3 * brace + 4 * heel + 6 * Arch(fold) + 5 * rollLeft + 7 * stepL;
            cuffRight = -7 * b - 3 * Arch(fold) - 5 * rollRight - 6 * stepR;
            if (p.Edge > 0)
                EdgeFeet(p.Edge, p.LaunchX);
            ReplantFeet();
            if (p.Air != null)
                FlyingFeet(p.Air);

            // Take the sideways load through the rib cage and pelvis. The knees
            // remain over the planted shoes until the sitting pose takes over.
            double standing = 1 - E((fold - .045) / .385);
            double settle = p.Compression * standing;
            double lag = Ink.Clamp(sway, -46, 46) * standing;
            double offset = Ink.Clamp(rootX + 43 * unit - ankleX, -84, 188);
            double transfer = p.LoadTransfer;
            chestX = rootX + unit * (29 - 20 * wall) - 9 * fold + 19 * transfer;
            chestX = L(chestX, rootX + 29 * unit - .235 * offset + 10 * transfer + .103 * lag - 2 * settle, standing);
            chestY = rootY + unit * (155 - 28 * fold) - 3 * fling + 2 * settle;
            hipsX = chestX - 77 * lean - 13 * fling + 14 * fold + 43 * transfer;
            hipsX = L(hipsX, chestX - .392 * offset - 4 * fling + 30 * transfer + .29 * lag + 6 * settle, standing);
            hipsY = chestY + unit * (156 + 7 * fold) + standing * (5 * a + 7 * b) + 5 * settle;
            if (p.Bind > 0)
            {
                Point collar = p.NormalBody.Transform(P(515, 727)), waist = p.NormalBody.Transform(P(515, 883));
                chestX = L(chestX, collar.X, p.Bind);
                chestY = L(chestY, collar.Y, p.Bind);
                hipsX = L(hipsX, waist.X, p.Bind);
                hipsY = L(hipsY, waist.Y, p.Bind);
            }
            kneesX = L(hipsX - 59 * lean + 15 * fling, rootX - 30, fold);
            kneesX = L(kneesX, ankleX - 14 * unit + .13 * offset - 6 * brace + 5 * settle, standing);
            double anchoredShin = E((fold - .048) / .354);
            double kneeTrack = L(ankleX - 8 * unit, stanceCenter + 46, E((fold - .25) / .535));
            kneesX = L(kneesX, kneeTrack - 33 * transfer + 2 * p.Peek, anchoredShin);
            // As the hips sink the shins rotate over the feet. At the bottom
            // the knees have their own floor reference: a look up or a nod
            // moves the chin, not both legs and the hands resting on them.
            double low = E((fold - .18) / .73);
            double planted = floor - 369 + 2.6 * Arch(low) + 1.5 * p.Peek;
            kneesY = L(hipsY + unit * (222 - 346 * fold), planted, low);
            double drawKnees = E((fold - .21) / .68);
            double stagger = Arch(E((fold - .20) / .69));
            double spacing = unit * (70 - 4 * drawKnees + 6 * stagger);
            kneeL = P(kneesX - spacing, kneesY - 23 * a - 4 * lift - unit * (12 * stagger + 6 * drawKnees));
            kneeR = P(kneesX + spacing, kneesY - 26 * b - 3 * lift + unit * (8 * stagger + 4 * drawKnees));
            if (p.Edge > 0)
            {
                double loading = E(p.Edge / .22);
                kneeL.X = L(kneeL.X, footL.X - 13, loading * .54);
                kneeR.X = L(kneeR.X, footR.X - 13, loading * .54);
                kneeL.Y -= loading * (floor - footL.Y) * .65;
                kneeR.Y -= loading * (floor - footR.Y) * .65;
            }
            hemX = L(ankleX + kneesX - hipsX, rootX - 54, fold) + capeLag * .54 + 27 * brace;
            hemX = L(hemX, ankleX + .104 * offset + capeLag * .51 + 4 * settle, standing);
            double drapeCenter = L(ankleX, kneesX, .52) + .17 * (hipsX - kneesX) - 4 * unit;
            hemX = L(hemX, drapeCenter + .33 * capeLag, anchoredShin);
            hemY = floor - unit * (196 - 158 * fold) - 5 * fling + 6 * settle;
            if (p.Bind > 0)
            {
                Point hem = p.NormalBody.Transform(P(529, 1243));
                hemX = L(hemX, hem.X, p.Bind);
                hemY = L(hemY, hem.Y, p.Bind);
            }
            if (p.Air != null)
                FlyingCloth(p.Air);
        }
        internal void Prepare()
        {
            if (!dirty)
                return;
            dirty = false;
            using (var d = actor.Open())
                Draw(d);
        }
        internal void Paint(DrawingContext d)
        {
            Prepare();
            d.DrawDrawing(actor);
        }
        void Draw(DrawingContext d)
        {
            DrawRear(d);
            BackCape(d);
            DrawFoot(d, false);
            DrawFoot(d, true);
            CostumeLayers(d, true);
            FinishHair();
        }
        void CostumeLayers(DrawingContext d, bool reacting)
        {
            contactKnee = E((fold - .23) / .54);
            skirtSeam = hipsY - unit;
            skirtFront = L(skirtSeam, kneesY + 82 * unit, E((fold - .51) / .31));
            Weave();
            // A single neck inside the high collar. Also part of RestLayers,
            // so no old corner peeks through when the head starts to turn.
            Capsule(d, P(rootX + 14 * unit, rootY + 69 * unit), P(chestX, chestY + 11 * unit), 31 * unit, C("E6B7C3"), Outline);
            Fabric(d);
            SleevePlane(d, 0);
            if (reacting)
                DrawHead(d);
            if (!gesture.Active)
                SleevePlane(d, 1);
        }
        void DrawHead(DrawingContext d)
        {
            var head = hair.Surface(sprites.RigidPart(0));
            bangs = new RigidSurface(head, skull);
            d.PushTransform(new MatrixTransform(skull));
            if (p.Edge > 0 || p.Air != null)
                sprites.EdgeExpression(d, p);
            else
            {
                d.DrawImage(head.Tile, Sprites.Standing);
                double part = p.Back ? 0 : 1 - E((p.Beat - .018) / .16);
                double start = p.Back ? 1 : E((p.Beat - .060) / .17);
                if (p.Back && p.Wet < .001)
                    start *= 1 - E(((p.Dabbed ? p.Wipe : p.Home) - .68) / .32);
                sprites.Glance(d, p.OpenL, p.OpenR, p.Look, home, p.Wet, start, p.Wide, p.FocusX, p.LookY, part);
                sprites.Wonder(d, p.Wonder * (1 - E((p.Beat - .035) / .112)));
            }
            d.Pop();
        }
    }
}
