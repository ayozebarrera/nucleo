using System;
using System.Collections.Generic;

// The shaped boss arenas of design/mapa/salas-repetitivas.md P10: the pieces of a fight are read from the room's own floor
// (tools/design/salas_hornos.py F6, salas_nucleo.py N2), not from a second list of coordinates. F6's crucibles are the two
// basins sunk in the floor; N2's pit is the run of air under the three slabs the Shadow breaks. Pure (unit-tested in
// ArenaFloorTests).

namespace Nucleo.Gameplay
{
    /// <summary>Reads gaps in an arena's floor row.</summary>
    public static class ArenaFloor
    {
        /// <summary>The runs of non-solid floor cells between <paramref name="lo"/> and <paramref name="hi"/> (both
        /// inclusive), left to right, as (first cell, cell after the last). <paramref name="solid"/>(x) tells whether the
        /// floor cell at column x holds the feet.</summary>
        public static List<(int x0, int x1)> Gaps(Func<int, bool> solid, int lo, int hi)
        {
            var gaps = new List<(int, int)>();
            int x = lo;
            while (x <= hi)
            {
                if (solid(x)) { x++; continue; }
                int x0 = x;
                while (x <= hi && !solid(x)) x++;
                gaps.Add((x0, x));
            }
            return gaps;
        }

        /// <summary>Splits the run [<paramref name="x0"/>, <paramref name="x1"/>) into <paramref name="count"/> slabs of equal
        /// width (world x of each slab's left and right edge).</summary>
        public static List<(float x0, float x1)> Slabs(float x0, float x1, int count)
        {
            var s = new List<(float, float)>();
            if (count <= 0 || x1 <= x0) return s;
            float w = (x1 - x0) / count;
            for (int i = 0; i < count; i++) s.Add((x0 + i * w, x0 + (i + 1) * w));
            return s;
        }
    }
}
