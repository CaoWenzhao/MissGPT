using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Stage
    {
        double smile, shyness, landedAt = -10;
        double AtEase => Ease((now - landedAt - .154) / .235) * (1 - Ease((now - landedAt - .613) / .376));
        void Arrival()
        {
            // Give the last weight shift a small, open-eyed response. A
            // short accidental pickup or a new gesture gets no extra cue.
            if (Frame != Beat.Watch || UsingSpace || petting || Air.Active && !Air.Returning)
                landedAt = -10;
            else if (Air.SinceLanding >= 0)
                landedAt = now - Air.SinceLanding;
        }
        void Respond(double dt)
        {
            bool smiling = Frame == Beat.Soft && !touchedCurl;
            double linger = petting ? 1 : Ease((touchUntil - now) / .34);
            double age = now - touchBegin;
            double goal = smiling ? linger * Ease((age - (comfort ? .145 : .09)) / (comfort ? .25 : .215)) : 0;
            goal = Math.Max(goal, Math.Max(.92 * Air.Nestle, .49 * Air.Withdraw));
            goal = Math.Max(goal, .56 * AtEase);
            smile += Ink.Clamp(goal - smile, -dt * 4.9, dt * 6.7);
            shyness = smiling && comfort ? 1 - Ease((age - .15) / .32) : 0;
            art.Emotion(smiling || smile > .02, smile, shyness);
        }
    }
    internal sealed partial class Sprites
    {
        bool personal;
        int warmth, hesitate;
        internal void Emotion(bool enabled, double smile, double shy)
        {
            personal = enabled;
            warmth = (int)Math.Round(12 * Ink.Clamp(smile));
            hesitate = (int)Math.Round(12 * Ink.Clamp(shy));
        }
        // Keep the approved endpoints. Between them the corners of the mouth
        // move on a single curve. A dissolve would leave a second mouth.
        BitmapSource ResponsePlate(string name)
        {
            if (!personal || name != "happy" && name != "tender" && name != "open")
                return Expression(name);
            return SmilePlate(warmth, hesitate);
        }
        BitmapSource SmilePlate(int warmth, int hesitate)
        {
            if (warmth == 12 && hesitate == 0)
                return Expression("happy");
            if (warmth == 0 && (hesitate == 12 || hesitate == 0))
                return Expression(hesitate == 12 ? "tender" : "open");
            double a = warmth / 12.0, b = hesitate / 12.0;
            var normal = Expression("open");
            return Cell("answer/" + warmth + "/" + hesitate, Standing, delegate (DrawingContext d)
            {
                d.DrawImage(normal, Standing);
                if (b > 0)
                {
                    d.PushOpacity(b);
                    d.DrawGeometry(null, Ink.P("866791", 8), Ink.G("M363,493 Q385,491 401,477 M531,454 Q552,464 575,464"));
                    Glint(d, 414, 600, 4);
                    Glint(d, 583, 581, 4);
                    d.Pop();
                }
                if (a > 0)
                {
                    d.PushOpacity(a);
                    FlushCheeks(d);
                    Glint(d, 417, 590, 6);
                    Glint(d, 583, 570, 6);
                    d.Pop();
                }
                d.DrawEllipse(Ink.B("FFE9DE"), null, new Point(491, 648), 24, 15);
                double span = 4 + 14 * a + 9 * b;
                double y = 648 - 5 * a + 5 * b;
                var path = new StreamGeometry();
                using (var c = path.Open())
                {
                    c.BeginFigure(new Point(491 - span, y + a), false, false);
                    c.QuadraticBezierTo(new Point(491, 649 + 6 * a - 8 * b), new Point(491 + span, y - a), true, true);
                }
                path.Freeze();
                d.DrawGeometry(null, Ink.P(a > .54 ? "B26077" : "A66872", 8 - a - 1.9 * b), path);
            });
        }
    }
}
