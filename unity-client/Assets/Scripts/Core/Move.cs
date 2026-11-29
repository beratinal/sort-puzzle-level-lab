using System;

namespace SortPuzzle.Core
{
    /// <summary>Move the top car of lane <see cref="From"/> onto lane <see cref="To"/>.</summary>
    public readonly struct Move : IEquatable<Move>
    {
        public readonly int From;
        public readonly int To;

        public Move(int from, int to)
        {
            From = from;
            To = to;
        }

        public bool Equals(Move other) => From == other.From && To == other.To;
        public override bool Equals(object obj) => obj is Move other && Equals(other);
        public override int GetHashCode() => From * 397 ^ To;
        public override string ToString() => From + "->" + To;

        public static bool operator ==(Move a, Move b) => a.Equals(b);
        public static bool operator !=(Move a, Move b) => !a.Equals(b);
    }
}
