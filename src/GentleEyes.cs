using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        static readonly Geometry[,] pupilRoom = new Geometry[2, Steps];
        static Geometry VisibleIris(bool right, int n)
        {
            int k = right ? 1 : 0;
            if (pupilRoom[k, n] == null)
            {
                var lid = OpenLid(right, n);
                var iris = new CombinedGeometry(GeometryCombineMode.Intersect, lid.Window, right ? rightEye : leftEye);
                var room = new CombinedGeometry(GeometryCombineMode.Exclude, iris, lid.Lash);
                room.Freeze();
                pupilRoom[k, n] = room;
            }
            return pupilRoom[k, n];
        }
        // When she smiles, leave the original irises visible below the two
        // moving lashes. They keep following the hand through the partial blink.
        void PetLids(DrawingContext d, BitmapSource face, int n, double x, double y, double boost)
        {
            Lids(d, n, n);
            if ((!personal && FollowHand < .01) || n < 4 || n >= Steps)
                return;
            double dx, dy;
            SightOffset(x, y, boost, out dx, out dy);
            for (int i = 0; i < 2; i++)
            {
                bool right = i != 0;
                d.PushClip(VisibleIris(right, n));
                d.DrawImage(face, Standing);
                Pupil(d, face, right ? rightEye : leftEye, right ? 568 : 404, right ? 563 : 581,
                    right ? 34 : 29, dx, dy, boost, true);
                d.Pop();
            }
        }
    }
}
