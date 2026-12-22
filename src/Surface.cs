using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    // Hit tests follow the same alpha grid, including the gaps between hair and horns.
    internal sealed class SpriteMask
    {
        internal readonly int[] Pixels;
        readonly int w, h;
        internal BitmapSource Tile
        {
            get; private set;
        }
        WriteableBitmap nextFrame;
        internal readonly Rect Bounds;
        internal SpriteMask(BitmapSource sprite) : this(sprite, Sprites.Standing) { }
        internal SpriteMask(BitmapSource sprite, Rect bounds)
        {
            Bounds = bounds;
            Tile = sprite;
            w = sprite.PixelWidth;
            h = sprite.PixelHeight;
            Pixels = new int[w * h];
            sprite.CopyPixels(Pixels, w * 4, 0);
        }
        internal SpriteMask(SpriteMask original)
        {
            Tile = new WriteableBitmap(original.Tile);
            w = Tile.PixelWidth;
            h = Tile.PixelHeight;
            Bounds = original.Bounds;
            Pixels = (int[])original.Pixels.Clone();
            nextFrame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
        }
        internal void Changed()
        {
            nextFrame.WritePixels(new Int32Rect(0, 0, w, h), Pixels, w * 4, 0);
            var last = (WriteableBitmap)Tile;
            Tile = nextFrame;
            nextFrame = last;
        }
        internal bool Contains(double u, double v)
        {
            if (u < 0 || v < 0 || u >= 1 || v >= 1)
                return false;
            return ((uint)Pixels[(int)(v * h) * w + (int)(u * w)] >> 24) >= 94;
        }
    }
    internal sealed partial class Sprites
    {
        readonly SpriteMask[] parts = new SpriteMask[5];
        static readonly string[] names = { "", "startle", "squint", "slip", "step", "catch", "brace", "squeeze", "look", "settle", "kneel", "sit", "nest", "curious", "slide", "half", "bend", "tuck", "ease", "sink" };
        readonly SpriteMask[] poses = new SpriteMask[names.Length];
        internal SpriteMask PoseMask(Pose pose)
        {
            int index = (int)pose;
            Rect bounds = pose == Pose.Curl || pose == Pose.Curious || pose == Pose.Tuck ? Nest : Standing;
            var tile = Plate("pix-snow-" + names[index], bounds);
            if (poses[index] == null || poses[index].Tile != tile)
                poses[index] = new SpriteMask(tile, bounds);
            return poses[index];
        }
        internal SpriteMask RigidPart(int part)
        {
            string key = part == 2 ? "pix-back-locks" : "pix-snow";
            var source = Plate(key, Standing);
            var tile = part == 2 ? source : part >= 3 ? ShoeLayer(part == 4) : Cell(key + "#hit" + part, Standing, delegate (DrawingContext d)
            {
                if (part == 1)
                {
                    d.DrawDrawing(Clothes(false));
                    d.DrawDrawing(Clothes(true));
                }
                else
                {
                    d.PushClip(fore);
                    d.DrawImage(source, Standing);
                    d.Pop();
                }
            });
            int slot = part;
            if (parts[slot] == null || parts[slot].Tile != tile)
                parts[slot] = new SpriteMask(tile, part == 2 ? new Rect(5, -5, 1050, 1493) : Standing);
            return parts[slot];
        }
    }
    internal struct BrushHit
    {
        internal Point Spot;
        internal double Amount, Extent;
        internal bool High;
    }
    internal struct RigidSurface
    {
        readonly SpriteMask mask;
        readonly Matrix inverse;
        internal RigidSurface(SpriteMask source, Matrix matrix)
        {
            mask = source;
            matrix.Invert();
            inverse = matrix;
        }
        internal bool Contains(Point p)
        {
            if (mask == null)
                return false;
            var uv = inverse.Transform(p);
            return mask.Contains((uv.X - mask.Bounds.X) / mask.Bounds.Width, (uv.Y - mask.Bounds.Y) / mask.Bounds.Height);
        }
        internal bool Empty
        {
            get
            {
                return mask == null;
            }
        }
    }
    internal struct CostumeSurface
    {
        readonly RigidSurface front, back, skirt, left, right;
        internal readonly Puppet rig;
        internal readonly Point Origin;
        internal const double Ratio = .934;
        internal CostumeSurface(Puppet source, Point eyes)
        {
            front = back = skirt = left = right = new RigidSurface();
            rig = source;
            Origin = eyes;
            source.Prepare();
        }
        // Use the five actual pivots from Upright. This also works if the next
        // interaction begins before both heels and the long hair have settled.
        internal CostumeSurface(Sprites sprites, double x, double y, double roll, double dx, double dy,
            double shoulder, double lift, double lag, double down)
        {
            rig = null;
            var root = Matrix.Identity;
            root.Scale(Ratio, Ratio);
            root.Translate(x, y);
            var torso = Matrix.Identity;
            torso.RotateAt(shoulder, 526, 1246);
            torso.Translate(0, -lift);
            torso.Append(root);
            var head = Matrix.Identity;
            head.RotateAt(roll, 495, 692);
            head.Translate(dx, dy);
            head.Append(torso);
            var locks = Matrix.Identity;
            locks.RotateAt(roll + lag, 498, 624);
            locks.Translate(dx, dy + down);
            locks.Append(torso);
            var l = Matrix.Identity;
            var r = Matrix.Identity;
            double angle = Ink.Clamp(lift / 29) * 9.2;
            l.RotateAt(-angle, 421, 1436);
            l.Append(root);
            r.RotateAt(angle, 653, 1436);
            r.Append(root);
            front = new RigidSurface(sprites.RigidPart(0), head);
            skirt = new RigidSurface(sprites.RigidPart(1), torso);
            back = new RigidSurface(sprites.RigidPart(2), locks);
            left = new RigidSurface(sprites.RigidPart(3), l);
            right = new RigidSurface(sprites.RigidPart(4), r);
            Origin = head.Transform(new Point(486, 572));
        }
        internal bool Empty
        {
            get
            {
                return rig == null && front.Empty;
            }
        }
        internal bool Contains(Point p)
        {
            if (rig != null)
                return rig.Contains(p);
            return front.Contains(p) || back.Contains(p) || skirt.Contains(p) || left.Contains(p) || right.Contains(p);
        }
    }
    // A rolling outside edge taken from the exact cel in use. Tiny gaps and tips
    // don't catch the toy separately. The head has an additional keep-out region.
    internal sealed class SideProfile
    {
        const int N = 136, Step = 10;
        const double Far = Stage.W + 400;
        readonly double[] edge = new double[N + 1], raw = new double[N + 1];
        // Filtering is for the drawn edge only. Hit detection still samples the
        // exact current cel, including immediate separation on a quick reversal.
        readonly double[] rim = new double[N + 1], support = new double[N + 1], filled = new double[N + 1];
        bool primed;
        internal bool Empty
        {
            get; private set;
        }
        Puppet prior;
        int revision;
        internal void Fit(CostumeSurface actor)
        {
            if (actor.rig != null && prior == actor.rig && revision == actor.rig.Revision)
                return;
            prior = actor.rig;
            revision = prior == null ? 0 : prior.Revision;
            Empty = actor.Empty;
            if (Empty)
                return;
            for (int i = 0; i <= N; i++)
            {
                double y = Step * i;
                raw[i] = Far;
                int run = 0;
                for (int x = 395; x < Stage.W; x += 8)
                {
                    if (!actor.Contains(new Point(x, y)))
                    {
                        run = 0;
                        continue;
                    }
                    if (++run < 3)
                        continue;
                    raw[i] = x - 16;
                    break;
                }
            }
            for (int i = 0; i <= N; i++)
            {
                double y = i * Step;
                double x = raw[i];
                // Fill small slits in the hair and round short tendrils.
                double sum = 0, w = 0;
                for (int k = Math.Max(0, i - 3); k <= Math.Min(i + 3, N); k++)
                {
                    if (raw[k] >= Far)
                        continue;
                    double wt = (4 - Math.Abs(k - i));
                    sum += raw[k] * wt;
                    w += wt;
                }
                filled[i] = Ink.Smooth((w - 1.0) / 14.0);
                if (w >= 4)
                    x = sum / w;
                if (Math.Abs(actor.Origin.Y - y) < 165)
                    x = Math.Min(actor.Origin.X - 193, x);
                edge[i] = x;
            }
            for (int i = 1; i <= N; i++)
                edge[i] = Math.Min(edge[i], edge[i - 1] + 15);
            for (int i = N - 1; i >= 0; i--)
                edge[i] = Math.Min(edge[i], edge[i + 1] + 15);
        }
        internal void ResetRim()
        {
            primed = false;
        }
        internal void PrepareRim(double dt)
        {
            if (Empty)
            {
                primed = false;
                return;
            }
            double grip = primed ? 1 - Math.Exp(-9 * dt) : 1;
            for (int i = 0; i <= N; i++)
            {
                // Short locks and horn tips can fall in or out of a sample
                // column between adjacent cels. A broad step should still
                // carry its outline with it immediately.
                double gap = Math.Abs(edge[i] - rim[i]);
                double speed = 7.5 + 80 * Ink.Smooth((gap - 25) / 65);
                double weight = primed ? 1 - Math.Exp(-speed * dt) : 1;
                rim[i] = Ink.Blend(rim[i], edge[i], weight);
                support[i] = Ink.Blend(support[i], filled[i], grip);
            }
            primed = true;
        }
        internal double Support(double y)
        {
            if (Empty || y <= 0 || y >= Stage.H)
                return 0;
            double u = y / Step;
            int i = (int)u;
            double end = Ink.Smooth(Math.Min(y, Stage.H - y) / 42);
            return Ink.Blend(support[i], support[i + 1], u - i) * end;
        }
        internal double Rim(double y)
        {
            if (Empty)
                return Far;
            if (y < 0)
                return rim[0] - y * 1.5;
            if (y >= Stage.H)
                return rim[N] + (y - Stage.H) * 1.5;
            double u = y / Step;
            int i = (int)u;
            return Ink.Blend(rim[i], rim[i + 1], u - i);
        }
        internal double At(double y)
        {
            if (Empty)
                return Far;
            if (y < 0)
                return edge[0] - y * 1.5;
            if (y >= Stage.H)
                return edge[N] + (y - Stage.H) * 1.5;
            double z = y / Step;
            int i = (int)z;
            return Ink.Blend(edge[i], edge[i + 1], z - i);
        }
        internal bool Touches(double y)
        {
            return !Empty && y >= 0 && y <= Stage.H && raw[(int)(y / Step)] < Far;
        }
    }
    internal sealed partial class Stage
    {
        internal CostumeSurface Costume()
        {
            art.Grid(cfg.Pixels);
            if (InCostume || edgeBody)
            {
                return new CostumeSurface(puppet, EyeCenter);
            }
            return new CostumeSurface(art, AX + centerShift - 486 * CostumeSurface.Ratio,
                H - 13 - 1439 * CostumeSurface.Ratio, turn, headX, headY, shoulder, footLift, hairAngle, hairDown);
        }
    }
}
