import asyncio, sys
from playwright.async_api import async_playwright
exec(open("/home/claude/work/store/raw.py").read().split("async def main")[0])
LEVEL=sys.argv[1]
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path="/usr/bin/google-chrome")
        pg=await b.new_page(viewport={"width":390,"height":844}, device_scale_factor=2.77)
        await pg.route("**/fonts.googleapis.com/**", lambda r: r.abort())
        init=f"""localStorage.clear();localStorage.setItem('cargo-level','{LEVEL}');localStorage.setItem('cargo-lang','"fa"');localStorage.setItem('cargo-starterSeen','true');localStorage.setItem('cargo-tourSeen','true');localStorage.setItem('cargo-rushSeen','true');localStorage.setItem('cargo-coins','840');localStorage.setItem('cargo-tutorialDone','true');localStorage.setItem('cargo-dailyDay',String({TODAY}));"""
        await pg.goto(U+"?nosplash"); await pg.evaluate(init); await pg.reload(); await pg.add_style_tag(content=CSS); await pg.wait_for_timeout(1400)
        await pg.evaluate("document.querySelector('#playBtn').click()"); await pg.wait_for_timeout(1300)
        k=0
        for i in range(40):
            m=await pg.evaluate("game.status==='playing'?pickMove(game.clone()):-1")
            if m<0: break
            pt=await pg.evaluate("c=>{const [x,y]=colPos(c,0);const r=cv.getBoundingClientRect();return {x:r.left+sx(x)/dpr,y:r.top+sy(y)/dpr}}",m)
            await pg.mouse.click(pt['x'],pt['y'])
            for t in (180,420):
                await pg.wait_for_timeout(t if t==180 else 240); k+=1
                await pg.screenshot(path=f"v2/frames/L{LEVEL}-{k:02d}.png")
            await pg.wait_for_timeout(500)
        await b.close()
asyncio.run(main())
