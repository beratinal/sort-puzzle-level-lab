using System;
using NUnit.Framework;
using SortPuzzle.Core;

namespace SortPuzzle.Tests
{
    public class GameSessionTests
    {
        private static GameSession S(string text, int capacity) => new GameSession(Board.Parse(text, capacity));

        [Test]
        public void Tap_Empty_Lane_Without_Selection_Is_Ignored()
        {
            Assert.AreEqual(TapKind.Ignored, S("AB BA -", 2).Tap(2).Kind);
        }

        [Test]
        public void Select_Then_Same_Lane_Deselects()
        {
            GameSession s = S("AB BA -", 2);
            Assert.AreEqual(TapKind.Selected, s.Tap(0).Kind);
            Assert.AreEqual(0, s.SelectedLane);
            Assert.AreEqual(TapKind.Deselected, s.Tap(0).Kind);
            Assert.AreEqual(-1, s.SelectedLane);
        }

        [Test]
        public void Two_Taps_Move_And_Count()
        {
            GameSession s = S("AB BA -", 2);
            s.Tap(0);
            TapResult r = s.Tap(2);
            Assert.AreEqual(TapKind.Moved, r.Kind);
            Assert.AreEqual(new Move(0, 2), r.Move);
            Assert.AreEqual(1, s.MoveCount);
        }

        [Test]
        public void Illegal_Target_Is_Rejected_And_Clears_Selection()
        {
            GameSession s = S("AB BA -", 2);
            s.Tap(0);
            Assert.AreEqual(TapKind.Rejected, s.Tap(1).Kind);
            Assert.AreEqual(0, s.MoveCount);
            Assert.AreEqual(-1, s.SelectedLane);
        }

        [Test]
        public void NoOp_Move_Is_Allowed_And_Counted()
        {
            GameSession s = S("AA A BBB -", 3);
            s.Tap(1);
            Assert.AreEqual(TapKind.Moved, s.Tap(3).Kind);
            Assert.AreEqual(1, s.MoveCount);
        }

        [Test]
        public void Undo_Restores_Board_And_Decrements_Counter()
        {
            GameSession s = S("AB BA -", 2);
            s.TryMove(new Move(0, 2));
            Assert.IsTrue(s.TryUndo(out Move undone));
            Assert.AreEqual(new Move(0, 2), undone);
            Assert.AreEqual(s.Start, s.Board);
            Assert.AreEqual(0, s.MoveCount);
            Assert.IsFalse(s.TryUndo(out _));
        }

        [Test]
        public void Restart_Resets_Everything()
        {
            GameSession s = S("AB BA -", 2);
            s.TryMove(new Move(0, 2));
            s.Tap(1);
            s.Restart();
            Assert.AreEqual(s.Start, s.Board);
            Assert.AreEqual(0, s.MoveCount);
            Assert.AreEqual(-1, s.SelectedLane);
            Assert.IsFalse(s.CanUndo);
        }

        [Test]
        public void Taps_Are_Ignored_Once_Solved()
        {
            GameSession s = S("AA BB -", 2);
            Assert.IsTrue(s.IsSolved);
            Assert.AreEqual(TapKind.Ignored, s.Tap(0).Kind);
        }

        [TestCase(7, 3)]
        [TestCase(8, 2)]
        [TestCase(11, 2)]
        [TestCase(12, 1)]
        public void StarRating_Thresholds(int moves, int stars)
        {
            Assert.AreEqual(stars, StarRating.For(moves, new StarThresholds(7, 11)));
        }

        [Test]
        public void StarThresholds_Reject_Bad_Order()
        {
            Assert.Throws<ArgumentException>(() => new StarThresholds(10, 5));
        }

        [Test]
        public void SolutionPlayer_Begin_Restarts_And_Solves()
        {
            GameSession s = S("AB BA -", 2);
            s.TryMove(new Move(0, 2));
            s.Tap(1);
            var player = new SolutionPlayer(s, new[] { new Move(0, 2), new Move(1, 0), new Move(1, 2) });
            player.Begin();
            Assert.AreEqual(0, s.MoveCount);
            while (player.HasNext) player.Step();
            Assert.IsTrue(s.IsSolved);
            Assert.AreEqual(3, s.MoveCount);
            Assert.Throws<InvalidOperationException>(() => player.Step());
        }

        [Test]
        public void SolutionPlayer_Illegal_Step_Throws()
        {
            var player = new SolutionPlayer(S("AB BA -", 2), new[] { new Move(0, 1) });
            player.Begin();
            Assert.Throws<IllegalMoveException>(() => player.Step());
        }
    }
}
