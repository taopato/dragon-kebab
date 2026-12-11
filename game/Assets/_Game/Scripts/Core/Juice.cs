using System.Collections;
using UnityEngine;

namespace DragonKebab
{
    // Game feel: hit-stop, slow motion and camera shake.
    public static class Juice
    {
        private static Coroutine running;

        public static float BaseScale => Game.Dev != null ? Game.Dev.TimeScale : 1f;

        // Freezes (or slows) time for a moment in real seconds.
        public static void HitStop(float seconds, float scale = 0.04f)
        {
            if (Game.I == null) return;
            if (running != null) Game.I.StopCoroutine(running);
            running = Game.I.StartCoroutine(Stop(seconds, scale));
        }

        private static IEnumerator Stop(float seconds, float scale)
        {
            Time.timeScale = BaseScale * scale;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = BaseScale;
            running = null;
        }

        public static void Shake(float amplitude, float duration) => CameraFollow.Shake(amplitude, duration);
    }
}
