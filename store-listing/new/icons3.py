import asyncio, math, sys
from playwright.async_api import async_playwright
INK="#2b1170"
C={"red":("#ff7a7a","#e53b3b","#b8262b"),"blu":("#7ab4ff","#3577ea","#2152b5"),"grn":("#86ec8f","#36b54b","#23853a"),"yel":("#ffe36e","#ffb21f","#d9850c"),"pur":("#c9a0ff","#8a52ea","#6233bb"),"org":("#ffb072","#ff7b2e","#cf5512")}
def lin(id,a,b): return f'<linearGradient id="{id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset="1" stop-color="{b}"/></linearGradient>'
DEFS="".join(lin("f"+k,v[0],v[1]) for k,v in C.items())
def cube(cx,cy,s,c,face=False,wink=False,rot=0,depth=.28):
    a,b,d=C[c]; h=s/2; k=s*depth; sw=s*.07
    top=f'M{-h} {-h} L{-h+k} {-h-k} L{h+k} {-h-k} L{h} {-h} Z'
    side=f'M{h} {-h} L{h+k} {-h-k} L{h+k} {h-k} L{h} {h} Z'
    g=f'<g transform="translate({cx} {cy}) rotate({rot})">'
    g+=f'<ellipse cx="{k/2}" cy="{h+s*.1}" rx="{s*.62}" ry="{s*.1}" fill="#1a0a40" opacity=".28"/>'
    g+=f'<path d="{top}" fill="{a}" stroke="{INK}" stroke-width="{sw}" stroke-linejoin="round"/>'
    g+=f'<path d="{side}" fill="{d}" stroke="{INK}" stroke-width="{sw}" stroke-linejoin="round"/>'
    g+=f'<rect x="{-h}" y="{-h}" width="{s}" height="{s}" rx="{s*.08}" fill="url(#f{c})" stroke="{INK}" stroke-width="{sw}"/>'
    # planks
    if not face:
        for f in (-.22,.12):
            g+=f'<rect x="{-h+s*.1}" y="{s*f}" width="{s*.8}" height="{s*.12}" rx="{s*.04}" fill="#fff" opacity=".28"/>'
        g+=f'<path d="M{-h+s*.1} {h-s*.1} L{h-s*.1} {-h+s*.1}" stroke="{d}" stroke-width="{s*.08}" stroke-linecap="round" opacity=".5"/>'
    g+=f'<rect x="{-h+s*.08}" y="{-h+s*.07}" width="{s*.5}" height="{s*.1}" rx="{s*.05}" fill="#fff" opacity=".45"/>'
    if face:
        ey=-s*.06; ex=s*.2; er=s*.13
        for i,x in enumerate((-ex,ex)):
            if wink and i==1:
                g+=f'<path d="M{x-er} {ey} Q{x} {ey-er*.9} {x+er} {ey}" stroke="{INK}" stroke-width="{s*.06}" fill="none" stroke-linecap="round"/>'
            else:
                g+=f'<ellipse cx="{x}" cy="{ey}" rx="{er}" ry="{er*1.12}" fill="#fff" stroke="{INK}" stroke-width="{s*.04}"/>'
                g+=f'<ellipse cx="{x+er*.18}" cy="{ey+er*.1}" rx="{er*.58}" ry="{er*.66}" fill="{INK}"/>'
                g+=f'<circle cx="{x+er*.38}" cy="{ey-er*.2}" r="{er*.22}" fill="#fff"/>'
        g+=f'<path d="M{-s*.17} {s*.17} Q0 {s*.4} {s*.17} {s*.17} Z" fill="#7a1530" stroke="{INK}" stroke-width="{s*.04}" stroke-linejoin="round"/>'
        g+=f'<path d="M{-s*.09} {s*.27} Q0 {s*.36} {s*.09} {s*.27} Q0 {s*.22} {-s*.09} {s*.27}Z" fill="#ff6b8a"/>'
        g+=f'<ellipse cx="{-s*.32}" cy="{s*.12}" rx="{s*.08}" ry="{s*.05}" fill="#ff8fb0" opacity=".75"/><ellipse cx="{s*.32}" cy="{s*.12}" rx="{s*.08}" ry="{s*.05}" fill="#ff8fb0" opacity=".75"/>'
    return g+'</g>'
def sparkle(x,y,s,op=1): return f'<path transform="translate({x} {y}) scale({s})" d="M0 -20 Q3 -3 20 0 Q3 3 0 20 Q-3 3 -20 0 Q-3 -3 0 -20Z" fill="#fff" opacity="{op}"/>'
def burst(c1,c2,cx=256,cy=260,n=14):
    r=""
    for i in range(n):
        a=i*2*math.pi/n; d=math.pi/n
        r+=f'<path d="M{cx} {cy} L{cx+700*math.cos(a):.0f} {cy+700*math.sin(a):.0f} L{cx+700*math.cos(a+d):.0f} {cy+700*math.sin(a+d):.0f}Z" fill="{c2}"/>'
    return f'<rect width="512" height="512" fill="{c1}"/>{r}<radialGradient id="vg"><stop offset=".55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#1b1060" stop-opacity=".3"/></radialGradient><rect width="512" height="512" fill="url(#vg)"/>'
def glow(cx,cy,r,col="#fff"): return f'<radialGradient id="gl"><stop offset="0" stop-color="{col}" stop-opacity=".75"/><stop offset="1" stop-color="{col}" stop-opacity="0"/></radialGradient><circle cx="{cx}" cy="{cy}" r="{r}" fill="url(#gl)"/>'
# D: crate mascot on a pile of crates
def D():
    s=burst("#2b9bff","#5ab8ff")+glow(256,250,240,"#e8f7ff")
    s+=cube(118,378,118,"blu",rot=-6)+cube(392,384,112,"grn",rot=6)+cube(250,410,104,"pur",rot=2)
    s+=cube(110,262,82,"yel",rot=-12)+cube(410,260,78,"red",rot=10)
    s+=cube(248,250,232,"red",face=True,rot=-3)
    s+=sparkle(70,110,1.3)+sparkle(440,110,1.0,.9)+sparkle(372,60,.6,.8)
    return s
def truck_front(cx,cy,s):
    # front view truck, s ~ width
    w=s; h=s*.78; g=f'<g transform="translate({cx} {cy})">'
    g+=f'<ellipse cx="0" cy="{h*.52}" rx="{w*.62}" ry="{w*.07}" fill="#1a0a40" opacity=".35"/>'
    # wheels
    for x in (-w*.36,w*.36): g+=f'<rect x="{x-w*.1}" y="{h*.22}" width="{w*.2}" height="{h*.3}" rx="{w*.05}" fill="#3a3550" stroke="{INK}" stroke-width="9"/>'
    # cab body
    g+=f'<rect x="{-w/2}" y="{-h*.5}" width="{w}" height="{h*.86}" rx="{w*.12}" fill="url(#fyel)" stroke="{INK}" stroke-width="11"/>'
    # windshield
    g+=f'<rect x="{-w*.4}" y="{-h*.42}" width="{w*.8}" height="{h*.34}" rx="{w*.07}" fill="#bfe9ff" stroke="{INK}" stroke-width="9"/>'
    g+=f'<path d="M{-w*.32} {-h*.38} L{-w*.16} {-h*.38} L{-w*.3} {-h*.13} Z" fill="#fff" opacity=".85"/>'
    # grill
    g+=f'<rect x="{-w*.24}" y="{h*.0}" width="{w*.48}" height="{h*.2}" rx="{w*.04}" fill="#4b3f6b" stroke="{INK}" stroke-width="8"/>'
    for i in range(3): g+=f'<rect x="{-w*.2}" y="{h*(.035+i*.055)}" width="{w*.4}" height="{h*.025}" rx="3" fill="#8f86b0"/>'
    # headlights
    for x in (-w*.38,w*.38):
        g+=f'<circle cx="{x}" cy="{h*.08}" r="{w*.075}" fill="#fff6b0" stroke="{INK}" stroke-width="8"/><circle cx="{x}" cy="{h*.08}" r="{w*.03}" fill="#fff"/>'
    # bumper
    g+=f'<rect x="{-w*.54}" y="{h*.26}" width="{w*1.08}" height="{h*.11}" rx="{w*.05}" fill="#d9d6e6" stroke="{INK}" stroke-width="9"/>'
    # roof light
    g+=f'<rect x="{-w*.14}" y="{-h*.58}" width="{w*.28}" height="{h*.08}" rx="{w*.04}" fill="#ff7b2e" stroke="{INK}" stroke-width="7"/>'
    return g+'</g>'
def E():
    s=burst("#2f7bea","#4b93f5",cy=300)+glow(256,240,240,"#bfe4ff")
    # crate pyramid behind/above cab
    s+=cube(150,168,92,"red",rot=-8)+cube(250,150,96,"grn",rot=3)+cube(352,170,90,"pur",rot=8)
    s+=cube(200,82,80,"yel",rot=-6)+cube(304,86,80,"org",rot=7)
    s+=truck_front(256,330,330)
    s+=sparkle(66,90,1.2)+sparkle(452,70,1.0,.9)+sparkle(450,250,.6,.8)
    return s
def F():
    # earlier side truck (icon A) + mascot crate riding on top, bigger
    import importlib.util
    spec=importlib.util.spec_from_file_location("i2","/home/claude/work/store/icons2.py")
    src=open("/home/claude/work/store/icons2.py").read().split("async def main")[0]
    ns={}; exec(src,ns)
    s=ns["bg"]("#7ad0ff","#3f86ee","#5a34c0",250,200)
    s+='<ellipse cx="262" cy="452" rx="235" ry="26" fill="#2a1466" opacity=".35"/>'
    s+=ns["crate"](96,300,72,"red",-4)
    s+=ns["truck"](48,420,"red","yel",1.0)
    s+=cube(212,236,150,"red",face=True,wink=True,rot=-6)
    s+=sparkle(360,92,1.4)+sparkle(80,120,.9,.8)+sparkle(440,210,.7,.7)
    s=ns["grads"]()+s
    return s
def svg(body): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="512" height="512"><defs>{DEFS}</defs>{body}</svg>'
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path="/usr/bin/google-chrome")
        pg=await b.new_page(viewport={"width":512,"height":512})
        for n,fn in [("d",D),("f",F)]:
            open("/home/claude/work/store/v3/_i.html","w").write(f'<html><body style="margin:0">{svg(fn())}</body></html>')
            await pg.goto("file:///home/claude/work/store/v3/_i.html"); await pg.wait_for_timeout(200)
            await pg.screenshot(path=f"/home/claude/work/store/v3/icon-{n}.png")
        await b.close()
asyncio.run(main())
