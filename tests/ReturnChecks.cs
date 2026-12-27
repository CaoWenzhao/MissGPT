using System;
using System.Windows;
using Lilac;

internal static partial class Checks
{
    // Read the rendered silhouette with a monitor to the left and above
    // the primary one. Include empty pixels just outside the visible edge.
    static void CheckFlightTarget(Stage pet, bool mirror, Point cursor)
    {
        var image = Draw(pet);
        int w = image.PixelWidth, h = image.PixelHeight;
        const int x = -1360, y = -541;
        var box = new Rect(x - .5, y - .5, w, h);
        var work = new Rect(-1800, -900, 1800, 900);
        var shape = pet.ReturnOutline;
        const int start = int.MaxValue - 12;
        var target = new ReturnTarget(box, work, mirror, shape, start);
        var pixels = new int[w * h];
        image.CopyPixels(pixels, 4 * w, 0);
        int inside = 0, outside = 0;
        for (int i = 0; i < pixels.Length; ++i)
        {
            if (((uint)pixels[i] >> 24) < 128) continue;
            int u = x + i % w, v = y + i / w;
            if (!target.Hit(u, v)) throw new Exception($"Missed visible pixel at {u}, {v}");
            ++inside;
            // Check just beyond each exposed row rather than relying on
            // a hard-coded position of a flapping wing.
            if (i % w >= 10 && (pixels[i - 10] >> 24) == 0 && target.Hit(u - 10, v)) ++outside;
            if (i % w < w - 10 && (pixels[i + 10] >> 24) == 0 && target.Hit(u + 10, v)) ++outside;
        }
        int px = x + (int)Math.Round((mirror ? 1 - cursor.X / Stage.W : cursor.X / Stage.W) * w);
        int py = y + (int)Math.Round(cursor.Y * h / Stage.H);
        if (!pet.Air.Passing || !target.Hit(px, py) || inside < 10000 || outside < 1500)
            throw new Exception($"Small return area at greeting: {inside}, {outside}, {px}, {py}");
        if (target.Hit(x, y) || target.Hit(x + w, y) || target.Hit(x - w, py) ||
            new ReturnTarget(box, new Rect(x, y, w, py - y), mirror, shape, start).Hit(px, py))
            throw new Exception("Covered empty corner or taskbar");

        int calls = 0;
        bool Recall() { ++calls; return true; }
        var button = new ReturnButton();
        var moved = new ReturnTarget(new Rect(x + 2 * w, y, w, h), work, mirror, shape, start);
        bool Press(ReturnTarget now, ReturnTarget prior, int age) =>
            button.Press(now, prior, px, py, unchecked(start + age), (a, b) => true, Recall);
        if (Press(null, target, 8) || Press(moved, target, 80) || Press(target, null, 300)
            || button.Press(target, null, px, py, start, (a, b) => false, Recall)
            || button.Press(target, null, px, py, start, (a, b) => true, () => false)
            || calls != 0 || button.Release())
            throw new Exception("Claimed a stale, obstructed or unpaired press");
        if (!Press(moved, target, 29) || !button.Release() || button.Release()
            || !Press(target, null, 35) || !button.Release() || button.Release() || calls != 2)
            throw new Exception("Lost a return or its matching release on a fast turn");
        Require(true, "right-click margin and priority during forehead contact " + (mirror ? "left" : "right"));
    }
}
