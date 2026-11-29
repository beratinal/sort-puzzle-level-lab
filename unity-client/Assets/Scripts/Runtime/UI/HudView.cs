using System;
using System.Globalization;
using SortPuzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SortPuzzle.Runtime
{
    /// <summary>Invisible full-screen surface behind the HUD that forwards board taps (mouse, touch, pen).</summary>
    public sealed class BoardInputSurface : MonoBehaviour, IPointerDownHandler
    {
        public event Action<Vector2> Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke(eventData.position);
    }

    /// <summary>Top bar (menu, level, move counter) and bottom bar (undo, restart, show solution).</summary>
    public sealed class HudView : MonoBehaviour
    {
        private const float TopHeight = 250f;
        private const float BottomHeight = 230f;

        private RectTransform topBar;
        private RectTransform bottomBar;
        private Canvas canvas;
        private TextMeshProUGUI title;
        private TextMeshProUGUI moves;
        private TextMeshProUGUI status;
        private Button undo;
        private Button restart;
        private Button solution;

        public event Action MenuClicked;
        public event Action UndoClicked;
        public event Action RestartClicked;
        public event Action SolutionClicked;

        public float TopBarPixels => topBar.rect.height * canvas.scaleFactor;
        public float BottomBarPixels => bottomBar.rect.height * canvas.scaleFactor;

        public static HudView Create(UiBuilder ui, Transform parent, Canvas canvas)
        {
            RectTransform root = UiBuilder.Stretch(UiBuilder.Rect("Hud", parent));
            var hud = root.gameObject.AddComponent<HudView>();
            hud.canvas = canvas;

            hud.topBar = ui.Panel("TopBar", root, Palette.Panel, false).rectTransform;
            hud.topBar.anchorMin = new Vector2(0f, 1f);
            hud.topBar.anchorMax = new Vector2(1f, 1f);
            hud.topBar.pivot = new Vector2(0.5f, 1f);
            hud.topBar.sizeDelta = new Vector2(0f, TopHeight);

            Button menu = ui.Button("Menu", hud.topBar, "Menu", Palette.Button, () => hud.MenuClicked?.Invoke(), 40f);
            UiBuilder.Place((RectTransform)menu.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                            new Vector2(36f, 0f), new Vector2(200f, 110f));

            hud.title = ui.Label("Title", hud.topBar, "", 60f, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiBuilder.Place(hud.title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f),
                            new Vector2(600f, 80f));
            hud.moves = ui.Label("Moves", hud.topBar, "", 46f, Palette.Text);
            UiBuilder.Place(hud.moves.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f),
                            new Vector2(600f, 64f));
            hud.status = ui.Label("Status", hud.topBar, "", 34f, Palette.TextMuted);
            UiBuilder.Place(hud.status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f),
                            new Vector2(700f, 50f));

            hud.bottomBar = ui.Panel("BottomBar", root, Palette.Panel, false).rectTransform;
            hud.bottomBar.anchorMin = Vector2.zero;
            hud.bottomBar.anchorMax = new Vector2(1f, 0f);
            hud.bottomBar.pivot = new Vector2(0.5f, 0f);
            hud.bottomBar.sizeDelta = new Vector2(0f, BottomHeight);
            var row = hud.bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(40, 40, 50, 50);
            row.spacing = 30f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;

            hud.undo = ui.Button("Undo", hud.bottomBar, "Undo", Palette.Button, () => hud.UndoClicked?.Invoke());
            hud.restart = ui.Button("Restart", hud.bottomBar, "Restart", Palette.Button, () => hud.RestartClicked?.Invoke());
            hud.solution = ui.Button("Solution", hud.bottomBar, "Show solution", Palette.Accent,
                                     () => hud.SolutionClicked?.Invoke());
            return hud;
        }

        public void SetLevel(Level level, int levelCount)
        {
            title.text = "Level " + level.Id.ToString(CultureInfo.InvariantCulture) + " / " +
                         levelCount.ToString(CultureInfo.InvariantCulture);
        }

        public void SetMoves(int count, int optimal)
        {
            moves.text = count.ToString(CultureInfo.InvariantCulture) + " / optimal " +
                         optimal.ToString(CultureInfo.InvariantCulture);
        }

        public void SetStatus(string text) => status.text = text;

        public void SetControls(bool canUndo, bool canRestart, bool canShowSolution)
        {
            undo.interactable = canUndo;
            restart.interactable = canRestart;
            solution.interactable = canShowSolution;
        }
    }
}
