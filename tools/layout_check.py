"""Village layout checker and search for Balance.RegionLayouts.

Mirrors the game's zone geometry (rings are circles, work areas are squares; both are painted slightly
larger than the trigger) and the unlock-pad offsets used in Core/Game.cs. It reports painted areas that
touch, areas or pads lying on station bodies, bodies too close to walk between, and areas outside the
walkable village.

  python tools/layout_check.py            check the layouts below (exit 1 on problems)
  python tools/layout_check.py --search   search new layouts for the regions in SEARCH and print them

Keep LAYOUTS in step with Core/Balance.cs RegionLayouts and the offsets with Core/Game.cs.
"""
import math, random, re, sys
from pathlib import Path

RING, SQUARE = 1.075, 1.125
R, WORK, REG, MONEY = 1.2, 1.0, 1.05, 1.3
PAD = 1.02

KEYS = ["counter", "drink", "grill1", "grill2", "grill3", "depot", "tent", "barracks", "feature"]
# side: kiosk side; bakery: the side of the village opened by its specialty oven; turns: clockwise quarter turns.
REGIONS = {
    "forest": dict(side=1, lane=0.0, bakery=1, turns=(0, 0, 0), trash=(-9.3, -12.2), feature=None),
    "fire":   dict(side=-1, lane=-1.2, bakery=0, turns=(2, 0, 1), trash=(8.0, -12.2), feature="well"),
    "ice":    dict(side=1, lane=-1.0, bakery=0, turns=(2, 2, 3), trash=(-9.3, -12.2), feature="bonfire"),
    "desert": dict(side=-1, lane=0.8, bakery=-1, turns=(3, 1, 2), trash=(8.0, -12.2), feature="spring"),
    "peak":   dict(side=1, lane=-0.45, bakery=0, turns=(1, 3, 0), trash=(7.8, -12.2), feature="ballista"),
}
LAYOUTS = {
    "forest": {'counter': (-6.8, -6.6), 'drink': (-1.8, -5.6), 'grill1': (0.2, -2.0), 'grill2': (6.4, -3.2), 'grill3': (11.65, -2.4), 'depot': (-4.6, 2.6), 'tent': (-8.4, 2.0), 'barracks': (2.4, 3.4), 'feature': None},
    "fire":   {'counter': (3.8, -6.8), 'drink': (1.6, 0.8), 'grill1': (-4.6, -3.2), 'grill2': (-7.2, 0.8), 'grill3': (-2.6, 1.6), 'depot': (4.6, 3.2), 'tent': (9.0, -6.0), 'barracks': (8.4, 1.2), 'feature': (4.4, -0.8)},
    "ice":    {'counter': (-3.4, -6.8), 'drink': (7.8, -4.2), 'grill1': (-5.0, 0.8), 'grill2': (7.4, 0.4), 'grill3': (3.4, -4.0), 'depot': (4.6, 3.4), 'tent': (-9.0, -5.2), 'barracks': (-8.4, 2.4), 'feature': (-0.2, -0.2)},
    "desert": {'counter': (5.6, -6.2), 'drink': (-6.0, -0.6), 'grill1': (2.5, 1.6), 'grill2': (-1.6, -3.6), 'grill3': (-11.65, -4.6), 'depot': (-4.6, 3.0), 'tent': (1.2, -7.6), 'barracks': (-8.4, 2.2), 'feature': (6.7, 2.6)},
    "peak":   {'counter': (-3.8, -7.9), 'drink': (6.0, -4.4), 'grill1': (4.4, 2.2), 'grill2': (-4.2, -1.0), 'grill3': (3.2, -2.8), 'depot': (-4.6, 3.2), 'tent': (9.0, 2.4), 'barracks': (-8.4, 2.4), 'feature': (0.2, 2.2)},
}

def add(o, d): return (o[0] + d[0], o[1] + d[1])

def rotate(offset, turns):
    x, z = offset
    return ((x, z), (z, -x), (-x, -z), (-z, x))[turns]

def kiosk(cfg):
    s, lane = cfg["side"], cfg["lane"]
    W = 4.6 if s == 1 else 6.6
    return (W * s, -9.8 + lane), (W * s, -8.1 + lane), ((W - 3.1) * s, -8.4 + lane)

def geometry(name, L):
    cfg = REGIONS[name]
    C, D, P, T, B, F = L["counter"], L["drink"], L["depot"], L["tent"], L["barracks"], L["feature"]
    G = [L["grill1"], L["grill2"], L["grill3"]]
    kbody, kwin, kmoney = kiosk(cfg)
    zones = [("stock", "c", add(C, (0, 1.75)), R), ("register", "s", add(C, (1.8, -0.92)), REG),
             ("money", "c", add(C, (-2.7, 1.2)), MONEY), ("ayranOut", "c", add(D, (0, -1.6)), R),
             ("depotIn", "c", add(P, (0, 1.85)), R), ("depotOut", "c", add(P, (0, -1.8)), R),
             ("upgrade", "c", add(T, (0, -1.9)), MONEY), ("trash", "c", add(cfg["trash"], (1.5, 0.6)), R),
             ("driveWin", "c", kwin, R), ("driveMoney", "c", kmoney, MONEY)]
    for i, g in enumerate(G):
        turn = cfg["turns"][i]
        zones += [(f"g{i+1}In", "c", add(g, rotate((0, 1.95), turn)), R),
                  (f"g{i+1}Out", "c", add(g, rotate((0, -2.0), turn)), R),
                  (f"g{i+1}Cook", "s", add(g, rotate((-2.35, 0), turn)), WORK)]
    if cfg["feature"] == "bonfire": zones.append(("fuel", "c", add(F, (0, -1.75)), 1.05))
    if cfg["bakery"]: zones.append(("dough", "c", add(G[2], rotate((-1.55, -3.4), cfg["turns"][2])), 0.6))
    bodies = [("counter", C, (2.94, 1.5)), ("barrel", D, (1.45, 0.73)), ("depot", P, (2.94, 1.5)),
              ("tent", T, (2.5, 1.32)), ("barracks", B, (3.0, 2.2)), ("kiosk", kbody, (2.94, 1.5)),
              ("gate", (0, 6.5), (3.1, 0.65)), ("towerL", (-7.2, 6.5), (1.8, 1.8)), ("towerR", (7.2, 6.5), (1.8, 1.8))]
    for i, g in enumerate(G):
        footprint = (1.78, 2.21) if cfg["turns"][i] % 2 else (2.21, 1.78)
        bodies.append((f"grill{i+1}", g, footprint))
    # Village props with colliders (VillageArt.CourtyardProps, World.BuildScenery); the fountain sits on the kiosk side.
    fountain = (11.7, -8.4) if name == "desert" else (9.4 * cfg["side"], -8.3 if cfg["side"] == 1 else -6.8 + cfg["lane"])
    bodies += [("decoFountain", fountain, (2.4, 2.4)),
               ("decoFenceR", (9.8, 4.6), (2.8, 0.5)), ("decoFenceL", (-9.7, 4.5), (2.8, 0.5))]
    if F is not None: bodies.append(("feature", F, (2.0, 2.0)))
    pads = [("cashierPad", add(C, (2.6, 2.6))), ("porterPad", add(C, (-2.7, 3.4))),
            ("barracksPad", add(B, (0, -2.6))), ("soldierPad", add(B, (0, -4.7))),
            ("supplyPad", add(P, (2.6 if P[0] <= 0 else -2.6, -0.6))), ("supply2Pad", add(P, (2.6 if P[0] <= 0 else -2.6, 1.5))),
            ("wallPad", (0, 4.3)), ("tower1Pad", (-7.2, 4.9)), ("tower2Pad", (7.2, 4.9))]
    for i, g in enumerate(G):
        oven = i == 2 and cfg["bakery"]
        pads.append((f"chef{i+1}Pad", add(g, rotate((-2.35, 2.25 if oven else -2.25), cfg["turns"][i]))))
    if F is not None and cfg["feature"] != "bonfire": pads.append(("featurePad", add(F, (0, -2.1))))
    if cfg["feature"] == "bonfire": pads += [("lumberPad", add(F, (2.0, 0.0))), ("heaterPad", add(F, (0.0, 2.6)))]
    if cfg["feature"] == "spring": pads.append(("shadesPad", add(C, (2.6, 4.6))))
    return zones, bodies, pads

def size(kind, r): return r * (SQUARE if kind == "s" else RING)

def touch(a, b):
    (_, ka, ca, ra), (_, kb, cb, rb) = a, b
    sa, sb = size(ka, ra), size(kb, rb)
    if ka == "s" and kb == "s":
        return abs(ca[0] - cb[0]) < sa + sb and abs(ca[1] - cb[1]) < sa + sb
    if ka == "s" or kb == "s":
        sq, ci = (a, b) if ka == "s" else (b, a)
        s, h, c, r = sq[2], size(sq[1], sq[3]), ci[2], size(ci[1], ci[3])
        dx = c[0] - max(s[0] - h, min(c[0], s[0] + h)); dz = c[1] - max(s[1] - h, min(c[1], s[1] + h))
        return dx * dx + dz * dz < r * r
    return math.dist(ca, cb) < sa + sb

def in_box(c, r, centre, ext):
    return abs(c[0] - centre[0]) < ext[0] / 2 + r - 0.15 and abs(c[1] - centre[1]) < ext[1] / 2 + r - 0.15

OWN = {"counter": ("stock", "register", "money"), "barrel": ("ayranOut",), "depot": ("depotIn", "depotOut"),
       "tent": ("upgrade",), "kiosk": ("driveWin", "driveMoney"), "feature": ("fuel",)}

def problems(name, L):
    cfg = REGIONS[name]
    zs, bs, ps = geometry(name, L)
    out = []
    for i in range(len(zs)):
        for j in range(i + 1, len(zs)):
            if touch(zs[i], zs[j]): out.append(f"OVERLAP {zs[i][0]} x {zs[j][0]}")
    for z in zs:
        for b in bs:
            own = z[0] in OWN.get(b[0], ()) or (b[0].startswith("grill") and z[0].startswith("g" + b[0][-1])) \
                or (b[0] == "grill3" and z[0] == "dough")
            if not own and in_box(z[2], size(z[1], z[3]), b[1], b[2]): out.append(f"{z[0]} on {b[0]}")
        x, zz = z[2]
        r = size(z[1], z[3]) * 0.5
        bakery = cfg["bakery"] if -8.8 <= zz <= 1.2 else 0
        west = -14.3 if bakery == -1 else -10.5
        east = 14.3 if bakery == 1 else 10.5
        if z[0] != "trash" and not (west + r <= x <= east - r and -12.6 <= zz <= 6.0 - r):
            out.append(f"{z[0]} outside at {x:.1f},{zz:.1f}")
    for i in range(len(bs)):
        for j in range(i + 1, len(bs)):
            a, b = bs[i], bs[j]
            if a[0].startswith(("deco", "tower", "gate")) and b[0].startswith(("deco", "tower", "gate")): continue
            if abs(a[1][0] - b[1][0]) < (a[2][0] + b[2][0]) / 2 + 0.7 and abs(a[1][1] - b[1][1]) < (a[2][1] + b[2][1]) / 2 + 0.7:
                out.append(f"bodies {a[0]} x {b[0]}")
        x, zz = bs[i][1]
        if not bs[i][0].startswith(("gate", "tower", "grill3", "deco", "kiosk")) and not (-9.6 <= x <= 9.6 and -10.9 <= zz <= 4.6):
            out.append(f"body {bs[i][0]} outside")
    for p in ps:
        for z in zs:
            if p[0].startswith("chef") and z[0].endswith("In"): continue
            c, r = z[2], size(z[1], z[3])
            if abs(p[1][0] - c[0]) < PAD + r - 0.25 and abs(p[1][1] - c[1]) < PAD + r - 0.25: out.append(f"pad {p[0]} on {z[0]}")
        for b in bs:
            if p[0][:5] == b[0][:5] or (p[0] == "featurePad" and b[0] == "feature") or b[0] == "decoFlagR": continue
            if in_box(p[1], PAD, b[1], b[2]): out.append(f"pad {p[0]} on body {b[0]}")
        if not (-9.9 <= p[1][0] <= 9.9 and -11.0 <= p[1][1] <= 5.4): out.append(f"pad {p[0]} outside")
    for i in range(len(ps)):
        for j in range(i + 1, len(ps)):
            if abs(ps[i][1][0] - ps[j][1][0]) < 2 * PAD - 0.2 and abs(ps[i][1][1] - ps[j][1][1]) < 2 * PAD - 0.2:
                out.append(f"pads {ps[i][0]} x {ps[j][0]}")
    # Customers queue south of the counter, then sideways away from the road: keep that strip clear.
    C = L["counter"]
    for k in range(6):
        q = add(C, (0, -2.0 - 1.2 * k)) if k < 2 else add(C, (-1.25 * (k - 1) * cfg["side"], -3.2))
        for z in zs:
            if z[0] in ("register",): continue
            if math.dist(q, z[2]) < size(z[1], z[3]) + 0.3 and z[1] == "c": out.append(f"queue {k} on {z[0]}")
    return out

# Where each station may stand (x range, z range), per region. Counter sits by the road, away from the kiosk.
def boxes(name):
    s = REGIONS[name]["side"]
    south = (-7.6, -2.4) if s == 1 else (2.4, 7.6)
    b = {"counter": (south, (-7.4, -5.4)), "drink": ((-8.5, 8.5), (-7.0, 1.5)),
         "grill1": ((-6.5, 8.5), (-4.5, 1.8)), "grill2": ((-6.5, 8.5), (-4.5, 1.8)), "grill3": ((-6.5, 8.5), (-4.5, 1.8)),
         "depot": ((-8.0, 8.0), (1.0, 3.2)), "tent": ((-9.0, 9.0), (-7.5, 3.0)), "barracks": ((-8.3, 8.3), (1.2, 3.4)),
         "feature": ((-6.0, 6.0), (-3.5, 3.0))}
    if REGIONS[name]["feature"] == "ballista": b["feature"] = ((-6.0, 6.0), (2.2, 3.6))
    return b

def search(name, seed=1, steps=60000, others=()):
    rnd = random.Random(seed)
    cfg, bx = REGIONS[name], boxes(name)
    keys = [k for k in KEYS if not (k == "feature" and cfg["feature"] is None) and not (k == "grill3" and cfg["bakery"])]
    forest = LAYOUTS["forest"]
    def pick(k):
        (x0, x1), (z0, z1) = bx[k]
        return (round(rnd.uniform(x0, x1) * 5) / 5, round(rnd.uniform(z0, z1) * 5) / 5)
    def cost(L):
        p = len(problems(name, L))
        moved = ("counter", "drink", "grill1", "grill2", "depot", "tent", "barracks")
        if name == "forest":   # the reference village only gets nudged
            same = sum(math.dist(L[k], forest[k]) for k in moved) * 0.15
        else:
            same = sum(1 for o in others for k in moved if math.dist(L[k], o[k]) < 3.0)
        extra = 0.0
        if cfg["feature"] == "bonfire": extra += sum(math.dist(L["feature"], L[g]) for g in ("grill1", "grill2", "grill3", "counter")) * 0.35
        return p * 10 + same * 3 + extra
    best = None
    for restart in range(12):
        L = {k: (forest[k] if name == "forest" else pick(k)) for k in keys}
        L["feature"] = L.get("feature")
        if cfg["bakery"]: L["grill3"] = LAYOUTS[name]["grill3"]
        c = cost(L); temp = 8.0
        for i in range(steps // 12):
            k = rnd.choice(keys)
            old = L[k]
            if rnd.random() < 0.5:
                L[k] = pick(k)
            else:
                (x0, x1), (z0, z1) = bx[k]
                L[k] = (round(min(x1, max(x0, old[0] + rnd.gauss(0, 0.8))) * 5) / 5, round(min(z1, max(z0, old[1] + rnd.gauss(0, 0.8))) * 5) / 5)
            n = cost(L)
            if n <= c or rnd.random() < math.exp((c - n) / max(0.05, temp)):
                c = n
            else:
                L[k] = old
            temp *= 0.9995
        if best is None or c < best[0]: best = (c, dict(L))
    return best

def check_runtime_layouts():
    source = (Path(__file__).resolve().parents[1] / "game/Assets/_Game/Scripts/Core/Balance.cs").read_text(encoding="utf-8")
    names = list(REGIONS)
    stations = source.split("[] RegionLayouts =", 1)[1].split("};", 1)[0]
    entries = re.findall(r"new Vector2\((-?\d+(?:\.\d+)?)f,\s*(-?\d+(?:\.\d+)?)f\)|Vector2\.zero", stations)
    kitchen = source.split("[] RegionKitchens =", 1)[1].split("};", 1)[0]
    turns = re.findall(r"\((-?\d+),\s*(-?\d+),\s*(-?\d+),\s*(-?\d+)\)", kitchen)
    if len(entries) != len(names) * len(KEYS) or len(turns) != len(names):
        raise SystemExit("Balance.cs layout table shape changed. Update the checker.")
    for row, name in enumerate(names):
        region_entries = entries[row * len(KEYS):(row + 1) * len(KEYS)]
        authored = {key: (float(x), float(z)) if x else None for key, (x, z) in zip(KEYS, region_entries)}
        if authored != LAYOUTS[name]:
            raise SystemExit(f"{name}: checker coordinates do not match Balance.cs")
        if tuple(map(int, turns[row])) != (*REGIONS[name]["turns"], REGIONS[name]["bakery"]):
            raise SystemExit(f"{name}: checker orientation or bakery side does not match Balance.cs")

if __name__ == "__main__":
    check_runtime_layouts()
    if "--search" in sys.argv:
        names = [a for a in sys.argv[1:] if not a.startswith("--")] or list(REGIONS)
        done = [LAYOUTS["forest"]]
        for n in names:
            c, L = min((search(n, seed=k, others=done) for k in (1, 2, 3)), key=lambda r: r[0])
            if n != "forest": done.append(L)
            print(n, round(c, 2), L)
            for p in problems(n, L): print("   ", p)
        sys.exit(0)
    bad = 0
    for n, L in LAYOUTS.items():
        for p in problems(n, L):
            print(f"{n}: {p}"); bad += 1
    print("problems:", bad)
    sys.exit(1 if bad else 0)
