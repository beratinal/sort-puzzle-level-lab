using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// World-space geometry of the board: lane boxes, car slots and the "lifted" spot above
    /// each lane. The same math places sprites and hit-tests taps, so they can never disagree.
    /// </summary>
    public sealed class BoardLayout
    {
        public const float CarWidth = 0.9f;
        public const float CarHeight = 0.5f;
        private const float Gap = 0.06f;
        private const float Pad = 0.1f;
        private const float ColumnGap = 0.32f;
        private const float LiftGap = 0.28f;
        private const float RowGap = 0.45f;

        private readonly Vector2[] centers;
        private readonly float laneHeight;
        private readonly float pitch;

        public int Rows { get; }
        public int Capacity { get; }
        public Rect Bounds { get; }
        public Vector2 LaneSize => new Vector2(CarWidth + 2f * Pad, laneHeight);
        private float LiftSpace => LiftGap + CarHeight;

        /// <summary>Picks one or two rows, whichever lets the board appear larger in the free area.</summary>
        public static BoardLayout Fit(int laneCount, int capacity, float freeAspect)
        {
            var one = new BoardLayout(laneCount, capacity, 1);
            if (laneCount < 5) return one;
            var two = new BoardLayout(laneCount, capacity, 2);
            return two.Scale(freeAspect) > one.Scale(freeAspect) ? two : one;
        }

        private BoardLayout(int laneCount, int capacity, int rows)
        {
            Rows = rows;
            Capacity = capacity;
            laneHeight = capacity * CarHeight + (capacity - 1) * Gap + 2f * Pad;
            pitch = CarWidth + 2f * Pad + ColumnGap;

            int topCount = rows == 1 ? laneCount : (laneCount + 1) / 2;
            float rowHeight = laneHeight + LiftSpace;
            float totalHeight = rows * rowHeight + (rows - 1) * RowGap;
            float width = topCount * pitch - ColumnGap;

            centers = new Vector2[laneCount];
            for (int i = 0; i < laneCount; i++)
            {
                int row = i < topCount ? 0 : 1;
                int index = row == 0 ? i : i - topCount;
                int count = row == 0 ? topCount : laneCount - topCount;
                float x = (index - (count - 1) / 2f) * pitch;
                float rowTop = totalHeight / 2f - row * (rowHeight + RowGap);
                float y = rowTop - LiftSpace - laneHeight / 2f;
                centers[i] = new Vector2(x, y);
            }
            Bounds = new Rect(-width / 2f, -totalHeight / 2f, width, totalHeight);
        }

        private float Scale(float aspect) => Mathf.Min(aspect / Bounds.width, 1f / Bounds.height);

        public Vector3 LaneCenter(int lane) => centers[lane];

        public Vector3 Slot(int lane, int indexFromBottom)
        {
            Vector2 c = centers[lane];
            return new Vector3(c.x, c.y - laneHeight / 2f + Pad + CarHeight / 2f + indexFromBottom * (CarHeight + Gap), 0f);
        }

        public Vector3 Lift(int lane)
        {
            Vector2 c = centers[lane];
            return new Vector3(c.x, c.y + laneHeight / 2f + LiftGap + CarHeight / 2f, 0f);
        }

        /// <summary>Lane under a world point: generous column-wide target including the lift area.</summary>
        public int LaneAt(Vector2 world)
        {
            for (int i = 0; i < centers.Length; i++)
            {
                Vector2 c = centers[i];
                if (Mathf.Abs(world.x - c.x) <= pitch / 2f &&
                    world.y >= c.y - laneHeight / 2f - 0.15f &&
                    world.y <= c.y + laneHeight / 2f + LiftSpace)
                    return i;
            }
            return -1;
        }
    }

    public static class CameraFitter
    {
        /// <summary>Fits <paramref name="bounds"/> into the screen area left between the HUD bars.</summary>
        public static void Fit(Camera camera, Rect bounds, float topPixels, float bottomPixels, float minSize = 3.5f)
        {
            float height = Mathf.Max(1f, Screen.height);
            float free = Mathf.Clamp(1f - (topPixels + bottomPixels) / height, 0.2f, 1f);
            float bottomFraction = bottomPixels / height;
            float size = Mathf.Max(bounds.height / 2f / free, bounds.width / 2f / camera.aspect) * 1.08f;
            size = Mathf.Max(size, minSize);
            camera.orthographicSize = size;
            float y = bounds.center.y - (bottomFraction + free / 2f - 0.5f) * 2f * size;
            camera.transform.position = new Vector3(bounds.center.x, y, -10f);
        }
    }
}
