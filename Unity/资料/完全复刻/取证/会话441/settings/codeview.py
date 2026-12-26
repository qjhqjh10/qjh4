# -*- coding: utf-8 -*-
"""只读：打印源文件 [起,止] 行，滤掉整行 // 注释，保留原行号。用法 python -I codeview.py file a b [maxw]"""
import sys, io, re
p, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
maxw = int(sys.argv[4]) if len(sys.argv) > 4 else 240
lines = io.open(p, encoding='utf-8', errors='replace').read().split('\n')
for i in range(a - 1, min(b, len(lines))):
    s = lines[i]
    t = s.strip()
    if not t or t.startswith('//'):
        continue
    # strip end-of-line // comment only when preceded by whitespace and not in quotes (rough)
    out = []
    q = False; j = 0
    while j < len(s):
        ch = s[j]
        if ch == '"' and (j == 0 or s[j-1] != '\\'):
            q = not q
        if not q and s[j:j+2] == '//':
            break
        out.append(ch); j += 1
    code = ''.join(out).rstrip()
    if not code.strip():
        continue
    ind = len(code) - len(code.lstrip())
    print('%5d %s' % (i + 1, code.strip()[:maxw]))
