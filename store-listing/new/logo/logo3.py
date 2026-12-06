import asyncio, numpy as np, math
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
from playwright.async_api import async_playwright
FD="/home/claude/work/fonts/node_modules/@fontsource/"
S=2  # render scale
import sys
MODE=sys.argv[1]  # fa or en
TEXT="بارچین" if MODE=="fa" else "BARCHIN"
SUB="arabic" if MODE=="fa" else "latin"
async def render():
    html=f'''<html><head><style>@font-face{{font-family:L;font-weight:900;src:url("file://{FD}{"lalezar/files/lalezar-arabic-400" if MODE=="fa" else "lilita-one/files/lilita-one-latin-400"}-normal.woff2")}}
body{{margin:0;background:#fff}} .t{{font-family:L;font-weight:900;font-size:{300*S}px;line-height:1.3;padding:{100*S}px {80*S}px;direction:{"rtl" if MODE=="fa" else "ltr"};display:inline-block;color:#000;letter-spacing:{0 if MODE=="fa" else 8*S}px}}</style></head><body><span class="t">{TEXT}</span></body></html>'''
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path="/usr/bin/google-chrome")
        pg=await b.new_page(viewport={"width":1500*S,"height":700*S})
        open("/home/claude/work/logo/_p.html","w").write(html); await pg.goto("file:///home/claude/work/logo/_p.html"); await pg.evaluate("document.fonts.ready"); await pg.wait_for_timeout(300)
        await pg.screenshot(path="/home/claude/work/logo/text2x.png"); await b.close()
asyncio.run(render())
m=np.array(Image.open("text2x.png").convert("L"))<128
m=np.pad(m,400)
lab,n=ndimage.label(m)
sizes=ndimage.sum(m,lab,range(1,n+1))
body=np.zeros_like(m); dots=[]; stack=None
if MODE=="fa":
    for i,sz in enumerate(sizes,1):
        ys,xs=np.where(lab==i)
        if sz>16000: body|=(lab==i)
        else:
            w=xs.max()-xs.min(); h=ys.max()-ys.min()
            if w>1.5*h:
                cx=xs.mean(); dots += [(cx-w*0.3,ys.mean()),(cx+w*0.3,ys.mean())]
            else: dots.append((xs.mean(),ys.mean()))
else:
    comps=sorted(range(1,n+1),key=lambda i:np.where(lab==i)[1].mean())
    for k,i in enumerate(comps):
        if k==5:  # the I becomes two stacked crates
            ys,xs=np.where(lab==i); stack=(xs.min(),xs.max(),ys.min(),ys.max())
        else: body|=(lab==i)
dots.sort(key=lambda d:(-d[0]))
print(len(dots),"dots")
ys,xs=np.where(body); x0,x1,y0,y1=xs.min(),xs.max(),ys.min(),ys.max()
PAD=140*S
def crop(a): return a[y0-PAD:y1+PAD, x0-PAD:x1+PAD]
body=crop(body); dots=[(x-(x0-PAD),y-(y0-PAD)) for x,y in dots]
if stack: stack=(stack[0]-(x0-PAD),stack[1]-(x0-PAD),stack[2]-(y0-PAD),stack[3]-(y0-PAD))
H,W=body.shape
def disk(r):
    y,x=np.ogrid[-r:r+1,-r:r+1]; return x*x+y*y<=r*r
def dil(a,r): return ndimage.binary_dilation(a,structure=disk(r))
CRATE=["#ff5a5a","#4f8dff","#ffc21f","#5fcf55","#a46cf5","#ff8a3d","#3fd0c9"]
def hexc(h): return tuple(int(h[i:i+2],16) for i in (1,3,5))
def make(fill_top,fill_bot,edge,deep,name,tilt=-3,bg=None):
    out=Image.new("RGBA",(W,H),(0,0,0,0)); arr=np.zeros((H,W,4),np.uint8)
    ol=dil(body,14*S)
    # 3D extrusion: outline shifted down
    for k in range(1,13*S):
        sh=np.roll(ol,k,axis=0); arr[sh & (arr[...,3]==0)]=(*hexc(deep),255)
    arr[ol]=(*hexc(edge),255)
    # gradient fill
    yy=np.linspace(0,1,H)[:,None]
    top=np.array(hexc(fill_top)); bot=np.array(hexc(fill_bot))
    by=np.where(body.any(1))[0]; ty,bt=by.min(),by.max()
    t=np.clip((np.arange(H)-ty)/(bt-ty),0,1)[:,None,None]
    grad=(top*(1-t)+bot*t).astype(np.uint8)
    grad=np.broadcast_to(grad,(H,W,3))
    arr[body,:3]=grad[body]; arr[body,3]=255
    # glossy highlight on the upper part of the letters
    inner=ndimage.binary_erosion(body,structure=disk(7*S))
    hl=inner & (np.roll(inner,-int(26*S),axis=0)==False)
    hl=inner & ~np.roll(inner,int(18*S),axis=0)
    arr[hl,:3]=(arr[hl,:3]*0.45+255*0.55).astype(np.uint8)
    img=Image.fromarray(arr,"RGBA")
    d=ImageDraw.Draw(img)
    for i,(cx,cy) in enumerate(dots):
        s=44*S; ang=[-8,6,-5,9,-7,5,-4][i%7]; col=hexc(CRATE[i%len(CRATE)])
        cr=Image.new("RGBA",(int(s*2.2),int(s*2.2)),(0,0,0,0)); cd=ImageDraw.Draw(cr); o=s*0.6
        st=7*S
        cd.rounded_rectangle([o,o+s*.12,o+s,o+s*1.12],radius=s*.2,fill=(*hexc(deep),255))
        cd.rounded_rectangle([o-st,o-st,o+s+st,o+s+st],radius=s*.2+st,fill=(*hexc(edge),255))
        cd.rounded_rectangle([o,o,o+s,o+s],radius=s*.18,fill=(*col,255))
        light=tuple(int(c*.62+255*.38) for c in col)
        for f in (.28,.58): cd.rounded_rectangle([o+s*.14,o+s*f,o+s*.86,o+s*(f+.13)],radius=s*.05,fill=(*light,255))
        cd.ellipse([o+s*.12,o+s*.08,o+s*.32,o+s*.2],fill=(255,255,255,255))
        cr=cr.rotate(ang,resample=Image.BICUBIC)
        img.alpha_composite(cr,(int(cx-cr.width/2),int(cy-cr.height/2)))
    if stack:
        sx0,sx1,sy0,sy1=stack; cw=(sx1-sx0)*1.75; hh=(sy1-sy0)/2; cxm=(sx0+sx1)/2
        for j,(col,ang) in enumerate([(hexc("#4f8dff"),3),(hexc("#ff5a5a"),-4)]):
            s2=min(cw,hh*1.02); cy=sy0+hh*(2*j+1)/2 - (j*4*S)
            cr=Image.new("RGBA",(int(s2*2.2),int(s2*2.2)),(0,0,0,0)); cd=ImageDraw.Draw(cr); o=s2*0.6; st=14*S
            cd.rounded_rectangle([o,o+s2*.1,o+s2,o+s2*1.1],radius=s2*.18,fill=(*hexc(deep),255))
            cd.rounded_rectangle([o-st,o-st,o+s2+st,o+s2+st],radius=s2*.18+st,fill=(*hexc(edge),255))
            cd.rounded_rectangle([o,o,o+s2,o+s2],radius=s2*.16,fill=(*col,255))
            light=tuple(int(c*.62+255*.38) for c in col)
            for f in (.27,.58): cd.rounded_rectangle([o+s2*.14,o+s2*f,o+s2*.86,o+s2*(f+.13)],radius=s2*.05,fill=(*light,255))
            cd.ellipse([o+s2*.12,o+s2*.07,o+s2*.3,o+s2*.18],fill=(255,255,255,255))
            cr=cr.rotate(ang,resample=Image.BICUBIC)
            img.alpha_composite(cr,(int(cxm-cr.width/2),int(cy-cr.height/2)))
    img=img.rotate(tilt,resample=Image.BICUBIC,expand=True)
    bb=img.getbbox(); img=img.crop(bb)
    img=img.resize((img.width//S,img.height//S),Image.LANCZOS)
    img.save(f"/home/claude/work/logo/{name}.png"); return img
make("#ffe066","#ff9f1c","#7a3d00","#4e2600",f"logoL-{MODE}")
