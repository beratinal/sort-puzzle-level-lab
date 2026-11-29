using System;
using System.Collections.Generic;

namespace SortPuzzle.Core
{
    public sealed class IllegalMoveException : InvalidOperationException
    {
        public IllegalMoveException(string message) : base(message) { }
    }

    /// <summary>
    /// The game rules. Mirrors python/sortlab/engine.py one-to-one:
    /// a move takes the single top car of a lane onto an empty lane, or onto a car
    /// of the same color in a lane that still has room.
    /// </summary>
    public static class Rules
    {
        public static bool IsLegal(Board board, Move move)
        {
            int n = board.LaneCount;
            if (move.From == move.To || move.From < 0 || move.From >= n || move.To < 0 || move.To >= n)
                return false;
            if (board.Height(move.From) == 0) return false;
            if (board.Height(move.To) == 0) return true;
            return board.Top(move.To) == board.Top(move.From) && board.Height(move.To) < board.Capacity;
        }

        /// <summary>All legal moves, source then target ascending, including no-ops.</summary>
        public static List<Move> LegalMoves(Board board)
        {
            var moves = new List<Move>();
            for (int from = 0; from < board.LaneCount; from++)
                for (int to = 0; to < board.LaneCount; to++)
                {
                    var m = new Move(from, to);
                    if (IsLegal(board, m)) moves.Add(m);
                }
            return moves;
        }

        /// <summary>True if the move does not change the board up to lane order.</summary>
        public static bool IsNoOp(Board board, Move move)
        {
            int[] rest = board.LaneCopy(move.From);
            if (rest.Length == 0) return false;
            Array.Resize(ref rest, rest.Length - 1);
            return board.LaneEquals(move.To, rest);
        }

        public static Board Apply(Board board, Move move)
        {
            if (!IsLegal(board, move))
                throw new IllegalMoveException("illegal move " + move + " in " + board);
            return board.WithMovedTop(move.From, move.To);
        }

        public static Board Replay(Board board, IEnumerable<Move> moves)
        {
            foreach (Move m in moves) board = Apply(board, m);
            return board;
        }

        public static bool IsLaneComplete(Board board, int lane)
        {
            int h = board.Height(lane);
            if (h != board.Capacity) return false;
            int c = board.CarAt(lane, 0);
            for (int i = 1; i < h; i++)
                if (board.CarAt(lane, i) != c) return false;
            return true;
        }

        public static bool IsSolved(Board board)
        {
            for (int i = 0; i < board.LaneCount; i++)
                if (board.Height(i) != 0 && !IsLaneComplete(board, i)) return false;
            return true;
        }

        /// <summary>Throws unless the board is a valid level (mirrors validate_level).</summary>
        public static void ValidateLevel(Board board)
        {
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < board.LaneCount; i++)
            {
                if (board.Height(i) > board.Capacity)
                    throw new ArgumentException("lane " + i + " exceeds capacity " + board.Capacity);
                for (int j = 0; j < board.Height(i); j++)
                {
                    int c = board.CarAt(i, j);
                    counts[c] = counts.TryGetValue(c, out int n) ? n + 1 : 1;
                }
            }
            if (counts.Count == 0) throw new ArgumentException("level has no cars");
            for (int c = 0; c < counts.Count; c++)
            {
                if (!counts.TryGetValue(c, out int n))
                    throw new ArgumentException("colors must be numbered 0..C-1");
                if (n != board.Capacity)
                    throw new ArgumentException("color " + c + " has " + n + " cars, expected " + board.Capacity);
            }
        }
    }
}
