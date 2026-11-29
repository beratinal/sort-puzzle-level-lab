using System;
using System.Collections.Generic;
using System.Text;

namespace SortPuzzle.Core
{
    /// <summary>
    /// Immutable puzzle state: lanes of colors from bottom to top (mirrors Python's State).
    /// Text notation: lanes separated by spaces, letters bottom -> top, "-" = empty lane.
    /// </summary>
    public sealed class Board : IEquatable<Board>
    {
        private readonly int[][] lanes;

        public int Capacity { get; }
        public int LaneCount => lanes.Length;

        public Board(IReadOnlyList<int[]> lanes, int capacity)
        {
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            if (capacity < 1) throw new ArgumentException("capacity must be >= 1", nameof(capacity));
            Capacity = capacity;
            this.lanes = new int[lanes.Count][];
            for (int i = 0; i < lanes.Count; i++)
                this.lanes[i] = lanes[i] == null ? Array.Empty<int>() : (int[])lanes[i].Clone();
        }

        // Internal constructor that takes ownership of the arrays (no copy).
        private Board(int[][] owned, int capacity, bool _)
        {
            lanes = owned;
            Capacity = capacity;
        }

        public int Height(int lane) => lanes[lane].Length;

        public int CarAt(int lane, int indexFromBottom) => lanes[lane][indexFromBottom];

        /// <summary>Top car color, or -1 for an empty lane.</summary>
        public int Top(int lane)
        {
            int[] l = lanes[lane];
            return l.Length == 0 ? -1 : l[l.Length - 1];
        }

        public int[] LaneCopy(int lane) => (int[])lanes[lane].Clone();

        internal bool LaneEquals(int a, int[] other)
        {
            int[] l = lanes[a];
            if (l.Length != other.Length) return false;
            for (int i = 0; i < l.Length; i++)
                if (l[i] != other[i]) return false;
            return true;
        }

        /// <summary>Returns a new board with the top car of <paramref name="from"/> moved (no rule checks).</summary>
        internal Board WithMovedTop(int from, int to)
        {
            var copy = (int[][])lanes.Clone();
            int[] src = lanes[from];
            int car = src[src.Length - 1];
            var newSrc = new int[src.Length - 1];
            Array.Copy(src, newSrc, newSrc.Length);
            var newDst = new int[lanes[to].Length + 1];
            Array.Copy(lanes[to], newDst, lanes[to].Length);
            newDst[newDst.Length - 1] = car;
            copy[from] = newSrc;
            copy[to] = newDst;
            return new Board(copy, Capacity, true);
        }

        public static Board Parse(string text, int capacity)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new FormatException("empty level description");
            var result = new List<int[]>();
            foreach (string token in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (token == "-")
                {
                    result.Add(Array.Empty<int>());
                    continue;
                }
                var lane = new int[token.Length];
                for (int i = 0; i < token.Length; i++)
                {
                    char ch = token[i];
                    // ordinal range check: culture-safe (tr-TR has special I/i rules)
                    if (ch < 'A' || ch > 'Z') throw new FormatException("invalid lane token: " + token);
                    lane[i] = ch - 'A';
                }
                result.Add(lane);
            }
            return new Board(result, capacity);
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lanes.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                if (lanes[i].Length == 0) sb.Append('-');
                foreach (int c in lanes[i]) sb.Append((char)('A' + c));
            }
            return sb.ToString();
        }

        public bool Equals(Board other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null || other.Capacity != Capacity || other.LaneCount != LaneCount) return false;
            for (int i = 0; i < lanes.Length; i++)
                if (!other.LaneEquals(i, lanes[i])) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as Board);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Capacity;
                foreach (int[] lane in lanes)
                {
                    h = h * 31 + lane.Length;
                    foreach (int c in lane) h = h * 31 + c;
                }
                return h;
            }
        }
    }
}
