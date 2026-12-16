using UnityEngine;

namespace DragonKebab
{
    // Isometric-style follow camera tuned for a portrait phone.
    public sealed class CameraFollow : MonoBehaviour
    {
        public const float Yaw = -11f;
        private const float MaxPortraitFieldOfView = 82f;
        public float Pitch = 52f, Distance = 19.5f, HorizontalFov = 36f;
        public Vector3 LookOffset = new Vector3(0, 0, 1.15f);
        private Camera cam;
        private Vector3 focus;
        private bool snapped;
        private float viewportAspect = 540f / 1170f;
        private float kingRevealAt = -10f;

        public void RevealKing() => kingRevealAt = Time.unscaledTime;
        private static float shakeAmp, shakeUntil, shakeLength = 0.2f;
        public static float MaxZ = 26f;
        // Dev only: when set, the camera looks at this fixed point instead of the player (store shots, checks).
        public static Vector3? DevLook;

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
            if (cam.pixelWidth > 0 && cam.pixelHeight > 0)
                viewportAspect = Mathf.Max(0.3f, cam.pixelWidth / (float)cam.pixelHeight);
            cam.fieldOfView = viewportAspect < 1f
                ? Mathf.Min(MaxPortraitFieldOfView, Camera.HorizontalToVerticalFieldOfView(HorizontalFov, viewportAspect))
                : 40f;
            Vector3 target = Game.I.Player.transform.position + LookOffset;
            Vector3 at = Game.I.Player.transform.position;
            bool outside = at.z > World.WallZ || (at.z >= World.SideSouth && Mathf.Abs(at.x) > World.SideFence - 0.5f);
            var bounds = World.CourtyardBounds(at.z);
            float minX = World.WestOpen && outside ? -World.SideOuter + 3.5f : bounds.Min + 3.5f;
            float maxX = World.EastOpen && outside ? World.SideOuter - 3.5f : bounds.Max - 3.5f;
            target.x = Mathf.Clamp(target.x, minX, maxX);
            target.z = Mathf.Clamp(target.z, -8.5f, MaxZ);
            if (DevLook.HasValue) target = DevLook.Value;
            focus = snapped ? Vector3.Lerp(focus, target, 1f - Mathf.Exp(-Time.deltaTime * 6f)) : target;
            snapped = true;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 shake = Vector3.zero;
            if (Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - Time.unscaledTime) / Mathf.Max(0.01f, shakeLength);
                float t = Time.unscaledTime * 55f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * 2f * shakeAmp * k;
            }
            float reveal = (Time.unscaledTime - kingRevealAt) / Balance.KingRevealSeconds;
            float zoom = reveal < 1f ? Mathf.Lerp(1f, Balance.KingRevealZoom, Mathf.Sin(reveal * Mathf.PI)) : 1f;
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * (Distance * zoom) + rot * shake, rot);
        }
    }
}
