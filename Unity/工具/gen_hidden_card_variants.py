#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_hidden_card_variants.py — 原版隐藏 SO 的**残差旁表**（`Resources/hidden_card_variants.json`）

会话462 · 子代理交付（隐藏 SO 审计 + 残差注册；不改规则引擎行为）。

==================================================================================================
为什么还要第五张表
==================================================================================================
原版是**一个 `RawCardScript` 资产库（1,351 张）**；隐藏只是 `showInCollectionOptions=0 /
inventoryOptions=10` 等**池闸标志**，不是「资产不存在」。D4 按用途把池外 222 张分进了四张旁表：

  · `enchantment_templates.json` 86 张（池外 80；另 6 张本身也在主池）—— 附魔模板
  · `choice_option_cards.json` 57 张 —— `choicesDefinition.filterSpecificCards` 的选项卡 SO
  · `offensive_env_cards.json` 39 张 —— 真正可装的进攻/环境效果卡
  · `tutorial_variants.json` 19 张 —— 名字带 `(tutorial)` / `(tutortial)` 的教程变体

四张表去重后覆盖池外 **195** 张；`222 − 195 = 27` 张仍没有任何可注册入口。这 27 张里有原版
**真的会用到**的：6 副 `*_BOT_FTUE_EASY` 的督军（`decklists.json.heroId`；EASY 版 20 血，不是池里
25/30 血那张）、`NecronsTutorial` 的督军、两副教程牌组里的变体卡、以及 `AM76 Armoured Lightning`
的 `unitsToSummon` 指名的 `Tempestus Scion_withVanguard`。不管它们是「在用」还是「旧版本残留」，
原版资产库里都查得到；D4 缺一个**只读、按 id 可查、不进任何池**的注册入口。

⇒ 单开第五张旁表，⛔ 不并进 `cards_engine.json`、⛔ 不改 `count`/任何分母、⛔ 不进可玩池。
   理由与附魔/选项/教程变体三张表完全同一条：主池 1,142 = 官方 1,129 + 13 张自设；官方可见 1,005。
   （`C2` 已把 13 张自设排除出官方可见池，本表不改回任何东西。）

==================================================================================================
收录规则（唯一，纯集合差 —— 不按名字/猜测）
==================================================================================================
  raw = `资料/普查产出_1018/allcards_1350/cards_raw.json`（原版当前 build 的 RawCardScript 快照，1,351）
  pool = `Resources/cards_engine.json` 的 `cards[].id`（1,142；含 13 张 `selfDesigned=1`）
  side = 上述四张现有旁表列出的 `id`
  本表 = raw.uniqueId − pool − side = **27**（现读）
生成期硬断言：27 张全部 `showInCollectionOptions == 0`、`inventoryOptions == 10`；id 两两不同、与主池/旁表零交集。

==================================================================================================
数据怎么来（⛔ 不手填数值、不猜能力）
==================================================================================================
  · 基础字段/flags/文本引用 = `cards_raw.json` 的 `full_raw` **原值**（cost←manaCost, attack←meleeAttack,
    ranged←rangeAttack, health←maxHealth, rarityRaw←cardRarity；`rarity`/`faction`/`type` 的字符串只是把
    原版枚举翻成**主池生成器同一套映射**，映射表从主池 1,129 张的 raw↔engine 交叉表现算，不写死猜测）。
  · 规则真值 = `Resources/cards_truth.json` 对应行，**整行原样**落在每张的 `truth` 键下（`abilities` /
    `activeAbility` / scoring 一文不丢）。
  · **v2（会话462 · 行为级接线）**：14 张非占位行另带 `engineRow` = `cards_engine` 同 schema 的完整结构化派生行
    （由主生成器 `gen_cards_engine.build()` 同一套函数产出，见 `build_engine_rows`；13 张 Normal Conditions
    空槽无 ability 不造行）。`CardDatabasePartial_HiddenVariants` 运行时把 `engineRow` 交给主 `Parse` 同一套映射挂到
    `CardDef`（触发/召唤/buff/主动能力等），仍是 Just-In-Time 旁表，⛔ 不进主池 `Load()` / `RawCardPool` 随机扫描 /
    收藏 / 组牌 / 开包 / 选秀 / 成就。`desc/descZh` 在这些行里留空：旧 OCR 文本解析器没有它们的真值行，不编造。
  · 名字/描述 = 官方 I2 表 `数据/游戏数据/官方本地化_en+zh-CN.json`。raw 只有引用键：
      - 名字键 = `Card_Name/<refNameId 或 uniqueId>`
      - 描述键 = `Card_Description/<cardDescriptionTextReferenceId 或 uniqueId>`（原版三元，缺键就是缺，不回退）
    本表把 `officialNameEn/Zh`、`officialDescEn/Zh` 按原值存下；它们是 **I2 模板原串**（可带 `[[…]]` /
    `((…))` / `$$…$$` 记号），⛔ 不是规则解析输入。键没有就留空串，⛔ 不编造。
  · `referencedBy` = 只读扫描的结果（排查用，不参与任何判据）：
      ① raw 其他卡的 `full_raw` 里指向本卡的 PPtr（path_id → uniqueId）；
      ② `数据/游戏数据/decklists.json` 的 `heroId` / `cardIds`（原版 236 副预组/教程/机器人牌组）；
      ③ `数据/游戏数据/prebuilt_decks_full.json` 的 `heroId` / `cardLibraryIds`（同 236 副，交叉核对）；
      ④ `数据/游戏数据/offensive_cards.json` 的 `armies.*.emptyOffensiveCard.cardRef`（空环境槽占位）。

==================================================================================================
用法（写盘脚本必须显式给动作档；不带参数 = 打印用法退出 2，一个字节都不写）
==================================================================================================
    python -I -X utf8 d:/4/Unity/工具/gen_hidden_card_variants.py --dry     # 只算 + 校验 + 读数，零写盘
    python -I -X utf8 d:/4/Unity/工具/gen_hidden_card_variants.py --check   # 与盘上逐字节比（一致 rc=0 / 不一致 rc=1）
    python -I -X utf8 d:/4/Unity/工具/gen_hidden_card_variants.py --write   # 原子写 Resources/hidden_card_variants.json
"""
import contextlib
import importlib.util
import io
import json
import os
import sys
import tempfile

ROOT = "d:/4/Unity"
RAW = os.path.join(ROOT, "资料/普查产出_1018/allcards_1350/cards_raw.json")
TRUTH = os.path.join(ROOT, "MyGame/Assets/RuleEngine/Resources/cards_truth.json")
RES = os.path.join(ROOT, "MyGame/Assets/RuleEngine/Resources")
ENGINE = os.path.join(RES, "cards_engine.json")
STATS = os.path.join(ROOT, "数据/游戏数据/card_stats.json")
GEN = os.path.join(ROOT, "工具/gen_cards_engine.py")
OFFENSIVE = os.path.join(ROOT, "数据/游戏数据/offensive_cards.json")
DECKLISTS = os.path.join(ROOT, "数据/游戏数据/decklists.json")
PREBUILT = os.path.join(ROOT, "数据/游戏数据/prebuilt_decks_full.json")
LOC = os.path.join(ROOT, "数据/游戏数据/官方本地化_en+zh-CN.json")
DST = os.path.join(RES, "hidden_card_variants.json")
# 「结构化列」由主生成器的同一套派生函数产出（只读：build() 返回 doc，本脚本不调用其 main()、不写任何主产物）。
ENGINE_ROW_SCHEMA_VERSION = 50
# 这两张没有同名 stats 行；只为 build() 的派生管线提供同阵营同卡类模板（规则/数值/文本全部由 truth/raw 覆盖）。
STATS_TEMPLATE_BY_ID = {
    "f3df0cfc57695654cb31a72b65470522": ("BlackLegion", "Abaddons Chosen"),  # 源表把撇号写成 Abaddons
    "SAU48": ("Sautekh", "Annihilation Command"),                              # REMOVED 卡无 stats，借用 Sautekh tactic 模板
}

SIDE_TABLES = (
    ("enchantment_templates.json", "templates"),
    ("choice_option_cards.json", "templates"),
    ("offensive_env_cards.json", "cards"),
    ("tutorial_variants.json", "cards"),
)

_USAGE = ("用法：python -I -X utf8 d:/4/Unity/工具/gen_hidden_card_variants.py {--dry | --check | --write}\n"
          "  --dry   = 只跑计算/校验、打印读数，零写盘\n"
          "  --check = 与盘上产物逐字节比（一致 rc=0 / 不一致 rc=1），零写盘\n"
          "  --write = 原子写 Resources/hidden_card_variants.json\n"
          "⛔ 一个都不给（或互相冲突）= 只打印本用法并退出 2。")

ARGS = set(a for a in sys.argv[1:] if a in ("--dry", "--check", "--write"))
if any(a in ("-h", "--help") for a in sys.argv[1:]):
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    print(_USAGE)
    sys.exit(0)
if len(ARGS) != 1 or len(ARGS) != len([a for a in sys.argv[1:] if a.startswith("-")]):
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    print(_USAGE)
    sys.exit(2)
DRY = "--dry" in ARGS
CHECK = "--check" in ARGS
WRITE = "--write" in ARGS

# 27 张残差里、不是 environment 空槽占位的那些，逐张标**原版档案形状**（只用于排查/报告；不影响数值）。
#   ⚠️ `unreferenced` 只表示「在本次扫描的四类原版数据里没找到引用者」，不等于证明原版永不引用它。
CATEGORY_BY_ID = {
    # 6 副 FTUE EASY 机器人的督军：decklists.json / prebuilt_decks_full.json 的 heroId
    "52520927841c93c4785d2690edb9fb1f": "warlord_easy",       # Grukk Face-Rippa
    "edb0fd16ad0760e47b4b37737f3e60bd": "warlord_easy",       # Medreyal Ghaelyn
    "b3a0be3e80b938144ba9364714823062": "warlord_easy",       # Haarken Worldclaimer
    "bd6baa4e586791244a25861a52dfab02": "warlord_easy",       # Tervigon
    "b5eedae31b83f564baba23db311c9112": "warlord_easy",       # Uriel Ventris
    "cb29b9bcde7995948a3c373401e67e3c": "warlord_easy",       # Nemesor Zahndrekh
    # NecronsTutorial 的督军（m_Name 尾 `_tutorial`；cardName 不带 `(tutorial)` ⇒ 没被第四张表收）
    "ef547f829b6491f45a8ad371f492278e": "warlord_tutorial",
    # 两副教程牌组 cardLibraryIds 里的变体卡（m_Name 尾 `_tutorial` / `_Tutorial_Khorne`）
    "77a7253295da8234f8c04de2ad5e2d59": "tutorial_deck_card",
    "f70efd9867a9cf3458b722aeaf2982bc": "tutorial_deck_card",
    # 被 cards_raw 别的卡 `summonCriteria.unitsToSummon` 点名
    "66486b3f61682ab42ba2ce0fa921002f": "unit_summon_variant",     # AM76 → withVanguard
    "2c2866efa62a21a49bbd4691eff428ec": "summoned_tactic_variant",  # c988 选项 → _card
    # m_Name 写 `_startinghand`，但本次扫描未找到任何引用者
    "8f0302f1603cc954392d90d5dabd22d5": "startinghand_named_unreferenced",
    "f3df0cfc57695654cb31a72b65470522": "startinghand_named_unreferenced",
    # m_Name 以 `REMOVED_` 开头、无引用者
    "SAU48": "removed_unreferenced",
}
CATEGORY_ORDER = (
    "empty_offensive_slot", "warlord_easy", "warlord_tutorial", "tutorial_deck_card",
    "unit_summon_variant", "summoned_tactic_variant",
    "startinghand_named_unreferenced", "removed_unreferenced",
)
RARITY = {0: "None", 1: "common", 2: "rare", 3: "epic", 4: "legendary", 5: "special"}
TYPE_OF_CARD_TYPE = {0: "unit", 10: "hero", 20: "tactic"}


def load(p):
    with open(p, encoding="utf-8") as f:
        return json.load(f)


def loc_pair(terms, key):
    v = terms.get(key)
    if v is None:
        return "", ""
    if isinstance(v, list):
        en = v[0] if len(v) > 0 and isinstance(v[0], str) else ""
        zh = v[1] if len(v) > 1 and isinstance(v[1], str) else ""
        return en, zh
    return str(v), str(v)


def walk_pptrs(node, path, pid2uid, out):
    """收集 full_raw 里所有指向卡 SO 的 PPtr（m_PathID → uniqueId）。"""
    if isinstance(node, dict):
        if "m_PathID" in node and "m_FileID" in node and set(node.keys()) <= {"m_FileID", "m_PathID", "m_AssetGUID", "m_SubObjectName", "m_SubObjectType"}:
            uid = pid2uid.get(node.get("m_PathID"))
            if uid:
                out.append((uid, path))
            return
        for k, v in node.items():
            walk_pptrs(v, path + "." + k if path else k, pid2uid, out)
    elif isinstance(node, list):
        for i, v in enumerate(node):
            walk_pptrs(v, path + "[" + str(i) + "]", pid2uid, out)


def _truth_trigger_projection(tr):
    """cards_truth.abilities → [(trigger, chosenAbility)]（逐 ability / logic 一条）。"""
    out = []
    for a in tr.get("abilities") or []:
        for lg in a.get("logic") or []:
            out.append((int(a["trigger"]), int(lg.get("chosenAbility", -1))))
    return out


def build_engine_rows(rows, raw_cards, truth_by_id, engine_by_id):
    """给 14 张非占位隐藏 SO 派生 **cards_engine 同 schema 的完整结构化行**（`engineRow`）。

    怎么派生（⛔ 不手写任何规则列）：
      · 复用主生成器 `gen_cards_engine.build()` 的**同一套**派生函数（import 后只调 build()，不调 main()，零写盘到产物）。
      · `build()` 以 card_stats 行为入口。隐藏 SO 在原 stats 表没有自己的行 ⇒ 克隆一张同名同阵营的池卡 stats 行
        作为「入口行」，名字换成 raw `m_Name` 当本次构建的唯一合成键，数值全部换成该隐藏 SO 的 truth/raw；
        两个没有同名 stats 的（f3df / SAU48，均未引用）各借用一张同阵营同卡类模板——**只借 schema 壳**，
        规则真值仍由 `cards_truth.json[uid]` 按 id 直查。`load_direct_ids` 的结果只在本次进程内补 14 个合成键 → uid。
      · build 返回后把**基础/flags/文本引用**逐项用本表 raw 真值覆盖（build 的 id/阵营查表只认识主池 id，
        对隐藏 id 的 inventory/show/initiative 会留 -1；这不是原版值，必须还原为 raw 的 0/10/20…）。
        `subtype` 取同卡池参照行（raw refNameId/同名同阵营）；`keywords/cardTraits` 保留 build 从 truth 派生的值
        （例如 66486 含 Vanguard）。
      · `desc/descZh` 留空：它们是**旧 OCR 文本解析器**的输入，隐藏 SO 没有对应的 OCR 行；
        ⛔ 不把官方 I2 模板硬塞给 parser。卡面显示由 `FaceTextFull` 查官方表（raw 描述引用已挂）。
      · 逐张断言：结构化触发投影 == truth.abilities 投影；summon ids == truth.unitsToSummon；
        vanguard 目标含 Vanguard；主池 `AM76.abilitySummon` 的 4 行 ids 全部指向 66486。
    """
    raw_by_uid = {c["uniqueId"]: c for c in raw_cards}
    targets = [r for r in rows if r["category"] != "empty_offensive_slot"]
    assert len(targets) == 14, "应给 14 张非占位隐藏 SO 派生结构化行，实得 %d" % len(targets)
    stats_doc = load(STATS)
    stats = stats_doc["cards"]
    by_name_fac = {}
    for r in stats:
        by_name_fac.setdefault((r.get("name"), r.get("faction")), []).append(r)

    added, synth_to_uid = [], {}
    for hv in targets:
        uid = hv["id"]
        raw_c = raw_by_uid[uid]
        tr = truth_by_id[uid]
        cand = by_name_fac.get((hv["name"], hv["faction"]))
        if not cand and uid in STATS_TEMPLATE_BY_ID:
            tfac, tname = STATS_TEMPLATE_BY_ID[uid]
            cand = [r for r in stats if r.get("faction") == tfac and r.get("name") == tname]
        assert cand, "隐藏 SO %s（%s）找不到 stats 入口行/模板" % (uid, hv["name"])
        p = dict(cand[0])
        syn = raw_c["m_Name"]                             # 本次临时构建的唯一名（不进任何产物列）
        p["name"] = syn
        p["ocrName"] = syn
        p["faction"] = hv["faction"]
        p["factionId"] = hv["cardArmy"]
        p["type"] = hv["type"]
        p["cost"] = tr["manaCost"]
        p["attack"] = tr["melee"]
        p["ranged_attack"] = tr["range"]
        p["health"] = tr["health"]
        p["armor"] = tr["armour"]
        p["hasStats"] = True
        p["desc"] = ""
        p["keywords"] = []
        p["keyword"] = ""
        p["__wf_hidden_uid"] = uid
        assert syn not in synth_to_uid
        synth_to_uid[syn] = uid
        added.append(p)

    merged = dict(stats_doc)
    merged["cards"] = stats + added
    fd, tmp = tempfile.mkstemp(prefix="wf_hidden_stats_", suffix=".json")
    os.close(fd)
    try:
        with io.open(tmp, "w", encoding="utf-8") as f:
            json.dump(merged, f, ensure_ascii=False)
        spec = importlib.util.spec_from_file_location("gen_cards_engine_for_hidden", GEN)
        g = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(g)
        g.SRC = tmp                                      # 只改「读哪张统计表」这一处（与 gen_tutorial_variants 同款）
        orig_load_direct = g.load_direct_ids

        def patched_load_direct(truth_rows, name_map):
            direct, ambiguous = orig_load_direct(truth_rows, name_map)
            for syn_name, h_uid in synth_to_uid.items():
                row = truth_rows[h_uid]
                direct[(row.get("cardArmy"), g._norm_name(syn_name))] = h_uid
            return direct, ambiguous

        g.load_direct_ids = patched_load_direct
        sink = io.StringIO()
        with contextlib.redirect_stdout(sink):
            doc = g.build()[0]
    finally:
        try:
            os.remove(tmp)
        except OSError:
            pass

    got = {r["id"]: r for r in doc["cards"] if r.get("id") in synth_to_uid.values()}
    assert set(got) == set(synth_to_uid.values()), "build() 未产出的隐藏 id：%s" % sorted(set(synth_to_uid.values()) - set(got))

    out = {}
    for hv in targets:
        uid = hv["id"]
        r = got[uid]
        tr = truth_by_id[uid]
        # ---- 基础字段/flags/引用：raw 真值覆盖 build 的池表兜底 ----
        base = {
            "name": hv["name"], "nameZh": hv["officialNameZh"], "desc": "", "descZh": "",
            "faction": hv["faction"], "type": hv["type"], "cardType": hv["cardType"], "spellType": hv["spellType"],
            "cost": hv["cost"], "attack": hv["attack"], "ranged": hv["ranged"], "health": hv["health"], "armour": hv["armour"],
            "rarity": hv["rarity"], "keyword": hv["keyword"], "cardShortId": hv["cardShortId"], "expansionPack": hv["expansionPack"],
            "initiative": hv["initiative"], "attackDamageType": hv["attackDamageType"], "useOverDraw": hv["useOverDraw"],
            "targeted": hv["targeted"], "whileInPlayAnim": hv["whileInPlayAnim"], "hasActiveAbility": hv["hasActiveAbility"],
            "hasAlternativeAbility": hv["hasAlternativeAbility"], "cantBeRandomlyCreated": hv["cantBeRandomlyCreated"],
            "inventoryOptions": hv["inventoryOptions"], "showInCollectionOptions": hv["showInCollectionOptions"],
            "refNameId": hv["refNameId"], "cardDescriptionTextReferenceId": hv["cardDescriptionTextReferenceId"],
            "activeAbilityTextReferenceId": hv["activeAbilityTextReferenceId"], "targetingTextReferenceId": hv["targetingTextReferenceId"],
        }
        for k, v in base.items():
            r[k] = v
        # subtype：取同卡池参照行（raw refNameId → 主池行；没有则同名同阵营主池行）
        pool_ref = engine_by_id.get(hv["refNameId"])
        if pool_ref is None:
            pool_ref = next((c for c in engine_by_id.values() if c.get("name") == hv["name"] and c.get("faction") == hv["faction"]), None)
        if pool_ref is not None:
            r["subtype"] = pool_ref.get("subtype", "")
            # 7 张隐藏督军：truth/raw 的 cardTraits 只写泛名 `talent`，build 的 keywords 得 ['Talent']；
            # 同卡池本体行有卡面全名 `Talent: <天赋名>`（如 `Talent: Da Red Waaagh`）。补全显示/关键词名（同一张天赋），
            # 让 CardDef.CollectTalent 有第二道兜底（第一道 = 隐藏 loader 把 trigger46 候选登记进 TalentCardData）。
            if hv["category"] in ("warlord_easy", "warlord_tutorial") and pool_ref.get("keywords") \
                    and all(str(k).lower().startswith("talent") for k in (r.get("keywords") or [])):
                r["keywords"] = list(pool_ref["keywords"])
                r["cardTraits"] = list(pool_ref.get("cardTraits") or r.get("cardTraits") or [])
        # ---- 结构化列硬断言：与 truth 投影逐条相等 ----
        got_proj = sorted((int(x["trigger"]), int(x["ca"])) for x in (r.get("triggerAbilityIndices") or []))
        want_proj = sorted(_truth_trigger_projection(tr))
        assert got_proj == want_proj, "%s triggerAbilityIndices 投影不符：%s vs %s" % (uid, got_proj, want_proj)
        want_trigs = sorted(set(t for t, _ in want_proj))
        assert sorted(r.get("abilityTriggers") or []) == want_trigs, "%s abilityTriggers %r vs %r" % (uid, r.get("abilityTriggers"), want_trigs)
        sum_map = {(int(x["ab"]), int(x["lg"])): list(x.get("ids") or []) for x in (r.get("abilitySummon") or [])}
        for ab, a in enumerate(tr.get("abilities") or []):
            for lg_i, lg in enumerate(a.get("logic") or []):
                want_ids = list(((lg.get("summon") or {}).get("unitsToSummon") or []))
                assert sum_map.get((ab, lg_i), None) == want_ids, "%s abilitySummon(%d,%d) %r vs truth %r" % (uid, ab, lg_i, sum_map.get((ab, lg_i)), want_ids)
        if tr.get("activeAbility", {}).get("logic"):
            assert r.get("activeAbilityLogic"), "%s 有 activeAbility.logic 但 activeAbilityLogic 为空" % uid
        # 基础字段覆盖后复核
        for k, v in base.items():
            assert r[k] == v, "%s 覆盖后 %s=%r ≠ %r" % (uid, k, r[k], v)
        out[uid] = r

    # ---- 三个具体回归点的生成期硬断言 ----
    vg = out["66486b3f61682ab42ba2ce0fa921002f"]
    assert "Vanguard" in (vg.get("keywords") or []) and "Vanguard" in (vg.get("cardTraits") or []), "66486 缺 Vanguard 真值"
    assert "Camouflage" in vg["keywords"] and "Duty" in vg["keywords"], "66486 基础 traits 不全"
    am76 = engine_by_id["AM76"]
    am_rows = [x for x in (am76.get("abilitySummon") or []) if "66486b3f61682ab42ba2ce0fa921002f" in (x.get("ids") or [])]
    assert len(am_rows) == 4, "主池 AM76.abilitySummon 指向 66486 的行应为 4，实得 %d" % len(am_rows)
    hero_rows = [r for r in targets if r["category"] in ("warlord_easy", "warlord_tutorial")]
    assert len(hero_rows) == 7
    for h in hero_rows:
        ti = [(x["trigger"], x["ca"]) for x in out[h["id"]].get("triggerAbilityIndices") or []]
        assert (46, 100) in ti, "%s 缺 trigger46→ca100 召天赋行" % h["id"]
        assert (out[h["id"]].get("abilitySummon") or [{}])[0].get("ids"), "%s 天赋候选 id 为空" % h["id"]
    report = {
        "structuredRows": len(out),
        "placeholderNoAbilities": len(rows) - len(out),
        "withTriggerAbilityIndices": sum(1 for r in out.values() if r.get("triggerAbilityIndices")),
        "withAbilityBuffs": sum(1 for r in out.values() if r.get("abilityBuffs")),
        "withActiveAbilityLogic": sum(1 for r in out.values() if r.get("activeAbilityLogic")),
        "talentHostRows": len(hero_rows),
    }
    return out, report


def build():
    raw_cards = load(RAW)["cards"]
    engine = load(ENGINE)
    truth_doc = load(TRUTH)
    truth_by_id = {r["id"]: r for r in truth_doc["cards"]}
    by_uid = {c["uniqueId"]: c for c in raw_cards}
    by_pid = {c["path_id"]: c["uniqueId"] for c in raw_cards}
    assert len(raw_cards) == 1351 and len(by_uid) == 1351 and len(by_pid) == 1351, "cards_raw.json 形状变了"
    eng_by_id = {c["id"]: c for c in engine["cards"]}
    assert len(engine["cards"]) == 1142 and len(eng_by_id) == 1142, "cards_engine.json 形状变了"
    assert engine.get("count") == 1142

    # 原版枚举 → D4 字符串映射：从主池 raw↔engine 交叉表现算（不写死）
    army_map = {}
    army_candidates, rarity_candidates = {}, {}
    for c in raw_cards:
        e = eng_by_id.get(c["uniqueId"])
        if e is None:
            continue
        army_candidates.setdefault(c["cardArmy"], set()).add(e["faction"])
        rarity_candidates.setdefault(c["cardRarity"], set()).add(e["rarity"])
    for k, v in army_candidates.items():
        assert len(v) == 1, "cardArmy %r → faction 不唯一：%r" % (k, sorted(v))
        army_map[k] = next(iter(v))
    for k, v in rarity_candidates.items():
        assert len(v) == 1 and RARITY.get(k) == next(iter(v)), "cardRarity %r → rarity 不唯一/不符：%r" % (k, sorted(v))
    # 13 个原版阵营码都应出现（现读主池覆盖全部 13 个）
    assert len(army_map) == 13

    side_sets = {}
    side_all = set()
    for fn, key in SIDE_TABLES:
        d = load(os.path.join(RES, fn))
        ids = [t["id"] for t in d[key]]
        s = set(ids)
        assert len(ids) == len(s) == d["count"], "%s count/重复不对" % fn
        assert s <= set(by_uid), "%s 有不在 raw 的 id" % fn
        side_sets[fn] = s
        side_all |= s
    hidden = set(by_uid) - set(eng_by_id)
    residual = sorted(hidden - side_all)
    covered = (set(by_uid) & set(eng_by_id)) | side_all
    assert len(hidden) == 222 and len(side_all & hidden) == 195 and len(residual) == 27, (
        "覆盖口径变了：hidden=%d side∩hidden=%d residual=%d" % (len(hidden), len(side_all & hidden), len(residual)))
    assert covered | set(residual) == set(by_uid), "应覆盖全部 1351 个 raw SO"
    assert not (set(residual) & (set(eng_by_id) | side_all)), "残差与已覆盖集合相交"

    # ---- 原版数据引用扫描（README: referencedBy 四类）----
    refs = {uid: [] for uid in residual}
    residual_set = set(residual)
    for c in raw_cards:
        if c["uniqueId"] in residual_set:
            continue
        hits = []
        walk_pptrs(c.get("full_raw", {}), "", by_pid, hits)
        for tgt, path in hits:
            if tgt in residual_set:
                refs[tgt].append("cards_raw.json:%s(%s):%s" % (c["uniqueId"], c["m_Name"], path))
    deck_doc = load(DECKLISTS)
    for d in deck_doc["decklists"]:
        did = d.get("deckId", "?")
        if d.get("heroId") in residual_set:
            refs[d["heroId"]].append("decklists.json[%s].heroId" % did)
        for i, cid in enumerate(d.get("cardIds") or []):
            if cid in residual_set:
                refs[cid].append("decklists.json[%s].cardIds[%d]" % (did, i))
    full_decks = load(PREBUILT)
    for i, d in enumerate(full_decks):
        did = d.get("deckId", "?")
        hero = d.get("heroId") or ""
        if isinstance(hero, str):
            for uid in residual_set:
                if ("targetId='%s'" % uid) in hero:
                    refs[uid].append("prebuilt_decks_full.json[%d/%s].heroId" % (i, did))
        for j, cid in enumerate(d.get("cardLibraryIds") or []):
            if cid in residual_set:
                refs[cid].append("prebuilt_decks_full.json[%d/%s].cardLibraryIds[%d]" % (i, did, j))
    off_doc = load(OFFENSIVE)
    for army, obj in (off_doc.get("armies") or {}).items():
        eo = obj.get("emptyOffensiveCard") or {}
        pid = ((eo.get("cardRef") or {}).get("m_PathID"))
        uid = by_pid.get(pid)
        if uid in residual_set:
            refs[uid].append("offensive_cards.json:armies.%s.emptyOffensiveCard.cardRef" % army)
        for slot in obj.get("cards") or []:
            ref = slot.get("cardRef") or {}
            uid2 = by_pid.get(ref.get("m_PathID"))
            if uid2 in residual_set:
                refs[uid2].append("offensive_cards.json:armies.%s.cards[%s].cardRef" % (army, slot.get("idx")))
    for uid in refs:
        refs[uid] = sorted(set(refs[uid]))

    terms = (load(LOC).get("terms") or {})
    rows = []
    cat_count = {}
    for uid in residual:
        c = by_uid[uid]
        fr = c.get("full_raw") or {}
        # ---- 硬闸：全部必须隐藏、不可入组/不可入收藏 ----
        assert c.get("showInCollectionOptions") == 0, (uid, "show")
        assert c.get("inventoryOptions") == 10, (uid, "inv")
        assert c["cardType"] in TYPE_OF_CARD_TYPE, (uid, c["cardType"])
        assert c["cardArmy"] in army_map and c["cardRarity"] in RARITY, uid
        assert uid in truth_by_id, "cards_truth 缺 %s" % uid
        tr = truth_by_id[uid]
        for tk, rk in (("manaCost", "manaCost"), ("melee", "meleeAttack"), ("range", "rangeAttack"),
                       ("health", "maxHealth"), ("armour", "armour"), ("cardType", "cardType"),
                       ("spellType", "spellType"), ("rarity", "cardRarity"), ("keyword", "keyword"),
                       ("cardType", "cardType")):
            assert tr.get(tk) == c.get(rk), "%s truth.%s=%r ≠ raw.%s=%r" % (uid, tk, tr.get(tk), rk, c.get(rk))
        # category：进攻空槽由扫描自动判定，其余必须是显式表里的
        is_empty_slot = any(".emptyOffensiveCard." in x for x in refs[uid])
        category = CATEGORY_BY_ID.get(uid)
        if is_empty_slot:
            assert category in (None, "empty_offensive_slot"), uid
            category = "empty_offensive_slot"
        assert category in CATEGORY_ORDER, "残差 %s（%s）没有归类" % (uid, c["m_Name"])
        cat_count[category] = cat_count.get(category, 0) + 1
        ref_name = c.get("refNameId") or ""
        desc_ref = fr.get("cardDescriptionTextReferenceId") or ""
        active_ref = fr.get("activeAbilityTextReferenceId") or ""
        target_ref = fr.get("targetingTextReferenceId") or ""
        name_key = "Card_Name/" + (ref_name or uid)
        desc_key = "Card_Description/" + (desc_ref or uid)
        ne, nz = loc_pair(terms, name_key)
        de, dz = loc_pair(terms, desc_key)
        row = {
            "id": uid,
            "mName": c["m_Name"],
            "name": c["cardName"],
            "nameZh": nz,
            "officialNameEn": ne,
            "officialNameZh": nz,
            "category": category,
            "faction": army_map[c["cardArmy"]],
            "cardArmy": c["cardArmy"],
            "type": TYPE_OF_CARD_TYPE[c["cardType"]],
            "cardType": c["cardType"],
            "spellType": c["spellType"],
            "cost": c["manaCost"],
            "attack": c["meleeAttack"],
            "ranged": c["rangeAttack"],
            "health": c["maxHealth"],
            "armour": c["armour"],
            "rarity": RARITY[c["cardRarity"]],
            "rarityRaw": c["cardRarity"],
            "keyword": c["keyword"],
            "cardShortId": c["cardShortId"],
            "expansionPack": c["expansionPack"],
            "initiative": c["initiative"],
            "attackDamageType": c["attackDamageType"],
            "useOverDraw": int(fr.get("useOverDraw", 0)),
            "targeted": int(fr.get("targeted", 0)),
            "whileInPlayAnim": int(fr.get("whileInPlayAnim", 0)),
            "hasActiveAbility": int(fr.get("hasActiveAbility", 0)),
            "hasAlternativeAbility": int(fr.get("hasAlternativeAbility", 0)),
            "autoAssign": int(fr.get("autoAssign", 0)),
            "cantBeRandomlyCreated": int(fr.get("cantBeRandomlyCreated", 0)),
            "inventoryOptions": c["inventoryOptions"],
            "showInCollectionOptions": c["showInCollectionOptions"],
            "refNameId": ref_name,
            "cardDescriptionTextReferenceId": desc_ref,
            "activeAbilityTextReferenceId": active_ref,
            "targetingTextReferenceId": target_ref,
            "officialNameKey": name_key,
            "textKey": desc_key,
            "officialDescEn": de,
            "officialDescZh": dz,
            "referencedBy": refs[uid],
            "truth": tr,
        }
        rows.append(row)
    order = {c: i for i, c in enumerate(CATEGORY_ORDER)}
    rows.sort(key=lambda r: (order[r["category"]], r["mName"], r["id"]))
    assert len(rows) == 27 and sum(cat_count.values()) == 27

    # 会话462 · 行为级接线：14 张非占位行附 `engineRow`（cards_engine 同 schema 的完整结构化派生行）；
    # 13 张空槽无 ability，不造行。engineRow 只随本旁表走，⛔ 不并回主池。
    engine_rows, engine_report = build_engine_rows(rows, raw_cards, truth_by_id, eng_by_id)
    for row in rows:
        if row["id"] in engine_rows:
            row["engineRow"] = engine_rows[row["id"]]

    doc = {
        "format": "wf-hidden-card-variants-v2",
        "version": 2,
        "source": "cards_raw.json（1,351 个 RawCardScript SO · full_raw 原值）+ cards_truth.json（规则真值整行）+ 官方本地化_en+zh-CN.json（I2 模板原串）；engineRow = 主生成器 gen_cards_engine.build() 同一套派生列（输入 truth 行按 id 直取，基础字段/flags 回填 raw）；四张现有旁表只用于算集合差",
        "note": "原版隐藏 SO 的残差注册表（27 张 = raw 1,351 − 主池 1,142 − 现有四张旁表覆盖的 195）。⛔ 不进 cards_engine.json / 不进 Load() 可玩池 / RawCardPool 随机扫描 / 收藏 / 组牌 / 开包 / 选秀 / 成就分母。v2：14 张非占位行带 engineRow（结构化触发/召唤/buff 等，与主卡表同 schema）；运行时由 CardDatabasePartial_HiddenVariants 复用主 Parse 挂载，仍为 Just-In-Time 旁表。13 张 Normal Conditions 空槽无 ability 只有基础字段。生成器 = 工具/gen_hidden_card_variants.py；⛔ 别手改。",
        "count": len(rows),
        "coverage": {
            "rawSo": len(raw_cards),
            "enginePool": len(engine["cards"]),
            "officialInEnginePool": sum(1 for c in engine["cards"] if not c.get("selfDesigned")),
            "selfDesignedInEnginePool": sum(1 for c in engine["cards"] if c.get("selfDesigned")),
            "hiddenOutsideEngine": len(hidden),
            "existingSideTables": {fn: len(side_sets[fn]) for fn, _ in SIDE_TABLES},
            "existingSideTablesCoverHiddenOutsideEngine": len(side_all & hidden),
            "residualRegisteredHere": len(rows),
            "allRawSoAccountedFor": len(covered | set(residual)),
            "byCategory": {k: cat_count[k] for k in CATEGORY_ORDER if k in cat_count},
            "engineRowSchemaVersion": ENGINE_ROW_SCHEMA_VERSION,
            "structured": engine_report,
        },
        "cards": rows,
    }
    return doc, cat_count


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    doc, cat = build()
    text = json.dumps(doc, ensure_ascii=False, indent=1) + "\n"
    data = text.encode("utf-8")
    cov = doc["coverage"]
    print("隐藏 SO 残差旁表 hidden_card_variants.json")
    print("  全库 raw SO            %d" % cov["rawSo"])
    print("  主池 cards_engine      %d（官方 %d + 自设 %d）" % (cov["enginePool"], cov["officialInEnginePool"], cov["selfDesignedInEnginePool"]))
    print("  主池之外的原版隐藏 SO  %d" % cov["hiddenOutsideEngine"])
    print("  现有四张旁表覆盖       %d / %d" % (cov["existingSideTablesCoverHiddenOutsideEngine"], cov["hiddenOutsideEngine"]))
    for fn, n in cov["existingSideTables"].items():
        print("      %-28s %d" % (fn, n))
    print("  本表补的残差           %d（全 %d 个 raw SO 都有归宿 = %s）" % (cov["residualRegisteredHere"], cov["rawSo"], cov["allRawSoAccountedFor"]))
    for k in CATEGORY_ORDER:
        if k in cat:
            print("      %-34s %d" % (k, cat[k]))
    st = cov["structured"]
    print("  v2 结构化 engineRow    %d 张（主生成器同套派生列；空槽无 ability %d 张不造行）" % (st["structuredRows"], st["placeholderNoAbilities"]))
    print("      triggerAbilityIndices 非空 %d · abilityBuffs 非空 %d · activeAbilityLogic 非空 %d · 督军天赋宿主 %d（均 trigger46→ca100）"
          % (st["withTriggerAbilityIndices"], st["withAbilityBuffs"], st["withActiveAbilityLogic"], st["talentHostRows"]))
    print("      硬断言：AM76.abilitySummon 四行 ids→66486；66486 keywords/cardTraits 含 Vanguard；各卡触发/召唤投影 == cards_truth")
    print("  引用读数（referencedBy 非空）:")
    for r in doc["cards"]:
        if r["referencedBy"]:
            print("      %s %-44s <- %s" % (r["id"][:12], r["mName"][:44], " ; ".join(x[:96] for x in r["referencedBy"][:4]) + (" …" if len(r["referencedBy"]) > 4 else "")))
    no_ref = [r for r in doc["cards"] if not r["referencedBy"]]
    print("  无引用者（本次四类来源扫不到）: %d 张 —— %s" % (len(no_ref), "、".join(r["mName"] for r in no_ref)))
    print("  本次产物大小: %d 字节 / %d 行（随 --write/--check 用）" % (len(data), text.count("\n")))

    if DRY:
        print("\n--dry：零写盘。")
        return
    if CHECK:
        if not os.path.exists(DST):
            print("❌ --check：产物不存在 %s" % DST)
            sys.exit(1)
        old = open(DST, "rb").read()
        if old == data:
            print("--check：%s 一致 ✅（%d 字节）" % (os.path.basename(DST), len(old)))
            return
        print("❌ --check：%s 不一致（盘上 %d 字节 / 本次 %d 字节）" % (os.path.basename(DST), len(old), len(data)))
        sys.exit(1)
    # --write：先写同目录临时件再原子替换（新文件；不改任何既有产物）
    tmp = DST + ".tmp_write"
    with open(tmp, "wb") as f:
        f.write(data)
    os.replace(tmp, DST)
    print("\n写入          %s（%d 字节）" % (DST, len(data)))


if __name__ == "__main__":
    main()
