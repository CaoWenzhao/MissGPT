using System;
using System.Windows;
using Lilac;

internal static partial class Checks
{
    // Measure what actually made it onto the stage. The lower strip contains
    // the hem, both shoes and the trailing hair. It should lag behind the face.
    private static double Silhouette(Stage stage, bool mirror, int direction)
    {
        var frame = Draw(stage);
        int w = frame.PixelWidth, h = frame.PixelHeight;
        var pix = new int[w * h];
        frame.CopyPixels(pix, w * 4, 0);
        int sum = 0, count = 0;
        for (int i = 0; i < pix.Length; ++i)
        {
            if ((uint)pix[i] < 0x60000000) continue;
            int x = i % w, y = i / w;
            if (x < 1 || x >= w - 1 || y < 1 || y >= h - 1)
                throw new Exception("Airborne shape cut off by the window");
            if (y < h * .84) continue;
            sum += x;
            count++;
        }
        if (count < 120) throw new Exception("Feet missing under the dress");
        double face = stage.EyeCenter.X * w / Stage.W;
        if (mirror) face = w - face;
        double tilt = direction * (face - sum / (double)count);
        if (tilt < 26) throw new Exception($"Flight silhouette has no direction: {tilt:F1}");
        return tilt;
    }

    private static void ShortPickup()
    {
        var screen = new Rect(0, 0, 1600, 900);
        var home = new Rect(1378, 720, 222, 180);
        var press = home.TopLeft + new Vector(160, 128);
        const double dt = 1.0 / 60;
        var air = new Flight();
        air.Take(press, screen, home, false);
        air.Release(press);
        if (air.Active) throw new Exception("Cancelled drag started a flight");
        // Cross the lift threshold then change our mind within 100 ms.
        air.Take(press, screen, home, false);
        for (int j = 0; j < 6; ++j) air.Step(dt, press - new Vector(0, 22));
        air.Release(press);
        if (!air.Returning || air.Weight <= 0) throw new Exception("Missing soft put-down");
        for (int i = 0; i < 60; ++i)
        {
            double old = air.Weight;
            double y = air.Position.Y;
            air.Step(0, press);
            air.Step(dt, press);
            if (air.Weight > old + .0001 || air.Position.Y < y - .001 || double.IsNaN(air.Bank))
                throw new Exception("Short put-down caused a second takeoff");
        }
        if (air.Active || air.Position != home.TopLeft)
            throw new Exception("Short put-down failed to return home");

        // Catch her partway through coming home and let her resume following.
        air.Take(press, screen, home, false);
        var hand = new Point(722, 348);
        for (int n = 0; n < 60; ++n) air.Step(dt, hand);
        air.Release(hand);
        air.GoHome();
        for (int n = 0; n < 53; ++n) air.Step(dt, hand);
        var before = air.Position;
        hand = before + new Vector(105, 112);
        air.Take(hand, screen, home, false);
        air.Step(dt, hand);
        if (!air.Held || (air.Position - before).Length > 1) throw new Exception("Midair catch jumped");
        air.Release(hand);
        if (!air.Following) throw new Exception("Midair release lost the flight");
        air.GoHome();
        for (int n = 0; n < 360; ++n) air.Step(dt, hand);
        Require(!air.Active && air.Position == home.TopLeft, "cancelled pickup, interrupted return and catch");
    }

    private static void FlightTurns()
    {
        foreach (int hz in new[] { 24, 60, 144 })
        foreach (bool mirror in new[] { false, true })
        {
            var desk = new Rect(0, 0, 2400, 1000);
            var dock = new Rect(mirror ? 0 : 2153, 800, 247, 200);
            var s = new Stage(new Prefs { Pixels = mirror ? 0 : 1, IdleMode = mirror ? 2 : 1,
                Mirror = mirror, CheckUpdates = false });
            var air = s.Air;
            double dt = 1.0 / hz;
            int sign = mirror ? -1 : 1;
            Point Cursor(double x, double y) => new Point(mirror ? desk.Width - x : x, y);
            int touches = 0;
            double coast = 0;
            void Tick(Point cursor)
            {
                double previous = air.Bank;
                air.Step(dt, cursor);
                if (Math.Abs(air.Bank - previous) > 10 * dt)
                    throw new Exception("Abrupt roll through reversal");
                coast = Math.Max(coast, air.Sail);
                double u = (cursor.X - air.Position.X) / dock.Width;
                var pt = new Point(Stage.W * (mirror ? 1 - u : u), Stage.H * (cursor.Y - air.Position.Y) / dock.Height);
                s.Advance(dt, pt, false);
                if (air.Contact)
                {
                    ++touches;
                    var eyes = s.EyeCenter - pt;
                    if (Math.Abs(air.Bank) > .35 || Math.Abs(eyes.X - sign * Flight.PointerInset) > 70 ||
                        eyes.Y < 209 || eyes.Y > 303)
                        throw new Exception("Off-centre forehead touch");
                }
            }

            // Include drawing both cold and warmed assets. Warming a layer
            // must not advance the pose, even if the pet has just been lifted.
            for (int i = 0; i < hz; ++i) s.Advance(dt, new Point(-800, 0), false);
            if (hz == 60) for (int i = 0; i < 40; ++i) s.PrimeFlightFrame();
            var held = Cursor(1240, 444);
            s.StartLift(Cursor(2310, 914), desk, dock);
            for (int i = 0; i < hz; ++i) Tick(held);
            air.Release(held);
            for (int i = 0; i < hz * 5 / 4; ++i) Tick(Cursor(220, 358));
            if (air.Bank > -.83 || air.Trail > -.8 || air.Facing > -.8 || air.Wind > -.72)
                throw new Exception("First turn too weak");
            double lean = Silhouette(s, mirror, -sign);
            int look = -1, chest = -1, feet = -1, hair = -1;
            for (int i = 0; i < hz * 3 / 2; ++i)
            {
                Tick(Cursor(2160, 490));
                if (look < 0 && air.Facing > 0) look = i;
                if (chest < 0 && air.Bank > 0) chest = i;
                if (feet < 0 && air.Trail > 0) feet = i;
                if (hair < 0 && air.Wind > 0) hair = i;
                if (i == hz / 3 && Visible(Draw(s)) < 8000) throw new Exception("Missing turn");
            }
            if (!(look >= 0 && chest > look && feet > chest && hair > feet && hair < hz))
                throw new Exception($"Turn order at {hz} Hz: {look} {chest} {feet} {hair}");
            double other = Silhouette(s, mirror, sign);
            if (other / lean < .55 || other / lean > 1.8 || coast < .3)
                throw new Exception($"Unbalanced cruise: {lean:F1}/{other:F1}, glide {coast:F2}");
            for (int i = 0; i < 7 * hz; ++i) Tick(Cursor(2160, 490));
            if (touches != 1 || air.Regard < .8 || air.Facing < .24 ||
                Math.Abs(air.Bank) > .03 || Math.Abs(air.Trail) > .03 || air.Sail > .02)
                throw new Exception("Failed to settle and face the cursor");
        }
        Require(true, "bank, toe and hair follow-through, glide and nuzzle in both directions");
    }
}
