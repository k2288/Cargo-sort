# The yard, in screen-friendly coordinates: u = across the screen (right +), v = down the screen (+).
# World: x = (v+u)/2, z = (v-u)/2. Ground pieces are world-axis boxes (diamonds on screen).
def W(u, v): return (v + u) / 2, (v - u) / 2
I, S, C, CM, RD = "models/industrial/", "models/suburban/", "models/cars/", "models/commercial/", "models/roads/"
# Interactive buildings: name, model, (u, v), rotation, scale, recolor, pad size (world units)
BUILDINGS = [
  ("office",  S + "building-type-c.glb", (-2.7, -10.5), 180, 1.25, {"wall": "#fbe7c6", "roof": "#d9433a"}, 2.6),
  ("scale",   I + "building-i.glb",      ( 2.9,  -8.6), 270, 1.15, {"wall": "#eaf6ff", "roof": "#22a7c7"}, 2.2),
  ("dock",    I + "building-s.glb",      ( 0.0,  -1.6), 0,   1.55, {"wall": "#f7e7c8", "roof": "#2f6fdc", "trim": "#7da7ff"}, 4.2),
  ("garage",  I + "building-h.glb",      (-3.0,   6.4), 90,  1.25, {"wall": "#fff1d6", "roof": "#ff7a2a"}, 2.6),
  ("fuel",    I + "building-c.glb",      ( 3.0,   7.6), 0,   1.05, {"wall": "#f2fbf0", "roof": "#2fa84a", "trim": "#8bd48b"}, 2.8),
  ("shop",    S + "building-type-m.glb", ( 0.0,  13.4), 180, 1.1,  {"wall": "#fff0f4", "roof": "#ff4f86"}, 2.4),
]
# Decorations (the 9 depot items), each: index, list of model pieces (u, v, rot, scale, url, recolor)
DECOS = {
  0: [],  # gate sign: drawn as an overlay sign on the entrance road
  1: "FENCE",
  2: [(-1.3, 0.6, 225, 1.0, RD + "light-curved.glb", None), (1.6, 3.9, 45, 1.0, RD + "light-curved.glb", None), (-1.6, 9.4, 225, 1.0, RD + "light-curved.glb", None)],
  3: [(2.6, -0.4, 300, 0.32, C + "tractor-shovel.glb", None)],
  4: [(-1.2, 7.6, 0, 0.55, C + "debris-tire.glb", None), (-1.0, 8.1, 40, 0.55, C + "debris-tire.glb", None), (-1.5, 8.2, 80, 0.55, C + "debris-tire.glb", None)],
  5: [(-0.6, -9.6, 0, 1.2, S + "planter.glb", None), (-4.4, -8.4, 0, 1.2, S + "planter.glb", None)],
  6: [],  # flag: overlay on the office roof
  7: [(4.2, -15.0, 0, 0.55, I + "chimney-large.glb", {"wall": "#eaf6ff", "roof": "#3e8ef7"})],
  8: [],  # billboard: overlay
}
# Always there: trees, crate piles at the dock, a parked truck.
STATIC = [(u, v, 0, k, S + "tree-large.glb", None) for (u, v, k) in [(-4.7, -16.5, 1.6), (-3.2, -17.8, 1.0), (0.4, -18, 1.5), (5.0, -10.5, 1.4), (-5.0, -4.5, 1.5), (-5.2, 1.5, 1.3), (5.1, 2.8, 1.4), (5.2, 11.5, 1.6), (-4.9, 11.8, 1.5), (-2.2, 17.6, 1.5), (3.6, 17.2, 1.3), (-0.6, -6.4, 1.1)]] + \
  [(u, v, 0, k, S + "tree-small.glb", None) for (u, v, k) in [(-3.8, -15.8, 1.2), (1.6, -17.2, 1.1), (4.6, -6.6, 1.1), (-4.4, 4.0, 1.1), (4.4, 13.4, 1.2), (-4.2, 15.0, 1.1), (1.8, 16.6, 1.1)]] + \
  [(u, v, r, .45, C + "box.glb", None) for (u, v, r) in [(-2.4, 0.4, 0), (-2.0, 0.6, 20), (-2.2, 0.9, 50), (-2.1, 0.6, 10)]]

# Fence: a row of 1-unit pieces along the back of the yard (world axes), as (x, z, rot) world positions.
FENCE = [(x + .5, -13.0, 0) for x in range(-13, -3)] + [(-13.0, z + .5, 90) for z in range(-13, -5)] + [(-3.0 + .5 + x, -13.0, 0) for x in range(2, 9)]
ROAD_V = 3.6     # the cross roads meet in front of the dock
GRASS_PATCHES = [(-3.5, -4, 3.2), (3.8, -3, 2.6), (-1.5, 4.8, 2.0), (4, 10.5, 3.0), (-3.8, 16, 2.8), (1.5, -14.5, 3.0), (-3.4, -13.5, 2.2)]
