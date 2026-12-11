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

        private void Awake() { cam = GetComponent<Camera>(); }

        private void LateUpdate()
        {
            if (Game.I == null || Game.I.Player == null) return;
            float aspect = Mathf.Max(0.3f, cam.aspect);
            cam.fieldOfView = aspect < 1f ? Camera.HorizontalToVerticalFieldOfView(HorizontalFov, aspect) : 40f;
            Vector3 target = Game.I.Player.transform.position + LookOffset;
            target.x = Mathf.Clamp(target.x, -5.5f, 5.5f);
            target.z = Mathf.Clamp(target.z, -8.5f, 26f);
            focus = snapped ? Vector3.Lerp(focus, target, 1f - Mathf.Exp(-Time.deltaTime * 6f)) : target;
            snapped = true;
            Quaternion rot = Quaternion.Euler(Pitch, 0f, 0f);
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * Distance, rot);
        }
    }
}
