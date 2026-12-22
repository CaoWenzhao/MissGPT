using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    // Each motion is a timed performance. The preview and the desktop run the same cues.
    internal struct ComfortCue
    {
        internal string Eyes;
        internal double Turn, Lean, Rise, Delight, Signal;
        internal int Style;
        static double Wave(double t, double start, double duration)
        {
            double p = Ink.Clamp((t - start) / duration);
            return Math.Sin(Math.PI * p) * Math.Sin(Math.PI * p);
        }
        static double Fade(double t, double start, double duration)
        {
            return Ink.Smooth((t - start) / duration);
        }
        internal static ComfortCue At(int style, double t)
        {
            var c = new ComfortCue { Style = style, Eyes = "tender" };
            if (t < 0)
                return c;
            switch (style)
            {
                case 0: // look at the hand, pause, then answer
                    c.Turn = 4 * Wave(t, .08, .75) - 3.1 * Wave(t, .66, 1);
                    c.Lean = 18 * Wave(t, .05, .60) - 34 * Wave(t, .60, .96);
                    c.Rise = -15 * Wave(t, .49, 1.2);
                    c.Delight = Fade(t, .54, .49);
                    c.Eyes = t < .83 ? "open" : "happy";
                    break;
                case 1: // shy bump, a quick peek, a second eager bump
                    double first = Wave(t, .15, .72), second = Wave(t, .86, 1.0);
                    c.Lean = -41 * first - 65 * second;
                    c.Turn = -3.6 * first - 5.0 * second;
                    c.Rise = -19 * first - 28 * second;
                    c.Delight = Fade(t, .40, .47);
                    c.Eyes = t < .34 ? "tender" : t < .70 ? "open" : "happy";
                    c.Signal = Wave(t, 1.15, .8);
                    break;
                case 2: // half a step away, a quick look back, then approach
                    c.Lean = 158 * Wave(t, -.18, 1.12) - 64 * Wave(t, .84, 1.3);
                    c.Turn = 4.4 * Wave(t, -.09, 1.1) - 5.5 * Wave(t, .75, 1.3);
                    c.Rise = 5 * Wave(t, 0, .7) - 22 * Wave(t, .87, 1.24);
                    c.Delight = Fade(t, .73, .51);
                    c.Eyes = t < .55 ? "tender" : t < 1.13 ? "open" : "happy";
                    c.Signal = Wave(t, 1.44, .7);
                    break;
                case 3: // a spark travels along the curl before her face gives her away
                    c.Lean = -29 * Wave(t, .54, .9);
                    c.Turn = 2.8 * Wave(t, .17, .60) - 3.2 * Wave(t, .55, .99);
                    c.Rise = -19 * Wave(t, .15, .4) - 13 * Wave(t, .55, .98);
                    c.Eyes = t < .49 ? "tender" : t < .93 ? "open" : "happy";
                    c.Delight = Fade(t, .66, .40);
                    c.Signal = Ink.Clamp((t - .07) / .92);
                    break;
                case 4: // a pair of tiny highlights floats off the cheeks
                    c.Lean = -26 * Wave(t, .6, 1.24);
                    c.Turn = -4.8 * Wave(t, .13, 1.6);
                    c.Rise = -19 * Wave(t, .54, 1.17);
                    c.Delight = Fade(t, .57, .54);
                    c.Eyes = t < .44 ? "tender" : t < .75 ? "open" : "happy";
                    c.Signal = Ink.Clamp((t - .32) / 1.06);
                    break;
                default: // one last, unsolicited nudge
                    c.Lean = -30 * Wave(t, .19, .88) - 74 * Wave(t, 1.26, .94);
                    c.Turn = 2.2 * Wave(t, .05, .60) - 4.7 * Wave(t, 1.18, 1.02);
                    c.Rise = -14 * Wave(t, .3, .8) - 27 * Wave(t, 1.29, .83);
                    c.Delight = Fade(t, .46, .53);
                    c.Eyes = t < .32 ? "tender" : t < .73 ? "open" : "happy";
                    c.Signal = Wave(t, 1.63, .82);
                    break;
            }
            return c;
        }
        internal void Accents(DrawingContext d, double ax, double ay)
        {
            if (Signal <= 0 || Signal >= 1)
                return;
            double a = Signal;
            if (Style == 3)
            {
                d.PushOpacity(Math.Sin(Math.PI * a));
                var star = new Point(ax - 78 * Math.Sin(a * 1.34 * Math.PI) + 44 * a, ay - 324 - 136 * Math.Sin(a * 2.2));
                Ink.Star(d, star, 30, "FFFFFF", a * 42);
                Ink.Star(d, star, 24, "FFB541", a * 42);
                Ink.Star(d, star + new Vector(-43, -31), 12, "FFF0AB", -a * 34);
                d.Pop();
            }
            else if (Style == 4)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    var at = new Point(ax + i * (88 + 132 * a), ay + 32 - 116 * a * a - i * 13);
                    d.PushOpacity(Math.Sin(Math.PI * a));
                    Ink.Star(d, at, 23, "CFB4FF", a * 86);
                    Ink.Star(d, at, 17, "FAFAFF", a * 86);
                    Ink.Star(d, at + new Vector(i * 23, -33), 11, "FFEDAF", -a * 34);
                    d.Pop();
                }
            }
            else if (Style != 0)
            {
                var at = new Point(ax - 221, ay - 180 - 41 * a);
                Ink.Heart(d, at, 33 * a, "FFF5FB", -15);
                Ink.Heart(d, at, 27 * a, "FF84AE", -15);
            }
        }
    }
}
