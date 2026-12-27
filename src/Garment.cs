using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        static Brush Silk(string a, string b, string c, double angle)
        {
            var brush = new LinearGradientBrush(C(a).Color, C(c).Color, angle);
            brush.GradientStops.Add(new GradientStop(C(b).Color, .54));
            brush.Freeze();
            return brush;
        }
        static readonly Brush lace = Silk("AD91CF", "F0D9FA", "C6A9E1", 83),
            complexion = Silk("F4BDBD", "FFDFD5", "FFF2E0", 90);
        string Outline
        {
            get
            {
                return "604671";
            }
        }
        static StreamGeometry Curve(Point a, Point b, Point c, Point e)
        {
            var path = new StreamGeometry();
            using (var g = path.Open())
            {
                g.BeginFigure(a, false, false);
                g.BezierTo(b, c, e, true, true);
            }
            return path;
        }
        static void Cord(DrawingContext d, Point a, Point b, Point c, Point e, Brush color, double width)
        {
            var pen = new Pen(color, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            d.DrawGeometry(null, pen, Curve(a, b, c, e));
        }
        static void Capsule(DrawingContext d, Point a, Point b, double radius, Brush fill, string border)
        {
            var pen = new Pen(fill, radius * 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            d.DrawLine(Line(border, radius * 2 + 12), a, b);
            d.DrawLine(pen, a, b);
        }
        // One pair of landmarks for the standing plate, the small corner
        // steps and any transition which begins or finishes with both feet down.
        internal static double ShoeCentre(bool right)
        {
            return right ? 598 : 466;
        }
        internal static double PlantedX(double origin, double ratio, bool right)
        {
            return origin + (ShoeCentre(right) - 486) * ratio;
        }
        void DrawFoot(DrawingContext d, bool right)
        {
            var f = right ? footR : footL;
            double angle = right ? cuffRight : cuffLeft;
            if (p.Air != null && p.Air.Feet > .002)
            {
                (right ? shoeR : shoeL).Draw(d, this, right, f, angle);
                return;
            }
            double x = ShoeCentre(right);
            // Use the same painted sock, inset and ankle in all poses.
            // The shin is concealed under the skirt. Drawing another outline
            // to a separate joint here made a second ankle during a transfer.
            d.PushTransform(new TranslateTransform(f.X, f.Y));
            d.PushTransform(new ScaleTransform(unit, unit));
            d.PushTransform(new RotateTransform(angle, 0, -37));
            d.DrawImage(sprites.ShoeLayer(right), new Rect(-x, -1439, 1052, 1495));
            d.Pop();
            d.Pop();
            d.Pop();
        }
        // A quiet facing under the skirt. It follows the waist and hem only,
        // so no bow-shaped line can extend behind a lifted sleeve.
        void BackCape(DrawingContext d)
        {
            var layer = sprites.CuffCell(10, new Rect(-292, -10, 584, 471), PaintFacing);
            double scale = (1 + .265 * fold) * unit;
            double bottom = Math.Min(floor - 7, hemY + (69 - 39 * fold) * unit);
            double top = hipsY - 12 * unit;
            var m = new Matrix(scale, 0, (hemX - hipsX) / 437, (bottom - top) / 437, hipsX, top);
            if (p.Air != null)
            {
                double a = p.Air.Weight;
                double q = p.Air.Trail * a;
                m.M11 *= 1 - .085 * a - .12 * q * q;
                m.M12 += .143 * q;
                m.M21 -= .036 * q;
                m.M22 -= .044 * a;
            }
            d.PushTransform(new MatrixTransform(m));
            d.DrawImage(layer.Tile, layer.Bounds);
            d.Pop();
        }
        static void PaintFacing(DrawingContext d)
        {
            var hem = Ink.G("M-71,0 C-127,110 -226,264 -258,385 Q-253,419 -188,413 Q-157,447 -93,428 Q-23,453 31,431 Q104,448 148,420 Q218,429 257,390 C225,279 115,74 71,0 Z");
            d.DrawGeometry(lace, Line("886697", 7.8), hem);
            d.PushClip(hem);
            for (int i = -2; i <= 2; i++)
            {
                double x = 108 * i;
                Cord(d, P(x * .3, 48), P(x * .48, 204), P(x * .9, 330), P(x, 441), C("59A98AC1"), 23);
            }
            Cord(d, P(-260, 385), P(-109, 450), P(94, 432), P(256, 390), C("6EEAD6FC"), 12);
            d.Pop();
        }
    }
}
