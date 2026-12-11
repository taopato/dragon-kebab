using UnityEngine;

namespace DragonKebab
{
    // A bin in the far corner of the village. Only the player uses it: standing in its circle throws
    // whatever is on the back into the bin, one item at a time. Workers never come here, and it sits
    // away from every station so nothing is binned by accident.
    public sealed class TrashBin : MonoBehaviour
    {
        public Zone Zone;
        private Transform lid;
        private float lidOpen;

        public static TrashBin Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("TrashBin", parent, pos);
            var bin = root.AddComponent<TrashBin>();
            VillageNavigation.Block(root.transform, 1.1f, 1.1f);
            Color body = Art.Hex("#3E7D4A"), dark = Art.Hex("#2A5634"), metal = Art.Hex("#90A4AE");
            Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.55f, 0), new Vector3(0.95f, 0.55f, 0.95f), body);
            Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 1.08f, 0), new Vector3(1.04f, 0.04f, 1.04f), dark);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(Mathf.Sin(a) * 0.47f, 0.55f, Mathf.Cos(a) * 0.47f), new Vector3(0.06f, 0.95f, 0.06f), dark, new Vector3(0, i * 60f, 0));
            }
            bin.lid = Art.Empty("Lid", root.transform, new Vector3(0f, 1.12f, 0.5f)).transform;
            Art.Prim(PrimitiveType.Cylinder, bin.lid, new Vector3(0f, 0.03f, -0.5f), new Vector3(1.06f, 0.05f, 1.06f), body);
            Art.Prim(PrimitiveType.Cube, bin.lid, new Vector3(0f, 0.1f, -0.5f), new Vector3(0.4f, 0.08f, 0.1f), metal);
            var sign = Ui.WorldCanvas(root.transform, new Vector3(0, 1.9f, 0), new Vector2(200, 50), 0.009f);
            sign.gameObject.AddComponent<Billboard>();
            Ui.Image(sign.transform, Sprites.RoundRect, new Color(0.18f, 0.12f, 0.08f, 0.85f), Vector2.zero, new Vector2(190, 50));
            Ui.Label(sign.transform, Loc.T("trash"), 32, Color.white, Vector2.zero, new Vector2(190, 50));
            bin.Zone = Zone.Create(ZoneKind.Trash, root.transform, Balance.TrashZoneOffset, null, ItemType.Meat, Art.Hex("#EF5350"), Balance.ZoneRadius);
            bin.Zone.Bin = bin;
            return bin;
        }

        // One item from the back into the bin.
        public void Throw(ItemStack back)
        {
            if (back == null || back.IsEmpty) return;
            Item item = back.TakeTop();
            if (item.Type == ItemType.Meat) Game.I.RecordSpoil(1);
            lidOpen = 0.6f;
            Tween.FlyTo(item.transform, transform, new Vector3(0f, 1.0f, 0f), 0.28f, 1.2f, () =>
            {
                ItemFactory.Release(item);
                Art.Burst(transform.position + Vector3.up * 1.2f, Art.Hex("#BDBDBD"), 4, 0.12f, 2f, 0.35f, 0.5f);
            });
            Sfx.Play(Sfx.Drop, 0.35f, 0.7f);
        }

        private void Update()
        {
            lidOpen = Mathf.Max(0f, lidOpen - Time.deltaTime);
            float angle = Mathf.Lerp(lid.localEulerAngles.x > 180f ? lid.localEulerAngles.x - 360f : lid.localEulerAngles.x, lidOpen > 0f ? -70f : 0f, Time.deltaTime * 12f);
            lid.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
