using System.Collections;
using System.Collections.Generic;
using SortPuzzle.Core;
using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Draws a <see cref="Board"/> and animates changes. The model changes first and
    /// synchronously; the view only chases it, so fast taps can never desync the two.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float LiftTime = 0.08f;
        private const float TravelTime = 0.16f;
        private const float DropTime = 0.1f;

        private readonly List<SpriteRenderer> lanes = new List<SpriteRenderer>();
        private List<CarView>[] stacks = new List<CarView>[0];
        private ProceduralSprites sprites;
        private Camera cam;
        private BoardLayout layout;
        private int capacity;
        private int selected = -1;
        private float topPixels;
        private float bottomPixels;

        public void Init(ProceduralSprites procedural, Camera camera)
        {
            sprites = procedural;
            cam = camera;
        }

        public void SetReservedPixels(float top, float bottom)
        {
            if (Mathf.Approximately(top, topPixels) && Mathf.Approximately(bottom, bottomPixels)) return;
            topPixels = top;
            bottomPixels = bottom;
            Relayout();
        }

        public void Show(Board board)
        {
            Clear();
            capacity = board.Capacity;
            stacks = new List<CarView>[board.LaneCount];
            for (int i = 0; i < board.LaneCount; i++)
            {
                var laneGo = new GameObject("Lane " + i);
                laneGo.transform.SetParent(transform, false);
                var r = laneGo.AddComponent<SpriteRenderer>();
                r.sprite = sprites.RoundedRect;
                r.drawMode = SpriteDrawMode.Sliced;
                r.color = Palette.Lane;
                r.sortingOrder = 0;
                if (sprites.SpriteMaterial != null) r.sharedMaterial = sprites.SpriteMaterial;
                lanes.Add(r);

                stacks[i] = new List<CarView>();
                for (int j = 0; j < board.Height(i); j++)
                    stacks[i].Add(CarView.Create(transform, sprites, board.CarAt(i, j)));
            }
            Relayout();
        }

        public void Hide() => Clear();

        /// <summary>Recomputes the layout for the current screen and snaps everything into place.</summary>
        public void Relayout()
        {
            if (lanes.Count == 0) return;
            float freeHeight = Mathf.Max(1f, Screen.height - topPixels - bottomPixels);
            layout = BoardLayout.Fit(lanes.Count, capacity, Screen.width / freeHeight);
            CameraFitter.Fit(cam, layout.Bounds, topPixels, bottomPixels);
            for (int i = 0; i < lanes.Count; i++)
            {
                lanes[i].transform.position = layout.LaneCenter(i);
                lanes[i].size = layout.LaneSize;
                for (int j = 0; j < stacks[i].Count; j++)
                {
                    bool lifted = i == selected && j == stacks[i].Count - 1;
                    stacks[i][j].Snap(lifted ? layout.Lift(i) : layout.Slot(i, j));
                }
            }
        }

        public int LaneAt(Vector2 screenPosition)
        {
            if (layout == null) return -1;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -cam.transform.position.z));
            return layout.LaneAt(world);
        }

        public bool IsAnimating
        {
            get
            {
                foreach (List<CarView> stack in stacks)
                    foreach (CarView car in stack)
                        if (car.IsAnimating) return true;
                return false;
            }
        }

        public void Select(int lane)
        {
            Deselect();
            if (stacks[lane].Count == 0) return;
            selected = lane;
            lanes[lane].color = Palette.LaneSelected;
            CarView car = Top(lane);
            car.SetRaised(true);
            car.Play(Tween.Move(car.transform, layout.Lift(lane), LiftTime, Ease.OutCubic));
        }

        public void Deselect()
        {
            if (selected < 0) return;
            int lane = selected;
            ClearSelection();
            CarView car = Top(lane);
            car.Play(Drop(car, layout.Slot(lane, stacks[lane].Count - 1)));
        }

        /// <summary>Invalid move: shake the lifted car, then put it back.</summary>
        public void Reject()
        {
            if (selected < 0) return;
            int lane = selected;
            ClearSelection();
            CarView car = Top(lane);
            car.Play(ShakeAndDrop(car, layout.Slot(lane, stacks[lane].Count - 1)));
        }

        /// <summary>Moves the top car of m.From onto m.To (no rule checks: undo uses reversed moves).</summary>
        public CarView ApplyMove(Move move)
        {
            ClearSelection();
            List<CarView> from = stacks[move.From];
            CarView car = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            stacks[move.To].Add(car);
            car.SetRaised(true);
            car.Play(Travel(car, layout.Lift(move.From), layout.Lift(move.To),
                            layout.Slot(move.To, stacks[move.To].Count - 1)));
            return car;
        }

        private IEnumerator Travel(CarView car, Vector3 liftFrom, Vector3 liftTo, Vector3 slot)
        {
            if ((car.transform.position - liftFrom).sqrMagnitude > 0.0001f)
                yield return Tween.Move(car.transform, liftFrom, LiftTime, Ease.OutCubic);
            yield return Tween.Move(car.transform, liftTo, TravelTime, Ease.InOutCubic);
            yield return Drop(car, slot);
        }

        private static IEnumerator Drop(CarView car, Vector3 slot)
        {
            yield return Tween.Move(car.transform, slot, DropTime, Ease.InCubic);
            car.SetRaised(false);
        }

        private static IEnumerator ShakeAndDrop(CarView car, Vector3 slot)
        {
            yield return Tween.Shake(car.transform, 0.12f, 0.25f);
            yield return Drop(car, slot);
        }

        private CarView Top(int lane) => stacks[lane][stacks[lane].Count - 1];

        private void ClearSelection()
        {
            if (selected >= 0) lanes[selected].color = Palette.Lane;
            selected = -1;
        }

        private void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            lanes.Clear();
            stacks = new List<CarView>[0];
            selected = -1;
            layout = null;
        }
    }
}
