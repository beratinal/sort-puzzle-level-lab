using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SortPuzzle.Core;
using SortPuzzle.Core.Serialization;
using UnityEngine;

namespace SortPuzzle.Tests
{
    public class LevelPackMapperTests
    {
        private const string TinyPack =
            "{\"version\":1,\"generator\":\"test\",\"levels\":[{\"id\":1,\"seed\":5,\"colors\":2,\"capacity\":2,\"empty\":1," +
            "\"lanes\":[{\"cars\":[0,1]},{\"cars\":[1,0]},{\"cars\":[]}]," +
            "\"solution\":[{\"from\":0,\"to\":2},{\"from\":1,\"to\":0},{\"from\":1,\"to\":2}]," +
            "\"optimalMoves\":3,\"stars\":{\"three\":3,\"two\":5},\"difficulty\":3.2,\"spike\":false}]}";

        private static LevelPackData Data(string json) => JsonUtility.FromJson<LevelPackData>(json);

        [Test]
        public void Valid_Pack_Maps_To_Domain()
        {
            LevelPack pack = LevelPackMapper.ToDomain(Data(TinyPack));
            Level level = pack.Levels[0];
            Assert.AreEqual(Board.Parse("AB BA -", 2), level.Start);
            Assert.AreEqual(3, level.OptimalMoves);
            Assert.AreEqual(5, level.Stars.Two);
            Assert.AreEqual(3.2f, level.Difficulty, 1e-6f); // parses invariantly even on a tr-TR machine
        }

        [Test]
        public void Field_Named_From_RoundTrips()
        {
            var m = JsonUtility.FromJson<MoveData>("{\"from\":2,\"to\":5}");
            Assert.AreEqual(2, m.from);
            Assert.AreEqual(5, m.to);
            StringAssert.Contains("\"from\":2", JsonUtility.ToJson(m));
        }

        [TestCase("\"version\":1", "\"version\":2")]
        [TestCase("\"empty\":1", "\"empty\":2")]
        [TestCase("{\"from\":1,\"to\":2}]", "{\"from\":1,\"to\":9}]")]
        [TestCase("{\"cars\":[1,0]}", "{\"cars\":[1,2]}")]
        [TestCase("\"optimalMoves\":3", "\"optimalMoves\":7")]
        public void Invalid_Packs_Are_Rejected(string find, string replace)
        {
            string json = TinyPack.Replace(find, replace);
            Assert.AreNotEqual(TinyPack, json, "test setup: replacement did not apply");
            Assert.Throws<LevelFormatException>(() => LevelPackMapper.ToDomain(Data(json)));
        }
    }

    /// <summary>
    /// Parity with Python: every optimal solution exported by the level lab must replay
    /// with the C# rules and end solved in exactly optimalMoves moves.
    /// </summary>
    public class LevelPackParityTests
    {
        private static LevelPack LoadPack()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "levels.json");
            string json = File.ReadAllText(path).TrimStart('﻿');
            return LevelPackMapper.ToDomain(JsonUtility.FromJson<LevelPackData>(json));
        }

        private static IEnumerable<TestCaseData> Levels()
        {
            foreach (Level level in LoadPack().Levels)
                yield return new TestCaseData(level).SetName("Level " + level.Id.ToString("D2") + " replays optimally");
        }

        [Test]
        public void PackFile_Loads_With_Contiguous_Ids()
        {
            LevelPack pack = LoadPack();
            Assert.AreEqual(30, pack.Levels.Count);
            for (int i = 0; i < pack.Levels.Count; i++) Assert.AreEqual(i + 1, pack.Levels[i].Id);
        }

        [TestCaseSource(nameof(Levels))]
        public void Solution_Replays_With_CSharp_Rules(Level level)
        {
            Board board = level.Start;
            Assert.IsFalse(Rules.IsSolved(board));
            foreach (Move m in level.Solution)
            {
                Assert.IsTrue(Rules.IsLegal(board, m), "illegal move " + m);
                Assert.IsFalse(Rules.IsNoOp(board, m), "optimal solutions never contain no-ops");
                board = Rules.Apply(board, m);
            }
            Assert.IsTrue(Rules.IsSolved(board));
            Assert.AreEqual(level.OptimalMoves, level.Stars.Three);

            var session = new GameSession(level.Start);
            var player = new SolutionPlayer(session, level.Solution);
            player.Begin();
            while (player.HasNext) player.Step();
            Assert.IsTrue(session.IsSolved);
            Assert.AreEqual(level.OptimalMoves, session.MoveCount);
            Assert.AreEqual(3, StarRating.For(session.MoveCount, level.Stars));
        }
    }
}
