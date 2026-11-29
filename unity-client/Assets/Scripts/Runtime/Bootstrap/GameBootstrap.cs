using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Entry point: after any scene loads, build the whole game from code. The scene file can
    /// stay empty - the user only presses Play.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            // Guard against double bootstrap without a static flag: domain reload is disabled in
            // this project, so static fields would survive between Play sessions.
            if (Object.FindAnyObjectByType<GameRoot>() != null) return;
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }
    }

    public static class SceneSetup
    {
        public static Camera EnsureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Background;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            return camera;
        }

        public static void EnsureEventSystem(Transform parent)
        {
            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem");
                go.transform.SetParent(parent, false);
                eventSystem = go.AddComponent<EventSystem>();
            }
            // The legacy StandaloneInputModule throws when only the new Input System is active.
            var legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.Destroy(legacy);
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>(); // assigns default UI actions itself
            eventSystem.sendNavigationEvents = false;
        }
    }
}
