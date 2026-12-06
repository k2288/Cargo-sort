import re, sys
from fontTools.ttLib import TTFont
src=open("/home/claude/repo/Cargo-sort/Assets/Scripts/Core/PersianShaper.cs",encoding="utf-8").read()
forms={}
for m in re.finditer(r"\{ '(.)', new\[\] \{ '(.)', '(.)', '(\\0|.)', '(\\0|.)' \} \}",src):
    base,iso,fin,ini,med=m.groups(); forms[base]=(iso,fin,None if ini=='\\0' else ini,None if med=='\\0' else med)
print(len(forms),"letters in the shaper")
f=TTFont(sys.argv[1]); cmap=f.getBestCmap()
gsub=f["GSUB"].table
def single_map(tag):
    out={}
    for fr in gsub.FeatureList.FeatureRecord:
        if fr.FeatureTag!=tag: continue
        for li in fr.Feature.LookupListIndex:
            lk=gsub.LookupList.Lookup[li]
            for st in lk.SubTable:
                if lk.LookupType==7: st=st.ExtSubTable
                if getattr(st,"mapping",None): 
                    for a,b in st.mapping.items(): out.setdefault(a,b)
    return out
fina,init,medi=single_map("fina"),single_map("init"),single_map("medi")
def ligs(tag):
    out={}
    for fr in gsub.FeatureList.FeatureRecord:
        if fr.FeatureTag!=tag: continue
        for li in fr.Feature.LookupListIndex:
            lk=gsub.LookupList.Lookup[li]
            for st in lk.SubTable:
                if lk.LookupType==7: st=st.ExtSubTable
                if hasattr(st,"ligatures"):
                    for first,ls in st.ligatures.items():
                        for l in ls: out[(first,)+tuple(l.Component)]=l.LigGlyph
    return out
lig={}
for t in ("rlig","liga","calt"): lig.update(ligs(t))
add={}; missing=[]
for base,(iso,fin,ini,med) in forms.items():
    g=cmap.get(ord(base))
    if g is None: missing.append(base); continue
    add[ord(iso)]=g
    add[ord(fin)]=fina.get(g,g)
    if ini: add[ord(ini)]=init.get(g,g)
    if med: add[ord(med)]=medi.get(g,g)
    if fina.get(g) is None and base not in "ء": print("no final form for",base,hex(ord(base)))
# lam-alef ligatures (isolated FEFB, final FEFC)
lam,alef=cmap.get(0x644),cmap.get(0x627)
for k,v in lig.items():
    names=list(k)
    if len(names)==2 and names[1] in (alef,fina.get(alef)) and names[0] in (lam,init.get(lam),medi.get(lam)):
        if names[0] in (lam,init.get(lam)): add.setdefault(0xFEFB,v)
        else: add.setdefault(0xFEFC,v)
print("letters not in font:",missing,"| lam-alef:",hex(0xFEFB) in [hex(c) for c in add], 0xFEFC in add)
for t in f["cmap"].tables:
    if t.isUnicode():
        for c,g in add.items():
            if t.format==4 and c>0xFFFF: continue
            t.cmap.setdefault(c,g)
f.save(sys.argv[2]); print("added",len(add),"pre-joined characters")
