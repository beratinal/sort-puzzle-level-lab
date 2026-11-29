using System;
using System.Collections.Generic;
using System.Globalization;
using SortPuzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortPuzzle.Runtime
{
    /// <summary>Grid of level cards with best stars and the generated difficulty score.</summary>
    public sealed class LevelSelectScreen : MonoBehaviour
    {
        private readonly List<(Level level, Image[] stars)> cards = new List<(Level, Image[])>();

        public event Action<int> LevelChosen;

        public static LevelSelectScreen Create(UiBuilder ui, Transform parent, LevelPack pack)
        {
            RectTransform root = UiBuilder.Stretch(UiBuilder.Rect("LevelSelect", parent));
            var screen = root.gameObject.AddComponent<LevelSelectScreen>();

            TextMeshProUGUI title = ui.Label("Title", root, "Sort Puzzle Level Lab", 84f, Palette.Text,
                                             TextAlignmentOptions.Center, FontStyles.Bold);
            UiBuilder.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f),
                            new Vector2(1000f, 110f));
            TextMeshProUGUI subtitle = ui.Label("Subtitle", root,
                pack.Levels.Count + " generated levels - each one proven solvable", 40f, Palette.TextMuted);
            UiBuilder.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -225f),
                            new Vector2(1000f, 60f));

            RectTransform grid = UiBuilder.Place(UiBuilder.Rect("Grid", root), new Vector2(0.5f, 0.5f),
                                                 new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1000f, 1380f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(176f, 206f);
            layout.spacing = new Vector2(30f, 28f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.UpperCenter;

            for (int i = 0; i < pack.Levels.Count; i++)
            {
                int index = i;
                Level level = pack.Levels[i];
                Button card = ui.Button("Level " + level.Id, grid, null, Palette.Card, () => screen.LevelChosen?.Invoke(index));
                if (level.IsSpike)
                {
                    var outline = card.gameObject.AddComponent<Outline>();
                    outline.effectColor = Palette.Spike;
                    outline.effectDistance = new Vector2(4f, -4f);
                }

                TextMeshProUGUI number = ui.Label("Number", card.transform, level.Id.ToString(CultureInfo.InvariantCulture),
                                                  68f, Palette.Text, TextAlignmentOptions.Center, FontStyles.Bold);
                UiBuilder.Place(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f),
                                new Vector2(170f, 90f));

                RectTransform starRow = UiBuilder.Place(UiBuilder.Rect("Stars", card.transform), new Vector2(0.5f, 0f),
                                                        new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(150f, 44f));
                var row = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.spacing = 4f;
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = false;
                row.childControlHeight = false;
                var stars = new Image[3];
                for (int s = 0; s < 3; s++) stars[s] = ui.StarImage("Star", starRow, 42f);

                TextMeshProUGUI difficulty = ui.Label("Difficulty", card.transform,
                    "D " + level.Difficulty.ToString("0", CultureInfo.InvariantCulture), 30f, Palette.TextMuted);
                UiBuilder.Place(difficulty.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f),
                                new Vector2(170f, 40f));

                screen.cards.Add((level, stars));
            }
            return screen;
        }

        public void Refresh(ProgressStore progress)
        {
            foreach ((Level level, Image[] stars) in cards)
            {
                int best = progress.GetBestStars(level);
                for (int s = 0; s < stars.Length; s++) stars[s].color = s < best ? Palette.StarOn : Palette.StarOff;
            }
        }
    }
}
