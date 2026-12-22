using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal static class Grip
    {
        static readonly Brush skin = FaceBrush();
        static Brush FaceBrush()
        {
            var b = new RadialGradientBrush(Ink.B("FFF8BB").Color, Ink.B("FFB948").Color)
            {
                Center = new Point(.37, .31),
                GradientOrigin = new Point(.34, .2),
                RadiusX = .7,
                RadiusY = .77
            };
            b.GradientStops.Add(new GradientStop(Ink.B("FFDF62").Color, .64));
            b.Freeze();
            return b;
        }
        static void Smile(DrawingContext d)
        {
            d.DrawGeometry(Ink.B("5D3741"), null, Ink.G("M-29,-3 Q-4,10 28,-6 C30,33 -22,42 -29,-3 Z"));
            d.DrawGeometry(Ink.B("FF7890"), Ink.P("823951", 2.2), Ink.G("M-8,14 Q0,13 12,5 C20,1 36,-5 38,7 C41,25 14,35 2,26 Q-4,22 -8,14Z"));
            d.DrawGeometry(null, Ink.P("C94261", 2.8), Ink.G("M10,9 Q17,15 24,15"));
            d.DrawEllipse(Ink.B("FFCFD6"), null, new Point(31, 7), 3, 3);
        }
        public static void Draw(DrawingContext d, Point center, double scale, double rotation, double time, double hover)
        {
            var m = Matrix.Identity;
            m.Scale(scale, scale);
            m.Rotate(rotation);
            m.Translate(center.X, center.Y);
            d.PushTransform(new MatrixTransform(m));
            d.DrawEllipse(Ink.B("293D265D"), null, new Point(0, 5), 54, 54);
            d.DrawEllipse(skin, Ink.P("FFF7FB", 4), new Point(0, 0), 50, 50);
            d.DrawEllipse(null, Ink.P("9B572D", 2.2), new Point(0, 0), 47.3, 47.3);
            d.DrawEllipse(Ink.B("84FF8561"), null, new Point(-33, 3), 9, 6);
            d.DrawEllipse(Ink.B("84FF8561"), null, new Point(33, 2), 9, 6);
            d.DrawGeometry(null, Ink.P("613141", 5.3), Ink.G("M-30,-10 Q-23,-32 -12,-13 M9,-15 Q16,-36 26,-15"));
            Smile(d);
            if (hover > .05)
            {
                d.PushOpacity(hover);
                Ink.Star(d, new Point(-38, -42), 13 + 2 * Math.Sin(time * 6), "FFF9DA", -12);
                Ink.Star(d, new Point(45, -29), 8, "FFF9DA", 18);
                d.Pop();
            }
            d.Pop();
        }
    }
}
