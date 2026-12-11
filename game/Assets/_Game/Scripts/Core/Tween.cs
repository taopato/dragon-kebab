using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Tiny tween helper (no package dependency). One active tween per transform and channel.
    public sealed class Tween : MonoBehaviour
    {
        private static Tween runner;
        private readonly Dictionary<(Transform, int), Coroutine> active = new Dictionary<(Transform, int), Coroutine>();

        private static Tween R
        {
            get
            {
                if (runner == null) runner = new GameObject("Tweens").AddComponent<Tween>();
                return runner;
            }
        }

        private static (Transform, int) Key(Transform t, int channel) => (t, channel);

        private static void Start(Transform t, int channel, IEnumerator routine)
        {
            var r = R;
            var key = Key(t, channel);
            if (r.active.TryGetValue(key, out Coroutine c) && c != null) r.StopCoroutine(c);
            r.active[key] = r.StartCoroutine(r.Wrap(key, routine));
        }

        public static void Kill(Transform t)
        {
            if (runner == null || t == null) return;
            for (int ch = 0; ch < 4; ch++)
            {
                var key = Key(t, ch);
                if (runner.active.TryGetValue(key, out Coroutine c) && c != null) runner.StopCoroutine(c);
                runner.active.Remove(key);
            }
        }

        private IEnumerator Wrap((Transform, int) key, IEnumerator routine)
        {
            yield return routine;
            active.Remove(key);
        }

        // Re-parents t under parent and flies it in local space to localTarget along an arc.
        public static void FlyTo(Transform t, Transform parent, Vector3 localTarget, float duration, float arc, Action done = null)
        {
            Vector3 world = t.position;
            Quaternion worldRot = t.rotation;
            t.SetParent(parent, true);
            t.position = world;
            t.rotation = worldRot;
            Start(t, 0, Fly(t, localTarget, duration, arc, done));
        }

        private static IEnumerator Fly(Transform t, Vector3 target, float duration, float arc, Action done)
        {
            Vector3 from = t.localPosition;
            Quaternion fromRot = t.localRotation;
            float time = 0f;
            while (time < duration && t != null)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                float e = 1f - (1f - k) * (1f - k);
                Vector3 p = Vector3.LerpUnclamped(from, target, e);
                p.y += Mathf.Sin(k * Mathf.PI) * arc;
                t.localPosition = p;
                t.localRotation = Quaternion.Slerp(fromRot, Quaternion.identity, e);
                yield return null;
            }
            if (t == null) yield break;
            t.localPosition = target;
            t.localRotation = Quaternion.identity;
            done?.Invoke();
        }

        public static void MoveLocal(Transform t, Vector3 target, float duration)
        {
            Start(t, 0, Fly(t, target, duration, 0f, null));
        }

        // Quick squash-and-stretch punch on scale, returning to baseScale.
        public static void Pop(Transform t, float amount = 0.25f, float duration = 0.25f, Vector3? baseScale = null)
        {
            Vector3 scale = baseScale ?? t.localScale;
            Start(t, 1, PopRoutine(t, scale, amount, duration));
        }

        private static IEnumerator PopRoutine(Transform t, Vector3 baseScale, float amount, float duration)
        {
            float time = 0f;
            while (time < duration && t != null)
            {
                time += Time.deltaTime;
                float k = time / duration;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * amount * (1f - k * 0.5f);
                t.localScale = new Vector3(baseScale.x * s, baseScale.y * (2f - s), baseScale.z * s);
                yield return null;
            }
            if (t != null) t.localScale = baseScale;
        }

        // Grows from zero with a slight overshoot.
        public static void ScaleIn(Transform t, Vector3 target, float duration = 0.45f, float delay = 0f)
        {
            t.localScale = Vector3.zero;
            Start(t, 1, ScaleInRoutine(t, target, duration, delay));
        }

        private static IEnumerator ScaleInRoutine(Transform t, Vector3 target, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float time = 0f;
            while (time < duration && t != null)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                float c1 = 1.9f, c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
                t.localScale = target * e;
                yield return null;
            }
            if (t != null) t.localScale = target;
        }

        public static void ScaleOut(Transform t, float duration, Action done)
        {
            Start(t, 1, ScaleOutRoutine(t, duration, done));
        }

        private static IEnumerator ScaleOutRoutine(Transform t, float duration, Action done)
        {
            Vector3 from = t.localScale;
            float time = 0f;
            while (time < duration && t != null)
            {
                time += Time.deltaTime;
                t.localScale = Vector3.Lerp(from, Vector3.zero, time / duration);
                yield return null;
            }
            done?.Invoke();
        }

        public static void Delay(float seconds, Action action) => R.StartCoroutine(DelayRoutine(seconds, action));

        private static IEnumerator DelayRoutine(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }
    }
}
