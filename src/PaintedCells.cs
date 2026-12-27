using System;
using System.Collections.Generic;
using Vertex = Lilac.StrandRig.Vertex;

namespace Lilac
{
    // The projected points move, but the UV lattice on each of these
    // cutouts is fixed. Skip quads which cannot contribute a single texel.
    // A grid belongs to one layout and is rebuilt when its stencil changes.
    internal sealed class PaintedCells
    {
        readonly int columns, rows;
        readonly double pad;
        readonly List<int> indices;
        int[] last;

        internal PaintedCells(int columns, int rows, bool filtered = false)
        {
            this.columns = columns;
            this.rows = rows;
            indices = new List<int>(columns * rows);
            // Tri samples half a texel each way. With a foreshortened
            // skirt, its extra integration taps can reach another 1.1.
            pad = filtered ? 1.601 : .501;
        }

        internal List<int> Visible(Vertex[] grid, int[] stencil, int width, int height)
        {
            if (last == stencil) return indices;
            int stride = columns + 1;
            indices.Clear();
            for (int row = 0; row < rows; ++row)
                for (int col = 0; col < columns; ++col)
                {
                    int a = row * stride + col;
                    var lo = grid[a];
                    var hi = grid[a + stride + 1];
                    // U and V increase across and down this grid.
                    int left = Math.Max(0, (int)Math.Floor(lo.U - pad));
                    int right = Math.Min(width, (int)Math.Ceiling(hi.U + pad));
                    int top = Math.Max(0, (int)Math.Floor(lo.V - pad));
                    int bottom = Math.Min(height, (int)Math.Ceiling(hi.V + pad));
                    if (HasInk(stencil, width, left, right, top, bottom)) indices.Add(a);
                }
            last = stencil;
            return indices;
        }

        static bool HasInk(int[] mask, int width, int x0, int x1, int y0, int y1)
        {
            for (int row = y0; row < y1; ++row)
                for (int x = x0; x < x1; ++x)
                    if ((uint)mask[row * width + x] >= 0x18000000) return true;
            return false;
        }
    }
}
