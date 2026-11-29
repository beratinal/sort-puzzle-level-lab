using System.Collections.Generic;

namespace SortPuzzle.Core
{
    /// <summary>A validated level from the pack (domain model, not the JSON DTO).</summary>
    public sealed class Level
    {
        public int Id { get; }
        public int Seed { get; }
        public Board Start { get; }
        public IReadOnlyList<Move> Solution { get; }
        public int OptimalMoves => Solution.Count;
        public StarThresholds Stars { get; }
        public float Difficulty { get; }
        public bool IsSpike { get; }

        public Level(int id, int seed, Board start, IReadOnlyList<Move> solution, StarThresholds stars,
                     float difficulty, bool isSpike)
        {
            Id = id;
            Seed = seed;
            Start = start;
            Solution = solution;
            Stars = stars;
            Difficulty = difficulty;
            IsSpike = isSpike;
        }
    }

    public sealed class LevelPack
    {
        public int Version { get; }
        public string Generator { get; }
        public IReadOnlyList<Level> Levels { get; }

        public LevelPack(int version, string generator, IReadOnlyList<Level> levels)
        {
            Version = version;
            Generator = generator;
            Levels = levels;
        }
    }
}
