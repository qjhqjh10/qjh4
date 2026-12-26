# -*- coding: utf-8 -*-
"""只读加载复刻/原版数据 + 静态复算 CardText/Badges 的规则表。
不写正本；只读取 d:/4 / d:/2 的文件。"""
import json, re, os, hashlib

ROOT = 'd:/4/Unity/MyGame/Assets'
CP = ROOT + '/CardPresentation'
RE = ROOT + '/RuleEngine'
RES_CP = CP + '/Resources'
RES_RE = RE + '/Resources'
RAW_ALL = 'd:/4/Unity/资料/普查产出_1018/allcards_1350/cards_raw.json'
OFFICIAL_SRC = 'd:/4/Unity/数据/游戏数据/官方本地化_13lang.json'


def load_json(p):
    raw = open(p, 'rb').read()
    return json.loads(raw.decode('utf-8-sig')), hashlib.md5(raw).hexdigest(), len(raw)


def strip_cs_comments(src):
    """Remove // and /* */ comments while leaving string/char literals intact."""
    out = []; i = 0; n = len(src)
    while i < n:
        c = src[i]; d = src[i:i + 2]
        if d == '//':
            j = src.find('\n', i)
            if j < 0: break
            out.append('\n'); i = j + 1; continue
        if d == '/*':
            j = src.find('*/', i + 2)
            if j < 0: break
            out.append('\n' * src.count('\n', i, j + 2)); i = j + 2; continue
        if c == '@' and i + 1 < n and src[i + 1] == '"':
            j = i + 1; out.append(c); i += 1
            while i < n:
                if src[i] == '"':
                    if i + 1 < n and src[i + 1] == '"': out.append('""'); i += 2; continue
                    out.append('"'); i += 1; break
                out.append(src[i]); i += 1
            continue
        if c == '"' or c == "'":
            q = c; out.append(c); i += 1
            while i < n:
                ch = src[i]; out.append(ch); i += 1
                if ch == '\\' and i < n: out.append(src[i]); i += 1; continue
                if ch == q: break
            continue
        out.append(c); i += 1
    return ''.join(out)


def cs_unquote(s):
    # C# regular string escapes used in Loc.cs (common subset + \u)
    if s is None: return None
    return json.loads('"' + s.replace('\\\'', "'") + '"') if '\\' in s else s


def load_loc():
    d, md5, size = load_json(RES_CP + '/official_loc_13lang.json')
    return d, {k: i for i, k in enumerate(d['keys'])}, md5, size


def parse_loc_hand():
    raw = open(CP + '/Core/Loc.cs', encoding='utf-8-sig').read()
    s = strip_cs_comments(raw)
    pat = re.compile(r'\{\s*"([^"]+)"\s*,\s*new Entry\("((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\)\s*\}')
    out = {}
    for k, zh, en in pat.findall(s):
        out[k] = (cs_unquote(zh), cs_unquote(en))
    return out


def parse_keyword_tables():
    """Return constants, Prefixes[(alias,target)], BodyKeywords[set], Implemented[set]."""
    raw = open(RE + '/Core/CardDef.cs', encoding='utf-8-sig').read()
    s = strip_cs_comments(raw)
    a = s.index('public static class KeywordTable'); b = s.index('public static class TraitReachability')
    seg = s[a:b]
    const = dict(re.findall(r'public const string (\w+)\s*=\s*"([^"]*)"\s*;', seg))
    # extra constants from RuleCore / ConditionEval
    extra = {}
    for path in [RE + '/Core/RuleCore.cs', RE + '/Core/ConditionEval.cs']:
        t = strip_cs_comments(open(path, encoding='utf-8-sig').read())
        for m in re.finditer(r'public const string (\w+)\s*=\s*"([^"]*)"\s*;', t):
            extra.setdefault(m.group(1), m.group(2))
    resolver = {}
    resolver.update(extra); resolver.update(const)

    def resolve(tok):
        tok = tok.strip()
        if tok.startswith('"') and tok.endswith('"'): return tok[1:-1]
        tok = tok.split('.')[-1]
        if tok in resolver: return resolver[tok]
        return None

    # Prefixes block
    pa = seg.index('public static readonly string[][] Prefixes')
    pb = seg.index('public static string Normalize(string item)', pa)
    pblock = seg[pa:pb]
    prefixes = []
    unresolved = []
    for m in re.finditer(r'new\[\]\s*\{\s*"([^"]+)"\s*,\s*([^}]+?)\s*\}', pblock):
        alias, rhs = m.group(1), m.group(2).strip()
        val = resolve(rhs)
        if val is None: unresolved.append((alias, rhs))
        else: prefixes.append((alias, val))

    # BodyKeywords is in CardDef class
    ma = s.index('public static readonly string[] BodyKeywords')
    mb = s.index('};', ma)
    body = set()
    for tok in re.findall(r'KeywordTable\.(\w+)', s[ma:mb]):
        if tok in const: body.add(const[tok])

    # Implemented
    ia = s.index('public static readonly HashSet<string> Implemented')
    ib = s.index('};', ia)
    impl = set()
    for tok in re.findall(r'[A-Za-z_][A-Za-z0-9_\.]*', s[ia:ib]):
        if tok == 'Implemented': continue
        v = resolve(tok)
        if v is not None: impl.add(v)
    impl.update(re.findall(r'"([^"]+)"', s[ia:ib]))
    return const, prefixes, body, impl, unresolved


def parse_keyword_aliases():
    s = strip_cs_comments(open(CP + '/Core/CardText.cs', encoding='utf-8-sig').read())
    a = s.index('static readonly Dictionary<string, string[]> KeywordZhAliases')
    b = s.index('static bool AlreadyInHay', a)
    out = {}
    for m in re.finditer(r'\{\s*"([^"]+)"\s*,\s*new\[\]\s*\{([^}]+)\}\s*\}', s[a:b]):
        out[m.group(1)] = re.findall(r'"([^"]*)"', m.group(2))
    return out


def load_cards():
    eng, md5e, sizee = load_json(RES_RE + '/cards_engine.json')
    raw, md5r, sizer = load_json(RAW_ALL)
    return eng['cards'], md5e, sizee, raw['cards'], md5r, sizer


def load_official_names():
    d, md5, size = load_json(RES_CP + '/official_names.json')
    return {e['k']: e for e in d['entries']}, md5, size


def load_trait_tips():
    d, md5, size = load_json(RES_CP + '/trait_tips.json')
    return d['entries'], md5, size


def load_lore():
    d, md5, size = load_json(RES_CP + '/lore_zh+en.json')
    return {e['k']: e for e in d['entries']}, md5, size


def load_sprites():
    raw = open(RES_CP + '/Fonts/Warpforge Trait TextSprites.asset', encoding='utf-8-sig').read()
    # TMP_SpriteAsset: m_SpriteCharacterTable 的条目缩进 4 空格（2 空格的是 Material / 主资产 / Sprite 对象）
    names = set(re.findall(r'^    m_Name: (.+)$', raw, re.M))
    return names
