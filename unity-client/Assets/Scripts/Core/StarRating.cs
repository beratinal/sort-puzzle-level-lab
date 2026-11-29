using System;

namespace SortPuzzle.Core
{
    /// <summary>Move limits for 3 and 2 stars (exported by the Python level lab).</summary>
    public readonly struct StarThresholds
    {
        public readonly int Three;
        public readonly int Two;

        public StarThresholds(int three, int two)
        {
            if (three < 0 || two < three)
                throw new ArgumentException("need 0 <= three <= two, got " + three + "/" + two);
            Three = three;
            Two = two;
        }
    }

    public static class StarRating
    {
        /// <summary>3 stars at or under the optimum, 2 up to the second limit, otherwise 1.</summary>
        public static int For(int moves, StarThresholds t)
        {
            if (moves <= t.Three) return 3;
            if (moves <= t.Two) return 2;
            return 1;
        }
    }
}
