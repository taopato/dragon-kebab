using UnityEngine;

namespace DragonKebab
{
    // First-session guide: a bouncing 3D arrow plus a hint line, step by step through the core loop.
    public sealed class Tutorial : MonoBehaviour
    {
        // Keep the original saved values for the unlock goal and tutorial completion.
        private enum Stage { Hunt, Feed, Take, Stock, Money, Unlock, Complete, Cook, Register }
        private Transform arrow;

        public bool IsComplete => Step == Stage.Complete;

        private Stage Step
        {
            get => (Stage)Game.I.Save.tutorialStep;
            set { Game.I.Save.tutorialStep = (int)value; Game.I.SaveNow(); }
        }

        public static Tutorial Create()
        {
            var t = new GameObject("Tutorial").AddComponent<Tutorial>();
            var save = Game.I.Save;
            // The first batch can be lost on a reload because carried and station items are session state.
            if (Game.Dev.SkipTutorial || save.IsUnlocked("grill2") || t.IsComplete) save.tutorialStep = (int)Stage.Complete;
            else if (t.Step != Stage.Unlock) save.tutorialStep = (int)Stage.Hunt;
            t.arrow = Art.Empty("GuideArrow", null).transform;
            var marker = Art.Prim(PrimitiveType.Quad, t.arrow, Vector3.zero, new Vector3(0.73f, 0.73f, 1f), Color.white, default, false);
            marker.GetComponent<MeshRenderer>().sharedMaterial = Art.Transparent(Sprites.Arrow, Art.Hex("#FFE0A0"));
            return t;
        }

        private void Update()
        {
            var g = Game.I;
            var p = g.Player;
            var grill = g.Grills[0];
            var counter = g.Counter;
            int meat = p.Back.CountOf(ItemType.Meat);
            int kebabs = p.Back.CountOf(ItemType.Kebab);
            if (!IsComplete && Step != Stage.Money && Step != Stage.Unlock && !counter.MoneyPile.IsEmpty)
                Step = Stage.Money;
            Vector3? target = null;
            string text = null;
            switch (Step)
            {
                case Stage.Hunt:
                    text = Loc.T("tut.hunt");
                    var prey = Fighter.Nearest(p.transform.position, 60f, false, true);
                    LooseItem drop = LooseItem.All.Count > 0 ? LooseItem.All[0] : null;
                    if (drop != null) target = drop.transform.position;
                    else if (prey != null) target = prey.transform.position + Vector3.up * 0.6f;
                    if (kebabs > 0) Step = Stage.Stock;
                    else if (grill.HasWork) Step = Stage.Cook;
                    else if (!grill.Output.IsEmpty) Step = Stage.Take;
                    else if (meat >= 3 || p.Back.IsFull) Step = Stage.Feed;
                    break;
                case Stage.Feed:
                    text = Loc.T("tut.feed");
                    target = grill.InZone.transform.position;
                    if (grill.HasWork && (meat == 0 || grill.Input.IsFull)) Step = Stage.Cook;
                    break;
                case Stage.Cook:
                    text = Loc.T("tut.cook");
                    target = grill.CookZone.transform.position;
                    if (kebabs > 0) Step = Stage.Stock;
                    else if (!grill.Output.IsEmpty && (!grill.HasWork || grill.Output.IsFull)) Step = Stage.Take;
                    break;
                case Stage.Take:
                    text = Loc.T("tut.take");
                    target = grill.OutZone.transform.position;
                    if (kebabs > 0 && (grill.Output.IsEmpty || p.Back.IsFull)) Step = Stage.Stock;
                    else if (grill.Output.IsEmpty && kebabs == 0) Step = Stage.Hunt;
                    break;
                case Stage.Stock:
                    text = Loc.T("tut.stock");
                    target = counter.StockZone.transform.position;
                    if (kebabs == 0 || counter.Display.IsFull) Step = Stage.Register;
                    break;
                case Stage.Register:
                    text = Loc.T("tut.register");
                    target = counter.RegisterZone.transform.position;
                    if (counter.Queue.Count > 0 && !counter.HasOrderToServe) Step = Stage.Hunt;
                    break;
                case Stage.Money:
                    text = Loc.T("tut.money");
                    target = counter.MoneyZone.transform.position;
                    if (counter.MoneyPile.IsEmpty) Step = Stage.Unlock;
                    break;
                case Stage.Unlock:
                    text = Loc.T("tut.unlock");
                    var def = g.Unlocks.Defs[0];
                    if (def.Pad != null && g.Economy.Money >= def.Pad.Remaining) target = def.PadPos;
                    if (g.Unlocks.IsUnlocked(def.Id)) Step = Stage.Complete;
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
                arrow.rotation = g.Cam.transform.rotation;
            }
            g.Hud.PointAt(IsComplete ? null : target);
        }
    }
}
