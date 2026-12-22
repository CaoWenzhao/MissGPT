using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Shapes;
namespace Lilac
{
    internal static class Ink
    {
        static readonly Dictionary<string, SolidColorBrush> colors = new Dictionary<string, SolidColorBrush>();
        static readonly Dictionary<string, Geometry> paths = new Dictionary<string, Geometry>();
        public static SolidColorBrush B(string hex)
        {
            SolidColorBrush b;
            if (!colors.TryGetValue(hex, out b))
            {
                b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
                b.Freeze();
                colors[hex] = b;
            }
            return b;
        }
        static readonly Dictionary<string, Dictionary<double, Pen>> pens = new Dictionary<string, Dictionary<double, Pen>>();
        public static Pen P(string col, double t)
        {
            Dictionary<double, Pen> set;
            if (!pens.TryGetValue(col, out set))
                pens[col] = set = new Dictionary<double, Pen>();
            Pen old;
            if (set.TryGetValue(t, out old))
                return old;
            var p = new Pen(B(col), t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            p.Freeze();
            if (set.Count < 12)
                set.Add(t, p);
            return p;
        }
        public static Geometry G(string path)
        {
            Geometry g;
            if (!paths.TryGetValue(path, out g))
            {
                g = Geometry.Parse(path);
                g.Freeze();
                paths[path] = g;
            }
            return g;
        }
        public static double Clamp(double v, double a = 0, double b = 1)
        {
            return Math.Min(b, Math.Max(a, v));
        }
        public static double Smooth(double x)
        {
            x = Clamp(x);
            return x * x * (3 - 2 * x);
        }
        public static double Blend(double a, double b, double x)
        {
            return a + (b - a) * x;
        }
        public static BitmapSource Read(string name)
        {
            using (Stream data = Desk.Read(name))
            {
                var img = BitmapFrame.Create(data, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (img.Format == PixelFormats.Pbgra32)
                {
                    img.Freeze();
                    return img;
                }
                var p = new FormatConvertedBitmap(img, PixelFormats.Pbgra32, null, 0);
                p.Freeze();
                return p;
            }
        }
        public static void Export(string file, BitmapSource src)
        {
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(src));
            using (var f = File.Create(file))
            {
                e.Save(f);
            }
        }
        public static RenderTargetBitmap Render(int width, int height, Action<DrawingContext> draw, BitmapScalingMode sampling = BitmapScalingMode.NearestNeighbor)
        {
            var v = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(v, sampling);
            using (var d = v.RenderOpen())
                draw(d);
            var r = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            if (sampling == BitmapScalingMode.NearestNeighbor)
            {
                var scene = new ContainerVisual();
                scene.Children.Add(v);
                r.Render(scene);
            }
            else
                r.Render(v);
            r.Freeze();
            return r;
        }
        public static FormattedText Text(string s, double size, string hex, bool bold = false)
        {
            return new FormattedText(s, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, bold ? FontWeights.DemiBold : FontWeights.Normal, FontStretches.Normal), size, B(hex), 1);
        }
        public static void PathAt(DrawingContext d, string path, double x, double y, double scale, Brush brush, Pen pen = null, double angle = 0)
        {
            var m = Matrix.Identity;
            m.Scale(scale, scale);
            m.Rotate(angle);
            m.Translate(x, y);
            d.PushTransform(new MatrixTransform(m));
            d.DrawGeometry(brush, pen, G(path));
            d.Pop();
        }
        public static void Heart(DrawingContext d, Point p, double radius, string color, double angle = 0)
        {
            PathAt(d, "M0,-5 C-5,-15 -17,-6 -8,3 L0,10 8,3 C17,-6 5,-15 0,-5Z", p.X, p.Y, radius / 10, B(color), null, angle);
        }
        public static void Star(DrawingContext d, Point p, double r, string color, double a = 0)
        {
            PathAt(d, "M0,-12 Q1,-1 9,0 Q1,1 0,12 Q-1,1 -9,0 Q-1,-1 0,-12Z", p.X, p.Y, r / 12, B(color), null, a);
        }
    }
}
