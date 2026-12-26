# -*- coding: utf-8 -*-
"""只读静态审计：复刻卡框 x 升级档资源覆盖 / 表路由 / 颜色统计。
运行：python -I -X utf8 D:/4/Unity/资料/完全复刻/取证/会话441/card_frame_max/audit_card_frame_static.py
唯一写入 = 同目录 audit_card_frame_static.json；不运行游戏/Unity、不改正本。
"""
import collections
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image

REPO = Path("d:/4")
PRES = REPO / "Unity/MyGame/Assets/CardPresentation"
ART = PRES / "Resources/Art"
OUT = Path(__file__).resolve().parent / "audit_card_frame_static.json"

# 与 Core/ArmyIcons.cs::Table 同序；与 Core/CardArtClanFrames.cs 的 Armies/ArmyNames/LongForm 同口径。
ARMIES = [
    (10, "Ultramarines", "Ultramarines"), (20, "Goff", "Orks"),
    (30, "SaimHann", "SaimHann"), (40, "Sautekh", "Sautekh"),
    (50, "BlackLegion", "BlackLegion"), (60, "Leviathan", "Leviathan"),
    (70, "TauEmpire", "Tau"), (80, "Sororitas", "Sororitas"),
    (90, "Genestealers", "GSC"), (100, "AstraMilitarum", "Astra Militarum"),
    (110, "DarkAngels", "DarkAngels"), (120, "EmperorsChildren", "Emperor Children"),
    (130, "SpaceWolves", "Space Wolves"),
]


def md5(path):
    return hashlib.md5(path.read_bytes()).hexdigest()


def frame_name(army, tier, tactic):
    i = next(i for i, row in enumerate(ARMIES) if row[0] == army)
    lf = i >= 9
    faction_txt = ARMIES[i][2]
    kind = "stratagem" if tactic else ("Troop" if lf else "troop")
    return ("40k_Cardframes_" if lf else "40k_Cardframe_") + kind + "_" + faction_txt + "_tier" + str(tier)


report = {"frames": {}, "sdf": {}, "matcaps": {}, "cards": {}}

# ---------- 104 frame textures ----------
frame_paths = {}
for army, faction, _ in ARMIES:
    for tier in range(1, 5):
        for tactic in (False, True):
            name = frame_name(army, tier, tactic)
            p = ART / "cards/clan" / ("frame_clan_" + name.replace(" ", "_") + ".png")
            frame_paths[(army, tier, tactic)] = p
assert len(frame_paths) == 104
assert all(p.exists() for p in frame_paths.values()), "card frame missing"
md5s = {k: md5(p) for k, p in frame_paths.items()}
assert all(Image.open(p).size == (1024, 1024) and Image.open(p).mode == "RGBA" for p in frame_paths.values())
tiers = {}
for tier in range(1, 5):
    coverage, lums, warms, rgbs = [], [], [], []
    for army, _, _ in ARMIES:
        for tactic in (False, True):
            im = np.asarray(Image.open(frame_paths[(army, tier, tactic)]).convert("RGBA")).astype(np.float32) / 255.0
            opaque = im[:, :, 3] >= 128 / 255
            px = im[:, :, :3][opaque]
            coverage.append(float(opaque.mean()))
            lums.append(float(np.mean(0.2126 * px[:, 0] + 0.7152 * px[:, 1] + 0.0722 * px[:, 2])))
            warms.append(float(np.mean(px[:, 0] + px[:, 1] - 2 * px[:, 2])))
            rgbs.append([float(px[:, i].mean()) for i in range(3)])
    tiers[str(tier)] = {
        "textures": 26,
        "opaque_coverage_pct": round(float(np.mean(coverage)) * 100, 3),
        "mean_luminance_0_1": round(float(np.mean(lums)), 4),
        "mean_warm_chroma_RplusGminus2B": round(float(np.mean(warms)), 4),
        "mean_RGB_0_1": [round(float(np.mean([rgb[i] for rgb in rgbs])), 4) for i in range(3)],
    }
report["frames"] = {
    "slots": 104, "present": 104, "size": [1024, 1024], "mode": "RGBA",
    "unique_md5": len(set(md5s.values())),
    "faction_type_sets_with_4_distinct_tiers": sum(len({md5s[(a, t, k)] for t in range(1, 5)}) == 4 for a, _, _ in ARMIES for k in (False, True)),
    "per_tier_stats_all_opaque_pixels": tiers,
    "tier4_md5_by_slot": {str(a) + ("_strat" if k else "_troop"): md5s[(a, 4, k)] for a, _, _ in ARMIES for k in (False, True)},
}

# ---------- 104 SDF references (103 unique paths due to original SO reuse) ----------
sdf_paths = {}
for army, faction, _ in ARMIES:
    for tier in range(1, 5):
        for tactic in (False, True):
            st = 3 if (army == 60 and tier == 4 and not tactic) else tier  # CardArtClanFrames.SdfTier
            name = faction.lower() + ("_strat" if tactic else "") + "_tier" + str(st) + ".png"
            sdf_paths[(army, tier, tactic)] = ART / "card_sdf" / name
assert len(sdf_paths) == 104 and len(set(sdf_paths.values())) == 103
assert all(p.exists() for p in sdf_paths.values()), "SDF missing"
sdf_md5 = {k: md5(p) for k, p in sdf_paths.items()}
assert all(Image.open(p).size == (128, 128) for p in set(sdf_paths.values()))
report["sdf"] = {
    "references": 104, "unique_paths": 103, "present": 104, "size": [128, 128],
    "unique_md5": len(set(sdf_md5.values())),
    "reused_slot": "army 60 Leviathan, tier4 troop -> tier3 SDF (original CardFramesSO reference; single reuse)",
    "faction_type_sets_with_4_distinct_tier_md5": sum(len({sdf_md5[(a, t, k)] for t in range(1, 5)}) == 4 for a, _, _ in ARMIES for k in (False, True)),
    "tier4_resolved_path_by_slot": {str(a) + ("_strat" if k else "_troop"): sdf_paths[(a, 4, k)].name for a, _, _ in ARMIES for k in (False, True)},
}

# ---------- 4 matcaps ----------
for n in ("MatCap_Card_Level1", "MatCap_Bronze", "MatCap_Silver", "MatCap_Gold"):
    p = ART / "card3d" / (n + ".png")
    im = Image.open(p)
    report["matcaps"][n] = {"file": str(p.relative_to(REPO)).replace("\\", "/"), "size": list(im.size), "mode": im.mode, "md5": md5(p)}
assert len({v["md5"] for v in report["matcaps"].values()}) == 4

# ---------- CardDef routing ----------
cards = json.loads((PRES.parent / "RuleEngine/Resources/cards_engine.json").read_text(encoding="utf-8"))["cards"]
by_faction = collections.Counter(c["faction"] for c in cards)
by_type = collections.Counter(c["type"] for c in cards)
valid_factions = {row[1] for row in ARMIES}
unknown = sorted(set(by_faction) - valid_factions)
assert not unknown, unknown
routes = collections.Counter()
for c in cards:
    is_unit = c["type"] in ("unit", "hero")  # RuleEngine/Core/CardDef.cs::IsUnit
    tactic = not is_unit
    army = next(a for a, f, _ in ARMIES if f == c["faction"])
    # CardView -> CardArt.Frame(faction, rarity, tactic, tier=CardArt.MaxTier) -> original texture must exist
    assert frame_paths[(army, 4, tactic)].exists()
    routes["troop_or_hero" if is_unit else "tactic_defence_enchantment"] += 1
report["cards"] = {
    "table": str((PRES.parent / "RuleEngine/Resources/cards_engine.json").resolve()),
    "total": len(cards), "by_faction": dict(by_faction), "by_type": dict(by_type),
    "frame_route_counts_if_all_tier4": dict(routes),
    "non_original_factions_in_table": unknown,
    "note": "2 enchantment rows are counted; whether they ever render is outside this static frame audit.",
}
OUT.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({k: report[k] for k in ("frames", "sdf", "matcaps", "cards")}, ensure_ascii=False, indent=2))
