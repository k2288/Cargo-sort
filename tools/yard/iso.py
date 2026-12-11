# Helper: drive render.html from Python. render(items, **opts) -> (PIL image, info)
import asyncio, base64, io, json
from playwright.async_api import async_playwright
from PIL import Image
class R:
    async def __aenter__(self):
        self.p = await async_playwright().start()
        self.b = await self.p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--use-gl=angle","--use-angle=swiftshader","--enable-unsafe-swiftshader"])
        self.pg = await self.b.new_page(); self.errs=[]
        self.pg.on("pageerror", lambda e: self.errs.append(str(e))); self.pg.on("console", lambda m: self.errs.append(m.text) if m.type=="error" else None)
        await self.pg.goto("http://localhost:8765/render.html"); await self.pg.wait_for_function("window.ready===true")
        return self
    async def render(self, items, **opts):
        r = await self.pg.evaluate("([i,o])=>renderScene(i,o)", [items, opts])
        im = Image.open(io.BytesIO(base64.b64decode(r["png"].split(",")[1]))).convert("RGBA")
        return im, r
    async def __aexit__(self, *a):
        await self.b.close(); await self.p.stop()
