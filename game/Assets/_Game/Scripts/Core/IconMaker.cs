using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DragonKebab
{
    // Renders a 3D model into a transparent texture once, for UI icons (upgrade rows).
    public static class IconMaker
    {
        private const int Layer = 31;

        public static Texture2D Render(string modelPath, float yaw = 35f, float pitch = 22f, int size = 192)
        {
            var root = new GameObject("IconRig");
            root.transform.position = new Vector3(0, -500f, 0);
            GameObject model = Art.Model(modelPath, root.transform, Vector3.zero, 1f, yaw);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            Bounds b = Art.Bounds(model);

            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.15f;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            Quaternion rot = Quaternion.Euler(pitch, 0f, 0f);
            cam.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * 20f, rot);
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;

            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = null;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request))
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "icon " + modelPath };
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
            }
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(camGo);
            Object.Destroy(root);
            return tex;
        }
    }
}
