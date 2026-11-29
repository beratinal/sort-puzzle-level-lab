using System;
using System.Collections.Generic;
using NUnit.Framework;
using SortPuzzle.Core;

namespace SortPuzzle.Tests
{
    /// <summary>Mirrors python/tests/test_engine.py so both engines provably share the rules.</summary>
    public class RulesTests
    {
        private static Board B(string text, int capacity) => Board.Parse(text, capacity);

        [Test]
        public void Parse_And_Format_RoundTrip()
        {
            Assert.AreEqual("AAB ABB - -", B("AAB ABB - -", 3).ToString());
        }

        [Test]
        public void Parse_Values()
        {
            Board b = B("BA - AB", 2);
            CollectionAssert.AreEqual(new[] { 1, 0 }, b.LaneCopy(0));
            Assert.AreEqual(0, b.Height(1));
            CollectionAssert.AreEqual(new[] { 0, 1 }, b.LaneCopy(2));
        }

        [TestCase("")]
        [TestCase("ab -")]
        [TestCase("A1 -")]
        public void Parse_Rejects_BadInput(string text)
        {
            Assert.Throws<FormatException>(() => Board.Parse(text, 2));
        }

        [Test]
        public void Board_Equality_Is_Structural()
        {
            Assert.AreEqual(B("AB BA -", 2), B("AB BA -", 2));
            Assert.AreNotEqual(B("AB BA -", 2), B("BA AB -", 2));
        }

        [Test]
        public void LegalMoves_Basic_ExactOrder()
        {
            CollectionAssert.AreEqual(new[] { new Move(0, 2), new Move(1, 2) }, Rules.LegalMoves(B("AB BA -", 2)));
        }

        [Test]
        public void Move_Onto_SameColor_With_Room()
        {
            CollectionAssert.Contains(Rules.LegalMoves(B("AB B -", 2)), new Move(0, 1));
        }

        [Test]
        public void No_Move_Onto_DifferentColor_Or_FullLane()
        {
            Board b = B("AB BA A", 2);
            Assert.IsFalse(Rules.IsLegal(b, new Move(0, 1)));
            Assert.IsFalse(Rules.IsLegal(b, new Move(1, 0)));
            Assert.IsFalse(Rules.IsLegal(b, new Move(2, 1)));
            Assert.IsTrue(Rules.IsLegal(b, new Move(1, 2)));
        }

        [Test]
        public void No_Move_From_Empty_Onto_Itself_Or_OutOfRange()
        {
            Board b = B("AB BA -", 2);
            Assert.IsFalse(Rules.IsLegal(b, new Move(2, 0)));
            Assert.IsFalse(Rules.IsLegal(b, new Move(0, 0)));
            Assert.IsFalse(Rules.IsLegal(b, new Move(0, 3)));
            Assert.IsFalse(Rules.IsLegal(b, new Move(-1, 2)));
        }

        [Test]
        public void Apply_Moves_TopCar_And_Keeps_Input()
        {
            Board b = B("AB BA -", 2);
            Assert.AreEqual(B("A BA B", 2), Rules.Apply(b, new Move(0, 2)));
            Assert.AreEqual(B("AB BA -", 2), b);
        }

        [Test]
        public void Apply_Illegal_Throws()
        {
            Assert.Throws<IllegalMoveException>(() => Rules.Apply(B("AB BA -", 2), new Move(0, 1)));
        }

        [TestCase("AA BB -", 2, true)]
        [TestCase("A A BB", 2, false)]
        [TestCase("AB BA -", 2, false)]
        public void IsSolved(string text, int capacity, bool expected)
        {
            Assert.AreEqual(expected, Rules.IsSolved(B(text, capacity)));
        }

        [Test]
        public void NoOps_Are_Legal_And_Detected()
        {
            Board b = B("AA A BBB -", 3);
            Assert.IsTrue(Rules.IsLegal(b, new Move(1, 3)) && Rules.IsNoOp(b, new Move(1, 3)));
            Assert.IsTrue(Rules.IsLegal(b, new Move(0, 1)) && Rules.IsNoOp(b, new Move(0, 1)));
            Assert.IsFalse(Rules.IsNoOp(b, new Move(0, 3)));
        }

        [Test]
        public void Equivalent_Moves_Count()
        {
            Assert.AreEqual(4, Rules.LegalMoves(B("AAB ABB - -", 3)).Count);
        }

        [Test]
        public void Stuck_State_Has_Only_A_NoOp()
        {
            Board b = B("A AB ABB CCC", 3);
            List<Move> moves = Rules.LegalMoves(b);
            CollectionAssert.AreEqual(new[] { new Move(2, 1) }, moves);
            Assert.IsTrue(Rules.IsNoOp(b, moves[0]));
        }

        [TestCase("AB BA -", 2)]
        [TestCase("AB AB -", 2)]
        [TestCase("AAB ABB - -", 3)]
        [TestCase("ABC ABC ABC - -", 3)]
        [TestCase("AB BC CA -", 2)]
        [TestCase("ABC ABC ABC -", 3)]
        [TestCase("AA BB -", 2)]
        [TestCase("ABA BAB -", 3)]
        public void ValidateLevel_Accepts_KnownLevels(string text, int capacity)
        {
            Assert.DoesNotThrow(() => Rules.ValidateLevel(B(text, capacity)));
        }

        [TestCase("AAA BB -", 2)]
        [TestCase("AB AB -", 3)]
        [TestCase("AC CA -", 2)]
        [TestCase("- -", 2)]
        public void ValidateLevel_Rejects_BadLevels(string text, int capacity)
        {
            Assert.Throws<ArgumentException>(() => Rules.ValidateLevel(new Board(ToLanes(text), capacity)));
        }

        [Test]
        public void Replay_KnownOptimum_Solves_Swap2()
        {
            Board end = Rules.Replay(B("AB BA -", 2), new[] { new Move(0, 2), new Move(1, 0), new Move(1, 2) });
            Assert.IsTrue(Rules.IsSolved(end));
        }

        // Board.Parse checks capacity only at validation time, so over-full lanes can be built for tests.
        private static List<int[]> ToLanes(string text)
        {
            var lanes = new List<int[]>();
            foreach (string t in text.Split(' '))
            {
                if (t == "-") { lanes.Add(Array.Empty<int>()); continue; }
                var lane = new int[t.Length];
                for (int i = 0; i < t.Length; i++) lane[i] = t[i] - 'A';
                lanes.Add(lane);
            }
            return lanes;
        }
    }
}
