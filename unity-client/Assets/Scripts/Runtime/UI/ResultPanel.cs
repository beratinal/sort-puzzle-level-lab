using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortPuzzle.Runtime
{
    /// <summary>Modal card shown when a level is solved or after the solution playback.</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        private TextMeshProUGUI title;
        private TextMeshProUGUI info;
        private TextMeshProUGUI badge;
        private Image[] stars;
        private Button next;
        private TextMeshProUGUI replayLabel;

        public event Action MenuClicked;
        public event Action ReplayClicked;
        public event Action NextClicked;

        public static ResultPanel Create(UiBuilder ui, Transform parent)
        {
            Image dim = ui.Panel("ResultPanel", parent, new Color(0f, 0f, 0f, 0.65f), false);
            UiBuilder.Stretch(dim.rectTransform); // raycast target: blocks the board while open
            var panel = dim.gameObject.AddComponent<ResultPanel>();

            Image card = ui.Panel("Card", dim.transform, Palette.Panel, true);
            UiBuilder.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                            new Vector2(880f, 860f));

            panel.title = ui.Label("Title", card.transform, "", 70f, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiBuilder.Place(panel.title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f),
                            new Vector2(820f, 100f));

            RectTransform starRow = UiBuilder.Place(UiBuilder.Rect("Stars", card.transform), new Vector2(0.5f, 1f),
                                                    new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(600f, 180f));
            var row = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 24f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = false;
            row.childControlHeight = false;
            panel.stars = new Image[3];
            for (int i = 0; i < 3; i++) panel.stars[i] = ui.StarImage("Star", starRow, 170f);

            panel.info = ui.Label("Info", card.transform, "", 48f, Palette.Text);
            UiBuilder.Place(panel.info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -410f),
                            new Vector2(820f, 70f));
            panel.badge = ui.Label("Badge", card.transform, "", 40f, Palette.StarOn, TextAlignmentOptions.Center, FontStyles.Bold);
            UiBuilder.Place(panel.badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -490f),
                            new Vector2(820f, 60f));

            RectTransform buttons = UiBuilder.Place(UiBuilder.Rect("Buttons", card.transform), new Vector2(0.5f, 0f),
                                                    new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(800f, 130f));
            var buttonRow = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            buttonRow.spacing = 24f;
            buttonRow.childForceExpandWidth = true;
            buttonRow.childForceExpandHeight = true;
            ui.Button("Menu", buttons, "Menu", Palette.Button, () => panel.MenuClicked?.Invoke());
            Button replay = ui.Button("Replay", buttons, "Replay", Palette.Button, () => panel.ReplayClicked?.Invoke());
            panel.replayLabel = replay.GetComponentInChildren<TextMeshProUGUI>();
            panel.next = ui.Button("Next", buttons, "Next", Palette.Accent, () => panel.NextClicked?.Invoke());

            dim.gameObject.SetActive(false);
            return panel;
        }

        public void ShowComplete(int levelId, int earnedStars, int moves, int optimal, bool newBest, bool hasNext)
        {
            title.text = "Level " + levelId.ToString(CultureInfo.InvariantCulture) + " complete";
            info.text = moves.ToString(CultureInfo.InvariantCulture) + " moves  (optimal " +
                        optimal.ToString(CultureInfo.InvariantCulture) + ")";
            badge.text = newBest ? "New best!" : "";
            replayLabel.text = "Replay";
            Open(hasNext, earnedStars);
        }

        public void ShowSolutionDone(int optimal, bool hasNext)
        {
            title.text = "Optimal solution";
            info.text = optimal.ToString(CultureInfo.InvariantCulture) + " moves - found by the level lab solver";
            badge.text = "Now try it yourself";
            replayLabel.text = "Try again";
            Open(hasNext, 0);
        }

        public void Hide() => gameObject.SetActive(false);

        private void Open(bool hasNext, int earnedStars)
        {
            next.gameObject.SetActive(hasNext);
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(PopStars(earnedStars));
        }

        private IEnumerator PopStars(int earned)
        {
            foreach (Image star in stars)
            {
                star.color = Palette.StarOff;
                star.transform.localScale = Vector3.one;
            }
            for (int i = 0; i < earned; i++)
            {
                yield return Tween.Wait(0.12f);
                stars[i].color = Palette.StarOn;
                yield return Tween.Scale(stars[i].transform, Vector3.one * 0.3f, Vector3.one, 0.3f, Ease.OutBack);
            }
        }
    }
}
