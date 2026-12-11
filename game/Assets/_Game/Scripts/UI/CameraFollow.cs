using UnityEngine;

namespace DragonKebab
{
    // Isometric-style follow camera tuned for a portrait phone.
    public sealed class CameraFollow : MonoBehaviour
    {
        public float Pitch = 50f, Distance = 17f, HorizontalFov = 30f;
        public Vector3 LookOffset = new Vector3(0, 0, 1.2f);
        private Camera cam;
        private Vector3 focus;
        private bool snapped;
        private static float shakeAmp, shakeUntil, shakeLength = 0.2f;
        public static float MaxZ = 26f;

        public static void Shake(float amplitude, float duration)
        {
            if (Time.unscaledTime < shakeUntil && amplitude < shakeAmp) return;
            shakeAmp = amplitude;
            shakeLength = duration;
            shakeUntil = Time.unscaledTime + duration;
        }

        private void Awake() { cam = GetComponent<Camera>(); }

        private void LateUpdate()
        {
            if (Game.I == null || Game.I.Player == null) return;
            float aspect = Mathf.Max(0.3f, cam.aspect);
            cam.fieldOfView = aspect < 1f ? Camera.HorizontalToVerticalFieldOfView(HorizontalFov, aspect) : 40f;
            Vector3 target = Game.I.Player.transform.position + LookOffset;
            target.x = Mathf.Clamp(target.x, -5.5f, 5.5f);
            target.z = Mathf.Clamp(target.z, -8.5f, MaxZ);
            focus = snapped ? Vector3.Lerp(focus, target, 1f - Mathf.Exp(-Time.deltaTime * 6f)) : target;
            snapped = true;
            Quaternion rot = Quaternion.Euler(Pitch, 0f, 0f);
            Vector3 shake = Vector3.zero;
            if (Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - Time.unscaledTime) / Mathf.Max(0.01f, shakeLength);
                float t = Time.unscaledTime * 55f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * 2f * shakeAmp * k;
            }
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * Distance + rot * shake, rot);
        }
    }
}
