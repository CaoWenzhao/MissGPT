using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lilac
{
    internal sealed partial class Stage
    {
        bool airArtQueued;
        static int flightQueued;

        // The desktop runtime JITs these relatively large mesh loops on first
        // use. Compile them once off the input thread. No dispatcher objects
        // or live pose state are accessed by the worker.
        static void WarmFlightCode()
        {
            if (Interlocked.Exchange(ref flightQueued, 1) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    PrepareFlight(typeof(Flight));
                    // A lift from a standing pose enters the whole edge rig
                    // for the first time, often in the middle of a pat.
                    PrepareFlight(typeof(FlightClock), nameof(FlightClock.Start));
                    PrepareFlight(typeof(Companion), nameof(Companion.TryLift), nameof(Companion.FlyStep));
                    PrepareFlight(typeof(Stage), nameof(StartLift), nameof(AirBody), nameof(PositionEdge));
                    PrepareFlight(typeof(WingStroke));
                    Puppet.PrepareFlight();
                    Sprites.PrepareFlight();
                }
                catch (Exception e) when (e is NotSupportedException || e is MemberAccessException
                    || e is System.Security.SecurityException || e is ArgumentException)
                {
                    // Normal first-call compilation remains available.
                }
            });
        }

        internal static void PrepareFlight(Type type, params string[] methods)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public
                | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var method in type.GetMethods(flags))
                if ((methods.Length == 0 || Array.IndexOf(methods, method.Name) >= 0)
                    && !method.ContainsGenericParameters && !method.IsAbstract)
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }

        // Allocate shared double buffers before drawing them for the first
        // time. These helpers leave the live pose and animation clock alone.
        internal void PrimeFlightFrame()
        {
            art.Grid(cfg.Pixels);
            switch (art.ReadyCels)
            {
                case 1:
                    leftStroke.Fit(art.Wing());
                    rightStroke.Fit(art.Wing());
                    break;
                case 2: puppet.FitFlightDress(cfg.Pixels); break;
                case 3: puppet.FitHair(cfg.Pixels); break;
                case 4: puppet.FitFlightShoes(art); break;
            }
            art.PrimeNextCel();
        }

        // Build one small cel at a time between paints. Cold WPF render-target
        // flushes are otherwise on the input path of the first lift and smile.
        void ScheduleFlightArt()
        {
            if (airArtQueued || !cfg.ShowWings || !art.ColdAirArt) return;
            WarmFlightCode();
            airArtQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate
            {
                airArtQueued = false;
                if (!IsLoaded || !cfg.ShowWings || Dispatcher.HasShutdownStarted) return;
                PrimeFlightFrame();
                ScheduleFlightArt();
            }));
        }
    }

    internal sealed partial class Puppet
    {
        internal static void PrepareFlight()
        {
            Stage.PrepareFlight(typeof(Slipper));
            Stage.PrepareFlight(typeof(HemSwing), nameof(HemSwing.Advance));
            Stage.PrepareFlight(typeof(StrandRig), nameof(StrandRig.Step));
            Stage.PrepareFlight(typeof(Puppet), nameof(LiftFrom), nameof(SetPose), nameof(Joints),
                nameof(Reconnect), nameof(Follow), nameof(EdgeFeet), nameof(EdgeArms),
                nameof(ReadyArms), nameof(FitElbow), nameof(AirCrease), nameof(FlyingHands),
                nameof(FlyingCloth), nameof(FlyingFeet), nameof(DrawRear), nameof(RasterHair),
                nameof(Draw), nameof(BackCape), nameof(DrawFoot), nameof(CostumeLayers),
                nameof(Fabric), nameof(Weave), nameof(DrawHead), nameof(SleevePlane));
        }

        internal void FitFlightDress(int level)
        {
            FitSleeves(level);
            FitGown(level);
        }

        internal void FitFlightShoes(Sprites art)
        {
            shoeL.Fit(art, false);
            shoeR.Fit(art, true);
        }

        internal static void PrimeFlightHands(Sprites art)
        {
            var model = new Puppet { sprites = art };
            model.PartingFingers(false);
            model.PartingFingers(true);
            model.PaintedHand(5);
            model.PaintedHand(11);
            model.ReturnHand(false);
            model.ReturnHand(true);
        }
    }

    internal sealed partial class Sprites
    {
        int readyCels;
        internal int ReadyCels => readyCels;
        internal static void PrepareFlight() =>
            Stage.PrepareFlight(typeof(Sprites), nameof(EdgeExpression), nameof(FlyingPortrait));
        internal bool ColdAirArt => readyCels < 3 + SlipperViews + Steps + 12;

        internal void PrimeNextCel()
        {
            if (!ColdAirArt) return;
            int index = readyCels++;
            if (index == 0)
            {
                Puppet.PrimeFlightHands(this);
                return;
            }
            index--;
            if (index < SlipperViews)
                AirShoe(index);
            else if (index == SlipperViews)
            {
                RigidPart(0);
                PreparePortrait(Expression("open"));
            }
            else if (index == SlipperViews + 1)
            {
                using (var d = new DrawingGroup().Open()) Wonder(d, .6);
            }
            else
            {
                int n = index - SlipperViews - 2;
                if (n < Steps)
                {
                    using (var d = new DrawingGroup().Open()) Lids(d, n, n);
                }
                else
                    SmilePlate(n - Steps + 1, 0);
            }
        }
    }
}
