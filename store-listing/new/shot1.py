import asyncio, base64
from playwright.async_api import async_playwright
exec(open("/home/claude/work/store/compose.py").read().split("def shot_html")[0])
img=base64.b64encode(open("/home/claude/work/store/v2/frames/L9-15.png","rb").read()).decode()
html=f'''<html><head><style>{FONTS}
body{{margin:0;width:1080px;height:1920px;overflow:hidden;background:linear-gradient(#58b4f2 0%,#3f7be8 45%,#6a3cc8 100%);position:relative;font-family:"Vazirmatn";font-weight:800;text-align:center;direction:rtl}}
.rays{{position:absolute;inset:0;background:{RAYS}}}
h1,h2{{position:relative;margin:0;font-weight:800;line-height:1.15}}
h1{{padding-top:60px;font-size:104px;color:#fff;-webkit-text-stroke:14px #2b1170;paint-order:stroke fill;text-shadow:0 10px 0 #2b1170}}
h2{{font-size:110px;color:#ffd23a;-webkit-text-stroke:14px #2b1170;paint-order:stroke fill;text-shadow:0 10px 0 #2b1170}}
.badges{{position:relative;margin-top:26px;display:flex;justify-content:center;gap:22px}}
.badges span{{background:#2b1170;color:#fff;font-size:44px;padding:10px 34px 14px;border-radius:40px;box-shadow:0 6px 0 rgba(0,0,0,.25)}}
.ph{{position:absolute;left:50%;top:520px;width:840px;height:1500px;transform:translateX(-50%);border-radius:86px 86px 0 0;overflow:hidden;border:18px solid #1a0b4a;border-bottom:none;box-shadow:0 30px 90px rgba(20,5,70,.6)}}
.ph img{{width:100%;display:block;margin-top:-196px}}
</style></head><body><div class="rays"></div><h1>جعبه‌ها را مرتب کن،</h1><h2>کامیون‌ها را راهی کن!</h2>
<div class="badges"><span>رایگان</span><span>بدون اینترنت</span><span>آرامش‌بخش</span></div>
<div class="ph"><img src="data:image/png;base64,{img}"></div></body></html>'''
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path="/usr/bin/google-chrome")
        pg=await b.new_page(viewport={"width":1080,"height":1920})
        open("/home/claude/work/store/v2/_s.html","w").write(html)
        await pg.goto("file:///home/claude/work/store/v2/_s.html"); await pg.evaluate("document.fonts.ready"); await pg.wait_for_timeout(400)
        await pg.screenshot(path="/home/claude/work/store/v2/screenshot-1-new.png"); await b.close()
asyncio.run(main())
