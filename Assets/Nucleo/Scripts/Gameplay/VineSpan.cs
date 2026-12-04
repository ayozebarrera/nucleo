namespace Nucleo.Gameplay
{
    /// <summary>What the drawn strand of a climbable vine ends on, at its top or its bottom.</summary>
    public enum VineEnd
    {
        /// <summary>Permanent rock ('#'): a ceiling it hangs from or a floor it rests on.</summary>
        Rock,
        /// <summary>A door or the room's edge: the strand keeps going past the edge, out of every camera view.</summary>
        Door,
        /// <summary>Another vine column of the same x: the two strands meet.</summary>
        Vine,
        /// <summary>A water surface: the strand dips into it.</summary>
        Water,
        /// <summary>The rim of the floor hole it comes out of (a vine rising out of a hole, or under a blocker floor of a
        /// tall room): it ends where the climb ends, as if hanging from the lip.</summary>
        HoleRim,
        /// <summary>A free hanging end, high over the ground (a jump-to-grab end): drawn with a natural tip.</summary>
        Tip,
    }

    /// <summary>Where the drawn strand of a climbable vine starts and ends, in room space (y up).</summary>
    public readonly struct VineStrandSpan
    {
        /// <summary>Lowest and highest y of the drawn strand.</summary>
        public readonly float Bottom, Top;
        /// <summary>What each end rests on.</summary>
        public readonly VineEnd BottomEnd, TopEnd;

        /// <summary>A span.</summary>
        public VineStrandSpan(float bottom, VineEnd bottomEnd, float top, VineEnd topEnd)
        {
            Bottom = bottom; BottomEnd = bottomEnd; Top = top; TopEnd = topEnd;
        }
    }

    /// <summary>
    /// The drawn extent of a climbable vine ('v' cells). A vine never ends in mid-air: its strand (visual only, the
    /// climbable cells stay the 'v' ones) hangs from permanent rock, or leaves through a door / the room's edge, or meets
    /// the next vine of its column. Cells that can disappear (crust, mechanisms, dry roots, barriers...) are not
    /// anchors: the strand runs on behind them, so it still hangs from something once they are gone (G1's crust, G2's
    /// mechanism), unless that would stand a fake vine up through a tall room: then, and for a vine climbing up out of
    /// a floor hole, it ends at the hole's rim, where the climb ends. At the bottom it rests on the ground when the
    /// ground is within the golem's reach, and otherwise ends with a natural tip.
    /// </summary>
    public static class VineSpan
    {
        /// <summary>Most empty cells between a vine's bottom and the ground that the strand still bridges down to
        /// (the golem, 2.3 m tall, standing there touches the lowest vine cell anyway).</summary>
        public const int MaxGroundGap = 2;

        /// <summary>Most empty cells a strand crosses over a blocker to reach the rock above it (a low chamber over
        /// a hole); with more, it would stand in the room above as a fake climbable vine and ends at the rim.</summary>
        public const int MaxCrossAir = 4;

        /// <summary>Metres a strand runs on past the room's edge or a door, so no camera sees it end.</summary>
        public const float PastEdge = 4f;

        /// <summary>Metres a strand dips under a water surface.</summary>
        public const float WaterDip = 0.6f;

        /// <summary>Cells that block the way but can disappear (they are drawn as room entities, not as rock).</summary>
        public const string Removable = "EcDFkwMLQnrtp";

        // Water cells, the murky pools ('w') included: a strand over them dips in.
        static bool IsWater(char c) => WaterCells.IsWater(c) || c == 'w';

        /// <summary>The drawn span of the vine column <paramref name="x"/> whose climbable cells run from row
        /// <paramref name="climbBottom"/> (lowest 'v' cell, from the bottom) up to <paramref name="climbTop"/> (one
        /// past the highest 'v' cell).</summary>
        public static VineStrandSpan Of(RoomGrid g, int x, int climbBottom, int climbTop)
        {
            // Bottom first: a vine whose foot is the room's edge or a door is the climb up out of a hole.
            char under = climbBottom > 0 ? g.At(x, climbBottom - 1) : '\0';
            bool fromBelow = climbBottom <= 0 || char.IsDigit(under);
            float bottom; VineEnd bottomEnd;
            if (fromBelow) { bottom = -PastEdge; bottomEnd = VineEnd.Door; }
            else
            {
                int y = climbBottom - 1;
                while (y >= 0 && !Stops(g.At(x, y))) y--;
                int gap = climbBottom - 1 - y;
                char c = y >= 0 ? g.At(x, y) : '\0';
                if (y >= 0 && c == 'v') { bottom = y + 1; bottomEnd = VineEnd.Vine; }
                else if (gap > MaxGroundGap) { bottom = climbBottom; bottomEnd = VineEnd.Tip; }
                else if (y < 0 || char.IsDigit(c)) { bottom = -PastEdge; bottomEnd = VineEnd.Door; }
                else if (IsWater(c)) { bottom = y + 1 - WaterDip; bottomEnd = VineEnd.Water; }
                else { bottom = y + 1; bottomEnd = VineEnd.Rock; }
            }

            // Top: up through air and removable cells to rock, a door, the edge or the next vine.
            float top; VineEnd topEnd;
            int t = climbTop, rim = -1, air = 0;
            while (t < g.H)
            {
                char c = g.At(x, t);
                if (c == '#' || c == 'v' || char.IsDigit(c)) break;
                if (!IsRemovableOrWater(c))
                {
                    if (rim < 0) rim = t; // first air cell: the rim of the hole the vine comes out of
                    air++;
                }
                t++;
            }
            if (t >= g.H || char.IsDigit(g.At(x, t))) { top = g.H + PastEdge; topEnd = VineEnd.Door; }
            else { top = t; topEnd = g.At(x, t) == 'v' ? VineEnd.Vine : VineEnd.Rock; }
            // What looks climbable must be climbable: past a blocker (a crust or dry-root floor, a mechanism) the
            // strand crosses a low chamber to its rock (G1), but never stands up through a tall room as a fake vine
            // (G3's and G4's dry-root floors): there, and for a vine rising out of a floor hole (the climb back up),
            // it ends at the rim of the hole it comes out of.
            if (rim >= 0 && (air > MaxCrossAir || (fromBelow && topEnd != VineEnd.Door))) { top = rim; topEnd = VineEnd.HoleRim; }
            return new VineStrandSpan(bottom, bottomEnd, top, topEnd);
        }

        // Where a strand going down stops: rock, a door, water or another vine (air and removable cells are crossed).
        static bool Stops(char c) => c == '#' || c == 'v' || char.IsDigit(c) || IsWater(c);

        static bool IsRemovableOrWater(char c) => Removable.IndexOf(c) >= 0 || IsWater(c);
    }
}
