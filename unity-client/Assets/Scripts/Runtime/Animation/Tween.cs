using System;
using System.Collections;
using UnityEngine;

namespace SortPuzzle.Runtime
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }

    /// <summary>Tiny coroutine-based tweens (no third-party packages). Each starts from the current value.</summary>
    public static class Tween
    {
        public static IEnumerator Move(Transform target, Vector3 to, float duration, Func<float, float> ease)
        {
            Vector3 from = target.position;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                target.position = Vector3.LerpUnclamped(from, to, ease(t / duration));
                yield return null;
            }
            target.position = to;
        }

        public static IEnumerator Scale(Transform target, Vector3 from, Vector3 to, float duration, Func<float, float> ease)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                target.localScale = Vector3.LerpUnclamped(from, to, ease(t / duration));
                yield return null;
            }
            target.localScale = to;
        }

        /// <summary>Damped horizontal shake that returns to the start position.</summary>
        public static IEnumerator Shake(Transform target, float amplitude, float duration)
        {
            Vector3 origin = target.position;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float offset = Mathf.Sin(k * Mathf.PI * 6f) * amplitude * (1f - k);
                target.position = origin + new Vector3(offset, 0f, 0f);
                yield return null;
            }
            target.position = origin;
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }
    }
}
