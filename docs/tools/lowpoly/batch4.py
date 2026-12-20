# nature + resource nodes
from regi import reg
import math

def ore(m, vein, vein2, base='rock', n=6):
    m.rock(0.62, (0, 0, 0), base, scale=(1.1, 1.0, 1.05))
    m.rock(0.42, (0.45, 0.3, 0), 'rock_d', scale=(1, 1, 0.9)); m.rock(0.35, (-0.48, -0.25, 0), base, scale=(1, 1, 0.8))
    for i in range(n):
        a = i * 2.4; r = 0.42 + (i % 2) * 0.1; z = 0.25 + (i % 3) * 0.18
        m.box((0.2, 0.2, 0.2), (r * math.cos(a), r * math.sin(a), z), vein if i % 2 else vein2, rot=(i * 30, i * 17, i * 41), base=False, bevel=0.03)

@reg
def StoneNode(m):
    m.rock(0.7, (0, 0, 0), 'stone', scale=(1.1, 0.95, 1.0))
    m.rock(0.45, (0.55, -0.25, 0), 'stone_l', scale=(1, 1, 0.8)); m.rock(0.38, (-0.6, 0.2, 0), 'stone_d', scale=(1, 1, 0.75))

@reg
def RockCluster(m):
    for i, (x, y, r) in enumerate(((0, 0, 0.45), (0.5, 0.2, 0.32), (-0.4, 0.3, 0.3), (0.1, -0.45, 0.25), (-0.45, -0.3, 0.2))):
        m.rock(r, (x, y, 0), ('rock', 'stone', 'rock_d', 'stone_l', 'rock')[i], scale=(1.1, 1, 0.7))

@reg
def MossBoulder(m):
    m.rock(1.9, (0, 0, 0), 'stone', scale=(1.15, 1.1, 0.75))
    m.rock(1.0, (1.5, -0.8, 0), 'stone_d', scale=(1, 1, 0.7))
    m.ball(1.5, (-0.2, 0.2, 1.3), 'leaf_d', scale=(1.1, 1.0, 0.25), jitter=0.15)
    m.ball(0.8, (0.7, -0.6, 1.2), 'leaf', scale=(1.0, 1.0, 0.25), jitter=0.15)
    for i in range(4): m.ball(0.25, (-1.6 + i * 0.4, 1.4, 0.1), 'grass', jitter=0.3)

@reg
def Coal(m): ore(m, 'coal', 'black', 'rock_d', 8)
@reg
def IronOre(m): ore(m, 'ironore', 'rust_l')
@reg
def CopperOre(m): ore(m, 'copper', 'teal')
@reg
def GoldOre(m): ore(m, 'gold', 'gold_l')

@reg
def CrystalNode(m):
    m.rock(0.5, (0, 0, 0), 'rock_d', scale=(1.2, 1.2, 0.6))
    for i, (x, y, h, rx, ry) in enumerate(((0, 0, 1.1, 0, 0), (0.3, 0.1, 0.7, 0, 25), (-0.25, 0.2, 0.75, -20, -15), (0.05, -0.3, 0.6, 25, 5), (-0.3, -0.2, 0.5, 15, -25))):
        m.cone(0.18 + h * 0.06, h, (x, y, 0.1), 'crystal_l' if i == 0 else ('crystal', 'crystal_d')[i % 2], sides=6, rot=(rx, ry, 0))

@reg
def CrystalRock(m):
    m.rock(0.75, (0, 0, 0), 'rock_d', scale=(1.1, 1.05, 0.8))
    for i in range(6):
        a = i * 1.05
        m.cone(0.14, 0.45 + (i % 3) * 0.2, (0.5 * math.cos(a), 0.5 * math.sin(a), 0.35), 'crystal' if i % 2 else 'crystal_l', sides=5, rot=(math.sin(a) * -40, math.cos(a) * 40, 0))

@reg
def CrystalSpire(m):
    m.rock(0.9, (0, 0, 0), 'rock_d', scale=(1.2, 1.1, 0.5))
    m.cone(0.45, 3.0, (0, 0, 0), 'crystal_l', sides=6)
    m.cone(0.3, 1.8, (0.55, 0.2, 0), 'crystal', sides=6, rot=(0, 20, 0))
    m.cone(0.28, 1.5, (-0.5, 0.25, 0), 'crystal_d', sides=6, rot=(-10, -22, 0))
    m.cone(0.22, 1.0, (0.1, -0.55, 0), 'crystal', sides=6, rot=(25, 5, 0))

@reg
def CrystalTree(m):
    m.beam((0, 0, 0), (0.1, 0, 1.6), 0.3, 'crystal_d', True, 6)
    for i, (x, y, z) in enumerate(((-1.0, 0.1, 2.3), (1.0, -0.2, 2.5), (0.1, 0.3, 2.9), (-0.4, -0.5, 2.6), (0.6, 0.6, 2.2))):
        m.beam((0.1, 0, 1.5), (x * 0.7, y * 0.7, z - 0.3), 0.14, 'crystal_d', True, 5)
        m.ball(0.6 - (i % 2) * 0.12, (x, y, z), 'crystal' if i % 2 else 'crystal_l', scale=(1, 1, 0.8), jitter=0.15)
    for x, y in ((0.4, 0.3), (-0.3, -0.35)): m.cone(0.12, 0.4, (x, y, 0), 'crystal_l', sides=5)

@reg
def IcyRock(m):
    m.rock(0.75, (0, 0, 0), 'ice_d', scale=(1.1, 1.0, 0.95))
    m.rock(0.5, (0.55, 0.2, 0), 'ice', scale=(1, 1, 0.9)); m.rock(0.4, (-0.55, -0.2, 0), 'ice', scale=(1, 1, 0.7))
    m.ball(0.55, (0, 0, 1.05), 'snow', scale=(1.2, 1.1, 0.3), jitter=0.2)

@reg
def SnowPile(m):
    m.ball(0.8, (0, 0, 0.1), 'snow', scale=(1.0, 1.0, 0.7), jitter=0.15, flat_bottom=True)
    m.ball(0.45, (0.55, 0.3, 0.05), 'snow', scale=(1, 1, 0.6), jitter=0.2, flat_bottom=True)
    m.ball(0.35, (-0.55, -0.3, 0.05), 'ice', scale=(1, 1, 0.6), jitter=0.2, flat_bottom=True)

@reg
def IceWall(m):
    # v0.44: one ~6 m stretch of the frozen wall on the road to the Hollow (it used to be plain cubes):
    # tall faceted chunks of ice with a few leaning slabs and shards, on a heap of broken ice, snow on the tops.
    # Front (-y) and back look alike.
    W = 6.0
    for i in range(7):  # the heap at the bottom
        x = -W / 2 + 0.45 + i * (W - 0.9) / 6
        m.rock(0.55 + (i % 3) * 0.12, (x, m.rng.uniform(-0.35, 0.35), 0), 'ice_d' if i % 2 else 'glass', scale=(1.25, 1.15, 0.55), jitter=0.2)
    chunks = ((-2.4, 2.2, 'ice'), (-1.55, 2.7, 'glass'), (-0.7, 2.35, 'ice'), (0.2, 2.95, 'ice_d'), (1.05, 2.45, 'ice'), (1.9, 2.75, 'glass'), (2.55, 2.1, 'ice'))
    for i, (x, h, c) in enumerate(chunks):  # tall rough chunks side by side
        sz = h / (1.3 * 0.62)
        m.rock(0.62, (x + m.rng.uniform(-0.1, 0.1), m.rng.uniform(-0.15, 0.15), 0), c, scale=(0.95, 1.05, sz), jitter=0.2,
               rot=(m.rng.uniform(-5, 5), m.rng.uniform(-6, 6), 0))
        if i % 2 == 0: m.ball(0.34, (x, 0, h * 0.8), 'snow', scale=(1.3, 1.5, 0.45), jitter=0.2)
    for x, h, r in ((-1.15, 2.5, -9), (0.65, 2.2, 8), (2.25, 1.9, -6)):  # a few flat slabs leaning between them
        m.box((0.9, 0.55, h), (x, m.rng.uniform(-0.3, 0.3), 0.05), 'ice', rot=(m.rng.uniform(-8, 8), r, m.rng.uniform(-25, 25)), taper=(0.55, 0.7))
    for i in range(6):  # six-sided shards leaning out of the front and back
        x = -2.2 + i * 0.88 + m.rng.uniform(-0.15, 0.15)
        y = (-0.6, 0.6)[i % 2]
        m.cyl(0.3, (1.9, 1.5, 2.3, 1.7, 2.1, 1.4)[i], (x, y, 0.15), ('ice_d', 'ice', 'glass', 'ice', 'ice_d', 'glass')[i], sides=6, r2=0.06,
              rot=((-24, 24)[i % 2] + m.rng.uniform(-4, 4), m.rng.uniform(-14, 14), m.rng.uniform(0, 60)))
    for x, y in ((-1.2, -1.0), (1.4, 1.0), (0.2, -1.05), (-2.6, 0.95), (2.7, -0.9)):  # loose chunks at the foot
        m.rock(0.26, (x, y, 0), 'ice', scale=(1.1, 1, 0.8), jitter=0.25)

@reg
def Rubble(m):
    for i in range(9):
        a = i * 2.1; r = 0.15 + (i % 3) * 0.2
        m.box((0.35 + (i % 2) * 0.2, 0.25, 0.18 + (i % 3) * 0.05), (r * math.cos(a), r * math.sin(a), 0.05 * (i % 4)), ('concrete', 'brick', 'concrete_d', 'brick_d')[i % 4], rot=(i * 9, i * 7, i * 40))
    m.rock(0.4, (0, 0, 0), 'concrete_d', scale=(1.2, 1, 0.7))
    m.beam((-0.5, 0.2, 0.15), (0.5, 0.4, 0.55), 0.05, 'rust'); m.beam((-0.2, -0.5, 0.1), (0.3, 0.3, 0.4), 0.04, 'rust')

@reg
def ScrapPile(m):
    m.rock(0.55, (0, 0, 0), 'dirt_d', scale=(1.4, 1.4, 0.5))
    with m.at((0.1, 0.0, 0.2), (8, -5, 20)): m.box((0.7, 0.5, 0.3), (0, 0, 0), 'rust', bevel=0.03)
    m.cyl(0.18, 0.6, (-0.4, 0.2, 0.15), 'metal', rot=(80, 0, 30), sides=8)
    m.cyl(0.25, 0.15, (0.35, 0.45, 0.05), 'tire', rot=(70, 0, 10), sides=10)
    m.box((0.6, 0.05, 0.4), (-0.15, -0.35, 0.3), 'metal_l', rot=(20, 10, -15))
    m.box((0.4, 0.3, 0.25), (0.45, -0.3, 0.05), 'blue_d', rot=(0, 15, 30), bevel=0.02)
    for i in range(4): m.beam((-0.6 + i * 0.3, -0.1, 0.1), (-0.3 + i * 0.25, 0.4, 0.6 + (i % 2) * 0.2), 0.04, 'rust_d' if i % 2 else 'metal_d')
    m.box((0.2, 0.2, 0.2), (0.0, 0.3, 0.45), 'yellow_d', rot=(30, 20, 10), bevel=0.02)

@reg
def FallenLog(m):
    m.cyl(0.28, 1.0, (-0.5, 0, 0.28), 'bark', rot=(0, 90, 0), sides=8)
    for x in (-0.505, 0.5): m.cyl(0.22, 0.02, (x, 0, 0.28), 'wood_l', rot=(0, 90, 0), sides=8)
    m.cyl(0.1, 0.02, (0.51, 0, 0.28), 'wood', rot=(0, 90, 0), sides=8)
    m.ball(0.2, (0.1, 0.05, 0.53), 'leaf_d', scale=(1.4, 1, 0.4), jitter=0.2)
    m.beam((-0.2, 0, 0.45), (-0.1, 0.35, 0.6), 0.06, 'bark')
    m.ball(0.06, (0.3, -0.25, 0.3), 'mush', scale=(1, 1, 0.5)); m.ball(0.05, (0.38, -0.26, 0.22), 'mush', scale=(1, 1, 0.5))

@reg
def Stump(m):
    m.cyl(0.42, 0.5, (0, 0, 0), 'bark', sides=8, r2=0.38)
    m.cyl(0.36, 0.03, (0, 0, 0.5), 'wood_l', sides=8); m.cyl(0.2, 0.035, (0, 0, 0.5), 'wood', sides=8)
    for a in (20, 140, 260):
        r = math.radians(a)
        m.beam((0.3 * math.cos(r), 0.3 * math.sin(r), 0.15), (0.6 * math.cos(r), 0.6 * math.sin(r), 0.0), 0.16, 'bark')
    m.beam((0, 0, 0.53), (0.15, 0.1, 0.53), 0.06, 'wood_d') if False else None
    m.ball(0.08, (0.2, -0.35, 0.2), 'mush', scale=(1, 1, 0.5)); m.ball(0.15, (-0.35, 0.1, 0.1), 'leaf', jitter=0.3)

def bush(m, col, col2, n=7, fruit=None, fcol=None):
    m.ball(0.42, (0, 0, 0.32), col, scale=(1.1, 1.1, 0.85), jitter=0.12)
    for i in range(n):
        a = i * math.pi * 2 / n
        m.ball(0.27, (0.33 * math.cos(a), 0.33 * math.sin(a), 0.22 + (i % 2) * 0.12), col2 if i % 2 else col, jitter=0.15)
    if fruit:
        for i in range(fruit):
            a = i * 2.4; z = 0.3 + (i % 3) * 0.15
            m.ball(0.06, (0.5 * math.cos(a), 0.5 * math.sin(a), z), fcol, sub=1)

@reg
def BerryBush(m): bush(m, 'leaf', 'leaf_d', 7, 12, 'berry')

@reg
def FiberBush(m):
    for i in range(16):
        a = i * 2.4; r = 0.12 + (i % 4) * 0.08
        m.beam((r * math.cos(a) * 0.3, r * math.sin(a) * 0.3, 0), (r * math.cos(a) * 1.6, r * math.sin(a) * 1.6, 0.55 + (i % 3) * 0.17), 0.06, ('grass', 'leaf_l', 'hay', 'leaf')[i % 4])
    m.cyl(0.25, 0.12, (0, 0, 0), 'leaf_d', sides=7)

@reg
def GrassTuft(m):
    for i in range(9):
        a = i * 2.4; r = 0.1 + (i % 3) * 0.05
        m.cone(0.05, 0.35 + (i % 3) * 0.1, (r * math.cos(a), r * math.sin(a), 0), 'grass' if i % 2 else 'leaf_l', sides=3, rot=(math.sin(a) * -20, math.cos(a) * 20, 0))

@reg
def Reeds(m):
    for i in range(12):
        a = i * 2.4; r = 0.1 + (i % 4) * 0.1
        h = 0.65 + (i % 3) * 0.18
        x, y = r * math.cos(a), r * math.sin(a)
        m.beam((x, y, 0), (x * 1.3, y * 1.3, h), 0.035, 'leaf' if i % 2 else 'olive')
        if i % 3 == 0: m.cyl(0.04, 0.16, (x * 1.3, y * 1.3, h - 0.02), 'wood_d', sides=6)
    m.cyl(0.5, 0.03, (0, 0, 0), 'water', sides=10)

@reg
def Flowers(m):
    m.cyl(0.3, 0.06, (0, 0, 0), 'grass', sides=8)
    cols = ['flower_y', 'flower_p', 'flower_w', 'red_l', 'purple', 'orange']
    for i in range(8):
        a = i * 2.4; r = 0.08 + (i % 3) * 0.08
        x, y = r * math.cos(a), r * math.sin(a); h = 0.18 + (i % 3) * 0.06
        m.beam((x, y, 0), (x, y, h), 0.02, 'leaf')
        m.cyl(0.06, 0.03, (x, y, h), cols[i % len(cols)], sides=5); m.cyl(0.02, 0.035, (x, y, h + 0.005), 'yellow', sides=4)
    for i in range(3): m.box((0.08, 0.03, 0.02), (0.1 * i - 0.1, 0.1, 0.08), 'leaf_l', rot=(0, 30, i * 60))

@reg
def Mushrooms(m):
    for i, (x, y, h, r) in enumerate(((0, 0, 0.32, 0.17), (0.18, 0.12, 0.22, 0.12), (-0.15, 0.1, 0.18, 0.1), (0.05, -0.18, 0.14, 0.08))):
        m.cyl(r * 0.35, h, (x, y, 0), 'cream', sides=6)
        m.cyl(r, r * 0.6, (x, y, h - 0.02), 'mush' if i != 2 else 'orange', sides=8, r2=r * 0.3)
        m.ball(r * 0.18, (x + r * 0.4, y, h + r * 0.15), 'white', sub=1)
    m.cyl(0.25, 0.03, (0, 0, 0), 'leaf_d', sides=7)
