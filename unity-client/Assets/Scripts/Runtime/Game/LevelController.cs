using System;
using System.Collections;
using System.Globalization;
using SortPuzzle.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Runs one level: wires taps to the <see cref="GameSession"/>, animates results on the
    /// <see cref="BoardView"/>, keeps the HUD in sync and handles undo, restart, completion and
    /// the optimal-solution playback.
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        private enum Phase { Idle, Playing, ShowingSolution, Finished }

        private BoardView board;
        private HudView hud;
        private ResultPanel result;
        private ProgressStore progress;

        private Level level;
        private int levelCount;
        private bool hasNext;
        private GameSession session;
        private Phase phase = Phase.Idle;
        private Vector2Int lastScreen;

        public event Action MenuRequested;
        public event Action NextRequested;

        public void Init(BoardView boardView, BoardInputSurface input, HudView hudView, ResultPanel resultPanel,
                         ProgressStore store)
        {
            board = boardView;
            hud = hudView;
            result = resultPanel;
            progress = store;

            input.Pressed += OnBoardPressed;
            hud.MenuClicked += () => MenuRequested?.Invoke();
            hud.UndoClicked += Undo;
            hud.RestartClicked += Restart;
            hud.SolutionClicked += () => StartCoroutine(ShowSolution());
            result.MenuClicked += () => MenuRequested?.Invoke();
            result.ReplayClicked += Restart;
            result.NextClicked += () => NextRequested?.Invoke();
        }

        public void Play(Level next, int count, bool more)
        {
            StopAllCoroutines();
            level = next;
            levelCount = count;
            hasNext = more;
            session = new GameSession(level.Start);
            result.Hide();
            hud.SetLevel(level, levelCount);
            hud.SetStatus("Tap a lane to pick up its top car");
            board.Show(level.Start);
            phase = Phase.Playing;
            RefreshHud();
        }

        public void Stop()
        {
            StopAllCoroutines();
            phase = Phase.Idle;
            result.Hide();
            board.Hide();
        }

        private void LateUpdate()
        {
            if (phase == Phase.Idle || Screen.width == 0 || Screen.height == 0) return;
            board.SetReservedPixels(hud.TopBarPixels, hud.BottomBarPixels);
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != lastScreen)
            {
                lastScreen = size;
                board.Relayout();
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || phase != Phase.Playing) return;
            bool ctrl = keyboard.ctrlKey.isPressed || keyboard.leftCommandKey.isPressed;
            if (ctrl && keyboard.zKey.wasPressedThisFrame) Undo();
            if (keyboard.rKey.wasPressedThisFrame) Restart();
            if (keyboard.escapeKey.wasPressedThisFrame) MenuRequested?.Invoke();
        }

        private void OnBoardPressed(Vector2 screenPosition)
        {
            if (phase != Phase.Playing) return;
            int lane = board.LaneAt(screenPosition);
            if (lane < 0)
            {
                session.ClearSelection();
                board.Deselect();
                return;
            }

            TapResult tap = session.Tap(lane);
            switch (tap.Kind)
            {
                case TapKind.Selected:
                    board.Select(lane);
                    break;
                case TapKind.Deselected:
                    board.Deselect();
                    break;
                case TapKind.Rejected:
                    board.Reject();
                    break;
                case TapKind.Moved:
                    board.ApplyMove(tap.Move);
                    if (session.IsSolved) StartCoroutine(Complete());
                    break;
            }
            RefreshHud();
        }

        private void Undo()
        {
            if (phase != Phase.Playing) return;
            board.Deselect();
            if (session.TryUndo(out Move undone)) board.ApplyMove(new Move(undone.To, undone.From));
            RefreshHud();
        }

        private void Restart()
        {
            if (phase != Phase.Playing && phase != Phase.Finished) return;
            StopAllCoroutines();
            result.Hide();
            session.Restart();
            board.Show(session.Board);
            hud.SetStatus("Tap a lane to pick up its top car");
            phase = Phase.Playing;
            RefreshHud();
        }

        private IEnumerator Complete()
        {
            phase = Phase.Finished;
            RefreshHud();
            while (board.IsAnimating) yield return null;
            yield return Tween.Wait(0.3f);
            int stars = StarRating.For(session.MoveCount, level.Stars);
            bool newBest = progress.TryRecord(level, stars);
            result.ShowComplete(level.Id, stars, session.MoveCount, level.OptimalMoves, newBest, hasNext);
        }

        private IEnumerator ShowSolution()
        {
            if (phase != Phase.Playing) yield break;
            phase = Phase.ShowingSolution;
            var player = new SolutionPlayer(session, level.Solution);
            player.Begin();
            board.Show(session.Board);
            RefreshHud();
            yield return Tween.Wait(0.4f);
            while (player.HasNext)
            {
                board.ApplyMove(player.Step());
                hud.SetStatus("Optimal solution: step " + player.StepIndex.ToString(CultureInfo.InvariantCulture) +
                              " / " + player.StepCount.ToString(CultureInfo.InvariantCulture));
                RefreshHud();
                while (board.IsAnimating) yield return null;
                yield return Tween.Wait(0.18f);
            }
            phase = Phase.Finished;
            RefreshHud();
            yield return Tween.Wait(0.3f);
            result.ShowSolutionDone(level.OptimalMoves, hasNext); // no stars are saved for a shown solution
        }

        private void RefreshHud()
        {
            hud.SetMoves(session.MoveCount, level.OptimalMoves);
            bool playing = phase == Phase.Playing;
            hud.SetControls(playing && session.CanUndo, playing && session.MoveCount > 0, playing);
        }
    }
}
