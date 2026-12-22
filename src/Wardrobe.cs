using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        // Idle is the rest pose of the same garment. Reuse the two groups,
        // keeping the train behind the shoes when she rises on her toes.
        readonly DrawingGroup[] clothes = new DrawingGroup[2];
        SpriteMask frill;
        void ResetClothes()
        {
            Array.Clear(clothes, 0, clothes.Length);
            Array.Clear(cuffs, 0, cuffs.Length);
            frill = null;
        }
        internal static readonly Rect Flounce = new Rect(0, 0, 827, 1902);
        internal SpriteMask DrapePanel()
        {
            if (frill == null)
                frill = new SpriteMask(Plate("rig-snow-ruffle", Flounce), Flounce);
            return frill;
        }
        DrawingGroup Clothes(bool front)
        {
            if (clothes[0] == null)
            {
                var model = new Puppet();
                clothes[0] = new DrawingGroup();
                clothes[1] = new DrawingGroup();
                model.RestLayers(this, new Prefs { Pixels = level },
                    clothes[0], clothes[1]);
            }
            return clothes[front ? 1 : 0];
        }
    }
    internal sealed partial class Puppet
    {
        internal void RestLayers(Sprites art, Prefs prefs, DrawingGroup back, DrawingGroup front)
        {
            floor = 1439;
            unit = 1;
            sprites = art;
            cfg = prefs;
            rootX = 486;
            rootY = 572;
            p = new Posture { LaunchX = rootX, RestX = rootX, Wipe = -1 };
            Joints(true);
            ReadyArms();
            using (var d = back.Open())
                BackCape(d);
            using (var d = front.Open())
                CostumeLayers(d, false);
        }
    }
}
