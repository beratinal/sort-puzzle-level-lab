using System.Collections;
using SortPuzzle.Core;
using TMPro;
using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>Composition root and app-level state machine: Loading -> LevelSelect <-> InLevel.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private enum AppState { Loading, LoadFailed, LevelSelect, InLevel }

        private readonly ProgressStore progress = new ProgressStore();
        private ProceduralSprites sprites;
        private UiBuilder ui;
        private Canvas canvas;
        private TextMeshProUGUI message;
        private RectTransform gameScreen;
        private LevelSelectScreen levelSelect;
        private LevelController controller;
        private LevelPack pack;
        private AppState state;
        private int currentIndex;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Camera camera = SceneSetup.EnsureCamera();
            SceneSetup.EnsureEventSystem(transform);

            sprites = new ProceduralSprites();
            ui = new UiBuilder(sprites);
            canvas = ui.CreateCanvas(transform);

            // Game screen: invisible tap surface first (lowest), then the HUD bars on top of it.
            gameScreen = UiBuilder.Stretch(UiBuilder.Rect("GameScreen", canvas.transform));
            var surfaceImage = ui.Panel("BoardInput", gameScreen, new Color(0f, 0f, 0f, 0f), false);
            UiBuilder.Stretch(surfaceImage.rectTransform);
            var input = surfaceImage.gameObject.AddComponent<BoardInputSurface>();
            HudView hud = HudView.Create(ui, gameScreen, canvas);
            ResultPanel result = ResultPanel.Create(ui, canvas.transform);

            message = ui.Label("Message", canvas.transform, "", 48f, Palette.TextMuted);
            UiBuilder.Stretch(message.rectTransform);
            message.textWrappingMode = TextWrappingModes.Normal;

            var boardView = new GameObject("Board").AddComponent<BoardView>();
            boardView.transform.SetParent(transform, false);
            boardView.Init(sprites, camera);

            controller = gameObject.AddComponent<LevelController>();
            controller.Init(boardView, input, hud, result, progress);
            controller.MenuRequested += ShowLevelSelect;
            controller.NextRequested += () => StartLevel(currentIndex + 1);

            gameScreen.gameObject.SetActive(false);
            SetState(AppState.Loading);
        }

        private IEnumerator Start()
        {
            message.text = "Loading levels...";
            yield return LevelPackLoader.Load(OnLoaded, OnFailed);
        }

        private void OnLoaded(LevelPack loaded)
        {
            pack = loaded;
            levelSelect = LevelSelectScreen.Create(ui, canvas.transform, pack);
            levelSelect.transform.SetSiblingIndex(0);
            levelSelect.LevelChosen += StartLevel;
            ShowLevelSelect();
        }

        private void OnFailed(string error)
        {
            message.text = error;
            Debug.LogError(error);
            SetState(AppState.LoadFailed);
        }

        private void ShowLevelSelect()
        {
            controller.Stop();
            levelSelect.Refresh(progress);
            SetState(AppState.LevelSelect);
        }

        private void StartLevel(int index)
        {
            if (index < 0 || index >= pack.Levels.Count) return;
            currentIndex = index;
            SetState(AppState.InLevel);
            controller.Play(pack.Levels[index], pack.Levels.Count, index + 1 < pack.Levels.Count);
        }

        private void SetState(AppState next)
        {
            state = next;
            message.gameObject.SetActive(state == AppState.Loading || state == AppState.LoadFailed);
            if (levelSelect != null) levelSelect.gameObject.SetActive(state == AppState.LevelSelect);
            gameScreen.gameObject.SetActive(state == AppState.InLevel);
        }

        private void OnDestroy() => sprites?.Dispose();
    }
}
