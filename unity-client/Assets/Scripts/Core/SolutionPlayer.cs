using System;
using System.Collections.Generic;

namespace SortPuzzle.Core
{
    /// <summary>Replays a stored optimal solution step by step on a session.</summary>
    public sealed class SolutionPlayer
    {
        private readonly GameSession session;
        private readonly IReadOnlyList<Move> solution;

        public int StepIndex { get; private set; }
        public int StepCount => solution.Count;
        public bool HasNext => StepIndex < solution.Count;

        public SolutionPlayer(GameSession session, IReadOnlyList<Move> solution)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.solution = solution ?? throw new ArgumentNullException(nameof(solution));
        }

        /// <summary>Resets the session to the start so the solution applies from move 1.</summary>
        public void Begin()
        {
            session.Restart();
            StepIndex = 0;
        }

        public Move Step()
        {
            if (!HasNext) throw new InvalidOperationException("solution already finished");
            Move m = solution[StepIndex];
            if (!session.TryMove(m))
                throw new IllegalMoveException("solution step " + (StepIndex + 1) + " (" + m + ") is illegal");
            StepIndex++;
            return m;
        }
    }
}
