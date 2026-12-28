#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""check_hidden_variants_wiring.py — 会话462 隐藏变体「行为级接线」纯数据断言（只读、零写盘、不启动 Unity/游戏）。

覆盖：
  1. 主池未动：cards_engine.json v50 / 1142 行 / md5 469a6870…；官方 1129 / 自设 13 / 官方可见 1005。
  2. hidden_card_variants.json：27 行全 show0/inv10；14 张非占位带 engineRow；结构化字段抽核
     （triggerAbilityIndices 投影==truth.abilities、abilitySummon.ids==truth.summon、66486 含 Vanguard）。
  3. AM76：主池 4 行 abilitySummon.ids → 66486；该 id 在隐藏表 engineRow 存在且 keywords/cardTraits 含 Vanguard。
  4. 六副 *_BOT_FTUE_EASY：数据面 prebuilt_deck_lists.json（Resources 与 数据/游戏数据 同 md5）的 heroId
     ==隐藏 warlord_easy id，且该隐藏行 hp=20 / category=warlord_easy / 有 trigger46→ca100；池内普通督军未被改数值。
  5. 教程映射：tutorial_decks.json —— NecronsTutorial heroId=ef547f…（已切隐藏）；OrksTutorial Makari=GOF2、
     BlackLegionDeckTutorial Unhallowed Gifts=141c5…（隐藏结构行已备但**如实未切**：普通卡文本引擎未替换，防回归）。
  6. 未回归：prebuilt_decks.json / prebuilt_decks_extra.json / 旧四旁表 md5 与接线前一致（若后续会话有意改它们，更新本断言）。
"""
import hashlib
import json
import os
import sys

R = "d:/4/Unity"
RES = R + "/MyGame/Assets/RuleEngine/Resources"
DATA = R + "/数据/游戏数据"
PASS, FAIL = [], []


def check(ok, msg):
    (PASS if ok else FAIL).append(msg)
    print(("PASS " if ok else "FAIL ") + msg)


def md5(p):
    return hashlib.md5(open(p, "rb").read()).hexdigest()


def load(p):
    return json.load(open(p, encoding="utf-8"))


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass

    # ---- 1 主池边界 ----
    eng_p = RES + "/cards_engine.json"
    check(md5(eng_p) == "469a6870c14fb3cbce5c7af7d8dd7298", "主池 cards_engine.json md5 未变（469a6870…）")
    eng = load(eng_p)
    cards = eng["cards"]
    off = [c for c in cards if not c.get("selfDesigned")]
    vis = [c for c in off if c.get("showInCollectionOptions") != 0]
    check(eng.get("version") == 50 and eng.get("count") == 1142 and len(cards) == 1142 and len({c["id"] for c in cards}) == 1142,
          "主池 v50 / count=1142 / id 唯一")
    check(len(off) == 1129 and sum(1 for c in cards if c.get("selfDesigned")) == 13, "官方 1129 + 自设 13 = 1142")
    check(len(vis) == 1005, "官方可见仍 1005")
    by_eng = {c["id"]: c for c in cards}
    for fn, want in (("enchantment_templates.json", "aa62be1e99d12dfb6758293a54e246fb"),
                     ("choice_option_cards.json", "32667043a5c138e7288a461b79f54b92"),
                     ("offensive_env_cards.json", "18ef65a546fb5d31c7b0b0cb778aea9c"),
                     ("tutorial_variants.json", "f7b3878e8b068d1f1775f5ecee3f5fd5"),
                     ("prebuilt_decks.json", "777b8506789a1e31d40d59390093973d"),
                     ("prebuilt_decks_extra.json", "6a3749f29d365ef8fa9b89835fd6d93e")):
        check(md5(os.path.join(RES, fn)) == want, "未回归：%s md5 保持" % fn)

    # ---- 2 新表结构化 ----
    hp = os.path.join(RES, "hidden_card_variants.json")
    h = load(hp)
    rows = h["cards"]
    by_h = {r["id"]: r for r in rows}
    truth = {c["id"]: c for c in load(os.path.join(RES, "cards_truth.json"))["cards"]}
    check(h.get("version") == 2 and h.get("count") == 27 and len(rows) == 27 and len(by_h) == 27, "hidden_card_variants v2 / 27 唯一行")
    check(all(r["showInCollectionOptions"] == 0 and r["inventoryOptions"] == 10 for r in rows), "27/27 show=0 / inv=10")
    check(not (set(by_h) & set(by_eng)), "隐藏表与主池 id 零交集")
    engrows = {r["id"]: r["engineRow"] for r in rows if isinstance(r.get("engineRow"), dict)}
    check(len(engrows) == 14 and sum(1 for r in rows if r["category"] == "empty_offensive_slot" and "engineRow" not in r) == 13,
          "14 张非占位带 engineRow；13 张空槽仅基础壳")
    structured_ok = True
    for uid, er in engrows.items():
        tr = truth[uid]
        want = []
        for a in tr.get("abilities") or []:
            for lg in a.get("logic") or []:
                want.append((a["trigger"], lg.get("chosenAbility")))
        got = [(x["trigger"], x["ca"]) for x in (er.get("triggerAbilityIndices") or [])]
        if sorted(got) != sorted(want):
            structured_ok = False; print("   trigger projection mismatch", uid, got, want)
        if not er.get("abilityTriggers") and want:
            structured_ok = False; print("   empty abilityTriggers", uid)
        for ab, a in enumerate(tr.get("abilities") or []):
            for lg_i, lg in enumerate(a.get("logic") or []):
                want_ids = list(((lg.get("summon") or {}).get("unitsToSummon") or []))
                sm = {(x["ab"], x["lg"]): x.get("ids") or [] for x in (er.get("abilitySummon") or [])}
                if sm.get((ab, lg_i), []) != want_ids:
                    structured_ok = False; print("   summon mismatch", uid, ab, lg_i, sm.get((ab, lg_i)), want_ids)
    check(structured_ok, "14 张 engineRow 的 triggerAbilityIndices/abilityTriggers/abilitySummon 与 cards_truth 投影逐项一致")
    check(all(not r.get("desc") and not r.get("descZh") for r in engrows.values()),
          "14 张 engineRow 的旧文本解析列留空（不把官方 I2 模板/自造文本喂 parser）")
    for uid in ("52520927841c93c4785d2690edb9fb1f", "edb0fd16ad0760e47b4b37737f3e60bd", "b3a0be3e80b938144ba9364714823062",
                "bd6baa4e586791244a25861a52dfab02", "b5eedae31b83f564baba23db311c9112", "cb29b9bcde7995948a3c373401e67e3c",
                "ef547f829b6491f45a8ad371f492278e"):
        er = engrows[uid]
        ti = [(x["trigger"], x["ca"]) for x in er.get("triggerAbilityIndices") or []]
        ok = (46, 100) in ti and any((x.get("ids") or []) for x in er.get("abilitySummon") or []) and by_h[uid]["health"] == (20 if by_h[uid]["category"] == "warlord_easy" else 25)
        check(ok, "%s %s：trigger46→ca100 + 天赋候选非空 + HP=%s" % (uid[:10], er["name"], by_h[uid]["health"]))

    # ---- 3 AM76 → 66486 ----
    am = by_eng["AM76"]
    hits = [x for x in (am.get("abilitySummon") or []) if "66486b3f61682ab42ba2ce0fa921002f" in (x.get("ids") or [])]
    check(len(hits) == 4, "AM76.abilitySummon 有 4 行 ids→66486…（原值未动）")
    vg = engrows.get("66486b3f61682ab42ba2ce0fa921002f")
    check(vg is not None and "Vanguard" in (vg.get("keywords") or []) and "Vanguard" in (vg.get("cardTraits") or [])
          and "Camouflage" in vg["keywords"] and "Duty" in vg["keywords"],
          "AM76 召唤目标 66486… 在隐藏表可解析：keywords/cardTraits 含 Vanguard + Camouflage + Duty（HP3 2/2/2）")
    check(vg and (vg["cost"], vg["attack"], vg["ranged"], vg["health"]) == (2, 2, 2, 3) and vg["expansionPack"] == 60,
          "66486… 基础值 2 费 2/2/3、expansionPack 60 来自 raw 真值")

    # ---- 4 FTUE EASY bot decks ----
    bl_path = os.path.join(RES, "prebuilt_deck_lists.json")
    bl_data = os.path.join(DATA, "prebuilt_deck_lists.json")
    check(md5(bl_path) == md5(bl_data), "prebuilt_deck_lists.json Resources 与 数据/游戏数据 两份一致")
    check(md5(bl_path) == "317b2b381096466191a6616829750b99", "prebuilt_deck_lists.json md5=317b2b38…（接线后重生成）")
    decks = load(bl_path)["decks"]
    bd = {d["deckId"]: d for d in decks}
    expect_easy = {
        "ASH_BOT_FTUE_EASY": "edb0fd16ad0760e47b4b37737f3e60bd",
        "BL_BOT_FTUE_EASY": "b3a0be3e80b938144ba9364714823062",
        "ORK_BOT_FTUE_EASY": "52520927841c93c4785d2690edb9fb1f",
        "SAU_BOT_FTUE_EASY": "cb29b9bcde7995948a3c373401e67e3c",
        "TL_BOT_FTUE_EASY": "bd6baa4e586791244a25861a52dfab02",
        "UM_BOT_FTUE_EASY": "b5eedae31b83f564baba23db311c9112",
    }
    for did, uid in expect_easy.items():
        d = bd.get(did)
        r = by_h.get(uid)
        ok = d is not None and d["heroId"] == uid and r is not None and r["category"] == "warlord_easy" and r["health"] == 20 \
            and d["complete"] and "hidden_card_variants" in (d.get("heroNote") or "")
        check(ok, "%s.heroId=%s…（隐藏 EASY HP20）" % (did, uid[:10]))
    hero_ids_in_list = {d["heroId"] for d in decks}
    check(hero_ids_in_list & set(engrows) == set(expect_easy.values()), "224 副预组中恰好 6 个隐藏 heroId，全为 EASY 六副（普通 bot/预组仍用主池 id）")
    check(len(decks) == 224 and len(bd) == 224 and sum(1 for d in decks if d["complete"]) == 224, "224/224 副完整")

    # ---- 5 教程变体（NecronsTutorial 隐藏督军已接线；两张教程牌组卡如实保留旧文本可执行替代）----
    tp = os.path.join(RES, "tutorial_decks.json")
    check(md5(tp) == "04e1875e8fb77b8db36b41a34b405282", "tutorial_decks.json md5=04e1875e…（仅教程3 督军改真隐藏 id）")
    td = load(tp)
    st = {s["stage"]: s for s in td["stages"]}
    ork = st[2]["player"]; nec = st[3]["player"]; bl = st[4]["player"]
    check(ork["deckId"] == "OrksTutorial" and ork["heroId"] == "GOF28" and ork["cardIds"][0] == "GOF2"
          and ork["complete"] is True and "77a7253295da8234f8c04de2ad5e2d59" in by_h and "engineRow" in by_h["77a7253295da8234f8c04de2ad5e2d59"],
          "教程2 OrksTutorial：heroId 仍 GOF28；Makari 仍用旧文本可执行池卡 GOF2（隐藏 77a725… 已注册结构行但**未**切换，防效果丢失）")
    check(nec["deckId"] == "NecronsTutorial" and nec["heroId"] == "ef547f829b6491f45a8ad371f492278e" and nec["complete"] is True
          and by_h[nec["heroId"]]["health"] == 25 and "engineRow" in by_h[nec["heroId"]]
          and "Talent:" in " ".join(by_h[nec["heroId"]]["engineRow"].get("keywords") or []),
          "教程3 玩家 NecronsTutorial：heroId=ef547f…（隐藏 _tutorial 督军 HP25；keywords 带 Talent 全名兜底；不再近似 SAU36）")
    check(bl["deckId"] == "BlackLegionDeckTutorial" and bl["cardIds"][2] == "141c5ed661a9e42bd9a793f0d2a1c682"
          and "f70efd9867a9cf3458b722aeaf2982bc" not in bl["cardIds"] and bl["complete"] is True
          and "f70efd9867a9cf3458b722aeaf2982bc" in by_h and "engineRow" in by_h["f70efd9867a9cf3458b722aeaf2982bc"],
          "教程4 BlackLegionDeckTutorial：Unhallowed Gifts 仍用旧文本可执行池卡 141c5…（隐藏 f70efd… 已注册结构行但**未**切换，防教程效果丢失）")
    check(td.get("stageCount") == 6 and sum(1 for s in td["stages"] for k in ("player", "ai") if s[k]["complete"]) == 12
          and not td.get("knownIssues"), "教程 6 关 12 副全部 complete、knownIssues（heroMismatch 明细）= []")
    check(all(st[i][k]["heroId"] not in by_h for i in st for k in ("player", "ai") if not (i == 3 and k == "player")),
          "其余 11 副教程方未引入隐藏 heroId")

    print("\n==== %d PASS / %d FAIL ====" % (len(PASS), len(FAIL)))
    return 0 if not FAIL else 1


if __name__ == "__main__":
    sys.exit(main())
