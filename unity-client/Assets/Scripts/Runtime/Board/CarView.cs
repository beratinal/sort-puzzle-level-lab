using System.Collections;
using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>One car: a tinted rounded block with a symbol. Runs at most one animation at a time.</summary>
    public sealed class CarView : MonoBehaviour
    {
        private SpriteRenderer body;
        private SpriteRenderer shine;
        private SpriteRenderer symbol;
        private Coroutine running;

        public bool IsAnimating => running != null;

        public static CarView Create(Transform parent, ProceduralSprites sprites, int color)
        {
            var go = new GameObject("Car " + color);
            go.transform.SetParent(parent, false);
            var car = go.AddComponent<CarView>();

            car.body = go.AddComponent<SpriteRenderer>();
            Setup(car.body, sprites, sprites.RoundedRect, Palette.Car(color));
            car.body.drawMode = SpriteDrawMode.Sliced;
            car.body.size = new Vector2(BoardLayout.CarWidth, BoardLayout.CarHeight);

            // a soft highlight strip gives the flat block a little depth
            car.shine = Child(go.transform, "Shine", sprites, sprites.RoundedRect, new Color(1f, 1f, 1f, 0.16f));
            car.shine.drawMode = SpriteDrawMode.Sliced;
            car.shine.size = new Vector2(BoardLayout.CarWidth - 0.16f, BoardLayout.CarHeight * 0.32f);
            car.shine.transform.localPosition = new Vector3(0f, BoardLayout.CarHeight * 0.22f, 0f);

            car.symbol = Child(go.transform, "Symbol", sprites, sprites.Symbol(color), Palette.SymbolTint(color));
            car.symbol.transform.localScale = Vector3.one * 0.3f;
            car.SetRaised(false);
            return car;
        }

        private static void Setup(SpriteRenderer r, ProceduralSprites sprites, Sprite sprite, Color color)
        {
            r.sprite = sprite;
            r.color = color;
            if (sprites.SpriteMaterial != null) r.sharedMaterial = sprites.SpriteMaterial;
        }

        private static SpriteRenderer Child(Transform parent, string name, ProceduralSprites sprites, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            Setup(r, sprites, sprite, color);
            return r;
        }

        /// <summary>Raised cars draw above resting ones.</summary>
        public void SetRaised(bool raised)
        {
            int baseOrder = raised ? 20 : 10;
            body.sortingOrder = baseOrder;
            shine.sortingOrder = baseOrder + 1;
            symbol.sortingOrder = baseOrder + 2;
        }

        public void Play(IEnumerator routine)
        {
            Stop();
            running = StartCoroutine(Run(routine));
        }

        public void Snap(Vector3 position)
        {
            Stop();
            transform.position = position;
        }

        private void Stop()
        {
            if (running != null) StopCoroutine(running);
            running = null;
        }

        private IEnumerator Run(IEnumerator routine)
        {
            yield return routine;
            running = null;
        }
    }
}
