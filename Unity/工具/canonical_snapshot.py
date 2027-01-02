# -*- coding: utf-8 -*-
"""canonical_snapshot.py — 原版 L0a / 复刻 wf-battle-trace/1 → 同一可观察快照 schema。

只做离线数据变换（不启动任何进程）。schema: wf-canonical-battle/1
  oracle  : wf_oracle_run.py 存的 snapshots/<label>.raw.json → canonical_from_oracle_raw
  replica : battle_trace.jsonl 的最后（或指定 seq 的）state 记录 → canonical_from_replica_trace
  s481    : 旧会话 s481 results/<tag>.json（简化 brief，仅用于离线回归；字段大量 unavailable）

口径（R_oracle/对拍合同.md §2）：
  · 视角 own = 本机玩家（原版 EnvOracle 的 player；复刻 trace 的 flags.my_seat），foe = 对手。
  · 实例号只作各自轨迹线索（instance），不参与 diff。
  · 读不到的字段一律字符串 "unavailable"，绝不用 currentBase* 冒充限时/光环后的有效攻：
      attack_melee / attack_ranged        = 主读数（原版 battle.card.CurrentMeleeAttack/CurrentRangeAttack；
                                            复刻 board[].attack/ranged_attack = ProjectMeleeAttack 投影）
      attack_melee_base / attack_ranged_base = 原版 state.units_*.atk_melee/atk_ranged（读的是 currentBase*，
                                            仅供对照，不作有效攻依据；复刻侧 unavailable）
  · 词条：原版 DefinedTrait 整数 → 枚举名（大小写规范化，与复刻 keywords 键同名）；值 = 层数
      （原版取 battle.traitval.withModifiers，缺失退回 value；复刻取 keywords 字典的 int 值）。
"""
import argparse
import hashlib
import io
import json
import os
import re
import sys
import time

SCHEMA = "wf-canonical-battle/1"
UNAVAIL = "unavailable"

# DefinedTrait 枚举（来源 d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs，134 个名字=值）
TRAIT_ID_TO_NAME = {
    0: "none", 5: "ephemeral", 10: "rally", 20: "sneakAttack", 40: "fast", 70: "stealth", 80: "shield",
    100: "stun", 110: "syphon", 120: "backlash", 130: "jam", 140: "ward", 145: "wardWb", 150: "cantAttack",
    160: "tainted", 180: "unstoppable", 190: "coward", 200: "poisoned", 220: "bloodThirst", 230: "dropPod",
    240: "dodge", 250: "unstunnable", 260: "slay", 280: "rage", 300: "doubleRage", 310: "invulnerable",
    320: "corrupt", 330: "markOfChaos", 340: "giantKiller", 350: "blast", 360: "berzerk", 370: "maintenance",
    380: "poisonous", 390: "flying", 400: "activeAbility", 405: "psychicAbility", 407: "plasmaAbility",
    410: "passiveAbility", 420: "whileInPlayAbility", 430: "survivor", 440: "survivorSpent",
    450: "relentless", 455: "transient", 460: "flank", 470: "sacrifice", 480: "vulnerable", 490: "reload",
    500: "notCollectable", 510: "secret", 520: "terror", 530: "trap", 540: "secretOrder",
    550: "secretIdentity", 570: "fear", 580: "meltdown", 590: "massive", 600: "resistant", 610: "pack",
    620: "psyker", 625: "reactor", 630: "firstStrike", 640: "precognition", 650: "swarm",
    660: "psychicPower", 665: "plasmaPower", 670: "sentinel", 680: "frenzied", 700: "spikes", 710: "horns",
    720: "daemonhost", 730: "summonRift", 750: "quest", 755: "questCompleted", 760: "requiem",
    770: "landing", 780: "mutation", 790: "chaosOnly", 820: "chooseOne", 840: "resolution", 845: "talent",
    850: "bastion", 860: "mission", 880: "nonCombatant", 900: "piercing", 910: "tide", 920: "mob",
    930: "concussive", 940: "large", 950: "mekaniak", 960: "support", 970: "pindown", 975: "blind",
    980: "vanguard", 985: "camouflage", 990: "sniper", 1000: "codex", 1010: "unstable", 1020: "armour",
    1030: "regeneration", 1040: "artifice", 1050: "remnant", 1060: "markOfKhorne", 1070: "markOfNurgle",
    1080: "markOfSlaanesh", 1090: "markOfTzeentch", 1100: "daemonicAllegiance", 1110: "strike",
    1130: "combo", 1120: "shuriken", 1140: "waystone", 1150: "synapse", 1160: "longrange",
    1170: "markerlight", 1180: "companion", 1185: "pray", 1190: "notDestroyRemnant", 1200: "ambush",
    1210: "uprising", 1220: "duty", 1225: "regiment", 1230: "teleport", 1235: "agenda", 1240: "stomp",
    1245: "stimulation", 1250: "ecstasy", 1255: "cruelty", 1260: "huntMark", 1265: "ferocity",
    1270: "dontReturnFerocity", 1275: "oath", 1276: "oathInAllTurns", 1277: "oathDouble",
    1278: "oathTripleActivation", 1280: "sentry",
}
_NAME_BY_LOWER = {}
for _i, _n in TRAIT_ID_TO_NAME.items():
    _NAME_BY_LOWER.setdefault(_n.lower(), _n)
_NAME_BY_LOWER.setdefault("firststrike", "firstStrike")

GAP_ORACLE = [
    "board.unit.slot", "board.unit.position", "board.unit.exhausted", "board.unit.remnant",
    "board.unit.last_attack_type", "board.unit.duty_used", "board.unit.prayed", "board.unit.leaving_remnant",
    "board.unit.face_down", "players.own.hand.printed_cost", "players.own.hand.cost_delta",
    "players.own.deck.ids_order", "players.foe.hand", "players.foe.deck.ids_multiset",
    "players.foe.cemetery", "players.foe.resources.faith", "players.foe.resources.spirit_stones",
    "players.foe.resources.quest_points", "players.foe.resources.quest_milestone",
    "players.foe.warlord.attack_melee_base", "players.foe.warlord.attack_ranged_base",
    "attack.valid_target(raw grid not sampled)", "rng.seed", "rng.cursor_roll_count",
    "effect.expiry_time(only inferred by end-turn polling; use end_turn_wait)",
]
GAP_REPLICA = [
    "flow.stage", "flow.ui_state", "board.unit.attack_melee_base", "board.unit.attack_ranged_base",
    "board.unit.position(oracle side unavailable; replica slot is trace-only)",
    "players.own.hand.effective_cost(no verified projection; only printed_cost+cost_delta)",
    "players.own.deck.ids_multiset", "actions.legal", "targets.available", "attack.valid_target",
    "rng.seed(recorded in battle_begin only, not controllable)", "rng.cursor_roll_count",
    "effect.expiry_time",
]


# ───────────────────────────── 小工具 ─────────────────────────────

def norm_trait_name(name):
    if name is None:
        return None
    s = str(name).strip()
    if not s:
        return s
    return _NAME_BY_LOWER.get(s.lower(), s)


def _int(v):
    """int or None（bool 不算 int；'True' 不算；-9999 等探针哨兵不算）。"""
    if isinstance(v, bool) or v is None:
        return None
    if isinstance(v, int):
        return None if v <= -9000 else v
    if isinstance(v, float):
        return None if v <= -9000 else int(v)
    if isinstance(v, str):
        s = v.strip()
        m = re.match(r"^-?\d+$", s)
        if not m:
            return None
        n = int(s)
        return None if n <= -9000 else n
    return None


def _int_or_u(v):
    n = _int(v)
    return UNAVAIL if n is None else n


def _bool(v):
    if isinstance(v, bool):
        return v
    if isinstance(v, str):
        s = v.strip().lower()
        if s in ("true", "1", "yes"):
            return True
        if s in ("false", "0", "no"):
            return False
    if isinstance(v, int):
        return bool(v)
    return None


def _bool_or_u(v):
    b = _bool(v)
    return UNAVAIL if b is None else b


_ATTACK_TYPE_NAMES = {"none": 0, "melee": 1, "ranged": 2, "spell": 3, "active": 4, "": None}


def _attack_type(v):
    if v is None or v == "":
        return UNAVAIL
    if isinstance(v, bool):
        return UNAVAIL
    if isinstance(v, int):
        return v if 0 <= v <= 4 else UNAVAIL
    s = str(v).strip()
    if re.match(r"^\d+$", s):
        n = int(s)
        return n if 0 <= n <= 4 else UNAVAIL
    return _ATTACK_TYPE_NAMES.get(s.lower(), UNAVAIL)


def _sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        while True:
            b = f.read(1 << 20)
            if not b:
                break
            h.update(b)
    return h.hexdigest()


def _write_json(path, obj):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=1, sort_keys=False)
        f.write("\n")


# ───────────────────────────── 原版 oracle → canonical ─────────────────────────────

def _oracle_keywords(trait_reply, tv_map):
    """trait_dump/currentTraits + traitval → {name: layers|unavailable}；dump 不可用返回 'unavailable'。"""
    if not isinstance(trait_reply, dict) or not trait_reply.get("ok"):
        return UNAVAIL
    cur = trait_reply.get("currentTraits")
    if not isinstance(cur, list):
        return UNAVAIL
    out = {}
    for t in cur:
        if not isinstance(t, dict):
            continue
        tid = _int(t.get("trait"))
        if tid is None:
            continue
        name = TRAIT_ID_TO_NAME.get(tid) or ("trait_%d" % tid)
        tv = (tv_map or {}).get(name)
        layers = UNAVAIL
        if isinstance(tv, dict) and tv.get("ok"):
            wm = tv.get("withModifiers")
            vl = tv.get("value")
            if _int(wm) is not None:
                layers = _int(wm)
            elif _int(vl) is not None:
                layers = _int(vl)
        out[name] = layers
    return dict(sorted(out.items()))


def _parse_info_traits(info):
    """battle.card.traits 形如 ['stun=false','cantAttack=false',...] → dict name→bool。"""
    out = {}
    for s in (info or {}).get("traits") or []:
        if isinstance(s, str) and "=" in s:
            k, v = s.split("=", 1)
            b = _bool(v)
            if b is not None:
                out[k.strip()] = b
    return out


def _oracle_unit(uid, raw_hint, info, trait_reply, tv_map, hp_hint=None, base_atk=None):
    info = info if isinstance(info, dict) and info.get("ok") else {}
    itraits = _parse_info_traits(info)
    raw = raw_hint or info.get("uniqueId")
    if not raw and isinstance(trait_reply, dict):
        raw = trait_reply.get("rawId")
    hp = hp_hint if hp_hint is not None else _int(info.get("currentHealth"))
    mh = _int(info.get("currentMaxHealth"))
    ar = _int(info.get("currentArmourValue"))
    a_m = _int(info.get("CurrentMeleeAttack"))
    a_r = _int(info.get("CurrentRangeAttack"))
    bm, br = None, None
    if isinstance(base_atk, (list, tuple)) and len(base_atk) == 2:
        bm, br = _int(base_atk[0]), _int(base_atk[1])
    ca = itraits.get("cantAttack")
    u = {
        "instance": _int(uid),
        "raw": raw if raw else UNAVAIL,
        "name": info.get("cardName") or UNAVAIL,
        "hp": hp if hp is not None else UNAVAIL,
        "max_hp": mh if mh is not None else UNAVAIL,
        "armour": ar if ar is not None else UNAVAIL,
        "attack_melee": a_m if a_m is not None else UNAVAIL,
        "attack_ranged": a_r if a_r is not None else UNAVAIL,
        "attack_melee_base": bm if bm is not None else UNAVAIL,
        "attack_ranged_base": br if br is not None else UNAVAIL,
        "keywords": _oracle_keywords(trait_reply, tv_map),
        "remnant": UNAVAIL,
        "exhausted": UNAVAIL,
        "summon_sickness": _bool_or_u(info.get("displaySummonSickness")) if "displaySummonSickness" in info else UNAVAIL,
        "cannot_attack": (UNAVAIL if ca is None else ca),
        "attacks_this_turn": _int_or_u(info.get("attacksThisTurn")) if "attacksThisTurn" in info else UNAVAIL,
        "used_active": _bool_or_u(info.get("usedActiveAbility")) if "usedActiveAbility" in info else UNAVAIL,
        "duty_used": UNAVAIL,
        "prayed": UNAVAIL,
        "current_attack_type": _attack_type(info.get("currentAttackType")) if "currentAttackType" in info else UNAVAIL,
        "last_attack_type": UNAVAIL,
        "slot": UNAVAIL,
        "position": UNAVAIL,
        "alive": True,   # 原版由「仍列在 Get*MinionsAndRemnantInPlay」推得
        "leaving_remnant": UNAVAIL,
        "face_down": UNAVAIL,
    }
    return u


def canonical_from_oracle_raw(raw, meta=None):
    """wf_oracle_run.py 的 snapshots/<label>.raw.json → canonical dict。"""
    br = (raw or {}).get("bridge") or {}
    st = br.get("state")
    if not isinstance(st, dict) or not st.get("ok"):
        raise ValueError("raw snapshot has no ok battle.state: %r" % (str(st)[:200],))
    cards = br.get("cards") or {}
    traits = br.get("traits") or {}
    traitvals = br.get("traitvals") or {}

    def info_of(uid):
        return cards.get(str(uid)) or {}

    def td_of(uid):
        return traits.get(str(uid)) or {}

    def tv_of(uid):
        return traitvals.get(str(uid)) or {}

    res = br.get("result") or {}
    is_over, outcome = False, "ongoing"
    if res.get("ok") is True:
        w = _int(res.get("winner"))
        is_over = True
        outcome = {10: "own_win", 20: "foe_win", 30: "draw"}.get(w, "unknown")

    stage = _int(st.get("stage"))
    ui = _int(st.get("ui_state"))
    flow = {
        "turn": _int_or_u(st.get("turn")),
        "active_side": ("own" if st.get("player_turn") is True else ("foe" if st.get("player_turn") is False else "unknown")),
        "is_over": is_over,
        "outcome": outcome,
        "stage": stage if stage is not None else UNAVAIL,
        "ui_state": ui if ui is not None else UNAVAIL,
        "mulligan_open": bool(stage == 40 or ui == 11),
    }

    # ── 双方督军
    uid_own = _int(st.get("hero_player"))
    uid_foe = _int(st.get("hero_enemy"))
    wl_own = _oracle_unit(uid_own, None, info_of(uid_own), td_of(uid_own), tv_of(uid_own),
                          hp_hint=_int(st.get("hero_hp_player")), base_atk=None)
    wl_foe = _oracle_unit(uid_foe, None, info_of(uid_foe), td_of(uid_foe), tv_of(uid_foe),
                          hp_hint=_int(st.get("hero_hp_enemy")), base_atk=None)

    # ── 资源
    env = br.get("env_state") or {}
    es = env.get("state") if isinstance(env, dict) and env.get("ok") else None
    foe_mana_t, foe_mana_u = None, None
    if isinstance(es, dict) and isinstance(es.get("enemy"), dict):
        foe_mana_t = _int(es["enemy"].get("totalMana"))
        foe_mana_u = _int(es["enemy"].get("unusedMana"))
    res_own = {
        "mana_total": _int_or_u(st.get("mana_total")),
        "mana_unused": _int_or_u(st.get("mana_unused")),
        "faith": _int_or_u(st.get("faith")) if "faith" in st else UNAVAIL,
        "spirit_stones": _int_or_u(st.get("spirit")) if "spirit" in st else UNAVAIL,
        "quest_points": UNAVAIL,
        "quest_milestone": UNAVAIL,
    }
    res_foe = {
        "mana_total": foe_mana_t if foe_mana_t is not None else UNAVAIL,
        "mana_unused": foe_mana_u if foe_mana_u is not None else UNAVAIL,
        "faith": UNAVAIL,
        "spirit_stones": UNAVAIL,
        "quest_points": UNAVAIL,
        "quest_milestone": UNAVAIL,
    }

    # ── 手牌（仅我方）
    hand_cards = []
    for h in st.get("hand") or []:
        if not isinstance(h, dict):
            continue
        hand_cards.append({
            "instance": _int(h.get("id")),
            "raw": h.get("raw_id") or h.get("name") or UNAVAIL,
            "cost": _int_or_u(h.get("cost")),          # 原版 state.hand[].cost = CurrentCost（有效费用）
            "printed_cost": UNAVAIL,
            "cost_delta": UNAVAIL,
        })
    hand_cards.sort(key=lambda c: (str(c["raw"]), (c["cost"] if isinstance(c["cost"], int) else -999), c["instance"] or 0))
    hand_own = {"count": len(hand_cards), "cards": hand_cards}
    hand_foe = {"count": UNAVAIL, "cards": UNAVAIL}

    # ── 牌库 / 墓地（我方）
    lst = br.get("lists") or {}
    if isinstance(lst, dict) and lst.get("ok"):
        deck_ids = sorted([str(x) for x in (lst.get("deck") or [])])
        cem_ids = sorted([str(x) for x in (lst.get("cemetery") or [])])
        deck_own = {"count": len(deck_ids), "ids_multiset": deck_ids}
        cem_own = {"count": len(cem_ids), "ids_multiset": cem_ids}
    else:
        deck_own = {"count": UNAVAIL, "ids_multiset": UNAVAIL}
        cem_own = {"count": UNAVAIL, "ids_multiset": UNAVAIL}
    deck_foe = {"count": UNAVAIL, "ids_multiset": UNAVAIL}
    cem_foe = {"count": UNAVAIL, "ids_multiset": UNAVAIL}

    players = {
        "own": {"warlord": wl_own, "resources": res_own, "hand": hand_own, "deck": deck_own, "cemetery": cem_own},
        "foe": {"warlord": wl_foe, "resources": res_foe, "hand": hand_foe, "deck": deck_foe, "cemetery": cem_foe},
    }

    # ── 在场单位
    def board_side(key):
        out = []
        for u in st.get(key) or []:
            if not isinstance(u, dict):
                continue
            uid = _int(u.get("id"))
            out.append(_oracle_unit(uid, u.get("raw_id") or u.get("name"), info_of(uid), td_of(uid), tv_of(uid),
                                    hp_hint=_int(u.get("hp")), base_atk=(u.get("atk_melee"), u.get("atk_ranged"))))
        out.sort(key=lambda x: (str(x["raw"]), str(x["hp"]), str(x["attack_melee"]), x["instance"] or 0))
        return out

    board = {"own": board_side("units_player"), "foe": board_side("units_enemy")}

    # ── 合法动作表（实例号→raw 归一；target_id==0 且 target_name 空 = 无目标哨兵）
    inst2raw = {}
    for h in st.get("hand") or []:
        if isinstance(h, dict) and _int(h.get("id")) is not None:
            inst2raw[_int(h.get("id"))] = h.get("raw_id")
    for key in ("units_player", "units_enemy"):
        for u in st.get(key) or []:
            if isinstance(u, dict) and _int(u.get("id")) is not None:
                inst2raw[_int(u.get("id"))] = u.get("raw_id")
    if uid_own is not None and wl_own["raw"] != UNAVAIL:
        inst2raw[uid_own] = wl_own["raw"]
    if uid_foe is not None and wl_foe["raw"] != UNAVAIL:
        inst2raw[uid_foe] = wl_foe["raw"]
    legal = []
    for a in st.get("actions") or []:
        if not isinstance(a, dict):
            continue
        tid = _int(a.get("target_id"))
        tname = a.get("target_name")
        tr = None
        if tid is not None and not (tid == 0 and not tname):
            tr = inst2raw.get(tid, "instance:%d" % tid)
        aid = _int(a.get("acting_id"))
        legal.append({
            "type": _int_or_u(a.get("type")),
            "type_name": a.get("type_name") or UNAVAIL,
            "acting_raw": inst2raw.get(aid, "instance:%s" % aid) if aid is not None else UNAVAIL,
            "target_raw": tr,
            "mana_cost": _int_or_u(a.get("mana_cost")),
        })
    legal.sort(key=lambda x: (str(x["type_name"]), str(x["acting_raw"]), str(x["target_raw"]), str(x["mana_cost"])))
    actions = {"legal": legal, "count": len(legal), "available": True}

    # ── 卡面「可用目标」battle.avail（只读派生）
    avail_rep = br.get("avail") or {}
    tlist = []
    for h in st.get("hand") or []:
        if not isinstance(h, dict):
            continue
        av = avail_rep.get(str(h.get("id")))
        if isinstance(av, dict) and av.get("ok"):
            cnt = _int(av.get("count"))
            tg = av.get("targets")
            tlist.append({"hand_raw": h.get("raw_id") or UNAVAIL, "should": av.get("should"), "count": cnt if cnt is not None else UNAVAIL,
                          "targets": sorted([str(x) for x in tg]) if isinstance(tg, list) else UNAVAIL})
        else:
            tlist.append({"hand_raw": h.get("raw_id") or UNAVAIL, "should": UNAVAIL, "count": UNAVAIL, "targets": UNAVAIL})
    tlist.sort(key=lambda x: str(x["hand_raw"]))
    targets = {"available": tlist}

    # ── 选择窗
    choosing = bool(st.get("choosing"))
    cands = []
    if choosing:
        for c in st.get("choices") or []:
            if isinstance(c, dict):
                cands.append(str(c.get("id")))
        cands.sort()
    choice = {"open": choosing, "candidates": cands}

    src = {"kind": "oracle", "probe": "EnvOracleProbe + AgentBridge(127.0.0.1)", "label": raw.get("label")}
    if meta:
        src.update(meta)
    return {
        "schema": SCHEMA,
        "checkpoint": (meta or {}).get("checkpoint") or raw.get("label") or UNAVAIL,
        "source": src,
        "flow": flow,
        "players": players,
        "board": board,
        "actions": actions,
        "targets": targets,
        "choice": choice,
        "clock": {"expiry": UNAVAIL},
        "gap_fields": GAP_ORACLE,
    }


# ───────────────────────────── 复刻 wf-battle-trace/1 → canonical ─────────────────────────────

def _replica_keywords(kw):
    if not isinstance(kw, dict):
        return UNAVAIL
    out = {}
    for k, v in kw.items():
        out[norm_trait_name(k)] = _int(v) if _int(v) is not None else UNAVAIL
    return dict(sorted(out.items()))


def _replica_unit(u, is_warlord=False):
    u = u or {}
    d = {
        "instance": _int(u.get("instance")),
        "raw": u.get("card") or UNAVAIL,
        "name": u.get("name") or UNAVAIL,
        "hp": _int_or_u(u.get("health")),
        "max_hp": _int_or_u(u.get("max_health")),
        "armour": _int_or_u(u.get("armor")),
        # 复刻 UnitState.Attack/RangedAttack = ProjectMeleeAttack/ProjectRangeAttack（当前有效值投影）
        "attack_melee": _int_or_u(u.get("attack")),
        "attack_ranged": _int_or_u(u.get("ranged_attack")),
        "attack_melee_base": UNAVAIL,
        "attack_ranged_base": UNAVAIL,
        "keywords": _replica_keywords(u.get("keywords")),
        "remnant": _bool_or_u(u.get("remnant")) if "remnant" in u else UNAVAIL,
        "exhausted": _bool_or_u(u.get("exhausted")) if "exhausted" in u else UNAVAIL,
        "summon_sickness": _bool_or_u(u.get("summon_sickness")) if "summon_sickness" in u else UNAVAIL,
        "cannot_attack": _bool_or_u(u.get("cannot_attack")) if "cannot_attack" in u else UNAVAIL,
        "attacks_this_turn": _int_or_u(u.get("attacks_this_turn")) if "attacks_this_turn" in u else UNAVAIL,
        "used_active": _bool_or_u(u.get("used_active")) if "used_active" in u else UNAVAIL,
        "duty_used": _bool_or_u(u.get("duty_used")) if "duty_used" in u else UNAVAIL,
        "prayed": _bool_or_u(u.get("prayed")) if "prayed" in u else UNAVAIL,
        "current_attack_type": _attack_type(u.get("current_attack_type")) if "current_attack_type" in u else UNAVAIL,
        "last_attack_type": _attack_type(u.get("last_attack_type")) if "last_attack_type" in u else UNAVAIL,
        "slot": UNAVAIL if is_warlord else _int_or_u(u.get("slot")),
        "position": UNAVAIL,
        "alive": _bool_or_u(u.get("alive")) if "alive" in u else UNAVAIL,
        "leaving_remnant": _bool_or_u(u.get("leaving_remnant")) if "leaving_remnant" in u else UNAVAIL,
        "face_down": _bool_or_u(u.get("face_down")) if "face_down" in u else UNAVAIL,
    }
    return d


def _replica_hand(p):
    cards = []
    for c in (p or {}).get("hand") or []:
        if not isinstance(c, dict):
            continue
        pc = _int(c.get("card_cost"))
        delta = _int(c.get("cost_delta"))
        cards.append({
            "instance": _int(c.get("instance")),
            "raw": c.get("card") or UNAVAIL,
            "cost": UNAVAIL,                      # 复刻 trace 无已校准的有效费用投影 → GAP（不拿印刷费冒充）
            "printed_cost": pc if pc is not None else UNAVAIL,
            "cost_delta": delta if delta is not None else UNAVAIL,
            "cost_hint": (pc + delta) if (pc is not None and delta is not None) else UNAVAIL,
        })
    cards.sort(key=lambda c: (str(c["raw"]), str(c["cost_hint"]), c["instance"] or 0))
    return {"count": len(cards), "cards": cards}


def _replica_outcome(state, my_seat):
    if not state.get("is_over"):
        return "ongoing"
    w = _int(state.get("winner"))
    if w == 3:
        return "draw"
    if w == 1:
        return "own_win" if my_seat == 0 else "foe_win"
    if w == 2:
        return "own_win" if my_seat == 1 else "foe_win"
    return "unknown"


def canonical_from_replica_state(state, meta=None):
    if not isinstance(state, dict) or state.get("kind") != "state":
        raise ValueError("not a replica trace state record")
    if state.get("schema") and state.get("schema") != "wf-battle-trace/1":
        raise ValueError("unsupported replica schema: %s" % state.get("schema"))
    flags = state.get("flags") or {}
    my_seat = _int(flags.get("my_seat"))
    if my_seat is None:
        my_seat = 0
    plist = state.get("players") or []
    byseat = {}
    for p in plist:
        if isinstance(p, dict):
            byseat[_int(p.get("seat"))] = p
    own = byseat.get(my_seat) or {}
    foe = byseat.get(1 - my_seat) or {}

    def side(p):
        return {
            "warlord": _replica_unit(p.get("warlord"), is_warlord=True),
            "resources": {
                "mana_total": _int_or_u(p.get("max_energy")),
                "mana_unused": _int_or_u(p.get("energy")),
                "faith": _int_or_u(p.get("faith")),
                "spirit_stones": _int_or_u(p.get("spirit_stones")),
                "quest_points": _int_or_u(p.get("quest_points")),
                "quest_milestone": _int_or_u(p.get("quest_milestone")),
            },
            "hand": _replica_hand(p),
            "deck": {"count": _int_or_u(p.get("deck_count")), "ids_multiset": UNAVAIL},
            "cemetery": {"count": _int_or_u(p.get("cemetery_count")),
                         "ids_multiset": sorted([str(x) for x in (p.get("cemetery_ids") or [])])},
        }

    def board_of(p):
        w = p.get("warlord") or {}
        wi = _int(w.get("instance"))
        out = []
        for u in p.get("board") or []:
            if not isinstance(u, dict):
                continue
            if u.get("warlord") is True or (_int(u.get("instance")) == wi and wi is not None):
                continue
            out.append(_replica_unit(u))
        out.sort(key=lambda x: (str(x["raw"]), str(x["hp"]), str(x["attack_melee"]), x["instance"] or 0))
        return out

    active = _int(state.get("active"))
    flow = {
        "turn": _int_or_u(state.get("turn")),
        "active_side": ("own" if active == my_seat else ("foe" if active in (0, 1) else "unknown")),
        "is_over": bool(state.get("is_over")),
        "outcome": _replica_outcome(state, my_seat),
        "stage": UNAVAIL,
        "ui_state": UNAVAIL,
        "mulligan_open": bool(state.get("mulligan_open")),
    }
    pend = state.get("pending") or {}
    win = state.get("windows") or {}
    open_ = bool(win.get("choose_open")) or (_int(pend.get("choose_sites")) or 0) > 0
    cands = []
    if open_:
        raw = pend.get("choice_card_ids") or []
        if isinstance(raw, list):
            cands = sorted([str(x) for x in raw])
    choice = {"open": open_, "candidates": cands}

    src = {
        "kind": "replica", "probe": "BattleRuntimeProbe wf-battle-trace/1",
        "battle_id": state.get("battle_id"), "seq": state.get("seq"), "reason": state.get("reason"),
        "frame": state.get("frame"), "t_ms": state.get("t_ms"), "my_seat": my_seat,
        "forfeited_by": state.get("forfeited_by"),
    }
    if meta:
        src.update(meta)
    return {
        "schema": SCHEMA,
        "checkpoint": (meta or {}).get("checkpoint") or "trace.seq=%s" % state.get("seq"),
        "source": src,
        "flow": flow,
        "players": {"own": side(own), "foe": side(foe)},
        "board": {"own": board_of(own), "foe": board_of(foe)},
        "actions": {"legal": UNAVAIL, "count": UNAVAIL, "available": False},
        "targets": {"available": UNAVAIL},
        "choice": choice,
        "clock": {"expiry": UNAVAIL},
        "gap_fields": GAP_REPLICA,
    }


def canonical_from_replica_trace(path, at="end", battle_id=None, meta=None):
    want_seq = None
    if at not in ("end", "first"):
        m = re.match(r"^(?:seq:|at_or_after_seq:)(\d+)$", at)
        if not m:
            raise ValueError("--at expects end|first|seq:N|at_or_after_seq:N")
        want_seq = int(m.group(1))
        at_after = at.startswith("at_or_after_seq:")
    chosen = None
    with open(path, "r", encoding="utf-8", errors="replace") as f:
        for line in f:
            if ('"kind": "state"' not in line[:80]) and ('"kind":"state"' not in line[:80]):
                continue
            try:
                o = json.loads(line)
            except Exception:
                continue
            if o.get("kind") != "state":
                continue
            if battle_id is not None and o.get("battle_id") != battle_id:
                continue
            if at == "end":
                chosen = o
            elif at == "first":
                if chosen is None:
                    chosen = o
            elif at_after:
                if (_int(o.get("seq")) or -1) >= want_seq:
                    chosen = o
                    break
            else:
                if _int(o.get("seq")) == want_seq:
                    chosen = o
    if chosen is None:
        raise ValueError("no matching state record in %s (at=%s)" % (path, at))
    return canonical_from_replica_state(chosen, meta=meta)


# ───────────────────────────── s481 旧结果（简化 brief）→ canonical ─────────────────────────────

def _s481_keywords(td, units_by_id, hero_targets):
    """td = step['traits']: {'enemyHero(0)': {...}, 'units':[{id,rawId,currentTraits:[{trait,value,...}]}]}
    部分轮询步骤只有 icons（['Atlas_trait_icon_blind',...]）无 currentTraits → 只归一存在性（层数 unavailable）。"""
    if not isinstance(td, dict):
        return

    def kw_of(obj):
        if isinstance(obj.get("currentTraits"), list):
            return dict(sorted({TRAIT_ID_TO_NAME.get(_int(t.get("trait")) or -1, "trait_%s" % t.get("trait")): UNAVAIL
                                for t in obj["currentTraits"] if isinstance(t, dict)}.items()))
        if isinstance(obj.get("icons"), list):
            out = {}
            for ic in obj["icons"]:
                if not isinstance(ic, str):
                    continue
                nm = ic
                if nm.startswith("Atlas_trait_icon_"):
                    nm = nm[len("Atlas_trait_icon_"):]
                out[norm_trait_name(nm)] = UNAVAIL
            return dict(sorted(out.items()))
        return None

    hero = td.get("enemyHero(0)")
    if isinstance(hero, dict):
        k = kw_of(hero)
        if k is not None:
            for tgt in hero_targets:
                if isinstance(tgt, dict):
                    tgt["keywords"] = dict(k)
    for tu in td.get("units") or []:
        if not isinstance(tu, dict):
            continue
        u = units_by_id.get(_int(tu.get("id")))
        if u is None:
            continue
        k = kw_of(tu)
        if k is not None:
            u["keywords"] = dict(k)


def canonical_from_s481(rec, at="end", meta=None):
    """s481 oracle/results/<tag>.json（oracle.brief 简化读数）→ 降级 canonical（只用于离线回归，不是新证据）。"""
    steps = (rec or {}).get("steps") or []
    if not steps:
        raise ValueError("s481 record has no steps")
    idx = None
    if at == "end":
        idx = len(steps) - 1
    elif at == "first":
        idx = 0
    elif re.match(r"^\d+$", str(at)):
        idx = int(at)
        if idx < 0:
            idx = len(steps) + idx
    else:
        for i, s in enumerate(steps):
            if s.get("label") == at:
                idx = i
                break
    if idx is None or idx < 0 or idx >= len(steps):
        raise ValueError("s481 label/index not found: %s (labels=%s)" % (at, [s.get("label") for s in steps]))
    step = steps[idx]
    b = step.get("state") or {}
    if not isinstance(b, dict):
        raise ValueError("step %s has non-dict state" % step.get("label"))

    def unit_from_brief(row):
        uid = row[0] if len(row) > 0 else None
        raw = row[1] if len(row) > 1 else None
        hp = _int(row[2]) if len(row) > 2 else None
        atk = _int(row[3]) if len(row) > 3 else None
        return {
            "instance": _int(uid), "raw": raw or UNAVAIL, "name": UNAVAIL,
            "hp": hp if hp is not None else UNAVAIL, "max_hp": UNAVAIL, "armour": UNAVAIL,
            "attack_melee": UNAVAIL, "attack_ranged": UNAVAIL,
            "attack_melee_base": atk if atk is not None else UNAVAIL, "attack_ranged_base": UNAVAIL,
            "keywords": UNAVAIL, "remnant": UNAVAIL, "exhausted": UNAVAIL, "summon_sickness": UNAVAIL,
            "cannot_attack": UNAVAIL, "attacks_this_turn": UNAVAIL, "used_active": UNAVAIL, "duty_used": UNAVAIL,
            "prayed": UNAVAIL, "current_attack_type": UNAVAIL, "last_attack_type": UNAVAIL, "slot": UNAVAIL,
            "position": UNAVAIL, "alive": True, "leaving_remnant": UNAVAIL, "face_down": UNAVAIL,
        }

    up = [unit_from_brief(r) for r in (b.get("UP") or [])]
    ue = [unit_from_brief(r) for r in (b.get("UE") or [])]
    hhp = b.get("hhp") or [None, None]
    mana = b.get("mana") or [None, None]

    def wl(hp):
        n = _int(hp)
        return {
            "instance": None, "raw": UNAVAIL, "name": UNAVAIL, "hp": n if n is not None else UNAVAIL,
            "max_hp": UNAVAIL, "armour": UNAVAIL, "attack_melee": UNAVAIL, "attack_ranged": UNAVAIL,
            "attack_melee_base": UNAVAIL, "attack_ranged_base": UNAVAIL, "keywords": UNAVAIL, "remnant": UNAVAIL,
            "exhausted": UNAVAIL, "summon_sickness": UNAVAIL, "cannot_attack": UNAVAIL, "attacks_this_turn": UNAVAIL,
            "used_active": UNAVAIL, "duty_used": UNAVAIL, "prayed": UNAVAIL, "current_attack_type": UNAVAIL,
            "last_attack_type": UNAVAIL, "slot": UNAVAIL, "position": UNAVAIL, "alive": UNAVAIL,
            "leaving_remnant": UNAVAIL, "face_down": UNAVAIL,
        }

    wl_own, wl_foe = wl(hhp[0] if len(hhp) > 0 else None), wl(hhp[1] if len(hhp) > 1 else None)

    def unit_from_brief_hand(row):
        uid = row[0] if len(row) > 0 else None
        raw = row[1] if len(row) > 1 else None
        c = _int(row[2]) if len(row) > 2 else None
        return {"instance": _int(uid), "raw": raw or UNAVAIL, "cost": c if c is not None else UNAVAIL,
                "printed_cost": UNAVAIL, "cost_delta": UNAVAIL}

    hand_cards = sorted([unit_from_brief_hand(r) for r in (b.get("hand") or [])],
                        key=lambda c: (str(c["raw"]), str(c["cost"]), c["instance"] or 0))

    # optional GOF31-style partial trait dump
    td = step.get("traits")
    if isinstance(td, dict):
        _s481_keywords(td, {u["instance"]: u for u in ue}, [wl_foe])

    pturn = b.get("pturn")
    stage = _int(b.get("stage"))
    flow = {
        "turn": _int_or_u(b.get("turn")),
        "active_side": ("own" if pturn is True else ("foe" if pturn is False else "unknown")),
        "is_over": False, "outcome": "ongoing",
        "stage": stage if stage is not None else UNAVAIL, "ui_state": UNAVAIL,
        "mulligan_open": bool(stage == 40),
    }
    res_own = {"mana_total": _int_or_u(mana[1] if len(mana) > 1 else None),
               "mana_unused": _int_or_u(mana[0] if len(mana) > 0 else None),
               "faith": UNAVAIL, "spirit_stones": UNAVAIL, "quest_points": UNAVAIL, "quest_milestone": UNAVAIL}
    res_foe = {"mana_total": UNAVAIL, "mana_unused": UNAVAIL, "faith": UNAVAIL, "spirit_stones": UNAVAIL,
               "quest_points": UNAVAIL, "quest_milestone": UNAVAIL}
    players = {
        "own": {"warlord": wl_own, "resources": res_own,
                "hand": {"count": len(hand_cards), "cards": hand_cards},
                "deck": {"count": _int_or_u(b.get("deck_n")), "ids_multiset": UNAVAIL},
                "cemetery": {"count": _int_or_u(b.get("cem")), "ids_multiset": UNAVAIL}},
        "foe": {"warlord": wl_foe, "resources": res_foe,
                "hand": {"count": UNAVAIL, "cards": UNAVAIL},
                "deck": {"count": UNAVAIL, "ids_multiset": UNAVAIL},
                "cemetery": {"count": UNAVAIL, "ids_multiset": UNAVAIL}},
    }
    up.sort(key=lambda x: (str(x["raw"]), str(x["hp"]), x["instance"] or 0))
    ue.sort(key=lambda x: (str(x["raw"]), str(x["hp"]), x["instance"] or 0))
    src = {"kind": "s481_brief", "probe": "s481 pythons oracle.brief(state) — 简化历史读数，只用于离线回归",
           "result_tag": (rec or {}).get("tag"), "step_label": step.get("label"), "step_index": idx}
    if meta:
        src.update(meta)
    return {
        "schema": SCHEMA, "checkpoint": (meta or {}).get("checkpoint") or ("%s@%s" % ((rec or {}).get("tag"), step.get("label"))),
        "source": src, "flow": flow, "players": players,
        "board": {"own": up, "foe": ue},
        "actions": {"legal": UNAVAIL, "count": UNAVAIL, "available": False},
        "targets": {"available": UNAVAIL},
        "choice": {"open": UNAVAIL, "candidates": UNAVAIL},
        "clock": {"expiry": UNAVAIL},
        "gap_fields": ["s481 brief 只有 turn/stage/pturn/mana/hhp/UP/UE/hand(+GOF31 部分词条)；其余全部 GAP"],
    }


# ───────────────────────────── CLI ─────────────────────────────

def _main(argv=None):
    ap = argparse.ArgumentParser(description="canonical_snapshot.py — 把原版对拍原始读数 / 复刻 battle_trace 归一成 wf-canonical-battle/1（纯离线）")
    sub = ap.add_subparsers(dest="cmd", required=True)
    o = sub.add_parser("oracle", help="wf_oracle_run 原始快照 raw.json → canonical")
    o.add_argument("--raw", required=True, help="snapshots/<label>.raw.json")
    o.add_argument("--out", default=None, help="写 canonical JSON（缺省只打印）")
    o.add_argument("--checkpoint", default=None)
    r = sub.add_parser("replica", help="复刻 battle_trace.jsonl → canonical")
    r.add_argument("--trace", required=True)
    r.add_argument("--at", default="end", help="end|first|seq:N|at_or_after_seq:N")
    r.add_argument("--battle-id", type=int, default=None)
    r.add_argument("--out", default=None)
    s = sub.add_parser("s481", help="s481 results/<tag>.json（简化 brief）→ 降级 canonical（仅离线回归）")
    s.add_argument("--result", required=True)
    s.add_argument("--at", default="end", help="end|first|step label|index")
    s.add_argument("--out", default=None)
    l = sub.add_parser("list-s481", help="列出 s481 result 的 step labels")
    l.add_argument("--result", required=True)
    a = ap.parse_args(argv)

    if a.cmd == "list-s481":
        rec = json.load(open(a.result, "r", encoding="utf-8"))
        for i, st in enumerate(rec.get("steps") or []):
            print("%2d  %s" % (i, st.get("label")))
        return 0
    if a.cmd == "oracle":
        raw = json.load(open(a.raw, "r", encoding="utf-8"))
        meta = {"checkpoint": a.checkpoint or raw.get("label"), "raw_path": os.path.basename(a.raw)}
        c = canonical_from_oracle_raw(raw, meta)
    elif a.cmd == "replica":
        meta = {"checkpoint": a.at, "trace_sha256": _sha256_file(a.trace)}
        c = canonical_from_replica_trace(a.trace, at=a.at, battle_id=a.battle_id, meta=meta)
    else:
        rec = json.load(open(a.result, "r", encoding="utf-8"))
        c = canonical_from_s481(rec, at=a.at, meta={"result_path": os.path.basename(a.result)})
    if a.out:
        _write_json(a.out, c)
        print("wrote", a.out)
    else:
        print(json.dumps(c, ensure_ascii=False, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(_main())
