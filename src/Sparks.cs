using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
namespace Lilac
{
    internal sealed class Sparks
    {
        struct Bit
        {
            public Point At;
            public Vector Velocity;
            public double Age, Life, Radius, Angle, Spin;
            public int Kind;
            public string Color;
        }
        readonly List<Bit> bits = new List<Bit>();
        readonly Random rng = new Random(71839);
        public int Count
        {
            get
            {
                return bits.Count;
            }
        }
        // A single little heart and its glint clear the fringe on either
        // side of the pointer. Visible even on the smallest desktop setting.
        internal void BrowTouch(Point brow, bool mirrored)
        {
            // A Windows pointer still slopes to the right at the left dock.
            double direction = mirrored ? -1 : 1;
            bits.Add(new Bit { At = brow + new Vector(-29 * direction, -20), Velocity = new Vector(-131 * direction, -212),
                Life = .62, Radius = 23, Spin = -49 * direction, Kind = 0, Color = "F26F97" });
            bits.Add(new Bit { At = brow + new Vector(31 * direction, -25), Velocity = new Vector(165 * direction, -282),
                Life = .48, Radius = 21, Angle = 2, Spin = 86 * direction, Kind = 1, Color = "F9B843" });
        }
        public void Scatter(Point source, int quantity, int kind)
        {
            for (int i = 0; i < quantity; i++)
            {
                double a = 2 * Math.PI * (rng.NextDouble() * .45 + .025 + i) / (double)quantity;
                var v = new Vector(Math.Cos(a), Math.Sin(a));
                double speed = 110 + 100 * rng.NextDouble();
                int k = rng.NextDouble() < .28 ? 1 : kind;
                if (bits.Count > 52)
                    bits.RemoveAt(0);
                bits.Add(new Bit { At = source + v * (k == 0 ? 32 : 20), Velocity = v * speed + new Vector(0, -90), Life = .42 + rng.NextDouble() * .40, Radius = 7 + rng.NextDouble() * 10, Angle = rng.Next(360), Spin = rng.Next(-160, 160), Kind = k, Color = k == 0 ? (i % 2 == 0 ? "FB6685" : "FF9BB3") : k == 1 ? (i % 2 == 0 ? "FFB531" : "FFDF88") : k == 2 ? "E8E1FF" : "AD8CE6" });
            }
        }
        public void Tick(double dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit b = bits[i];
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    bits.RemoveAt(i);
                    continue;
                }
                b.Velocity.Y += (b.Kind == 0 ? -50 : 340) * dt;
                b.At += b.Velocity * dt;
                b.Angle += b.Spin * dt;
                bits[i] = b;
            }
        }
        public void Draw(DrawingContext d)
        {
            foreach (var b in bits)
            {
                double k = b.Age / b.Life;
                double r = b.Radius * (.5 + .65 * Math.Sin(Math.PI * k));
                d.PushOpacity(1 - Ink.Smooth((k - .55) / .45));
                if (b.Kind == 0)
                {
                    Ink.Heart(d, b.At, r + 3, "FFF2FA", b.Spin * .28);
                    Ink.Heart(d, b.At, r, b.Color, b.Spin * .28);
                }
                else if (b.Kind == 1)
                {
                    Ink.Star(d, b.At, r + 4, "FFFDFF", b.Angle);
                    Ink.Star(d, b.At, r, b.Color, b.Angle);
                }
                else
                {
                    d.DrawEllipse(Ink.B("8BDCDAFF"), Ink.P("F4F0FF", 2), b.At, r * .6, r * .6);
                    d.DrawEllipse(Ink.B("FFFFFF"), null, b.At - new Vector(r * .19, r * .19), r * .19, r * .19);
                }
                d.Pop();
            }
        }
    }
}
