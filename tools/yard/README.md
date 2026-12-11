# Yard art (isometric)

The depot yard on the home screen is rendered from 3D models into 2D sprites, so the game itself stays 2D.

- `render.html` - three.js page (headless Chrome) with one fixed isometric camera (yaw 45°, pitch 30°,
  orthographic) and a palette recolor (grey walls/roofs -> any colors, accents kept).
- `layout.py` - where everything stands. `u` = across the screen, `v` = down the screen.
- `render_yard.py` - renders `bg.webp` (grass, roads, pads, trees) and one sprite per building /
  decoration (plus grey "locked" / "ghost" versions) and the trucks in 4 headings, and writes
  `yard.json` with their positions in the 880x1520 frame.
- `iso.py` - drives the page from Python (Playwright).

Models: Kenney City Kit (Industrial, Suburban, Roads) and Car Kit, CC0 (kenney.nl). Put them in
`models/<kit>/` (GLB + Textures) next to these files, then:

    npm install three@0.170.0
    python3 -m http.server 8765 &      # the page loads models over http
    python3 render_yard.py out
    cp out/*.webp ../../web-preview/yard/

and paste `out/yard.json` into the `/*YARD*/ ... /*END*/` marker in web-preview/index.html.
Swapping in a different (e.g. paid) pack means changing the model paths in layout.py and re-rendering.
