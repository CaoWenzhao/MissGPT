using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Lilac
{
    // Preserve the exact pixel grid prepared by the WPF renderer. Keeping just two
    // premultiplied grids in the exe avoids decoding megabyte art during a gesture.
    internal static class CelBank
    {
        internal static string Tag(int grid, string key)
        {
            return "cel." + grid + "." + key;
        }
        internal static BitmapSource Get(int grid, string key)
        {
            using (var stream = Desk.Read(Tag(grid, key)))
            using (var zip = new DeflateStream(stream, CompressionMode.Decompress))
            using (var blob = new BinaryReader(zip))
            {
                int w = blob.ReadInt32(), h = blob.ReadInt32();
                if (w <= 0 || h <= 0 || w > 512 || h > 512)
                    throw new InvalidDataException(key);
                var pixels = blob.ReadBytes(w * h * 4);
                var tile = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
                tile.Freeze();
                return tile;
            }
        }
    }
}
