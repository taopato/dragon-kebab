using UnityEngine;

namespace DragonKebab
{
    // Small hand props built from primitives (no extra model downloads).
    public static class Props
    {
        // Grill tongs: two steel arms joined by a wooden grip, held like the weapons (blade along the hand's forward).
        public static Transform Tongs(Transform hand)
        {
            var pivot = Art.Empty("Tongs", hand).transform;
            pivot.localPosition = new Vector3(0f, -0.05f, 0f);
            pivot.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Color steel = Art.Hex("#B0BEC5"), grip = Art.Hex("#6D4C41");
            Art.Prim(PrimitiveType.Cube, pivot, new Vector3(0f, 0.06f, 0f), new Vector3(0.07f, 0.16f, 0.07f), grip, default, false);
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Art.Prim(PrimitiveType.Cube, pivot, new Vector3(side * 0.025f, 0.28f, 0f), new Vector3(0.022f, 0.34f, 0.04f), steel, default, false).transform;
                arm.localRotation = Quaternion.Euler(0f, 0f, -side * 4f);
            }
            Art.SetLayerShadows(pivot.gameObject, false);
            return pivot;
        }
    }
}
