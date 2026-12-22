using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Puppet
    {
        // Reuse the projected textures. A separate WPF render and readback here
        // used to stall input before the visible frame was drawn.


        int rearW, rearH, gownW, gownH;
        static bool Painted(Point q, Rect rect, int[] data, int width, int height)
        {
            double x = q.X - rect.X, y = q.Y - rect.Y;
            if (x < 0 || y < 0 || x >= rect.Width || y >= rect.Height)
                return false;
            int i = (int)(x * width / rect.Width) + (int)(y * height / rect.Height) * width;
            return ((uint)data[i] >> 24) >= 94;
        }
        bool InsideShoe(Point q, Point sole, double angle)
        {
            Point ankle = sole - new Vector(0, 47 * unit);
            var a = angle * Math.PI / 180;
            double s = Math.Sin(a), c = Math.Cos(a);
            Vector v = q - ankle;
            double x = (v.X * c + v.Y * s) / unit, y = (v.Y * c - v.X * s) / unit;
            return y >= -106 && y <= 46 && Math.Abs(x) < (y < -48 ? 42 : 61);
        }
        internal bool Contains(Point q)
        {
            if (q.X < rootX - 755 || q.Y < rootY - 602 || q.Y > floor + 11)
                return false;
            if (bangs.Contains(q))
                return true;
            if (q.Y < rootY - 143)
                return false;
            if (Painted(q, rearBox, rearPixels, rearW, rearH))
                return true;
            if (q.Y < rootY + 5)
                return false;
            if (Painted(q, clothBox, clothPixels, gownW, gownH))
                return true;
            if (PaintedThread(q))
                return true;
            return q.Y > floor - 284 && (InsideShoe(q, footL, cuffLeft) || InsideShoe(q, footR, cuffRight));
        }
    }
}
