# -*- coding: utf-8 -*-
"""只读静态取证：解析 AssetRipper 导出的原版 prefab YAML，打印节点树（含 active/文本/I2 词条/脚本类）。
用法: python -I -X utf8 prefab_tree.py <prefab> [--depth N] [--root 名字子串] [--tsv out.tsv]
"""
import sys, re, io, os, json
import yaml

SCRIPTS = r"d:/2/tools/assetripper_out/ExportedProject/Assets/Scripts"

def guid_map():
    m = {}
    for base, _, files in os.walk(SCRIPTS):
        for f in files:
            if f.endswith('.cs.meta'):
                p = os.path.join(base, f)
                try:
                    t = io.open(p, encoding='utf-8', errors='ignore').read()
                except Exception:
                    continue
                mm = re.search(r'^guid:\s*([0-9a-f]+)', t, re.M)
                if mm:
                    m[mm.group(1)] = f[:-8]
    return m

UGUI_GUID = 'd3e719b59ab71ba3f6b398058c866280'
UGUI_FID = {
    '-765806418': 'Image', '-1254083943': 'AspectRatioFitter', '-405508275': 'HorizontalLayoutGroup',
    '-1200242548': 'ContentSizeFitter', '1297475563': 'VerticalLayoutGroup', '1679637790': 'LayoutElement',
    '1367256648': 'ScrollRect', '-146154839': 'Mask', '2109663825': 'Toggle?', '-2061169968': 'Selectable?',
    '1148083418': 'TMP_InputField?', '1980459831': 'CanvasGroup?',
}

def load(path):
    text = io.open(path, encoding='utf-8', errors='replace').read()
    parts = re.split(r'(?m)^--- !u!(\d+) &(\d+)\s*$', text)
    objs = {}
    # parts[0] header, then triples
    for i in range(1, len(parts), 3):
        cid, fid, body = parts[i], parts[i+1], parts[i+2]
        try:
            d = yaml.safe_load(body)
        except Exception as e:
            sys.stderr.write('yaml fail %s: %s\n' % (fid, e))
            continue
        if not isinstance(d, dict) or not d:
            continue
        typ = list(d.keys())[0]
        objs[fid] = (int(cid), typ, d[typ] or {})
    return objs

def ref(v):
    return str(v.get('fileID')) if isinstance(v, dict) and 'fileID' in v else None

def main():
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument('prefab')
    ap.add_argument('--depth', type=int, default=99)
    ap.add_argument('--root', default=None)
    ap.add_argument('--tsv', default=None)
    ap.add_argument('--all-inactive', action='store_true')
    ap.add_argument('--locale', default=None, help='official_loc_13lang.json path for term lookup')
    a = ap.parse_args()
    gm = guid_map()
    objs = load(a.prefab)
    loc = None
    if a.locale and os.path.exists(a.locale):
        loc = json.load(io.open(a.locale, encoding='utf-8'))
    # index: gameobject -> comps
    go_comp = {}
    rt_of_go = {}
    for fid, (cid, typ, d) in objs.items():
        if typ == 'GameObject':
            go_comp[fid] = [ref(c.get('component')) if isinstance(c, dict) and 'component' in c else ref(c) for c in d.get('m_Component', [])]
    for fid, (cid, typ, d) in objs.items():
        if typ in ('RectTransform', 'Transform'):
            g = ref(d.get('m_GameObject'))
            rt_of_go[g] = fid
    def comp_desc(cfid):
        cid, typ, d = objs[cfid]
        if typ == 'MonoBehaviour':
            s = d.get('m_Script') or {}
            g = s.get('guid', '')
            if g == UGUI_GUID:
                return UGUI_FID.get(str(s.get('fileID')), 'UGUI:' + str(s.get('fileID')))
            return gm.get(g, 'MB:' + g[:8])
        if typ == 'RectTransform':
            return 'RectTransform'
        return typ
    rows = []
    def walk(gfid, depth, path, on_parent_active):
        go = objs[gfid][2]
        name = go.get('m_Name', '?')
        active = go.get('m_IsActive', 1) == 1
        comps = go_comp.get(gfid, [])
        descs = []
        text = ''
        term = ''
        extra = []
        for c in comps:
            if c is None or c not in objs:
                continue
            cid, typ, d = objs[c]
            if typ == 'MonoBehaviour':
                s = d.get('m_Script') or {}
                g = s.get('guid', '')
                if g == UGUI_GUID:
                    continue
                cls = gm.get(g, 'MB:' + g[:8])
                if g == '67dfb1fdfb2b407222eda8e23ac8b724':
                    cls = 'TMP'
                descs.append(cls)
                if cls == 'Localize':
                    term = d.get('mTerm', '') or ''
                    t2 = d.get('mTermSecondary', '') or ''
                    if t2:
                        term += '|' + t2
                elif 'm_text' in d and isinstance(d.get('m_text'), str):
                    pass
                KEEP = {'EverguildButton': ('m_Interactable',), 'EverguildToggle': ('m_IsOn', 'm_Interactable'), 'PlatformBasedComponents': ('platforms',), 'LanguageSelector': ()}
                if cls in KEEP:
                    for k in KEEP[cls]:
                        if k not in d: continue
                        v = d[k]
                        if isinstance(v, list) and cls == 'PlatformBasedComponents':
                            # compress: platformType -> [(goName, enabled)]
                            out = []
                            for ent in v:
                                pt = ent.get('platformType')
                                gs = []
                                for g in ent.get('gameObjectsToToggle', []) or []:
                                    gf = ref(g.get('gameObjectsToToggle'))
                                    nm = objs[gf][2].get('m_Name') if gf in objs else gf
                                    gs.append('%s:%s' % (nm, g.get('enabled')))
                                out.append('pt%s[%s]' % (pt, ', '.join(gs)))
                            extra.append('PBC ' + ' | '.join(out))
                        else:
                            sv = json.dumps(v, ensure_ascii=False) if not isinstance(v, str) else v
                            extra.append('%s=%s' % (k, sv))
            else:
                if typ == 'MonoBehaviour':
                    pass
        # TMP text: MonoBehaviour with m_text
        for c in comps:
            if c is None or c not in objs:
                continue
            cid, typ, d = objs[c]
            if typ == 'MonoBehaviour' and 'm_text' in d and isinstance(d.get('m_text'), str) and 'm_Script' in d and (d.get('m_Script') or {}).get('guid') == '67dfb1fdfb2b407222eda8e23ac8b724':
                text = d.get('m_text', '')
                descs.append('TMP')
                fs = d.get('m_fontSize')
                if fs is not None:
                    extra.append('fs=%s' % fs)
        on_self = on_parent_active and active
        rows.append((gfid, depth, name, active, on_parent_active, text, term, ' '.join(descs), ' ; '.join(extra), path))
        rtfid = rt_of_go.get(gfid)
        if rtfid and depth < a.depth:
            rt = objs[rtfid][2]
            for ch in rt.get('m_Children', []) or []:
                cr = ref(ch)
                if cr in objs:
                    cgo = ref(objs[cr][2].get('m_GameObject'))
                    if cgo in objs:
                        walk(cgo, depth + 1, path + '/' + name, on_self)
    # find roots
    child_rt = set()
    for fid, (cid, typ, d) in objs.items():
        if typ in ('RectTransform', 'Transform'):
            for ch in d.get('m_Children', []) or []:
                child_rt.add(ref(ch))
    roots = []
    for g, r in rt_of_go.items():
        if r not in child_rt and g in objs:
            roots.append(g)
    for g in roots:
        go = objs[g][2]
        if a.root and a.root.lower() not in go.get('m_Name', '').lower():
            continue
        walk(g, 0, '', True)
    out = io.open(a.tsv, 'w', encoding='utf-8', newline='\n') if a.tsv else None
    cur_root = None
    for (gfid, depth, name, active, pa, text, term, descs, extra, path) in rows:
        if depth == 0:
            cur_root = name
            if out:
                out.write('ROOT\t%s\t%s\n' % (gfid, name))
        else:
            line = '%s%s  [%s] comps={%s} text=%r term=%r %s' % ('  ' * depth, name, 'A' if active else 'F', descs, text, term, extra)
            print(line)
            if out:
                out.write('%s\t%d\t%s\t%s\t%s\t%s\t%s\t%s\t%s\n' % (cur_root, depth, gfid, name, 'A' if active else 'F', text.replace('\t', ' ').replace('\n', '\\n'), term, descs.replace('\t', ' '), extra.replace('\t', ' ')))
    if out:
        out.close()
    print('TOTAL_NODES', len(rows), 'ROOTS', len(roots))

if __name__ == '__main__':
    main()
