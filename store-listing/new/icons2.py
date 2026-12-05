import asyncio, math
from playwright.async_api import async_playwright
INK="#2b1170"
COL={"red":("#ff7a7a","#e03a3a"),"yel":("#ffe066","#ffa51c"),"grn":("#7ae889","#2fae45"),"blu":("#6aa9ff","#2f6fe0"),"pur":("#c79bff","#8a4fe8")}
def grads():
    return "".join(f'<linearGradient id="g{k}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset="1" stop-color="{b}"/></linearGradient>' for k,(a,b) in COL.items())
def crate(cx,cy,s,c,rot=0):
    h=s/2; r=s*.18; sw=s*.075
    return f'''<g transform="translate({cx} {cy}) rotate({rot})">
 <rect x="{-h}" y="{-h+s*.07}" width="{s}" height="{s}" rx="{r}" fill="{INK}" opacity=".45"/>
 <rect x="{-h}" y="{-h}" width="{s}" height="{s}" rx="{r}" fill="url(#g{c})" stroke="{INK}" stroke-width="{sw}"/>
 <rect x="{-h+s*.12}" y="{-s*.17}" width="{s*.76}" height="{s*.12}" rx="{s*.05}" fill="#fff" opacity=".28"/>
 <rect x="{-h+s*.12}" y="{s*.08}" width="{s*.76}" height="{s*.12}" rx="{s*.05}" fill="#fff" opacity=".28"/>
 <ellipse cx="{-h+s*.24}" cy="{-h+s*.2}" rx="{s*.08}" ry="{s*.05}" fill="#fff" opacity=".9" transform="rotate(-30 {-h+s*.24} {-h+s*.2})"/>
</g>'''
def wheel(x,y,r):
    return f'<circle cx="{x}" cy="{y+5}" r="{r}" fill="{INK}" opacity=".4"/><circle cx="{x}" cy="{y}" r="{r}" fill="#3a3550" stroke="{INK}" stroke-width="9"/><circle cx="{x}" cy="{y}" r="{r*.45}" fill="#d9d6e6" stroke="{INK}" stroke-width="6"/><circle cx="{x}" cy="{y}" r="{r*.14}" fill="{INK}"/>'
def truck(x,y,c,cab="yel",scale=1.0):
    # side view facing right, origin = left-bottom of bed; bed 250 wide
    a,b=COL[c]
    g=f'<g transform="translate({x} {y}) scale({scale})">'
    g+=f'<rect x="-6" y="-14" width="390" height="34" rx="14" fill="#4b3f6b" stroke="{INK}" stroke-width="9"/>'  # chassis
    # cab
    g+=f'<path d="M262 -14 L262 -150 Q262 -170 282 -170 L330 -170 Q352 -170 362 -150 L390 -92 Q396 -80 396 -66 L396 -14 Z" fill="url(#g{cab})" stroke="{INK}" stroke-width="10" stroke-linejoin="round"/>'
    g+=f'<path d="M290 -148 L332 -148 Q342 -148 347 -138 L368 -96 L290 -96 Z" fill="#bfe9ff" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>'
    g+=f'<path d="M298 -142 L316 -142 L300 -108 Z" fill="#fff" opacity=".8"/>'
    g+=f'<rect x="372" y="-60" width="26" height="16" rx="6" fill="#fff3b0" stroke="{INK}" stroke-width="6"/>'
    # bed walls
    g+=f'<rect x="0" y="-110" width="252" height="104" rx="16" fill="url(#g{c})" stroke="{INK}" stroke-width="10"/>'
    g+=f'<rect x="16" y="-96" width="220" height="16" rx="8" fill="#fff" opacity=".35"/>'
    g+="".join(f'<rect x="{18+i*58}" y="-72" width="44" height="52" rx="8" fill="{INK}" opacity=".12"/>' for i in range(4))
    g+=wheel(70,26,40)+wheel(330,26,40)
    return g+'</g>'
def sparkle(x,y,s,op=1):
    return f'<path transform="translate({x} {y}) scale({s})" d="M0 -20 Q3 -3 20 0 Q3 3 0 20 Q-3 3 -20 0 Q-3 -3 0 -20Z" fill="#fff" opacity="{op}"/>'
def rays(cx,cy,color="#fff",op=.14,n=12):
    out=""
    for i in range(n):
        a=i*2*math.pi/n; d=.16
        out+=f'<path d="M{cx} {cy} L{cx+800*math.cos(a):.0f} {cy+800*math.sin(a):.0f} L{cx+800*math.cos(a+d):.0f} {cy+800*math.sin(a+d):.0f}Z" fill="{color}" opacity="{op}"/>'
    return out
def bg(top,mid,bot,cx=256,cy=230):
    return f'<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/><stop offset=".6" stop-color="{mid}"/><stop offset="1" stop-color="{bot}"/></linearGradient><rect width="512" height="512" fill="url(#sky)"/>{rays(cx,cy)}'
def design_a():
    # A: red truck loaded with red crates, one more flying in
    s=bg("#7ad0ff","#3f86ee","#5a34c0",250,200)
    s+='<ellipse cx="262" cy="448" rx="230" ry="26" fill="#2a1466" opacity=".35"/>'
    s+=crate(92,302,74,"red",-4)+crate(166,300,74,"red",3)  # loaded crates peeking above bed
    s+=truck(48,414,"red","yel",1.0)
    s+=crate(236,150,92,"red",14)
    s+='<path d="M196 196 Q170 232 160 262" stroke="#fff" stroke-width="9" stroke-linecap="round" fill="none" stroke-dasharray="2 22" opacity=".9"/>'
    s+=sparkle(330,110,1.3)+sparkle(80,170,.9,.8)+sparkle(420,200,.7,.7)
    return s
def design_b():
    # B: crates of four colors flying into a matching truck, big and bold, warm background
    s=bg("#ffd36b","#ff8a3d","#d9485a",256,220)
    s+='<ellipse cx="262" cy="452" rx="235" ry="26" fill="#5a1430" opacity=".35"/>'
    s+=crate(96,300,72,"blu",-5)+crate(170,298,72,"blu",4)
    s+=truck(46,418,"blu","yel",1.0)
    s+=crate(120,128,84,"blu",-12)+crate(250,96,70,"grn",10)+crate(372,150,76,"red",-8)
    s+='<path d="M140 178 Q150 220 150 250" stroke="#fff" stroke-width="9" stroke-linecap="round" fill="none" stroke-dasharray="2 22" opacity=".9"/>'
    s+=sparkle(430,70,1.0)+sparkle(52,70,.8,.8)
    return s
def design_c():
    # C: crane hook lowering a green crate into a green truck, purple night-ish background with glow
    s=bg("#59e0c5","#2a9fd0","#3c2fb0",256,250)
    s+='<circle cx="256" cy="250" r="200" fill="#fff" opacity=".10"/>'
    s+='<ellipse cx="262" cy="452" rx="235" ry="26" fill="#1c1260" opacity=".35"/>'
    s+=crate(96,300,72,"grn",-4)
    s+=truck(46,418,"grn","red",1.0)
    # crane cable and hook
    s+=f'<rect x="166" y="-10" width="12" height="118" fill="#4b3f6b" stroke="{INK}" stroke-width="5"/>'
    s+=f'<path d="M172 104 L172 120 Q172 140 152 140 Q138 140 136 128" stroke="{INK}" stroke-width="12" fill="none" stroke-linecap="round"/>'
    s+=f'<path d="M172 104 L172 120 Q172 140 152 140 Q138 140 136 128" stroke="#ffcf2e" stroke-width="6" fill="none" stroke-linecap="round"/>'
    s+=f'<path d="M138 150 L172 128 L206 150" stroke="{INK}" stroke-width="7" fill="none"/>'
    s+=crate(172,200,96,"grn",0)
    s+='<path d="M120 266 L120 284 M172 268 L172 290 M224 266 L224 284" stroke="#fff" stroke-width="8" stroke-linecap="round" opacity=".8"/>'
    s+=sparkle(380,120,1.3)+sparkle(440,250,.8,.8)+sparkle(330,60,.7,.7)
    return s
def svg(body,round_=False):
    inner=f'<defs>{grads()}<clipPath id="c"><rect width="512" height="512" rx="{256 if round_ else 0}"/></clipPath></defs><g clip-path="url(#c)">{body}</g>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="512" height="512">{inner}</svg>'
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch()
        pg=await b.new_page(viewport={"width":512,"height":512})
        for name,fn in [("a",design_a),("b",design_b),("c",design_c)]:
            open("/home/claude/work/store/v2/_i.html","w").write(f'<html><body style="margin:0">{svg(fn())}</body></html>')
            await pg.goto("file:///home/claude/work/store/v2/_i.html"); await pg.wait_for_timeout(200)
            await pg.screenshot(path=f"/home/claude/work/store/v2/icon-{name}.png")
        await b.close()
asyncio.run(main())
