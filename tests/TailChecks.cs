using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Lilac;
using Forms = System.Windows.Forms;

internal static partial class Checks
{
    // Toggle the tail without a simulation tick. This measures the part that
    // actually survives compositing with the hair, wings, skirt and slippers.
    static void TailSilhouette(Stage stage, Prefs prefs, int trailingSide)
    {
        var first = Draw(stage);
        int width = first.PixelWidth, height = first.PixelHeight;
        var on = new int[width * height];
        var off = new int[on.Length];
        first.CopyPixels(on, width * 4, 0);
        prefs.ShowTail = false;
        try { Draw(stage).CopyPixels(off, width * 4, 0); }
        finally { prefs.ShowTail = true; }

        // Hiding the wings shifts the dress 124 units towards the edge.
        // Measure from her waist so moving the outfit cannot lose the tail.
        double hip = stage.Shoulders.Waist.X * width / Stage.W;
        int visible = 0, outer = 0;
        double reach = 0;
        for (int i = 0; i < on.Length; ++i)
        {
            int delta = (int)((uint)on[i] >> 24) - (int)((uint)off[i] >> 24);
            if (delta < 96) continue;
            int x = i % width, y = i / width;
            if (prefs.Mirror) x = width - x - 1;
            if (x == 0 || x >= width - 1 || y < 1 || y >= height - 1)
                throw new Exception("Tail crossed the viewport");
            if (y <= height / 2) throw new Exception("Tail covered the portrait");
            double span = (x + .5 - hip) * trailingSide / width;
            if (span > .223) ++outer;
            reach = Math.Max(reach, span);
            ++visible;
        }
        // The shorter curl still has to be legible behind a banked heel,
        // and substantially visible when she rests on the floor.
        if (visible < (stage.Air.Active ? 455 : 860) || outer < 150)
            throw new Exception($"Tail not clear of the dress: {trailingSide}, {visible}, {outer}");
        if (!stage.Air.Active && reach > .317)
            throw new Exception($"Resting tail extends too far from the waist: {reach:F3}");
        Draw(stage).CopyPixels(off, width * 4, 0);
        if (!on.SequenceEqual(off)) throw new Exception("Painting twice changed the tail pose");
    }

    // Measure the visible tip and the open space to the outside wing.
    // During a lift from the rail the hidden base can enter the left half
    // before the tip has moved. Mask it using the actual foreground.
    static int TailCrest(Stage stage, bool peeking = false)
    {
        var group = new DrawingGroup();
        using (var d = group.Open()) stage.DrawCharacter(d);
        const int w = 336, h = 272;
        var layers = Ink.Render(3 * w, h, d =>
        {
            d.PushTransform(new ScaleTransform(.2, .2));
            d.DrawDrawing(group.Children[0]);
            d.PushTransform(new TranslateTransform(Stage.W, 0));
            d.DrawDrawing(group.Children[1]);
            d.PushTransform(new TranslateTransform(Stage.W, 0));
            for (int j = 3; j < group.Children.Count; j++)
                d.DrawDrawing(group.Children[j]);
            d.Pop();
            d.Pop();
            d.Pop();
        });
        var pixels = new int[w * h * 3];
        layers.CopyPixels(pixels, 12 * w, 0);
        int gap = h, crest = h, wing = -h, area = 0;
        // DrawCharacter is in rig space. RenderScene performs mirroring.
        for (int x = 0; x < (peeking ? w : w / 2); ++x)
        {
            int upper = -h, lower = 2 * h;
            for (int y = 0; y < h; ++y)
            {
                int i = y * 3 * w + x;
                if (((uint)pixels[i + 2 * w] >> 24) >= 128) continue;
                if (((uint)pixels[i] >> 24) > 81) lower = Math.Min(lower, y);
                if (((uint)pixels[i + w] >> 24) > 81)
                {
                    upper = y;
                    ++area;
                }
            }
            wing = Math.Max(wing, upper);
            gap = Math.Min(gap, lower - upper);
            crest = Math.Min(crest, lower);
        }
        // At the rail a drooping outside wing can hide behind a single
        // forelock. A visible point by itself is not a visible membrane.
        if (peeking && area < 900) throw new Exception("Hidden outer wing at the rail: " + area);
        // Their horizontal spans can be disjoint during the sweep.
        if (wing < 0 || crest == h) throw new Exception("Missing outline on pickup");
        if (gap < 4) throw new Exception($"Wing / tail gap on lift: {gap}");
        return crest;
    }

    // Starting a lift at the second pat beat used to join the tail and
    // the downward-pointing left wingtip into one closed loop. Check the
    // painted outer layers, including the tilted and mirrored poses.
    static void TailOnLift()
    {
        const double dt = 1.0 / 60;
        foreach (bool left in new[] { false, true })
        {
            var stage = new Stage(new Prefs { IdleMode = 2, Mirror = left, Pixels = left ? 0 : 1 });
            var dock = new Rect(left ? 0 : 1193, 700, 247, 200);
            var away = new Point(-420, -300);
            for (int i = 0; i < 116; ++i) stage.Advance(dt, away, false);
            TailCrest(stage, true);
            var p = stage.TopHair;
            var grab = dock.TopLeft + new Vector(dock.Width * (left ? 1 - p.X / Stage.W : p.X / Stage.W),
                dock.Height * p.Y / Stage.H);
            stage.Pat(p, true);
            for (int i = 0; i < 31; ++i) stage.Advance(dt, p, true);
            TailCrest(stage, true);
            stage.StartLift(grab, new Rect(0, 0, 1440, 900), dock);
            int crest = -1;
            for (int i = 0; i < 18; ++i)
            {
                var hand = grab + new Vector((left ? 1 : -1) * Math.Max(0, i - 4) * 4, -38 - 4 * i);
                var air = stage.Air;
                air.Step(dt, hand, true);
                var delta = hand - air.Position;
                stage.Advance(dt, new Point(Stage.W * (left ? 1 - delta.X / dock.Width : delta.X / dock.Width),
                    Stage.H * delta.Y / dock.Height), true);
                if (i < 4) continue;
                int next = TailCrest(stage);
                if (crest >= 0 && Math.Abs(next - crest) > 6)
                    throw new Exception($"Tail jerk on pickup: {crest} to {next}");
                crest = next;
            }
        }
        Require(true, "the outside wing stays clear of the side lock while peeking from either rail");
        Require(true, "continuous tail motion below the wingtip through a lift from a pat");
    }

    // The tail passes behind the dress on a turn. Read horizontal reach
    // in the moving waist frame before the dress conceals the tip.
    static double TailReach(ImageDrawing tail, double waistX)
    {
        var source = (System.Windows.Media.Imaging.BitmapSource)tail.ImageSource;
        int w = source.PixelWidth, h = source.PixelHeight;
        var pixels = new int[w * h];
        source.CopyPixels(pixels, w * 4, 0);
        int min = w, max = -1;
        for (int i = 0; i < pixels.Length; ++i)
        {
            if (((uint)pixels[i] >> 24) < 128) continue;
            min = Math.Min(min, i % w);
            max = Math.Max(max, i % w);
        }
        if (max < min) throw new Exception("Missing tail on turn");
        double center = tail.Rect.Left + tail.Rect.Width * (min + max + 1.0) / (2 * w);
        return center - waistX;
    }

    // Read the final transforms, including animated mesh cropping. Comparing
    // the untrimmed wing alone misses a subtle slide at the top of a stroke.
    static ImageDrawing CheckBack(Stage stage, ref Vector? origin)
    {
        var mount = stage.Shoulders;

        var layers = new DrawingGroup();
        using (var d = layers.Open()) stage.DrawCharacter(d);

        var tail = (ImageDrawing)layers.Children[0];
        var registration = tail.Rect.TopLeft - mount.Waist;
        if (origin.HasValue && (registration - origin.Value).Length > .001)
            throw new Exception("Tail slipped off the waist");
        origin = registration;

        Point BaseOf(int index) =>
            ((DrawingGroup)layers.Children[index]).Transform.Value.Transform(DragonWing.Base);
        var left = BaseOf(1);
        var right = BaseOf(2);
        var span = right - left;
        if ((left - mount.Socket(false)).Length > .001 ||
            (right - mount.Socket(true)).Length > .001 ||
            Math.Abs(Math.Atan2(span.Y, span.X) - mount.Roll) > .0001)
            throw new Exception("A wing root moved independently of the shoulders");
        return tail;
    }

    static void PatCurl()
    {
        var s = new Stage(new Prefs { IdleMode = 1, Pixels = 1 });
        var away = new Point(-500, -500);
        for (int i = 0; i < 130; ++i) s.Advance(1.0 / 60, away, false);
        s.Pat(s.TopHair, true);
        // The first lift should be higher and the second softer, with
        // daylight under the wing even at the top of the movement.
        int At(int count)
        {
            for (int i = 0; i < count; ++i) s.Advance(1.0 / 60, away, false);
            return TailCrest(s);
        }
        int low = At(13), first = At(12), between = At(16), second = At(12), settled = At(12);
        Require(low - first >= 12 && between - first >= 12 && second - first >= 3
            && between - second >= 7 && settled - second >= 5,
            "a pat gives the short tail two distinct, diminishing curls");
    }

    static void TailMotion()
    {
        TailOnLift();
        PatCurl();
        foreach (bool mirror in new[] { false, true })
        {
            var cfg = new Prefs { IdleMode = 1, Mirror = mirror, Pixels = mirror ? 0 : 1 };
            var stage = new Stage(cfg);
            var screen = new Rect(0, 0, 1440, 900);
            var dock = new Rect(mirror ? 0 : 1193, 700, 247, 200);
            var away = new Point(-510, -510);
            const double dt = 1.0 / 60;
            for (int i = 0; i < 80; ++i) stage.Advance(dt, away, false);
            if (!cfg.ShowTail) throw new Exception("Tail not enabled for a new pet");
            Vector? origin = null;
            CheckBack(stage, ref origin);
            TailSilhouette(stage, cfg, -1);
            cfg.ShowWings = false;
            for (int i = 0; i < 65; ++i) stage.Advance(dt, away, false);
            TailSilhouette(stage, cfg, -1);
            cfg.ShowWings = true;
            var air = stage.Air;
            Point At(int x, int y) => new Point(mirror ? 1440 - x : x, y);
            void Travel(Point to, int frames, int heading = 0)
            {
                bool banked = false, trailing = false, followed = false;
                for (int i = 0; i < frames; ++i)
                {
                    if (air.Active) air.Step(dt, to);
                    stage.Advance(dt, away, false);
                    if (i % 9 != 0) continue;
                    var tail = CheckBack(stage, ref origin);
                    if (heading == 0 || followed) continue;
                    // Shoulders lead and the free end follows. In both turns
                    // the tail must sweep behind her during the bank, before
                    // she straightens up to hover at the new target.
                    var mount = stage.Shoulders;
                    double lean = heading * mount.Roll;
                    double reach = heading * TailReach(tail, mount.Waist.X);
                    if (!banked && lean > .08 && reach > 65) trailing = true;
                    if (heading * air.Bank > .9 && lean > .23)
                    {
                        banked = true;
                        if (trailing && reach < -100) followed = true;
                    }
                }
                if (heading != 0 && !banked)
                    throw new Exception("No sustained bank towards " + heading);
                if (heading != 0 && !followed)
                    throw new Exception("Tail did not follow the shoulders through the turn towards " + heading);
            }
            var high = At(1180, 527);
            stage.StartLift(At(1346, 835), screen, dock);
            Travel(high, 44);
            // Being carried sideways is not a decision to change heading.
            TailSilhouette(stage, cfg, -1);
            air.Release(high);
            Travel(At(93, 238), 100, -1);
            TailSilhouette(stage, cfg, 1);
            Travel(At(1358, 488), 137, 1);
            TailSilhouette(stage, cfg, -1);
            air.GoHome();
            Travel(away, 350);
            if (air.Active) throw new Exception("Tail test did not land");
            TailSilhouette(stage, cfg, -1);
        }
        Require(true, "wing roots and tail follow shoulder and waist motion through both banks and landing");
        Require(true, "the shoulders lead the tail through a change of direction on both sides");
        Require(true, "tail is visible on both headings, behind the body and independent of the wings");
    }

    static void ToggleTail(Companion w)
    {
        var cfg = w.Config;
        bool start = cfg.ShowTail;
        for (int i = 0; i < 2; ++i)
        using (var menu = w.Options())
        {
            var panel = menu.Items.OfType<Forms.ToolStripMenuItem>().Single(x => x.Text == "偏好设置");
            var item = panel.DropDownItems.OfType<Forms.ToolStripMenuItem>().Single(x => x.Text == "显示小龙尾");
            if (item.Checked != cfg.ShowTail) throw new Exception("Tail checkmark is stale");
            item.PerformClick();
            if (cfg.ShowTail != (i == 1 ? start : !start) || !cfg.ShowWings || !w.Pet.Air.Following)
                throw new Exception("Tail setting interrupted flight");
        }
    }
}
