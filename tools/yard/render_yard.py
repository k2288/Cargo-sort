# Renders the depot yard in layers for the game: one background plus a sprite per building / decoration /
# truck direction, all from the same isometric camera, and writes their positions to yard.json.
import asyncio, json, os, sys
from PIL import Image
from iso import R
from layout import *

OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/work/iso/out"
os.makedirs(OUT, exist_ok=True)
PX, FW, FH, CY = 88, 880, 1520, 0.6
FRAME = dict(px=PX, w=FW, h=FH, center=[0, 0], centerY=CY)

def piece(u, v, rot, sc, url, rc, grey=False, y=0):
    x, z = W(u, v); it = {"url": url, "x": x, "z": z, "rot": rot, "scale": sc, "y": y}
    if grey: it["grey"] = True
    elif rc: it["recolor"] = rc
    return it

def crop(im):
    bb = im.getchannel("A").point(lambda a: 255 if a > 6 else 0).getbbox()
    if not bb: return None, None
    x0, y0, x1, y1 = max(0, bb[0] - 2), max(0, bb[1] - 2), min(im.width, bb[2] + 2), min(im.height, bb[3] + 2)
    return im.crop((x0, y0, x1, y1)), [x0, y0]

async def main():
    layout = {"w": FW, "h": FH, "px": PX, "sprites": {}, "roads": {}}
    async with R() as r:
        async def sprite(name, items, depth, extra=None):
            im, _ = await r.render(items, shadowCatcher=True, **FRAME)
            c, off = crop(im)
            if c is None: print("empty", name); return
            c.save(f"{OUT}/{name}.webp", "WEBP", quality=88, method=6)
            layout["sprites"][name] = {"x": off[0], "y": off[1], "w": c.width, "h": c.height, "depth": depth, **(extra or {})}

        # Background: grass, patches, roads, pads, trees, crate piles. Shadows land on the ground.
        items = [{"shape": "box", "x": 0, "z": 0, "w": 80, "d": 80, "color": "#7cc957", "y": -0.03}]
        for (u, v, k) in GRASS_PATCHES:
            x, z = W(u, v); items.append({"shape": "box", "x": x, "z": z, "w": k, "d": k * 0.8, "h": 0.005, "color": "#6dbb4c", "rot": 20})
        rx, rz = W(0, ROAD_V)
        items += [{"shape": "box", "x": rx, "z": rz, "w": 40, "d": 1.3, "h": 0.04, "color": "#5d5a7a"},
                  {"shape": "box", "x": rx, "z": rz, "w": 1.3, "d": 40, "h": 0.04, "color": "#5d5a7a"}]
        for k in range(-20, 21):  # dashed centre lines
            items += [{"shape": "box", "x": rx + k + .5, "z": rz, "w": .45, "d": .07, "h": .045, "color": "#ffd84a"},
                      {"shape": "box", "x": rx, "z": rz + k + .5, "w": .07, "d": .45, "h": .045, "color": "#ffd84a"}]
        for n, url, (u, v), rot, sc, rc, pad in BUILDINGS:
            x, z = W(u, v); items.append({"shape": "box", "x": x, "z": z, "w": pad, "d": pad, "h": 0.06, "color": "#cdc7dc"})
        items += [piece(*p) for p in STATIC]
        im, info = await r.render(items, shadowCatcher=False, anchors=[[rx - 20, 0, rz], [rx + 20, 0, rz], [rx, 0, rz - 20], [rx, 0, rz + 20], [rx, 0, rz]], **FRAME)
        im.convert("RGB").save(f"{OUT}/bg.webp", "WEBP", quality=82, method=6)
        a = info["anchors"]
        layout["roads"] = {"x": [a[0], a[1]], "z": [a[2], a[3]], "cross": a[4]}

        # Buildings (and grey "locked" versions of the stations).
        for n, url, (u, v), rot, sc, rc, pad in BUILDINGS:
            await sprite(n, [piece(u, v, rot, sc, url, rc, y=0.06)], v)
            if n in ("garage", "fuel"): await sprite(n + "-off", [piece(u, v, rot, sc, url, rc, grey=True, y=0.06)], v)
        # Decorations: built and ghost versions.
        for k, pcs in DECOS.items():
            if pcs == "FENCE": pcs = [((z - x) * 0 + (x - z), x + z, rot, 1.0, S + "fence.glb", None) for (x, z, rot) in FENCE]
            if not pcs: continue
            v = sum(p[1] for p in pcs) / len(pcs)
            await sprite(f"deco{k}", [piece(*p) for p in pcs], v)
            await sprite(f"deco{k}-ghost", [piece(*p, grey=True) for p in pcs], v)
        # Gift: a pile of parcels by the office.
        await sprite("gift", [piece(-0.2, -12.4, 0, .5, C + "box.glb", None), piece(0.25, -12.2, 30, .5, C + "box.glb", None), piece(0.0, -12.0, 15, .5, C + "box.glb", None, y=.32)], -12.2)
        # Trucks for the roads: four headings, at the crossroads (anchor = their ground point).
        for rot in (0, 90, 180, 270):
            im, info = await r.render([{"url": C + "delivery.glb", "x": rx, "z": rz, "rot": rot, "scale": 0.3}], shadowCatcher=True, anchors=[[rx, 0, rz]], **FRAME)
            c, off = crop(im); c.save(f"{OUT}/truck{rot}.webp", "WEBP", quality=88, method=6)
            ax, ay = info["anchors"][0]
            layout["sprites"][f"truck{rot}"] = {"x": off[0], "y": off[1], "w": c.width, "h": c.height, "ax": round(ax - off[0], 1), "ay": round(ay - off[1], 1)}
        if r.errs: print("render warnings:", set(r.errs))
    json.dump(layout, open(f"{OUT}/yard.json", "w"), indent=1)
    print("sprites:", len(layout["sprites"]))

asyncio.run(main())
