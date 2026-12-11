using UnityEngine;

namespace DragonKebab
{
    // First-session guide: a bouncing 3D arrow plus a hint line, step by step through the core loop.
    public sealed class Tutorial : MonoBehaviour
    {
        private Transform arrow;
        private int startMeatGrill, startSold;

        private int Step
        {
            get => Game.I.Save.tutorialStep;
            set { Game.I.Save.tutorialStep = value; Game.I.SaveNow(); }
        }

        public static Tutorial Create()
        {
            var t = new GameObject("Tutorial").AddComponent<Tutorial>();
            t.arrow = Art.Empty("GuideArrow", null).transform;
            var cone = Art.Prim(PrimitiveType.Cube, t.arrow, new Vector3(0, 0.5f, 0), new Vector3(0.22f, 0.7f, 0.22f), Art.Hex("#FFD54F"), default, false);
            var head = Art.Prim(PrimitiveType.Cube, t.arrow, new Vector3(0, 0.05f, 0), new Vector3(0.48f, 0.48f, 0.22f), Art.Hex("#FFD54F"), new Vector3(0, 0, 45), false);
            cone.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#FFC107"));
            head.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#FFC107"));
            return t;
        }

        private void Update()
        {
            var g = Game.I;
            var p = g.Player;
            Vector3? target = null;
            string text = null;
            switch (Step)
            {
                case 0:
                    text = "Ormana git, ejderhaları avla!";
                    var prey = Fighter.Nearest(p.transform.position, 60f, false, true);
                    LooseItem drop = LooseItem.All.Count > 0 ? LooseItem.All[0] : null;
                    if (drop != null) target = drop.transform.position;
                    else if (prey != null) target = prey.transform.position + Vector3.up * 0.6f;
                    if (p.Back.CountOf(ItemType.Meat) >= 3 || p.Back.IsFull) Step = 1;
                    break;
                case 1:
                    text = "Eti ızgaraya bırak";
                    target = g.Grills[0].InZone.transform.position;
                    if (g.Grills[0].Input.Count > 0 && p.Back.CountOf(ItemType.Meat) == 0) Step = 2;
                    break;
                case 2:
                    text = "Pişen kebapları al";
                    target = g.Grills[0].OutZone.transform.position;
                    if (p.Back.CountOf(ItemType.Kebab) >= 1 && g.Grills[0].Output.Count == 0) Step = 3;
                    break;
                case 3:
                    text = "Kebapları tezgâha götür, müşterilere sat";
                    target = g.Counter.RegisterZone.transform.position;
                    if (g.Counter.MoneyPile.Count > 0) Step = 4;
                    break;
                case 4:
                    text = "Parayı topla";
                    target = g.Counter.MoneyZone.transform.position;
                    if (g.Counter.MoneyPile.Count == 0) Step = 5;
                    break;
                case 5:
                    text = "Para biriktir, 2. ızgarayı aç!";
                    var def = g.Unlocks.Defs[0];
                    if (def.Pad != null && g.Economy.Money >= def.Pad.Remaining) target = def.PadPos;
                    if (g.Unlocks.IsUnlocked(def.Id)) Step = 6;
                    break;
                default:
                    // After the tutorial: point at a pad the player can already afford.
                    foreach (var d in g.Unlocks.VisiblePads())
                        if (g.Economy.Money >= d.Pad.Remaining) { target = d.PadPos; break; }
                    break;
            }
            g.Hud.Hint(text);
            arrow.gameObject.SetActive(target.HasValue);
            if (target.HasValue)
            {
                arrow.position = target.Value + Vector3.up * (2.2f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.5f);
                arrow.rotation = Quaternion.Euler(0, Time.time * 90f, 0);
            }
            g.Hud.PointAt(Step < 6 ? target : null);
        }
    }
}
