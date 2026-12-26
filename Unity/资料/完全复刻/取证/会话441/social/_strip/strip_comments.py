# read-only audit helper: emit comment-stripped copies into the evidence dir only
import sys, os, re
src_dir, dst_dir = sys.argv[1], sys.argv[2]
for name in os.listdir(src_dir):
    if not name.endswith('.cs'): continue
    if not re.match(r'^(Social|Friends|Chat|Alliance|Duel|Challenge|PracticeChallenge)', name): continue
    s = open(os.path.join(src_dir, name), encoding='utf-8-sig').read()
    out=[]; i=0; n=len(s); state='code'
    while i<n:
        c=s[i]; d=s[i:i+2]
        if state=='code':
            if d=='//':
                j=s.find('\n',i); i=n if j<0 else j; out.append(' '*0); continue
            if d=='/*':
                state='block'; out.append('  '); i+=2; continue
            if c=='"':
                # verbatim @"..." or normal or char; simple handling
                if i>0 and s[i-1]=='@':
                    j=i+1
                    while j<n:
                        if s[j]=='"':
                            if j+1<n and s[j+1]=='"': j+=2; continue
                            break
                        j+=1
                    out.append(s[i:j+1]); i=j+1; continue
                j=i+1
                while j<n:
                    if s[j]=='\\': j+=2; continue
                    if s[j]=='"': break
                    j+=1
                out.append(s[i:j+1]); i=j+1; continue
            if c=="'":
                j=i+1
                while j<n:
                    if s[j]=='\\': j+=2; continue
                    if s[j]=="'": break
                    j+=1
                out.append(s[i:j+1]); i=j+1; continue
            out.append(c); i+=1
        else:
            if d=='*/': state='code'; out.append('  '); i+=2; continue
            out.append('\n' if c=='\n' else ' '); i+=1
    txt=''.join(out)
    txt='\n'.join(l.rstrip() for l in txt.splitlines() if l.strip())
    open(os.path.join(dst_dir,name+'.txt'),'w',encoding='utf-8',newline='\n').write(txt)
    print(name, len(txt.splitlines()))
