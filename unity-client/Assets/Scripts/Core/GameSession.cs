using System;
using System.Collections.Generic;

namespace SortPuzzle.Core
{
    public enum TapKind { Ignored, Selected, Deselected, Moved, Rejected }

    /// <summary>What a tap on a lane did, so the view can animate it.</summary>
    public readonly struct TapResult
    {
        public readonly TapKind Kind;
        public readonly int Lane;
        public readonly Move Move;

        public TapResult(TapKind kind, int lane, Move move = default)
        {
            Kind = kind;
            Lane = lane;
            Move = move;
        }
    }

    /// <summary>
    /// One play-through of a level: current board, tap-to-select-then-move,
    /// undo history and move counter (undo decrements the counter).
    /// </summary>
    public sealed class GameSession
    {
        private readonly Stack<(Board before, Move move)> history = new Stack<(Board, Move)>();

        public Board Start { get; }
        public Board Board { get; private set; }
        public int SelectedLane { get; private set; } = -1;
        public int MoveCount => history.Count;
        public bool CanUndo => history.Count > 0;
        public bool IsSolved => Rules.IsSolved(Board);

        public GameSession(Board start)
        {
            Start = start ?? throw new ArgumentNullException(nameof(start));
            Board = start;
        }

        public TapResult Tap(int lane)
        {
            if (IsSolved || lane < 0 || lane >= Board.LaneCount)
                return new TapResult(TapKind.Ignored, lane);

            if (SelectedLane < 0)
            {
                if (Board.Height(lane) == 0) return new TapResult(TapKind.Ignored, lane);
                SelectedLane = lane;
                return new TapResult(TapKind.Selected, lane);
            }

            if (SelectedLane == lane)
            {
                SelectedLane = -1;
                return new TapResult(TapKind.Deselected, lane);
            }

            var move = new Move(SelectedLane, lane);
            SelectedLane = -1;
            return TryMove(move)
                ? new TapResult(TapKind.Moved, lane, move)
                : new TapResult(TapKind.Rejected, lane, move);
        }

        public bool TryMove(Move move)
        {
            if (!Rules.IsLegal(Board, move)) return false;
            history.Push((Board, move));
            Board = Rules.Apply(Board, move);
            return true;
        }

        public bool TryUndo(out Move undone)
        {
            SelectedLane = -1;
            if (history.Count == 0)
            {
                undone = default;
                return false;
            }
            var (before, move) = history.Pop();
            Board = before;
            undone = move;
            return true;
        }

        public void Restart()
        {
            history.Clear();
            Board = Start;
            SelectedLane = -1;
        }

        public void ClearSelection() => SelectedLane = -1;
    }
}
