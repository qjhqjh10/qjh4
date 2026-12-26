# -*- coding: utf-8 -*-
"""静态复算复刻的卡面关键词补印 / 官方记号渲染 / 徽章规则。
严格按 d:/4 现行源码逐行转写；无 Unity 运行时。输出为「模拟结果」，报告里标注非实机。"""
import re
import wf_data as w

CONST, PREFIXES, BODY, IMPL, _ = w.parse_keyword_tables()
HAND = w.parse_loc_hand()
ALIASES = w.parse_keyword_aliases()
SPRITES = w.load_sprites()
OFFNAMES, _, _ = w.load_official_names()
OFFLOC, OFFIDX, _, _ = w.load_loc()

SPRITE_KEY = {
    'frenzied': 'destroyer', 'rage': 'penitence', 'markOfChaos': 'darkpact',
    'concussive': 'concussion', 'markOfSlaanesh': 'darkpact',
}
NEVER_SUPPLEMENT = {'ephemeral'}
CARRIES = {'armour', 'blast', 'companion', 'ecstasy', 'markerlight', 'oath', 'regeneration',
           'sentry', 'shuriken', 'tide', 'vulnerable', 'huntmark'}


def key_of(s):
    if not s: return None
    s = re.sub(r'_?\d+$', '', s)
    if not s: return None
    if s in SPRITE_KEY: return SPRITE_KEY[s]
    return s.lower()


def norm_badge(s):
    return ''.join(ch.lower() for ch in s if ch.isalnum())


def normalize_kw(item):
    if not item: return None
    s = item.split(':', 1)[0].strip().lower()
    if not s: return None
    for a, t in PREFIXES:
        if s.startswith(a): return t
    return None


def has_number(item):
    return any(ch.isdigit() for ch in item.split(':', 1)[0])


def first_number(s):
    m = re.search(r'\d+', s)
    return int(m.group(0)) if m else 1


def parse_keywords(card):
    kws = {}
    num = set()
    for item in card.get('keywords', []) or []:
        name = normalize_kw(item)
        if name is None: continue
        printed = has_number(item)
        if not printed and name in kws:  # numSeen semantics: once a printed entry seen, unprinted ignored
            # parse: if a printed entry already seen for name skip; else overwrite
            pass
        # exact port
        # printed flag and numseen
        # implemented below with separate seen set
        pass
    # exact port with numSeen
    kws = {}; numSeen = set()
    for item in card.get('keywords', []) or []:
        name = normalize_kw(item)
        if name is None: continue
        printed = has_number(item)
        if not printed and name in numSeen: continue
        kws[name] = first_number(item.split(':', 1)[0])
        if printed: numSeen.add(name)
    for item in card.get('keywords', []) or []:
        if has_number(item):
            k = normalize_kw(item)
            if k is not None: num.add(k)
    if card.get('armour', 0) > 0:
        kws['armour'] = card['armour']
    return kws, num


def hand_get(term):
    v = HAND.get(term)
    return v


def keyword_zh(key):
    t = 'Card_Trait/' + key.strip().lower()
    v = HAND.get(t)
    return v[0] if v else None


def keyword_en(key):
    t = 'Card_Trait/' + key.strip().lower()
    v = HAND.get(t)
    if v: return v[1]
    s = key.strip()
    return s[:1].upper() + s[1:] if s else s


# ---- declarations / alias logic ----
QUOTED = re.compile(r'["“\']([^"”\']+)["”\']')


def ends_with_linebreak(hay, k):
    lt = hay.rfind('<', 0, k + 1)
    if lt < 0 or k - lt > 5: return False
    inner = hay[lt + 1:k].replace(' ', '').replace('/', '')
    return inner.lower() == 'br'


def is_declaration_at(hay, pos, ln):
    if pos > 0 and hay[pos - 1] == '[' and pos + ln < len(hay) and hay[pos + ln] == ']': return True
    for m in QUOTED.finditer(hay):
        if m.start(1) <= pos and pos + ln <= m.end(1): return True
    k = pos - 1
    while k >= 0 and hay[k] in ' \t': k -= 1
    if k < 0: return True
    if hay[k] in '.。．;；,，\n\r': return True
    return ends_with_linebreak(hay, k)


def declared_in_body(hay, word):
    if not hay or not word: return False
    i = 0; low = hay.lower(); wl = word.lower()
    while i <= len(hay) - len(word):
        p = low.find(wl, i)
        if p < 0: return False
        if is_declaration_at(hay, p, len(word)): return True
        i = p + 1
    return False


def declared_by_official_mark(hay, canonical):
    if not hay or not canonical: return False
    i = 0
    while i < len(hay) - 3:
        a = hay.find('[[', i)
        if a < 0: return False
        b = hay.find(']]', a + 2)
        if b < 0: return False
        tok = hay[a + 2:b].strip()
        if tok and key_of(tok).lower() == canonical.strip().lower(): return True
        i = b + 2
    return False


def already_in_hay(hay, key):
    for a in ALIASES.get(key, []):
        if declared_in_body(hay, a): return True
    return False


def carries_value(key, value, numeric_keys):
    k = norm_badge(key)
    if numeric_keys is not None and k in numeric_keys: return True
    if value >= 2: return True
    return k in CARRIES


def keyword_segment(card, zh, body):
    """Port of CardText.KeywordSegment. Returns (rendered_markup, [(key,word,colon)])."""
    kws, num = parse_keywords(card)
    hay = body or ''
    parts = []
    for key, val in kws.items():
        if key in NEVER_SUPPLEMENT: continue  # CanonicalKey(key) for canonical lowercase
        word = keyword_zh(key) if zh else keyword_en(key)
        if not word: continue
        if declared_in_body(hay, word): continue
        if declared_by_official_mark(hay, key): continue
        other = keyword_en(key) if zh else keyword_zh(key)
        if other and declared_in_body(hay, other): continue
        if zh and already_in_hay(hay, key): continue
        if val > 0 and carries_value(key, val, num): word += ' ' + str(val)
        # seen is by final word; duplicate final words suppressed
        if any(p[0] == word for p in parts): continue
        sprite = key  # Badges.SpriteOf: canonical name; short alias exists for all hand keys
        has_sprite = sprite in SPRITES
        if has_sprite:
            item = '<link=%s><nobr><sprite name="%s">%s</nobr></link>' % (key, sprite, word)
        else:
            item = '<link=%s><nobr>%s</nobr></link>' % (key, word)
        is_body = key in BODY
        item += ('：' if zh else ':') if is_body else ('。' if zh else '.')
        parts.append((word, item, key, is_body, has_sprite))
    if not parts: return '', []
    out = ''.join(p[1] for p in parts) if zh else ' '.join(p[1] for p in parts) + ' '
    return out, [(p[2], p[0], p[3], p[4]) for p in parts]


# ---- official markup renderer (zh/en; CardIcons.OfficialTerm / RewriteMarks) ----
def hand_exact(term): return HAND.get(term)


def official_term(term, zh):
    """zh/en path of CardIcons.OfficialTerm: hand table first, then official_names bulk (no direct lang13 for zh/en)."""
    if not term: return None
    v = HAND.get(term)
    if v is not None:
        s = v[0] if zh else v[1]
        return s or None
    v = OFFNAMES.get(term)
    if v is not None:
        s = v.get('zh' if zh else 'en')
        if s:
            # Loc.BulkOr: if value has official marks it rewrites them recursively
            if '[[' in s or '((' in s or '$$' in s:
                s = rewrite_marks(s, zh)
            return s or None
    return None


def norm_ident(s):
    return ''.join(ch.lower() for ch in s if ch.isalnum())


def trait_term_of(enum, zh):
    t = official_term('Card_Trait/' + enum, zh)
    if t: return t
    n = norm_ident(enum)
    if n and n != enum:
        return official_term('Card_Trait/' + n, zh)
    return None


RX_MOD = re.compile(r'\(\((.*?)\)\)')
RX_REF = re.compile(r'\$\$(.*?)\$\$')
RX_TRAIT = re.compile(r'\[\[(.*?)\]\]')


def rewrite_marks(text, zh):
    if not text: return text
    def mod(m):
        parts = m.group(1).split(',')
        term = official_term('Modular_Description/' + parts[0], zh)
        if not term: return m.group(0)
        if len(parts) > 1 and parts[1]: term = term.replace('{0}', parts[1])
        if len(parts) > 2 and parts[2]: term = term.replace('{1}', parts[2])
        # QuoteSprites: add quotes to <sprite name=X> (none expected in these)
        return term
    s = RX_MOD.sub(mod, text)
    def ref(m):
        t = official_term('Card_Name/' + m.group(1), zh)
        return t if t else m.group(0)
    s = RX_REF.sub(ref, s)
    def trait(m):
        name = m.group(1)
        term = trait_term_of(name, zh)
        sprite_name = 'Atlas_trait_icon_' + name
        has_sprite = sprite_name in SPRITES
        if not term and not has_sprite: return m.group(0)
        if not term:
            inner = name
        else:
            inner = '<nobr>' + (('<sprite name="%s">' % sprite_name) if has_sprite else '') + '<b>' + term + '</b></nobr>'
        return '<link=%s>%s</link>' % (name, inner)
    s = RX_TRAIT.sub(trait, s)
    # mana (N): no Mana0..8 in sprite asset -> left as-is
    for n in range(0, 9):
        mark = '(%d)' % n
        if mark in s and ('Mana%d' % n) in SPRITES:
            s = s.replace(mark, ' <sprite name="Mana%d">' % n)
    return s


def plain(markup):
    """Approximate final on-screen plain text: drop TMP tags, keep visible words."""
    if markup is None: return None
    s = re.sub(r'<br\s*/?>', '\n', markup)
    s = re.sub(r'</?(?:link|nobr|b|i|u|color|size|sup|sub|mark|sprite)[^>]*>', '', s)
    return s
