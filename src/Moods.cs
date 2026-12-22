using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Lilac
{
    internal sealed partial class Sprites
    {
        static void Glint(DrawingContext d, double x, double y, double radius)
        {
            d.DrawRectangle(Ink.B("FFFEFE"), null, new Rect(x - radius, y - radius, radius * 2, radius * 2));
        }
        static void FlushCheeks(DrawingContext d)
        {
            var brush = new RadialGradientBrush(Ink.B("66FF849C").Color, Ink.B("00FFA990").Color);
            foreach (var p in new Point[] { new Point(402, 635), new Point(576, 620) })
            {
                d.DrawEllipse(brush, null, p, 43, 24);
                d.PushTransform(new TranslateTransform(p.X, p.Y));
                d.DrawGeometry(null, Ink.P("90EA8D98", 4.5), Ink.G("M-17,7 L-11,-5 M-4,5 L2,-7 M10,3 L16,-9"));
                d.Pop();
            }
        }
        // Use the pupil openings. Clip after sampling as well so a partial
        // texel can never light the cheek when the head turns.
        static Geometry EyePair()
        {
            var pair = new GeometryGroup();
            pair.Children.Add(leftEye);
            pair.Children.Add(rightEye);
            pair.Freeze();
            return pair;
        }
        static readonly Lazy<Geometry> irisWindows = new Lazy<Geometry>(EyePair);
        static readonly Rect poolBox = new Rect(350, 532, 287, 91);
        static Brush ClearWater()
        {
            var b = new LinearGradientBrush(Ink.B("599AA0E6").Color, Ink.B("DAAACAFA").Color, 90);
            b.GradientStops.Add(new GradientStop(Ink.B("B9BDDEFF").Color, .60));
            b.Freeze();
            return b;
        }
        static readonly Brush softWater = ClearWater();
        static void Reflection(DrawingContext p, bool right)
        {
            p.PushClip(right ? rightEye : leftEye);
            p.DrawGeometry(softWater, null, Ink.G(right ?
                "M532,577 Q575,588 625,560 L632,605 L532,607Z" :
                "M359,576 Q385,600 436,592 L437,622 L357,621Z"));
            p.DrawGeometry(null, Ink.P("B07773BE", 5.1), Ink.G(right ?
                "M544,577 Q577,585 614,565" :
                "M366,582 Q390,601 429,593"));
            p.DrawGeometry(null, Ink.P("FFFFFF", 6.8), Ink.G(right ?
                "M571,586 Q585,585 602,577" :
                "M379,594 Q387,600 401,601"));
            p.DrawEllipse(Ink.B("FFFFFF"), null, right ? new Point(602, 575) : new Point(378, 593), 9.2, 8.1);
            p.DrawEllipse(Ink.B("F3E6FFFF"), null, right ? new Point(574, 593) : new Point(402, 610), 7.3, 3.8);
            p.DrawEllipse(Ink.B("F4FFFFFF"), null, right ? new Point(551, 582) : new Point(419, 598), 5.3, 4.8);
            p.DrawEllipse(Ink.B("EFFFFFFF"), null, right ? new Point(583, 551) : new Point(416, 572), 4.7, 4.7);
            p.Pop();
        }
        void Tears(DrawingContext d, double strength)
        {
            if (strength < .002)
                return;
            d.PushClip(irisWindows.Value);
            PaintWater(d, strength);
            d.Pop();
        }
        void PaintWater(DrawingContext d, double strength)
        {
            var tile = Cell("tears", poolBox, delegate (DrawingContext p)
            {
                p.PushTransform(new TranslateTransform(-poolBox.X, -poolBox.Y));
                Reflection(p, false);
                Reflection(p, true);
                p.Pop();
            });
            d.PushOpacity(Ink.Clamp(strength));
            d.DrawImage(tile, poolBox);
            d.Pop();
        }
        BitmapSource Mood(string face)
        {
            var original = Expression(face == "watery" ? "dew" : face == "beam" ? "smile" : "open");
            return Cell("snow" + "/" + face, Standing, delegate (DrawingContext d)
            {
                d.DrawImage(original, Standing);
                if (face == "watery")
                {
                    FlushCheeks(d);
                    Tears(d, 1);
                    Glint(d, 390, 580, 5);
                    Glint(d, 550, 562, 5);
                    d.DrawGeometry(Ink.B("FFE8DE"), null, Ink.G("M467,617 H516 V652 H467Z"));
                    d.DrawGeometry(null, Ink.P("A96177", 7), Ink.G("M464,643 Q471,629 484,635 Q493,629 504,638 L511,643"));
                }
                else if (face == "quiet" || face == "tender")
                {
                    d.DrawGeometry(null, Ink.P("866791", 8), Ink.G("M363,493 Q385,491 401,477 M531,454 Q552,464 575,464"));
                    if (face == "quiet")
                        Tears(d, 1);
                    Glint(d, 414, 600, 4);
                    Glint(d, 583, 581, 4);
                    if (face == "tender")
                    {
                        d.DrawEllipse(Ink.B("FFE9DE"), null, new Point(491, 649), 19, 14);
                        d.DrawGeometry(null, Ink.P("A66872", 6.1), Ink.G("M476,653 Q489,641 502,653"));
                    }
                }
                else if (face == "lost" || face == "fluster" || face == "round")
                {
                    d.DrawGeometry(null, Ink.P("8B7294", 6), Ink.G("M367,489 Q383,479 399,480 M530,455 Q551,443 570,452"));
                    if (face == "round")
                    {
                        d.DrawEllipse(Ink.B("CD7785"), Ink.P("964F6A", 3.8), new Point(491, 648), 8.4, 10);
                        d.DrawEllipse(Ink.B("FFB5AC"), null, new Point(492, 651), 5, 4);
                    }
                    else if (face == "fluster")
                    {
                        d.DrawRectangle(Ink.B("FFE9DE"), null, new Rect(469, 635, 45, 28));
                        d.DrawGeometry(null, Ink.P("AC6375", 6.6), Ink.G("M469,650 Q476,639 484,648 Q490,653 496,646 Q503,640 510,647"));
                    }
                }
                else if (face == "joy" || face == "happy")
                {
                    FlushCheeks(d);
                    Glint(d, 417, 590, 6);
                    Glint(d, 583, 570, 6);
                    d.DrawEllipse(Ink.B("FFE9DE"), null, new Point(491, 648), 24, 15);
                    d.DrawGeometry(null, Ink.P("B26077", 7), Ink.G(face == "joy" ? "M470,643 Q493,663 511,640" : "M473,644 Q491,655 508,642"));
                }
                else if (face == "beam")
                {
                    FlushCheeks(d);
                    d.DrawGeometry(Ink.B("EF8A98"), Ink.P("995265", 5), Ink.G("M464,632 Q485,637 512,628 Q511,660 489,660 Q470,661 464,632Z"));
                    d.DrawGeometry(Ink.B("FFF5EE"), null, Ink.G("M469,634 Q489,638 507,632 L505,639 473,642Z"));
                }
            });
        }
    }
}
