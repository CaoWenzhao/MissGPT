using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lilac;
using Newtonsoft.Json.Linq;
using Velopack;
using Velopack.Locators;
using Velopack.Sources;

internal static partial class Checks
{
    private static void Require(bool value, string label)
    {
        if (!value)
            throw new InvalidOperationException(label);
        Console.WriteLine("PASS  " + label);
    }

    private static void Reject<T>(Action operation, string label) where T : Exception
    {
        try
        {
            operation();
        }
        catch (T) { Require(true, label); return; }
        throw new InvalidOperationException("Unexpected success: " + label);
    }

    private static BitmapSource Draw(Stage stage)
    {
        return Ink.Render(420, 340, d =>
        {
            d.PushTransform(new ScaleTransform(.25, .25));
            stage.RenderScene(d);
            d.Pop();
        });
    }

    private static int Visible(BitmapSource img)
    {
        var bytes = new byte[img.PixelWidth * img.PixelHeight * 4];
        img.CopyPixels(bytes, img.PixelWidth * 4, 0);
        int visible = 0;
        for (int i = 3; i < bytes.Length; i += 4)
            if (bytes[i] >= 128)
                visible++;
        return visible;
    }

    // Compare the same pose, without an animation tick between layers. This
    // catches geometry that disappears under the hair or clips at the screen.
    private static int WingTop(Stage stage, Prefs prefs, bool peeking)
    {
        var image = Draw(stage);
        int w = image.PixelWidth, h = image.PixelHeight;
        var with = new int[w * h];
        var without = new int[w * h];
        image.CopyPixels(with, w * 4, 0);
        prefs.ShowWings = false;
        try { Draw(stage).CopyPixels(without, w * 4, 0); }
        finally { prefs.ShowWings = true; }

        int top = h, outer = 0, inner = 0;
        for (int i = 0; i < with.Length; ++i)
        {
            if (((int)((uint)with[i] >> 24) - (int)((uint)without[i] >> 24)) < 68)
                continue;
            int x = prefs.Mirror ? w - 1 - i % w : i % w;
            int y = i / w;
            if (x < 2 || x >= w - 2 || y < 2 || y >= h - 2)
                throw new InvalidOperationException("Clipped wing");
            if (x < stage.EyeCenter.X * .25) outer++;
            else inner++;
            top = Math.Min(top, y);
        }
        if (outer < 700 || (peeking ? inner > 8 : inner < 700))
            throw new InvalidOperationException($"Wing coverage: {outer}, {inner}");
        return top;
    }

    private static void CheckWings(int level)
    {
        const double dt = 1.0 / 60;
        var away = new Point(-350, 440);
        foreach (bool peeking in new[] { false, true })
        {
            var cfg = new Prefs { Pixels = level, IdleMode = peeking ? 2 : 1, Mirror = level == 0 };
            var pet = new Stage(cfg);
            for (int f = 0; f < 120; f++) pet.Advance(dt, away, false);
            int idle = WingTop(pet, cfg, peeking);
            int peaks = 0;
            bool raised = false;
            pet.Pat(pet.TopHair, true);
            if (peeking) pet.LetGo();
            for (int f = 1; f <= 90; f++)
            {
                if (!peeking) pet.SlideHead(pet.TopHair);
                pet.Advance(dt, peeking ? away : pet.TopHair, !peeking);
                if (!raised && pet.WingBeat > .45) peaks++;
                raised = pet.WingBeat > .45;
                if ((f == 18 || f == 42) && WingTop(pet, cfg, peeking) > idle - 8)
                    throw new InvalidOperationException("Wing stroke not visible");
                if (f == 30 && WingTop(pet, cfg, peeking) < idle - 6)
                    throw new InvalidOperationException("Wings did not settle between strokes");
            }
            Require(peaks == 2 && !pet.Greeting, peeking ? "two strokes on tap at edge" : "two strokes on sustained pat");
            pet.LetGo();
            pet.Pat(pet.Horn, true);
            Require(!pet.Greeting, "horn touch stays distinct");
        }
    }

    private static void ExerciseScene(string output)
    {
        string[] cels = typeof(Stage).Assembly.GetManifestResourceNames().Where(s => s.StartsWith("cel.")).ToArray();
        Require(cels.Length == 22, "bundled sprites");
        foreach (string sprite in cels)
        {
            var cell = CelBank.Get(sprite[4] - '0', sprite.Substring(6));
            if (Visible(cell) == 0)
                throw new InvalidDataException(sprite);
        }
        foreach (int level in new[] { 0, 1 })
        {
            CheckWings(level);
            var stage = new Stage(new Prefs { Pixels = level, IdleMode = 1, Mirror = level == 0 });
            var dt = 1.0 / 60;
            for (int n = 0; n < 80; n++)
                stage.Advance(dt, new Point(0, 0), false);
            var standing = Draw(stage);
            Require(Visible(standing) > 8000, "idle render level " + level);
            if (output != null)
                Ink.Export(Path.Combine(output, "pet-" + level + ".png"), standing);
            stage.Pat(stage.TopHair, true);
            for (int n = 0; n < 40; n++)
                stage.Advance(dt, stage.TopHair, true);
            Require(stage.Pats == 1 && Visible(Draw(stage)) > 8000, "head interaction");
            stage.LetGo();
            stage.Pat(stage.Horn, true);
            for (int n = 0; n < 10; n++)
                stage.Advance(dt, stage.Horn, true);
            stage.LetGo();
            Require(stage.Pats == 2 && stage.IsHorn(stage.Horn), "horn detection");
            stage.Grab(stage.Handle);
            for (int n = 0; n < 180; n++)
            {
                stage.Advance(dt, stage.HandleFor(stage.Cheek) + new Vector(170, Math.Sin(n * .15) * 215), true);
                if (n % 20 == 0 && Visible(Draw(stage)) < 3000)
                    throw new Exception("Empty animation frame");
            }
            Require(stage.Pulling && stage.Landings > 0, "drag and contact");
            stage.LetGo();
            for (int n = 0; n < 480; n++)
                stage.Advance(dt, new Point(0, 0), false);
            Require(!stage.Pulling && !stage.UsingSpace && Visible(Draw(stage)) > 8000, "release and recovery");
        }

        var panel = new UpdateWindow(delegate
        {
        });
        panel.Present("新版本  2.0.1  ·  3.8 MB", "优化了探头和摸头的小动作。\n保留原来的大小和位置。", "下载并重启", true, null);
        var content = (FrameworkElement)panel.Content;
        content.Measure(new Size(400, double.PositiveInfinity));
        content.Arrange(new Rect(new Point(), content.DesiredSize));
        content.UpdateLayout();
        Require(content.ActualHeight > 160 && content.ActualHeight < 450, "update window layout");
        if (output != null)
        {
            var bitmap = new RenderTargetBitmap(400, (int)Math.Ceiling(content.DesiredSize.Height), 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(content);
            Ink.Export(Path.Combine(output, "window.png"), bitmap);
        }
        panel.Close();
    }

    private static void CheckRelease(string directory)
    {
        string json = File.ReadAllText(Path.Combine(directory, "update.json"));
        var verified = SignedGitHubSource.Verify(json).Assets.Single();
        Require(verified.Version.ToString() == Companion.CurrentVersion, "signed version and assembly version agree");
        var bad = JObject.Parse(json);
        var bytes = Convert.FromBase64String((string)bad["Payload"]);
        bytes[10] ^= 1;
        bad["Payload"] = Convert.ToBase64String(bytes);
        Reject<CryptographicException>(() => SignedGitHubSource.Verify(bad.ToString()), "reject modified manifest");
        Reject<InvalidDataException>(() => SignedGitHubSource.Verify("{}"), "reject unsigned manifest");

        var source = new SignedGitHubSource(() => Task.FromResult(json), asset => new SimpleFileSource(new DirectoryInfo(directory)));
        var packages = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "MissGPT-Check-" + Guid.NewGuid().ToString("N")));
        try
        {
            var previous = new TestVelopackLocator("MissGPT", "1.9.6", packages.FullName);
            var manager = new UpdateManager(source, locator: previous);
            var update = manager.CheckForUpdates();
            Require(update?.TargetFullRelease.Version.ToString() == Companion.CurrentVersion, "upgrade from earlier version");
            manager.DownloadUpdates(update);
            var package = new FileInfo(Path.Combine(packages.FullName, verified.FileName));
            Require(package.Exists && package.Length == verified.Size, "download and verify package");
            var current = new UpdateManager(source, locator: new TestVelopackLocator("MissGPT", Companion.CurrentVersion, packages.FullName));
            Require(current.CheckForUpdates() == null, "no repeated update");
            var future = new UpdateManager(source, locator: new TestVelopackLocator("MissGPT", "99.0.0", packages.FullName));
            Require(future.CheckForUpdates() == null, "no downgrade");
            var offline = new SignedGitHubSource(() => Task.FromException<string>(new IOException("Offline")), asset => null);
            Reject<IOException>(() => new UpdateManager(offline, locator: previous).CheckForUpdatesAsync().GetAwaiter().GetResult(), "offline failure propagates without installing");
            var badDir = packages.CreateSubdirectory("invalid");
            File.WriteAllText(Path.Combine(badDir.FullName, verified.FileName), "truncated");
            var damaged = new SignedGitHubSource(() => Task.FromResult(json), a => new SimpleFileSource(badDir));
            Reject<InvalidDataException>(() => damaged.DownloadReleaseEntry(null, verified,
                Path.Combine(packages.FullName, "test.partial"), i => { }, CancellationToken.None).GetAwaiter().GetResult(),
                "reject damaged package");
        }
        finally
        {
            packages.Delete(true);
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            string images = args.Length > 1 ? Directory.CreateDirectory(args[1]).FullName : null;
            ExerciseScene(images);
            FlightPaths();
            FlightTurns();
            ShortPickup();
            WingRhythm();
            TailMotion();
            FlightWindow(false);
            FlightWindow(true);
            if (args.Length > 0 && args[0] != "-")
                CheckRelease(Path.GetFullPath(args[0]));
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
