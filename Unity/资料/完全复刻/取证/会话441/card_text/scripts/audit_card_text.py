# -*- coding: utf-8 -*-
"""会话441 · D4 卡牌可见文字只读静态审计（不跑游戏/Unity/构建，不改正本）。
用法：cd 任意目录 && python -I -X utf8 <本文件>
输入：d:/4 的复刻数据/源码 + d:/2 派生的 cards_raw.json；只写本目录 out/。
"""
import os, sys, json, re, csv, hashlib, collections, datetime
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import wf_data as W
import wf_rules as R

OUT = os.path.normpath(os.path.join(HERE, '..', 'out'))
os.makedirs(OUT, exist_ok=True)

LOC, IDX, MD5_LOC, SIZE_LOC = W.load_loc()
ENG, MD5_ENG, SIZE_ENG, RAW, MD5_RAW, SIZE_RAW = W.load_cards()
RAWMAP = {x['uniqueId']: x for x in RAW}
N, ONDISK_MD5, ONDISK_SIZE = W.load_official_names()
TIPS_ROWS, MD5_TIPS, SIZE_TIPS = W.load_trait_tips()
TIPS = {e['key']: e for e in TIPS_ROWS}
LORE, MD5_LORE, SIZE_LORE = W.load_lore()
HAND = R.HAND
OFFNAMES = R.OFFNAMES
SPRITES = R.SPRITES
CUSTOM_TRANSFORMS = sorted(c['id'] for c in ENG if c['id'] not in RAWMAP)
BASE = [c for c in ENG if c['id'] in RAWMAP]
SYNTH = [c for c in ENG if c['id'] not in RAWMAP]
WHITELIST = {'AM72'}  # BattleDriver.OfficialFaceTextWhitelist

def tsv_cell(v):
    if v is None: return ''
    s = str(v)
    return s.replace('\r', '\\r').replace('\n', '\\n').replace('\t', '\\t')

def write_tsv(path, header, rows):
    with open(path, 'w', encoding='utf-8-sig', newline='') as f:
        w = csv.writer(f, delimiter='\t', lineterminator='\n', quoting=csv.QUOTE_MINIMAL)
        w.writerow(header)
        for r in rows:
            w.writerow([tsv_cell(x) for x in r])

def md5(path):
    h = hashlib.md5()
    with open(path, 'rb') as f:
        for buf in iter(lambda: f.read(1 << 20), b''): h.update(buf)
    return h.hexdigest()

def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for buf in iter(lambda: f.read(1 << 20), b''): h.update(buf)
    return h.hexdigest()

def desc_key(c, raw):
    # engine refs == raw refs (checked in summary)
    ref = raw['full_raw'].get('cardDescriptionTextReferenceId', '') or ''
    return 'Card_Description/' + (ref if ref else c['id'])

def official_plain(key, lang, zh):
    """原版：I2 当前语档命中该键（中文档空则按原版回退规则由复刻同表；本案基准全非空）。"""
    if key not in IDX: return None
    raw = LOC[lang][IDX[key]]
    return R.plain(R.rewrite_marks(raw, zh))

def current_face(c, raw, lang, zh):
    """静态复刻 BattleDriver.FaceTextFull → (visible plain, core markup, seg markup, raw body, used_official, notes_known)."""
    key = desc_key(c, raw)
    off = LOC[lang][IDX[key]] if key in IDX else None
    if c['id'] in WHITELIST:
        body = c.get('descZh') if zh else c.get('desc')
        body = body or ''
        used_official = False
        core = R.rewrite_marks(body, zh)
    else:
        if off is not None and off != '':
            body = off; used_official = True
        else:
            body = (c.get('descZh') if zh else c.get('desc')) or ''
            used_official = False
        core = R.rewrite_marks(body, zh)
    seg, parts = R.keyword_segment(c, zh, body)
    # UnimplementedNotes: keyword branch statically checked = 0 for all; effect mechanism branch is NOT statically decidable.
    return R.plain(seg + core), core, seg, body, used_official, parts

# ---------- subtype / race prediction (原版 GameStaticData.CardRaceToString vs CardView.SubtypeLine) ----------
KW_ENUM = {0:'none',5:'Infantry',10:'Vehicle',15:'Monster',20:'Building',25:'Battlesuit',30:'Drone',35:'Beast',40:'Daemon'}
SPELL_ENUM = {90:'PsychicPower',150:'Secret',180:'OverlordPower',190:'MarkOfChaos',210:'DefensiveCard',220:'Invocation',230:'Sabotage',240:'Genomic',260:'CombatElixir',265:'Rune',270:'Codicil'}
RACE_MAP = {'Psychic Power':'PsychicPower','Combat Elixir':'CombatElixir','Genomic Enhancement':'Genomic','Overlord Power':'OverlordPower','Dark Pact':'MarkOfChaos','Defence':'DefensiveCard'}
RACE_HAND = {'Card_Race/Infantry':('步兵','Infantry'),'Card_Race/Vehicle':('载具','Vehicle'),'Card_Race/Warlord':('战将','Warlord'),'Card_Race/DefensiveCard':('防守','Defence'),'Card_Race/Monster':('怪物','Monster'),'Card_Race/Beast':('野兽','Beast'),'Card_Race/Battlesuit':('战斗服','Battlesuit'),'Card_Race/Drone':('无人机','Drone'),'Card_Race/PsychicPower':('心灵力量','Psychic Power'),'Card_Race/CombatElixir':('战斗灵药','Combat Elixir'),'Card_Race/Daemon':('恶魔','Daemon'),'Card_Race/Secret':('秘密','Secret'),'Card_Race/MarkOfChaos':('黑暗契约','Dark Pact'),'Card_Race/Sabotage':('破坏','Sabotage'),'Card_Race/Codicil':('附则','Codicil'),'Card_Race/Genomic':('基因增强','Genomic Enhancement'),'Card_Race/Invocation':('祈祷','Invocation'),'Card_Race/OverlordPower':('霸主力量','Overlord Power'),'Card_Race/Rune':('符文','Rune')}

def orig_race_key(c, raw):
    fr = raw['full_raw']
    if fr.get('cardRaceTextReferenceId'):
        return 'Card_Race/' + fr['cardRaceTextReferenceId']
    ct = raw['cardType']
    if ct == 0: return 'Card_Race/' + KW_ENUM.get(raw['keyword'], '?')
    if ct == 10: return 'Card_Race/Warlord'
    if ct == 20:
        if raw['spellType'] == 0: return None
        return 'Card_Race/' + SPELL_ENUM.get(raw['spellType'], '?' + str(raw['spellType']))
    return None

def repl_race_key(c):
    t = c['type']; sub = c.get('subtype', '')
    if t == 'unit': nm = sub
    elif t == 'hero': nm = 'Warlord'
    elif t == 'defence': nm = 'Defence'
    elif t == 'tactic':
        if c.get('spellType', 0) == 0: return None
        nm = sub
    else: return None
    return 'Card_Race/' + RACE_MAP.get(nm, nm)

def race_val(key, lang):
    if key is None: return None
    z = 'zh' if lang == 'zh' else 'en'
    # original GetTranslation official I2; replica RaceTerm first hand table then official
    return LOC[z][IDX[key]] if key in IDX else None

# ======================================================================
# 1) 卡面逐卡逐字段（1129 张原版池内卡 × 5 字段 × zh/en）
# ======================================================================
HEAD_CARD = ['cardId','名称','字段','语言','原版原文(en/zh)','复刻现值','差异类别','优先级','复刻出处','原版出处','建议动作','备注','原版原始词条','复刻原始串']
rows = []
stats = collections.defaultdict(collections.Counter)
desc_fallback_warn = []
diff_rows = []
affected_cards = collections.defaultdict(set)
link_cards = collections.defaultdict(lambda: {'zh': set(), 'en': set()})
link_occ = collections.Counter()
mis_refs = []; missing_name_cards = []; lore_absent = []

for c in BASE:
    cid = c['id']; raw = RAWMAP[cid]; name = c.get('name') or cid
    # ---------------- 卡名 ----------------
    key = 'Card_Name/' + cid
    for lang in ('zh', 'en'):
        zh = lang == 'zh'
        orig_raw = LOC[lang][IDX[key]] if key in IDX else None
        orig_plain = orig_raw
        if orig_raw is None:
            # 原版 I2 无此键：显示回退依 I2 缺词条行为，静态无法确证 → 边界，不计命中率
            cur = c.get('nameZh') if zh else None
            cur = cur if cur else (HAND.get('Card_Name/' + name, (None, None))[0 if zh else 1] if 'Card_Name/' + name in HAND else name)
            if zh and not c.get('nameZh'):
                cur = name
            cat, prio, action, note = '官方缺键（隐藏内部卡）', '边界', '不施工；两张 enchantment 模板 showInCollectionOptions=0 / inventoryOptions=10，不进公开收藏与手牌', '原版官方表无 Card_Name/<id>；复刻回退英文名（中文档也是英文）。'
            stats['pool']['boundary'] += 1; missing_name_cards.append(cid)
        else:
            cur = c.get('nameZh') if zh else None
            if zh:
                cur = cur if cur else (HAND.get('Card_Name/' + name, (None, None))[0] if 'Card_Name/' + name in HAND else None)
                if cur is None: cur = orig_raw  # TermOr → OfficialCurrent exact key
            else:
                # CardText.Name(c) 英文档：Name(c.Name) → TermOr("Card_Name/"+c.Name, c.Name) → 官方同键兜底
                # engine name 正常即显示串；不直接用官方 key（SAU57 因此丢尾空格）
                cur = c['name']
            if orig_raw == cur:
                cat, prio, action, note = '一致', '—', '无', ''
            else:
                if cid == 'SAU57' and lang == 'en':
                    cat, prio, action = '大小写标点', 'P2', '若要逐字节照原版：英文卡名改走官方 Card_Name/<id>（保留尾随空格）；不可见，可接受不改'
                    note = '仅尾随一个 U+0020；中文名与语义一致。'
                else:
                    cat, prio, action = '待核', 'P1', '逐项复核'; note = ''
        rec = dict(cid=cid, name=name, field='卡名', lang=lang, orig=orig_plain, cur=cur, cat=cat, prio=prio,
                   repl_src='Core/CardText.cs:Name(CardDef) 844-902 → cards_engine.name/nameZh（非中英走 official_loc Card_Name/<id>）',
                   orig_src='官方 localization Card_Name/<id>（原版 RawCardScript.GetCardNameTerm/GetLocalizedCardName 2133-2188）',
                   action=action, note=note, raw_orig=orig_raw, raw_cur=cur)
        rows.append(rec); stats['pool'][('name', lang, cat)] += 1
        if cat not in ('一致',) and prio != '边界': affected_cards[cid].add(('卡名', cat, prio))

    # ---------------- 卡面正文 ----------------
    key = desc_key(c, raw)
    for lang in ('zh', 'en'):
        zh = lang == 'zh'
        orig_raw = LOC[lang][IDX[key]] if key in IDX else None
        orig_plain = R.plain(R.rewrite_marks(orig_raw, zh)) if orig_raw is not None else None
        cur_plain, core, seg, body, used_off, parts = current_face(c, raw, lang, zh)
        # collect actually produced link ids from runtime markup for tooltip impact
        for m in re.finditer(r'<link=([^>]+)>', seg + core):
            lid = m.group(1); link_cards[lid][lang].add(cid); link_occ[(lid, lang)] += 1
        if orig_raw is None:
            if cid in ('ASH61', 'TL61'):
                cat, prio = '官方无描述键（白板单位）', '边界'
                action = '不施工：原版 RawCardScript 无 desc 引用/无技能树，官方 I2 无 Card_Description/<id>；复刻 desc 空，显示无规则文字。'
                note = 'ASH61 Weapons Platform / TL61 Stranded Termagant：两版数据都是无描述白板单位；原版缺键时 I2 返回空还是键名未在闭服客户端实拍，边界不计命中率。'
            else:
                cat, prio = '官方缺键（隐藏内部卡）', '边界'
                action, note = '不作公开卡面文案；隐藏附魔模板两版都无 Card_Description/<id>', '原版官方表无键；复刻回落 cards_engine 空串/旧值，不进公开上屏。'
            stats['pool']['boundary'] += 1
        elif orig_plain == cur_plain:
            cat, prio, action, note = '一致', '—', '无', ''
            if cid == 'GOF27' and zh:
                note = '两版最终文本都含官方中文行自带的未解析 [[盔甲]]/[[震荡的]]/[[不稳定]]/[[集结]]（原版源缺陷，不计复刻差异）。'
            if cid == 'GOF8':
                note = 'cards_engine.desc/descZh 为空，运行时走官方 [[tide]] 2 → 潮汐 2，显示正确。'
        else:
            # 已知三类真差异
            if cid == 'AM72':
                cat, prio = '错词（有意偏离官方表）', 'P0'
                action = 'FaceTextFull 的 OfficialFaceTextWhitelist 去掉 AM72（或整表清空），走官方 Card_Description/AM72；同步改钉 PnP 的测试。'
                note = '复刻为贴 PnP 印刷卡保留白名单，读 cards_engine 的旧显示正文；原版数字客户端官方表是 [[slay]]/Slay。效果关键词被改成 Strike/攻击，语义不同。'
            elif cid == 'GOF76':
                cat, prio = '多余（复刻补印关键词）', 'P1'
                action = '用官方正文时不要前置 KeywordSegment 的合成段（至少对 GOF76 抑制 stomp）；若要保留 PnP 补印，应由用户拍板“数字原版优先”还是“印刷卡优先”。'
                note = '官方 en/zh 两列都只有 [[talent]]…；复刻 KeywordSegment 因 keywords 含 Stomp 且正文未声明，额外补了图标+词。'
            elif cid == 'GOF27' and zh:
                cat, prio = '多余（复刻补印关键词）', 'P1'
                action = '同 GOF76：官方正文路径不补 talent；另把官方 zh 行损坏单列上报（修复中文需人工，不可自译）。'
                note = '官方 zh 行本身是坏的（含 4 个中文伪 token，缺 Talent 行）；复刻仍读它，又补了「才能。」前缀。英文原文正常。'
            else:
                cat, prio, action, note = '待核', 'P1', '逐项复核', ''
            affected_cards[cid].add(('卡面正文', cat, prio))
        rec = dict(cid=cid, name=name, field='卡面正文', lang=lang, orig=orig_plain, cur=cur_plain, cat=cat, prio=prio,
                   repl_src='Battle/BattleDriver.cs:28502-28579 FaceTextFull → CardIcons.RewriteMarks → CardText.KeywordSegment(325-445) → CardIcons.Rewrite(292-501)',
                   orig_src='官方 localization ' + key + '（原版 RawCardScript.GetLocalizedCardDesc 2317-2349 + SupportMethods.ModifyLocalization）',
                   action=action, note=note, raw_orig=orig_raw, raw_cur='SEG=' + seg + ' || CORE=' + core)
        rows.append(rec); stats['pool'][('正文', lang, cat)] += 1
        if used_off is False and cat == '一致' and cid not in ('GOF8',):
            desc_fallback_warn.append(cid + ':' + lang)

    # ---------------- 副标题（兵种/法术类型） ----------------
    ok = orig_race_key(c, raw); rk = repl_race_key(c)
    for lang in ('zh', 'en'):
        ov = race_val(ok, lang); rv = race_val(rk, lang)
        # replica hand overrides official
        if rk in RACE_HAND: rv = RACE_HAND[rk][0 if lang == 'zh' else 1]
        if ov is None and rv is None:
            cat, prio, action, note = '一致', '—', '无', '原版 spellType=0 / 复刻 spellTypeKnown&&==0，两版都不显示此副标题行。'
        elif ov == rv:
            cat, prio, action, note = '一致', '—', '无', ''
        else:
            cat, prio = '错译/错卡文本（子类型）', 'P1'
            action = '把 cards_engine.json 的 BL1 subtype 改回 Daemon（修 gen_cards_engine 的 subtype 来源/cardface_fixes，再重生成）；或渲染时 unit 副标题直接取 raw.keyword 对应枚举，不用手填 subtype。'
            note = '原版 cardType=0 → Card_Race/枚举名(raw.keyword=40→Daemon→恶魔/Daemon)；复刻印 d.subtype=Infantry→步兵/Infantry。其余 1128 张该行/空白逐张一致。'
            affected_cards[cid].add(('副标题', cat, prio))
        rows.append(dict(cid=cid, name=name, field='副标题(兵种/类型)', lang=lang, orig=ov, cur=rv, cat=cat, prio=prio,
                         repl_src='Battle/BattleDriver.cs:28431-28441 ToCardData → Core/CardView.cs:5401 SubtypeLine / 5489 RaceTerm / 14250 TacticSubtypeLineShown（data: cards_engine.subtype）',
                         orig_src='RawCardScript.cardRaceTextReferenceId/cardType/keyword/spellType → GameStaticData.CardRaceToString → MinionRaceToString → I2 Card_Race/<enum>',
                         action=action, note=note, raw_orig=ok, raw_cur=rk))
        stats['pool'][('副标题', lang, cat)] += 1

    # ---------------- 风味文本 ----------------
    lk = 'Warlord_Lore/' + cid
    for lang in ('zh', 'en'):
        ov = LOC[lang][IDX[lk]] if lk in IDX else None
        row = LORE.get(lk); rv = None
        if row is not None:
            rv = row.get('zh') if lang == 'zh' else row.get('en')
        if ov is None and rv is None:
            cat, prio, action, note = '一致', '—', '无', '当前官方表也无 Warlord_Lore/<id>（原版 SetCardLore 空串隐藏底板；复刻同样隐藏）。'
            lore_absent.append(cid)
        elif ov == rv:
            cat, prio, action, note = '一致', '—', '无', ''
        else:
            cat, prio, action, note = '待核', 'P1', '以官方 Warlord_Lore/<id> 覆盖 lore_zh+en.json', ''
            affected_cards[cid].add(('风味文本', cat, prio))
        rows.append(dict(cid=cid, name=name, field='风味文本(Lore)', lang=lang, orig=ov, cur=rv, cat=cat, prio=prio,
                         repl_src='Resources/lore_zh+en.json → Core/Loc.cs:3369 Lore / 339? LoreTerm → Battle/CardDisplayWindow.cs:1711 RefreshLore · Shell/CardDetailPopup.cs:2229',
                         orig_src='I2 ' + lk + '（原版 RawCardScript.GetLocalizedFlavourText 2351-2361 → CardDisplayWindow.SetCardLore）',
                         action=action, note=note, raw_orig=ov, raw_cur=rv))
        stats['pool'][('风味', lang, cat)] += 1

    # ---------------- 阵营行 ----------------
    fak = 'Armies/' + c.get('faction', '')
    for lang in ('zh', 'en'):
        ov = LOC[lang][IDX[fak]] if fak in IDX else None
        hv = HAND.get(fak)
        # replica CardText.Faction→TermOr(Armies/<faction>) — hand first, then official same key
        # hand may use English "Orks" while official en same; compare both
        rv = hv[0 if lang == 'zh' else 1] if hv else ov
        if ov == rv: cat, prio, action, note = '一致', '—', '无', ''
        else: cat, prio, action, note = '待核', 'P1', '对齐官方 Armies/<枚举名>', ''
        rows.append(dict(cid=cid, name=name, field='阵营', lang=lang, orig=ov, cur=rv, cat=cat, prio=prio,
                         repl_src='Core/CardText.cs:827 Faction → Core/Loc.cs 手写 Armies/<faction>（缺则官方）',
                         orig_src='GameStaticData.ArmyToLocalizedString → I2 Armies/<army enum>',
                         action=action, note=note, raw_orig=fak, raw_cur=hv))
        stats['pool'][('阵营', lang, cat)] += 1
        if cat != '一致': affected_cards[cid].add(('阵营', cat, prio))

print('pool field rows', len(rows), 'diffs', sum(1 for r in rows if r['prio'] in ('P0','P1','P2')), 'boundary', sum(1 for r in rows if r['prio']=='边界'))

# ======================================================================
# 2) 进攻/环境卡 39（不属 cards_engine 池；另一张运行时表）
# ======================================================================
ENV, MD5_ENV, SIZE_ENV = W.load_json(W.RES_RE + '/offensive_env_cards.json')
env_rows = []
env_stats = collections.Counter()
for c in ENV['cards']:
    cid = c['id']; name = c['name']
    for field, prefix, keyf, loclang in [('卡名','Card_Name/','name','en'),('卡名','Card_Name/','nameZh','zh'),('卡面正文','Card_Description/','desc','en'),('卡面正文','Card_Description/','descZh','zh')]:
        lang = 'zh' if loclang == 'zh' else 'en'
        key = prefix + cid
        ov = LOC[lang][IDX[key]] if key in IDX else None
        rv = c.get(keyf)
        ok = ov == rv
        cat = '一致' if ok else ('官方缺键' if ov is None else '旧译/异文（待核）')
        prio = '—' if ok else ('边界' if ov is None else 'P1')
        env_rows.append(dict(cid=cid, name=name, field='环境卡·' + field, lang=lang, orig=ov, cur=rv, cat=cat, prio=prio,
                             repl_src='RuleEngine/Resources/offensive_env_cards.json → CardDatabase.OffensiveEnvCards（第二张表；不经 cards_engine）',
                             orig_src='官方 ' + key,
                             action='无' if ok else '对齐官方', note='环境效果卡/进攻卡：官方 39 张、showInCollectionOptions=0，不进收藏/组牌；原版运行时可作为战场环境卡显示。', raw_orig=ov, raw_cur=rv))
        env_stats[(field, lang, cat)] += 1

# ======================================================================
# 3) 数据层旧列（未上屏）逐卡对照
# ======================================================================
legacy_rows = []; legacy_stats = collections.Counter()
for c in BASE:
    cid = c['id']; raw = RAWMAP[cid]; key = desc_key(c, raw)
    for lang, fld, loclang in [('en','desc','en'),('zh','descZh','zh')]:
        ov = LOC[loclang][IDX[key]] if key in IDX else None
        rv = c.get(fld)
        if ov is None:
            cat = '官方缺键（白板单位/隐藏内部卡）'
        elif (rv if rv is not None else '') == ov:
            cat = '一致'
        elif rv is None or rv == '':
            cat = '缺失'
        else:
            if re.search(r'\[(Attack|Melee|Ranged|Spirit Stone|Faith|Health|[A-Z][A-Za-z ]+)\]', rv or ''): cat = '旧版自译/OCR（含旧[]记号）'
            elif lang == 'zh' and rv == c.get('desc'): cat = '旧版自译/未译英文'
            else: cat = '旧版自译/旧OCR异文'
        legacy_rows.append(dict(cid=cid, name=c['name'], field='cards_engine.' + fld, lang=lang, orig=ov, cur=rv, cat=cat,
                                repl_src='RuleEngine/Resources/cards_engine.json → CardDef.' + ('Desc' if fld=='desc' else 'DescZh') + '；正常上屏被 BattleDriver.FaceTextFull 官方表覆盖（AM72 白名单例外）；引擎 EffectText.Parse 仍只读 Desc',
                                orig_src='官方 ' + key + '（' + loclang + '）', action='不直接回滚此列（引擎解析输入）；只在展示层用官方，或另立 display 字段', note=''))
        legacy_stats[(fld, cat)] += 1
        if cat == '一致': legacy_stats[(fld, 'total')] += 1
# total per field
for fld in ('desc','descZh'):
    legacy_stats[(fld,'total')] = sum(v for (f,cat),v in legacy_stats.items() if f==fld and isinstance(cat,str) and cat not in ('total',))

# ======================================================================
# 4) 关键词 tooltip：原版 GetTraitTooltip vs TipText.Trait 静态复算
# ======================================================================
def kw_display(rawid, zh):
    t = 'Card_Trait/' + rawid.lower()
    if t in HAND: return HAND[t][0 if zh else 1]
    if t in OFFNAMES: return OFFNAMES[t]['zh' if zh else 'en']
    if t in IDX:
        v = LOC['zh' if zh else 'en'][IDX[t]]
        if v: return v
    return None

def kw_en(rawid):
    t = 'Card_Trait/' + rawid.lower()
    if t in HAND: return HAND[t][1]
    return rawid[:1].upper() + rawid[1:] if rawid else rawid

def replica_tip(rawid, zh):
    lang = 'zh' if zh else 'en'
    disp = kw_display(rawid, zh); en = kw_en(rawid)
    title = disp if disp else en
    ann = False
    if disp and en and disp != en:
        title = HAND['Tips/Trait/TitleWithEn'][0 if zh else 1].replace('{0}', disp).replace('{1}', en); ann = True
    canon = R.key_of(rawid)
    row = TIPS.get(canon)
    if row is None:
        body = HAND['Tips/Trait/NoRulebookEntry'][0 if zh else 1]
        return title, body, canon, None, 'missing_row', ann, disp, en
    body = row['bodyZh'] if zh else row['bodyEn']
    if not body: body = row['bodyEn'] if zh else row['bodyZh']
    if body and '[[' in body or body and '((' in body or body and '$$' in body:
        body = R.rewrite_marks(body, zh)
    body = R.plain(body) if body else body
    return title, body, canon, row.get('src'), 'row', ann, disp, en

# all links actually produced at runtime for pool zh/en
all_link_ids = set()
for lid in link_cards: all_link_ids.add(lid)
tip_rows = []; tip_stats = collections.defaultdict(collections.Counter); tip_diff_cards = collections.defaultdict(set)
for lid in sorted(all_link_ids, key=str.lower):
    if lid in ('melee','ranged'):
        # numeric-stat link: TipText.ByLink special-cases these; compare to official Tips/* hand which equals official loc
        for lang in ('zh','en'):
            k = 'Tips/' + ('MeleeAttackTip' if lid == 'melee' else 'RangedAttackTip')
            ov = LOC[lang][IDX[k]] if k in IDX else None
            # hand table value equals official verified separately
            rv = HAND[k][0 if lang=='zh' else 1]
            ok = ov == rv
            tip_rows.append(dict(lid=lid, canon='(stat link)', lang=lang, orig_title='（数值tooltip；非关键词）', cur_title='（复刻直接返回正文句；无独立标题）', title_cat='不适用（非 trait）', orig_body=ov, cur_body=rv, body_cat='一致' if ok else '待核', cat='一致（数值图标专用）' if ok else '待核', prio='—' if ok else 'P1', orig_src=k+'（官方）', repl_src='Core/Tooltip.cs:1161 ByLink → TipText.Melee/Ranged（手写表）', n_en=len(link_cards[lid]['en']), n_zh=len(link_cards[lid]['zh'])))
            tip_stats[lang]['stat_consistent' if ok else 'stat_diff'] += 1
        continue
    canon = R.key_of(lid)
    for lang in ('zh','en'):
        zh = lang == 'zh'
        rowt = LOC['zh' if zh else 'en'][IDX['CardTraitDescription/' + lid]] if ('CardTraitDescription/' + lid) in IDX else None
        ot_raw = LOC['zh' if zh else 'en'][IDX['Card_Trait/' + lid]] if ('Card_Trait/' + lid) in IDX else None
        ot = ot_raw
        ob = R.plain(R.rewrite_marks(rowt, zh)) if rowt is not None else None
        rt, rb, canon, src, state, ann, disp, en = replica_tip(lid, zh)
        tcat = '一致' if rt == ot else ('多余（标题附英文括注）' if ann and disp and ot and ot in rt else ('错译/英文残留（标题）' if (rt == lid or rt == canon) else '错译/异文（标题）'))
        if rb == ob: bcat = '一致'
        elif state == 'missing_row': bcat = '缺失（无条目占位）'
        else: bcat = '错译/错正文（映射到别的词条）'
        # overall category / priority
        if state == 'missing_row':
            cat, prio = '缺失（tooltip 无词条，回退自造占位）+标题英文残留', 'P0'
            action = '直接按官方枚举名取 Card_Trait/%s 与 CardTraitDescription/%s（补成官方词条，勿再用规则书占位句）。' % (lid, lid)
        elif bcat != '一致':
            cat, prio = '错词/错正文（映射到 darkpact 的通则）', 'P0'
            action = 'markOfSlaanesh 不要经 Badges.KeyOf 折成 darkpact；按原版枚举名独立取 Card_Trait/CardTraitDescription 的 markOfSlaanesh（Dark Pact of Excess / 过度黑暗契约，+2近战远程）。'
        elif tcat.startswith('错译') and ann:
            cat, prio = '错译（zh 标题用旧手写词）+多余括注', 'P2'
            action = '按原始枚举名直取官方 Card_Trait/cantAttack=不能攻击/Can\'t Attack；并去掉英文括注。'
        elif tcat.startswith('错译'):
            cat, prio = '错译/英文残留（标题大小写归一化失败）', 'P0'
            action = '标题按原始 link id 精确取官方 Card_Trait/%s（zh=%s / en=%s），不要先 ToLower 再查。' % (lid, ot, ot)
        elif tcat.startswith('多余'):
            cat, prio = '多余（中文标题附加英文括注）' if zh else '多余（英文标题附加非官方括注）', 'P1'
            if lid in ('frenzied','rage') and not zh:
                action = 'TipText.Trait 不要用 KeywordDisplay(原始枚举名)+KeywordEn 拼括注；frenzied/rage 官方标题已是 Destroyer/Penitence。'
            else:
                action = '去掉 Tips/Trait/TitleWithEn 的「中文（English）」括注；原版 TraitNameToStringNoImage(enum,true) 只印本地化标题。'
        else:
            cat, prio, action = '一致', '—', '无'
        if prio in ('P0','P1','P2'):
            for cc in link_cards[lid][lang]: tip_diff_cards[cc].add((prio, cat))
        tip_rows.append(dict(lid=lid, canon=canon, lang=lang, orig_title=ot, cur_title=rt, title_cat=tcat,
                             orig_body=ob, cur_body=rb, body_cat=bcat, cat=cat, prio=prio,
                             orig_src='官方 Card_Trait/%s + CardTraitDescription/%s（TextTooltipController.GetTraitTooltip → GameStaticData.GetTraitDesc）' % (lid, lid),
                             repl_src='Core/Tooltip.cs:1188 TipText.Trait → KeywordDisplay/KeywordEn + trait_tips[Badges.KeyOf(%s)=%s] src=%s' % (lid, canon, src),
                             action=action, n_en=len(link_cards[lid]['en']), n_zh=len(link_cards[lid]['zh'])))
        tip_stats[lang][prio] += 1; tip_stats[lang][cat] += 1

# ======================================================================
# 5) 主动技能 / 目标提示 词条审计（同一官方表，运行时渲染）
# ======================================================================
abl_rows = []; abl_stats = collections.Counter(); abl_issues = []
for c in BASE:
    cid = c['id']; ref = c.get('activeAbilityTextReferenceId') or ''
    if not (c.get('hasActiveAbility') == 1 or ref): continue
    key = 'Card_Abilities/' + (ref or cid)
    for lang in ('en','zh'):
        zh = lang == 'zh'
        raw = LOC[lang][IDX[key]] if key in IDX else None
        if raw is None:
            cat, prio, orig_plain, cur_plain = '官方缺词条（两版同缺）', '边界', None, None
            abl_stats['missing'] += 1
        else:
            orig_plain = R.plain(R.rewrite_marks(raw, zh)); cur_plain = orig_plain
            resid = re.findall(r'\[\[.*?\]\]|\(\(.*?\)\)|\$\$.*?\$\$', R.rewrite_marks(raw, zh))
            if resid:
                cat, prio = '官方源坏模板（复刻渲染后残留标记）', 'P1'
                abl_stats['residue'] += 1; abl_issues.append((cid, c['name'], lang, key, resid))
            else:
                cat, prio = '一致', '—'; abl_stats['consistent'] += 1
        abl_rows.append(dict(cid=cid, name=c['name'], key=key, lang=lang, orig=orig_plain, cur=cur_plain, cat=cat, prio=prio,
                             raw=raw, note=('复刻 AbilityText.Term/RewriteMarks；原版 GetLocalizedAbilityDesc + ModifyLocalization' if raw is not None else '官方两者均无 Card_Abilities/SOR66；原版/复刻都取不到正式技能文本')))

# targeting refs: only nonzero refs invoke localized prompt
tgt_stats = collections.Counter(); tgt_issues = []
for c in BASE:
    ref = c.get('targetingTextReferenceId') or ''
    if not ref: continue
    key = 'Card_Targeted/' + ref
    for lang in ('en','zh'):
        if key not in IDX: tgt_stats['missing'] += 1; tgt_issues.append((c['id'],lang,'MISSING')); continue
        raw = LOC[lang][IDX[key]]; out = R.rewrite_marks(raw, lang=='zh')
        resid = re.findall(r'\[\[.*?\]\]|\(\(.*?\)\)|\$\$.*?\$\$', out)
        if resid: tgt_stats['residue'] += 1; tgt_issues.append((c['id'],lang,resid))
        else: tgt_stats['ok'] += 1

# ======================================================================
# 6) 写出 TSV
# ======================================================================
main_header = ['cardId','名称','字段','语言','原版原文(en/zh)','复刻现值','差异类别','优先级','复刻出处','原版出处','建议动作','备注','原版原始词条','复刻原始串']
write_tsv(os.path.join(OUT, 'card_text_diff.tsv'), main_header,
          [[r['cid'], r['name'], r['field'], r['lang'], r['orig'], r['cur'], r['cat'], r['prio'], r['repl_src'], r['orig_src'], r['action'], r['note'], r['raw_orig'], r['raw_cur']] for r in rows])
write_tsv(os.path.join(OUT, 'env_card_text_diff.tsv'), main_header,
          [[r['cid'], r['name'], r['field'], r['lang'], r['orig'], r['cur'], r['cat'], r['prio'], r['repl_src'], r['orig_src'], r['action'], r['note'], r['raw_orig'], r['raw_cur']] for r in env_rows])
write_tsv(os.path.join(OUT, 'data_layer_legacy_diff.tsv'),
          ['cardId','名称','字段','语言','官方现值','cards_engine旧值','类别','复刻出处','原版出处','建议'],
          [[r['cid'], r['name'], r['field'], r['lang'], r['orig'], r['cur'], r['cat'], r['repl_src'], r['orig_src'], r['action']] for r in legacy_rows])
write_tsv(os.path.join(OUT, 'trait_tooltip_diff.tsv'),
          ['linkId','复刻规范键','语言','原版标题','复刻标题','标题差异','原版正文','复刻正文','正文差异','差异类别','优先级','原版条目来源','复刻取值路径','英文受影响卡数','中文受影响卡数','建议动作'],
          [[r['lid'], r.get('canon',''), r['lang'], r['orig_title'], r['cur_title'], r.get('title_cat',''), r['orig_body'], r['cur_body'], r.get('body_cat',''), r['cat'], r['prio'], r['orig_src'], r['repl_src'], r['n_en'], r['n_zh'], r.get('action','')] for r in tip_rows])
write_tsv(os.path.join(OUT, 'ability_text_audit.tsv'),
          ['cardId','名称','词条键','语言','官方原版','复刻静态输出','类别','优先级','说明'],
          [[r['cid'], r['name'], r['key'], r['lang'], r['orig'], r['cur'], r['cat'], r['prio'], r['note']] for r in abl_rows])

# ======================================================================
# 7) 汇总 / 输入哈希 / 恢复方案
# ======================================================================
def count_prefix(counter, prefix): return int(sum(v for k,v in counter.items() if isinstance(k, tuple) and len(k)==3 and k[0]==prefix))
pool_total = len(rows)
pool_diff_rows = [r for r in rows if r['prio'] in ('P0','P1','P2')]
pool_boundary_rows = [r for r in rows if r['prio']=='边界']
pool_consistent = sum(1 for r in rows if r['cat']=='一致')
by_prio = collections.Counter(r['prio'] for r in rows)
by_cat = collections.Counter(r['cat'] for r in rows)
by_field_lang = collections.defaultdict(collections.Counter)
for r in rows: by_field_lang[r['field'] + '/' + r['lang']][r['cat']] += 1
env_total = len(env_rows); env_consistent = sum(1 for r in env_rows if r['cat']=='一致'); env_diff = sum(1 for r in env_rows if r['prio'] in ('P0','P1','P2'))
legacy_summary = {}
for fld in ('desc','descZh'):
    legacy_summary[fld] = {k[1]: int(v) for k,v in legacy_stats.items() if k[0]==fld and isinstance(k[1], str)}

inputs = [
    W.RES_RE + '/cards_engine.json', W.RES_RE + '/cards_truth.json', W.RES_RE + '/offensive_env_cards.json',
    W.RES_CP + '/official_loc_13lang.json', W.RES_CP + '/official_names.json', W.RES_CP + '/lore_zh+en.json', W.RES_CP + '/trait_tips.json',
    W.RES_CP + '/Fonts/Warpforge Trait TextSprites.asset', W.RAW_ALL, W.OFFICIAL_SRC,
    W.CP + '/Core/CardText.cs', W.CP + '/Core/CardIcons.cs', W.CP + '/Core/Badges.cs', W.CP + '/Core/Tooltip.cs', W.CP + '/Core/CardView.cs',
    W.CP + '/Core/Loc.cs', W.CP + '/Core/AbilityText.cs', W.CP + '/Battle/BattleDriver.cs', W.CP + '/Battle/SkillPanel.cs', W.CP + '/Battle/CardDisplayWindow.cs',
    W.CP + '/Shell/CardDetailPopup.cs', W.RE + '/Data/CardDatabase.cs', W.RE + '/Data/StarterCards.cs', W.RE + '/Core/CardDef.cs',
    'd:/2/tools/decomp_full/GameStaticData__CardRaceToString.c', 'd:/2/tools/decomp_full/GameStaticData__MinionRaceToString.c',
    'd:/2/tools/decomp_full/RawCardScript__GetLocalizedCardDesc.c', 'd:/2/tools/decomp_full/GameStaticData__GetTraitDesc.c',
    'd:/2/tools/decomp_full/TextTooltipController__GetTraitTooltip.c', 'd:/2/tools/decomp_full/RawCardScript__GetLocalizedCardDescWithLineBreak.c',
]
input_hashes = []
for p in inputs:
    if not os.path.exists(p):
        input_hashes.append(dict(path=p, missing=True)); continue
    input_hashes.append(dict(path=p.replace('\\','/'), bytes=os.path.getsize(p), md5=md5(p), sha256=sha256(p)))

# independent integrity check: replica official_loc vs decoded source terms
_SRC, _, _ = W.load_json(W.OFFICIAL_SRC)
_srclangs = _SRC['_langs']; _terms = _SRC['terms']; _valdiff = 0
for i, k in enumerate(LOC['keys']):
    t = _terms.get(k)
    if t is None: _valdiff += 1; continue
    for j, l in enumerate(_srclangs):
        if LOC[l][i] != t[j]: _valdiff += 1
_ref_mismatch = []
for c in BASE:
    fr = RAWMAP[c['id']]['full_raw']
    for f in ('cardDescriptionTextReferenceId','activeAbilityTextReferenceId','targetingTextReferenceId'):
        if (c.get(f) or '') != (fr.get(f) or ''): _ref_mismatch.append((c['id'], f, c.get(f), fr.get(f)))
summary = {
    'generatedAt': datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S'),
    'scope': {
        'truthPriority': '原始解包 allcards RawCardScript（d:/2 派生 cards_raw）+ 官方 I2 13语言当前表（d:/4 数据/游戏数据/官方本地化_13lang.json，已核 10862×13 与 Resources 逐值相等）',
        'notUsedAsTruth': ['E:/warpforge 离线 mod 数据（仅备查；机械教等改动不混入原版基准）'],
        'official13_md5': MD5_LOC, 'official13_source_value_differences': _valdiff, 'engine_ref_vs_raw_mismatches': _ref_mismatch,
        'cards_engine_count': len(ENG), 'raw_allcards_count': len(RAW), 'pool_original_count': len(BASE), 'synthetic_non_original_count': len(SYNTH),
        'synthetic_ids': CUSTOM_TRANSFORMS, 'offensive_env_count': len(ENV['cards']),
        'pool_categories': dict(collections.Counter(c['type'] for c in BASE)),
        'raw_only_count': len([x for x in RAW if x['uniqueId'] not in {c['id'] for c in ENG}]),
        'raw_only_note': '222 张不在 cards_engine：142+12 附魔/隐藏事件模板、39 进攻/环境卡（另表审）、19 教程/旧督军副本、2 其他隐藏单位/督军变体、10 教程/隐藏督军、3 隐藏非教程督军；不做收藏卡面基准。',
    },
    'pool_card_text': {
        'unit': 'field instances = card × field × language', 'cards': len(BASE), 'fields_per_card': ['卡名','卡面正文','副标题(兵种/类型)','风味文本(Lore)','阵营'],
        'languages': ['zh','en'], 'total_instances': pool_total,
        'exact_consistent_instances': pool_consistent, 'true_difference_instances': len(pool_diff_rows), 'boundary_unverifiable_instances': len(pool_boundary_rows),
        'hit_rate_exact_including_n': round(pool_consistent / pool_total * 100, 4),
        'hit_rate_exact_excluding_boundary': round(pool_consistent / (pool_total - len(pool_boundary_rows)) * 100, 4),
        'by_priority': dict(by_prio), 'by_category': dict(by_cat),
        'by_field_lang': {k: dict(v) for k,v in by_field_lang.items()},
        'cards_with_true_diff': sorted({r['cid'] for r in pool_diff_rows}),
        'cards_with_true_diff_count': len({r['cid'] for r in pool_diff_rows}),
        'cards_fully_exact_count': len(BASE) - len({r['cid'] for r in pool_diff_rows}) - len(set(missing_name_cards)) - len({'ASH61','TL61'}),
        'cards_boundary_hidden_missing_official': sorted(set(missing_name_cards)),
        'cards_official_no_lore_count': len(set(lore_absent)),
        'blank_units_no_official_desc': ['ASH61','TL61'],
        'pool_public_displayable_cards': len(BASE) - len(set(missing_name_cards)),
        'diff_rows': [{k: r[k] for k in ('cid','name','field','lang','orig','cur','cat','prio','action','note')} for r in pool_diff_rows],
    },
    'offensive_env_cards': {'cards': len(ENV['cards']), 'instances': env_total, 'consistent': env_consistent, 'diff': env_diff, 'by_field_lang': {f'{k[0]}/{k[1]}/{k[2]}': v for k,v in env_stats.items()}},
    'all_original_visible_plus_env': {'instances': pool_total + env_total, 'consistent': pool_consistent + env_consistent, 'diff': len(pool_diff_rows) + env_diff, 'boundary': len(pool_boundary_rows)},
    'legacy_data_layer': {'note': 'cards_engine.desc/descZh 仍为旧 OCR/自译；FaceTextFull 正常用官方表覆盖，只有 AM72 白名单读旧展示值。引擎解析仍用 Desc，不可直接批量回滚。', 'stats': legacy_summary},
    'trait_tooltip': {'note': '按原版原始 enum link id 的官方 Card_Trait/CardTraitDescription 对照复刻 TipText.Trait 静态输出；1 行=1 link×1 语言。', 'rows': len(tip_rows),
                      'stats_by_lang': {k: dict(v) for k,v in tip_stats.items()},
                      'zh_priority': dict(collections.Counter(r['prio'] for r in tip_rows if r['lang']=='zh')),
                      'en_priority': dict(collections.Counter(r['prio'] for r in tip_rows if r['lang']=='en')),
                      'en_affected_cards': {k: sorted(v.get('en', [])) for k,v in link_cards.items()},
                      'zh_affected_cards': {k: sorted(v.get('zh', [])) for k,v in link_cards.items()},
                      'cards_with_any_zh_tip_diff': len({c for c in tip_diff_cards if any(True for _ in [0])}),
                      'tip_diff_cards_by_prio': {p: len({r['lang']+'|'+str(r['n_en'])+'|'+str(r['n_zh']) for r in tip_rows if False}) for p in []},
                      'link_occurrences': {f'{k[0]}|{k[1]}': v for k,v in sorted(link_occ.items())},
                      'missing_tip_rows_links': sorted([r['lid'] for r in tip_rows if r['lang']=='zh' and r['cat'].startswith('缺失')]),
                      'wrong_mapping_links': sorted(set(r['lid'] for r in tip_rows if r['cat'].startswith('错词/错正文'))),
                      }
    ,
    'active_ability_text': {'cards_reachable': len([c for c in BASE if c.get('hasActiveAbility')==1 or c.get('activeAbilityTextReferenceId')]), 'stats_lang_instances': dict(abl_stats), 'issues': [list(x) for x in abl_issues], 'missing_card_SOR66_note': '官方两语均无 Card_Abilities/SOR66；原版 GetLocalizedAbilityDesc 同样缺键，不是复刻新增差异。'},
    'targeted_text': {'cards_with_nonzero_ref': len([c for c in BASE if c.get('targetingTextReferenceId')]), 'lang_instances': dict(tgt_stats), 'issues': [list(x) for x in tgt_issues]},
    'unverified_static_boundary': [
        'BattleDriver.UnimplementedNotes / MechanismFails：keyword 分支已静态复算=0；tactic/defence 的 EffectText.IsFullyParsed / OpHasMechanism 需完整解析器，未在静态审计中证明是否为 0。若运行时会追加「效果本版结算不了*/效果本版没作用*」属于复刻自创星号，需实机或引擎测试确认。',
        '其他 11 种语言的运行时逐卡输出未纳入 11290 基准（数据表 10862×13 与源逐值一致；中英已硬对比）。',
        'TMP 实际排版/缺字（动态字体、sprite 缺失到字形级）未跑游戏截图，只静态核对 m_SpriteCharacterTable 名字存在。',
        '原版 I2 缺词条时原版 UI 的精确兜底串（两张隐藏附魔模板、SW11/SW21 的 zh 坏键）未在闭服客户端实拍；复刻侧残留为静态确定。',
    ],
    'input_hashes': input_hashes,
}
# correct tip summary derivations
tip_cards_by_prio = collections.defaultdict(set)
for lid in link_cards:
    for lang in ('zh','en'):
        rs = [r for r in tip_rows if r['lid']==lid and r['lang']==lang]
        if rs and rs[0]['prio'] in ('P0','P1','P2'):
            tip_cards_by_prio[rs[0]['prio']].update(link_cards[lid][lang])
summary['trait_tooltip'].pop('tip_diff_cards_by_prio', None)
summary['trait_tooltip']['affected_cards_by_priority'] = {k: {'count': len(v), 'ids': sorted(v)} for k,v in tip_cards_by_prio.items()}
summary['trait_tooltip']['any_lang_affected_cards_count'] = len(set().union(*tip_cards_by_prio.values())) if tip_cards_by_prio else 0
summary['trait_tooltip']['zh_affected_cards_count'] = len(set().union(*[link_cards[lid]['zh'] for lid in link_cards if any(r['lid']==lid and r['lang']=='zh' and r['prio']!='—' for r in tip_rows)])) if any(r['lang']=='zh' and r['prio']!='—' for r in tip_rows) else 0

restore = {
    'schema': 'card_text_restore_plan/v1',
    'note': '只读审计给出的确定性恢复目标；未改任何正本。',
    'P0': [
        {'id':'AM72','file':'CardPresentation/Battle/BattleDriver.cs','anchor':'OfficialFaceTextWhitelist (约28497行)','current':'new HashSet<string> { "AM72" }','target':'去掉 AM72 白名单（空集），FaceTextFull 直接走官方 Card_Description/AM72。复刻现值 zh=攻击/strike、en=Strike；官方原版 zh=消灭/slay、en=Slay。官方 Card_Description/AM72、cards_engine.descZh 已含 [[strike]] 旧值；不要改官方表。同步移除/改写钉 PnP 白名单的断言。'},
        {'id':'tooltip:markOfSlaanesh','file':'CardPresentation/Core/Badges.cs + Core/Tooltip.cs','anchor':'Badges.SpriteKey 中 markOfSlaanesh→darkpact；TipText.Trait 的 canonical 查表','target':'markOfSlaanesh 独立取官方 Card_Trait/markOfSlaanesh=过度黑暗契约/Dark Pact of Excess、CardTraitDescription/markOfSlaanesh=赐予+2近战攻击和+2远程攻击/Give +2 Melee Attack and +2 Ranged Attack。'},
        {'id':'tooltip:markOfKhorne|markOfNurgle|markOfTzeentch','file':'CardPresentation/Resources/trait_tips.json + Core/Tooltip.cs','anchor':'TIPS 缺 key；回退 NoRulebookEntry','target':'从官方 Card_Trait/<enum> + CardTraitDescription/<enum> 直取（或用官方表重新生成这 3 行）；不要规则书占位句。'},
        {'id':'tooltip:questPoints','file':'CardPresentation/Resources/trait_tips.json + Core/Tooltip.cs','anchor':'Badges.KeyOf("questPoints")→lower questpoints 不在 TIPS；错误落到无条目，不是 quest 行','target':'按原始 enum id questPoints 直接取官方：任务进度/Quest Progress；为每赚取3点任务进度向卡组加一张秘密。'},
        {'id':'tooltip:markOfChaos','file':'CardPresentation/Core/Tooltip.cs','anchor':'TipText.Trait 的 CardText.KeywordDisplay(key)/KeywordEn(key) 先 ToLowerInvariant，查不到 camelCase 官方键','target':'标题按原始 enum id 精确取官方 Card_Trait/markOfChaos=黑暗契约/Dark Pact（正文现已正确）。'},
    ],
    'P1': [
        {'id':'BL1','file':'RuleEngine/Resources/cards_engine.json（生成器侧同步修）','current':{'subtype':'Infantry','keyword':40},'target':{'subtype':'Daemon'},'why':'原版 CardRaceToString: cardType=0 → ((Keyword)raw.keyword).ToString()=Daemon → Card_Race/Daemon → 恶魔 / Daemon；复刻目前显示 步兵 / Infantry。'},
        {'id':'tooltip:zh-title-parenthetical（全量）','file':'CardPresentation/Core/Tooltip.cs','anchor':'TipText.Trait: if disp != en then Loc.T("Tips/Trait/TitleWithEn").Replace(...)','target':'中文标题只印官方本地化名；去掉英文括注。英文 frenzied/rage 也不要拼 "Destroyer (Frenzied)" / "Penitence (Rage)"。'},
        {'id':'GOF76','file':'CardPresentation/Battle/BattleDriver.cs FaceTextFull（或 KeywordSegment 调用点）','current':'官方正文前补 Stomp./践踏。','target':'官方正文路径不前置合成 seg；若要保留印刷卡补印，需用户明确放弃“数字原版优先”。'},
        {'id':'GOF27','file':'同上；另官方 zh 源行损坏单列','current':'官方 zh 坏行前再补 才能。','target':'去掉补印；官方 zh 坏行需人工官方翻译修复（不能自译冒充）。'},
    ],
    'P2': [
        {'id':'SAU57','lang':'en','file':'CardPresentation/Core/CardText.cs:Name(CardDef)','current':'Tomb World','target':'Tomb World （官方 Card_Name/SAU57 末尾一个空格）','note':'仅空白；若改为英文档也读官方 Card_Name/<id> 则自动一致。“一致率”硬断言可用逐字节；不强求可见修复可记可接受。'},
        {'id':'tooltip:cantAttack','lang':'zh','file':'Tooltip.cs/Card_Trait/cantattack 手写表','current':'无法攻击','target':'不能攻击（官方 Card_Trait/cantAttack zh；en Can\'t Attack 已一致）'},
    ],
    'source_defects_not_replica_drift': [
        {'id':'GOF27','lang':'zh','official':'[[盔甲]] 2<br>[[震荡的]]<br>[[不稳定]] [[集结]]: ((Stun_a_random_enemy))','note':'官方 zh 是中文伪 token，复刻与原文一致保留；修复刻≠修官方。'},
        {'id':'SW11 / SW21','file':'Card_Abilities/SW11 · SW21 zh','note':'官方 zh 把模组键翻成中文 ((近战攻击图标x,+3)) 等，复刻渲染后残留 raw ((…))；英文正常。需补官方正确的 zh 模板或回退英文，不能猜。'},
        {'id':'官方未译/异文','note':'Card_Description 多行 zh==en 或 zh 数值异 en（如 EffectIdolatrous zh=易伤8 vs en=1）；属官方源，不是复刻可擅改；是否修需用户另行拍板。'},
    ],
}
with open(os.path.join(OUT, 'summary.json'), 'w', encoding='utf-8') as f: json.dump(summary, f, ensure_ascii=False, indent=2)
with open(os.path.join(OUT, 'restore_plan.json'), 'w', encoding='utf-8') as f: json.dump(restore, f, ensure_ascii=False, indent=2)
# hashes of outputs/scripts
outs = []
for d in ('scripts', 'out'):
    p = os.path.normpath(os.path.join(HERE, '..', d))
    for fn in sorted(os.listdir(p)):
        fp = os.path.join(p, fn)
        if os.path.isfile(fp) and fn != 'artifact_hashes.json': outs.append(dict(path=fp.replace('\\','/'), bytes=os.path.getsize(fp), md5=md5(fp), sha256=sha256(fp)))
with open(os.path.join(OUT, 'artifact_hashes.json'), 'w', encoding='utf-8') as f: json.dump(outs, f, ensure_ascii=False, indent=2)

print('boundary details', [(r['cid'],r['field'],r['lang']) for r in pool_boundary_rows]); print('missing name cards',missing_name_cards)
print('POOL rows', pool_total, 'consistent', pool_consistent, 'diff', len(pool_diff_rows), 'boundary', len(pool_boundary_rows), 'byPrio', dict(by_prio))
print('ENV', env_total, env_consistent, env_diff)
print('LEGACY', legacy_summary)
print('TIP rows', len(tip_rows), {k:dict(v) for k,v in tip_stats.items()})
print('TIP affected by prio', {k:len(v) for k,v in tip_cards_by_prio.items()})
print('ABILITY', dict(abl_stats), 'issues', abl_issues, 'TARGET', dict(tgt_stats))
print('diff rows:')
for r in pool_diff_rows: print(' ', r['cid'], r['lang'], r['field'], r['prio'], r['cat'], '| orig=', repr(str(r['orig'])[:130]), '| cur=', repr(str(r['cur'])[:130]))
