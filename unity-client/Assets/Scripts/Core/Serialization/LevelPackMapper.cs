using System;
using System.Collections.Generic;

namespace SortPuzzle.Core.Serialization
{
    public sealed class LevelFormatException : Exception
    {
        public LevelFormatException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>Validates JSON DTOs and turns them into domain objects.</summary>
    public static class LevelPackMapper
    {
        public const int SupportedVersion = 1;

        public static LevelPack ToDomain(LevelPackData data)
        {
            if (data == null) throw new LevelFormatException("pack is empty");
            if (data.version != SupportedVersion)
                throw new LevelFormatException("unsupported pack version " + data.version);
            if (data.levels == null || data.levels.Length == 0)
                throw new LevelFormatException("pack has no levels");

            var levels = new List<Level>(data.levels.Length);
            foreach (LevelData lv in data.levels) levels.Add(ToDomain(lv));
            return new LevelPack(data.version, data.generator, levels);
        }

        public static Level ToDomain(LevelData lv)
        {
            if (lv == null) throw new LevelFormatException("null level entry");
            string where = "level " + lv.id + ": ";
            try
            {
                if (lv.lanes == null || lv.lanes.Length != lv.colors + lv.empty)
                    throw new LevelFormatException(where + "lane count must equal colors + empty");

                var lanes = new List<int[]>(lv.lanes.Length);
                foreach (LaneData lane in lv.lanes) lanes.Add(lane?.cars ?? Array.Empty<int>());
                var board = new Board(lanes, lv.capacity);
                Rules.ValidateLevel(board);

                var distinct = new HashSet<int>();
                for (int i = 0; i < board.LaneCount; i++)
                    for (int j = 0; j < board.Height(i); j++) distinct.Add(board.CarAt(i, j));
                if (distinct.Count != lv.colors)
                    throw new LevelFormatException(where + "expected " + lv.colors + " colors, found " + distinct.Count);

                var solution = new List<Move>();
                foreach (MoveData m in lv.solution ?? Array.Empty<MoveData>())
                {
                    if (m == null || m.from < 0 || m.from >= board.LaneCount || m.to < 0 || m.to >= board.LaneCount)
                        throw new LevelFormatException(where + "solution move out of range");
                    solution.Add(new Move(m.from, m.to));
                }
                if (lv.optimalMoves != solution.Count)
                    throw new LevelFormatException(where + "optimalMoves does not match the solution length");
                if (lv.stars == null) throw new LevelFormatException(where + "missing star thresholds");

                return new Level(lv.id, lv.seed, board, solution, new StarThresholds(lv.stars.three, lv.stars.two),
                                 lv.difficulty, lv.spike);
            }
            catch (LevelFormatException)
            {
                throw;
            }
            catch (ArgumentException e)
            {
                throw new LevelFormatException(where + e.Message, e);
            }
        }
    }
}
