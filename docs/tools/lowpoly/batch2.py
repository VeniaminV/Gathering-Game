# furniture and camp stations. front = -y
from regi import reg
import math

def legs(m, w, d, h, col='wood_d', t=0.07, inset=0.04):
    for x in (-1, 1):
        for y in (-1, 1): m.box((t, t, h), (x * (w / 2 - inset - t / 2), y * (d / 2 - inset - t / 2), 0), col)

def drawer(m, x, y, z, w, h, col='wood_l', knob='metal_l'):
    m.box((w, 0.03, h), (x, y - 0.015, z), col)
    m.box((0.1, 0.03, 0.03), (x, y - 0.04, z + h / 2 - 0.015), knob)

@reg
def Bed(m):
    W, L = 1.1, 2.0  # headboard at -y (Unity +z)
    legs(m, W, L, 0.25, 'wood_d', 0.09, 0.0)
    m.box((W, L, 0.14), (0, 0, 0.2), 'wood', bevel=0.02)
    m.box((W * 0.96, L * 0.95, 0.2), (0, 0.02, 0.34), 'cream', bevel=0.04)
    m.box((W * 0.98, L * 0.6, 0.06), (0, 0.38, 0.5), 'blue', bevel=0.03)
    m.box((W * 1.0, 0.25, 0.22), (0, 0.0, 0.34), 'blue_d', bevel=0.03)
    m.box((W * 0.65, 0.3, 0.12), (0, -0.72, 0.54), 'white', bevel=0.05)
    m.box((W + 0.06, 0.1, 0.95), (0, -L / 2 - 0.03, 0), 'wood_d', bevel=0.02)
    m.box((W + 0.1, 0.13, 0.06), (0, -L / 2 - 0.03, 0.95), 'wood_dd')
    m.box((W + 0.06, 0.1, 0.55), (0, L / 2 + 0.03, 0), 'wood_d', bevel=0.02)

@reg
def BunkBeds(m):
    W, L = 1.0, 2.0
    for x in (-1, 1):
        for y in (-1, 1): m.box((0.09, 0.09, 1.8), (x * (W / 2), y * (L / 2), 0), 'wood_d')
    for z, blanket in ((0.25, 'olive'), (1.1, 'red_d')):
        m.box((W, L, 0.1), (0, 0, z), 'wood')
        m.box((W * 0.94, L * 0.94, 0.14), (0, 0, z + 0.1), 'cream', bevel=0.03)
        m.box((W * 0.96, L * 0.6, 0.05), (0, 0.35, z + 0.23), blanket, bevel=0.02)
        m.box((W * 0.6, 0.28, 0.1), (0, -0.75, z + 0.24), 'white', bevel=0.04)
    for z in (1.45, 1.62): m.box((0.05, L, 0.05), (-W / 2, 0, z), 'wood_d')
    for z in (1.45, 1.62): m.box((0.05, L * 0.5, 0.05), (W / 2, 0.5, z), 'wood_d')
    for z in (0.35, 0.65, 0.95, 1.25): m.box((0.05, 0.4, 0.04), (W / 2 + 0.02, -L / 2 + 0.3, z), 'wood_l')
    m.box((0.06, 0.06, 1.7), (W / 2 + 0.02, -L / 2 + 0.52, 0), 'wood_d')

@reg
def Nightstand(m):
    m.box((0.6, 0.55, 0.55), (0, 0, 0.04), 'wood', bevel=0.02)
    legs(m, 0.6, 0.55, 0.06, 'wood_d', 0.06, 0.02)
    m.box((0.64, 0.58, 0.05), (0, 0, 0.59), 'wood_d', bevel=0.01)
    drawer(m, 0, -0.275, 0.36, 0.5, 0.18); drawer(m, 0, -0.275, 0.12, 0.5, 0.18)
    m.cyl(0.08, 0.04, (0.12, 0.05, 0.64), 'metal_d', sides=8); m.cyl(0.02, 0.25, (0.12, 0.05, 0.64), 'metal_d', sides=5)
    m.cyl(0.12, 0.15, (0.12, 0.05, 0.86), 'lamp', sides=8, r2=0.07)
    m.box((0.18, 0.12, 0.03), (-0.15, 0.0, 0.64), 'red_d')

@reg
def Bookshelf(m):
    W, D, H = 1.2, 0.4, 1.8
    m.box((W, D, 0.06), (0, 0, 0), 'wood_d')
    for x in (-1, 1): m.box((0.06, D, H), (x * (W / 2 - 0.03), 0, 0), 'wood_d')
    m.box((W, 0.04, H), (0, D / 2 - 0.02, 0), 'wood')
    m.box((W + 0.04, D + 0.04, 0.06), (0, 0, H), 'wood_dd')
    cols = ['red', 'blue', 'green_p', 'yellow_d', 'brick_d', 'blue_d', 'cream', 'olive', 'purple', 'orange']
    for k, z in enumerate((0.06, 0.48, 0.9, 1.32)):
        m.box((W - 0.1, D - 0.04, 0.04), (0, 0, z), 'wood_d')
        x = -W / 2 + 0.1
        i = k * 3
        while x < W / 2 - 0.15:
            bw = m.rng.uniform(0.05, 0.1); bh = m.rng.uniform(0.25, 0.36)
            tilt = 0 if m.rng.random() > 0.15 else 12
            m.box((bw, D * 0.75, bh), (x + bw / 2, 0, z + 0.04), cols[i % len(cols)], rot=(0, tilt, 0))
            x += bw + 0.008; i += 1
            if m.rng.random() < 0.08: x += 0.12

@reg
def Desk(m):
    m.box((1.4, 0.75, 0.06), (0, 0, 0.72), 'wood', bevel=0.01)
    m.box((0.45, 0.7, 0.72), (0.45, 0, 0), 'wood_d')
    for i in range(3): drawer(m, 0.45, -0.35, 0.06 + i * 0.22, 0.38, 0.18)
    for y in (-1, 1): m.box((0.06, 0.06, 0.72), (-0.65, y * 0.3, 0), 'wood_d')
    m.box((0.06, 0.6, 0.06), (-0.65, 0, 0.15), 'wood_d')
    m.box((0.4, 0.3, 0.02), (-0.2, 0, 0.78), 'paper', rot=(0, 0, 8)); m.box((0.3, 0.22, 0.03), (-0.15, -0.05, 0.79), 'paper', rot=(0, 0, -10))
    m.box((0.12, 0.12, 0.04), (0.3, 0.15, 0.78), 'metal_d'); m.cyl(0.02, 0.3, (0.3, 0.15, 0.8), 'metal_d', rot=(0, -20, 0), sides=5)
    m.box((0.2, 0.12, 0.08), (0.42, 0.15, 1.06), 'lamp')
    m.cyl(0.04, 0.1, (-0.5, 0.2, 0.78), 'red', sides=8)
    # chair
    with m.at((-0.1, -0.6, 0)):
        legs(m, 0.42, 0.42, 0.44, 'wood_d', 0.05, 0.0)
        m.box((0.44, 0.44, 0.05), (0, 0, 0.44), 'wood_l')
        m.box((0.44, 0.05, 0.45), (0, -0.2, 0.49), 'wood_l')
    m.parts[-1:] = m.parts[-1:]

@reg
def KitchenCabinet(m):
    W, D, H = 1.2, 0.6, 0.9
    m.box((W, D, 0.08), (0, 0.02, 0), 'dark')
    m.box((W, D - 0.04, H - 0.08), (0, 0.02, 0.08), 'cream')
    for x in (-0.3, 0.3):
        m.box((0.56, 0.03, 0.55), (x, -D / 2 + 0.01, 0.12), 'white', bevel=0.01)
        m.box((0.03, 0.03, 0.14), (x + (0.2 if x < 0 else -0.2), -D / 2 - 0.02, 0.45), 'metal')
    for x in (-0.3, 0.3): drawer(m, x, -D / 2 + 0.02, 0.7, 0.56, 0.12, 'white', 'metal')
    m.box((W + 0.04, D + 0.02, 0.06), (0, 0, H), 'stone_l')
    m.box((0.45, 0.35, 0.04), (0.3, 0.05, H + 0.03), 'metal_d')
    m.cyl(0.02, 0.25, (0.3, 0.2, H + 0.06), 'metal', sides=5); m.box((0.02, 0.15, 0.02), (0.3, 0.13, H + 0.3), 'metal')
    m.cyl(0.11, 0.1, (-0.3, 0.05, H + 0.06), 'red_d', sides=8)

@reg
def Fridge(m):
    W, D, H = 0.8, 0.75, 1.75
    m.box((W, D, H), (0, 0, 0), 'mint', bevel=0.07)
    m.box((W * 0.96, 0.04, H * 0.62), (0, -D / 2 - 0.0, 0.04), 'mint', bevel=0.02)
    m.box((W * 0.96, 0.04, H * 0.3), (0, -D / 2 - 0.0, H * 0.67), 'mint', bevel=0.02)
    m.box((0.05, 0.06, 0.45), (W / 2 - 0.12, -D / 2 - 0.04, 0.6), 'metal_l')
    m.box((0.05, 0.06, 0.25), (W / 2 - 0.12, -D / 2 - 0.04, H * 0.7), 'metal_l')
    m.box((0.12, 0.02, 0.1), (-0.15, -D / 2 - 0.03, 1.0), 'red'); m.box((0.15, 0.02, 0.12), (-0.05, -D / 2 - 0.03, 0.8), 'paper')
    m.box((0.2, 0.02, 0.25), (0.15, -D / 2 - 0.025, 0.25), 'rust')
    m.box((W, 0.05, 0.06), (0, -D / 2, 0.0), 'dark')

@reg
def MedFridge(m):
    W, D, H = 0.8, 0.7, 0.95
    m.box((W, D, H), (0, 0, 0), 'med', bevel=0.05)
    m.box((W * 0.92, 0.04, H * 0.85), (0, -D / 2, 0.06), 'white', bevel=0.02)
    m.box((0.05, 0.05, 0.3), (W / 2 - 0.12, -D / 2 - 0.04, 0.35), 'metal')
    m.box((0.08, 0.02, 0.25), (-0.1, -D / 2 - 0.03, 0.5), 'cross'); m.box((0.25, 0.02, 0.08), (-0.1, -D / 2 - 0.03, 0.585), 'cross')
    m.box((0.25, 0.02, 0.1), (-0.1, -D / 2 - 0.03, 0.2), 'blue_l')

@reg
def DrinksCooler(m):
    W, D, H = 0.9, 0.7, 1.9
    m.box((W, D, H), (0, 0, 0), 'red', bevel=0.04)
    m.box((W * 0.86, 0.03, H * 0.7), (0, -D / 2, 0.35), 'glass_d')
    for z in (0.45, 0.75, 1.05, 1.35, 1.65):
        m.box((W * 0.8, 0.02, 0.02), (0, -D / 2 - 0.02, z + 0.22), 'metal')
        for i in range(6):
            m.cyl(0.04, 0.2, (-0.3 + i * 0.12, -D / 2 + 0.06, z), ('can_r', 'can_g', 'can_b', 'can_y', 'orange', 'white')[(i + int(z * 10)) % 6], sides=6)
    m.box((W, 0.04, 0.3), (0, -D / 2, H - 0.32), 'white'); m.box((W * 0.7, 0.045, 0.14), (0, -D / 2, H - 0.25), 'red_d')
    m.box((W, 0.05, 0.25), (0, -D / 2, 0.02), 'dark')

@reg
def Footlocker(m):
    W, D, H = 0.95, 0.55, 0.5
    m.box((W, D, H * 0.8), (0, 0, 0), 'olive', bevel=0.03)
    m.box((W + 0.02, D + 0.02, H * 0.2), (0, 0, H * 0.8), 'olive_d', bevel=0.03)
    for x in (-1, 1): m.box((0.06, D + 0.04, H + 0.02), (x * (W / 2 - 0.12), 0, 0), 'metal_d')
    m.box((0.12, 0.04, 0.12), (0, -D / 2 - 0.02, H * 0.65), 'metal_l')
    for x in (-1, 1): m.box((0.04, 0.12, 0.06), (x * (W / 2 + 0.02), 0, H * 0.6), 'dark')
    m.box((0.3, 0.02, 0.1), (0.2, -D / 2 - 0.01, 0.15), 'cream')

@reg
def Toolbox(m):
    m.box((0.6, 0.3, 0.25), (0, 0, 0), 'red', bevel=0.03)
    m.box((0.62, 0.32, 0.08), (0, 0, 0.25), 'red_d', bevel=0.02, taper=(0.95, 0.8))
    for x in (-1, 1): m.box((0.04, 0.04, 0.12), (x * 0.15, 0, 0.32), 'dark')
    m.box((0.34, 0.05, 0.04), (0, 0, 0.44), 'dark')
    m.box((0.08, 0.02, 0.06), (0, -0.16, 0.2), 'metal_l')
    m.box((0.2, 0.02, 0.06), (0.15, -0.16, 0.06), 'rust')

@reg
def Locker(m):
    W, D, H = 0.95, 0.5, 1.85
    for i, c in enumerate(('metal', 'blue_d', 'metal')):
        x = -W / 3 + i * W / 3
        m.box((W / 3 - 0.01, D, H), (x, 0, 0), 'metal_d')
        m.box((W / 3 - 0.05, 0.03, H - 0.12), (x, -D / 2, 0.06), c)
        for z in (1.5, 1.56, 1.62): m.box((W / 3 - 0.12, 0.035, 0.02), (x, -D / 2 - 0.01, z), 'iron')
        m.box((0.03, 0.04, 0.12), (x + 0.08, -D / 2 - 0.02, 0.95), 'metal_l')
    m.box((W + 0.02, D + 0.02, 0.05), (0, 0, H), 'iron')
    m.box((0.15, 0.03, 0.2), (0.3, -D / 2 - 0.02, 0.4), 'rust'); m.box((0.15, 0.035, 0.1), (-0.32, -D / 2 - 0.02, 1.3), 'paper')

@reg
def Wardrobe(m):
    W, D, H = 1.3, 0.6, 1.95
    m.box((W, D, H - 0.1), (0, 0, 0.1), 'wood', bevel=0.02)
    legs(m, W, D, 0.12, 'wood_dd', 0.09, 0.0)
    m.box((W + 0.08, D + 0.06, 0.08), (0, 0, H), 'wood_d', bevel=0.02)
    for x in (-1, 1):
        m.box((W / 2 - 0.06, 0.03, H - 0.4), (x * W / 4, -D / 2, 0.42), 'wood_l', bevel=0.01)
        m.box((W / 2 - 0.2, 0.035, H - 0.75), (x * W / 4, -D / 2 - 0.01, 0.6), 'wood')
        m.box((0.03, 0.04, 0.12), (x * 0.06, -D / 2 - 0.03, 1.1), 'gold')
    drawer(m, 0, -D / 2, 0.16, W - 0.12, 0.2)

def shelf_unit(m, W, D, H, n, frame='metal_d', board='metal_l', back=None):
    for x in (-1, 1):
        for y in (-1, 1): m.box((0.05, 0.05, H), (x * (W / 2 - 0.025), y * (D / 2 - 0.025), 0), frame)
    if back: m.box((W, 0.03, H * 0.95), (0, D / 2 - 0.02, 0.05), back)
    zs = [0.08 + i * (H - 0.15) / (n - 1) for i in range(n)]
    for z in zs: m.box((W, D, 0.04), (0, 0, z), board)
    return zs

@reg
def ShopShelf(m):
    W, D, H = 1.3, 0.45, 1.6
    zs = shelf_unit(m, W, D, H, 4, 'metal_d', 'metal_l', 'metal')
    cols = ['can_r', 'can_g', 'can_b', 'can_y', 'orange', 'white', 'red_d', 'teal']
    for k, z in enumerate(zs[:-1]):
        x = -W / 2 + 0.1
        while x < W / 2 - 0.1:
            c = cols[(k * 3 + int(x * 10)) % len(cols)]
            if (k + int(x * 7)) % 3 == 0: m.box((0.16, 0.2, 0.22), (x + 0.08, -0.05, z + 0.04), c); x += 0.18
            else:
                for j in range(2): m.cyl(0.045, 0.13, (x + 0.05, -0.12 + j * 0.13, z + 0.04), c, sides=7)
                x += 0.11
            if m.rng.random() < 0.12: x += 0.15

@reg
def PantryShelf(m):
    W, D, H = 1.3, 0.45, 1.8
    zs = shelf_unit(m, W, D, H, 4, 'wood_d', 'wood', 'wood_d')
    for k, z in enumerate(zs[:-1]):
        for i in range(6):
            x = -0.5 + i * 0.2
            if (i + k) % 4 == 3: continue
            if k == 0: m.box((0.17, 0.3, 0.2), (x, 0, z + 0.04), 'canvas', bevel=0.03); continue
            m.cyl(0.06, 0.18, (x, -0.05, z + 0.04), 'glass', sides=7)
            m.cyl(0.05, 0.1, (x, -0.05, z + 0.05), ('red', 'orange', 'leaf', 'yellow', 'berry')[(i + k) % 5], sides=7)
            m.cyl(0.062, 0.03, (x, -0.05, z + 0.22), ('red_d', 'yellow_d', 'cloth')[i % 3], sides=7)

@reg
def MedShelf(m):
    W, D, H = 1.3, 0.4, 1.6
    zs = shelf_unit(m, W, D, H, 4, 'metal', 'med', 'med')
    for k, z in enumerate(zs[:-1]):
        for i in range(5):
            x = -0.48 + i * 0.24
            if (i + k) % 3 == 1:
                m.box((0.18, 0.2, 0.14), (x, 0, z + 0.04), 'white'); m.box((0.06, 0.205, 0.04), (x, 0, z + 0.09), 'cross')
            elif (i + k) % 3 == 0:
                for j in range(2): m.cyl(0.04, 0.12, (x - 0.04 + j * 0.08, -0.05, z + 0.04), ('orange', 'blue_l', 'white')[(i + j) % 3], sides=6)
            else: m.box((0.16, 0.15, 0.22), (x, 0, z + 0.04), 'blue_l')
    m.box((0.12, 0.02, 0.04), (0, -D / 2 - 0.0, H - 0.2), 'cross'); m.box((0.04, 0.02, 0.12), (0, -D / 2, H - 0.24), 'cross')

@reg
def CashCounter(m):
    W, D, H = 1.3, 0.65, 1.0
    m.box((W, D, H), (0, 0, 0), 'wood', bevel=0.02)
    for i in range(5): m.box((0.24, 0.02, H - 0.15), (-0.52 + i * 0.26, -D / 2, 0.08), 'wood_l' if i % 2 else 'plank')
    m.box((W + 0.06, D + 0.06, 0.06), (0, 0, H), 'wood_dd')
    with m.at((0.25, 0.05, H + 0.06)):
        m.box((0.45, 0.4, 0.15), (0, 0, 0), 'metal_d', bevel=0.02)
        m.box((0.4, 0.15, 0.2), (0, 0.1, 0.15), 'metal_d', rot=(-20, 0, 0))
        m.box((0.3, 0.02, 0.12), (0, 0.02, 0.25), 'teal', rot=(-20, 0, 0))
        m.box((0.36, 0.2, 0.02), (0, -0.08, 0.15), 'dark')
    m.box((0.3, 0.2, 0.05), (-0.3, 0.0, H + 0.06), 'paper')

@reg
def TrophyShelf(m):
    W, D, H = 1.5, 0.45, 1.9
    zs = shelf_unit(m, W, D, H, 4, 'wood_d', 'wood', 'wood_dd')
    m.box((W + 0.06, D + 0.04, 0.08), (0, 0, H), 'wood_d')
    m.box((0.3, 0.03, 0.3), (0, -D / 2 - 0.01, H - 0.05), 'gold')
    for k, z in enumerate(zs[:-1]):
        for i in range(3):
            x = -0.45 + i * 0.45
            m.box((0.18, 0.12, 0.05), (x, 0, z + 0.04), 'wood_dd')
            if (i + k) % 3 == 0: m.cyl(0.07, 0.12, (x, 0, z + 0.09), 'gold', sides=8, r2=0.03); m.cyl(0.1, 0.1, (x, 0, z + 0.21), 'gold_l', sides=8, r2=0.06)
            elif (i + k) % 3 == 1: m.ball(0.09, (x, 0, z + 0.18), 'crystal', scale=(1, 1, 1.4))
            else: m.box((0.08, 0.08, 0.2), (x, 0, z + 0.09), 'stone_l', rot=(0, 0, 20)); m.ball(0.07, (x, 0, z + 0.32), 'bark', scale=(1.5, 1, 0.8))

@reg
def ExpeditionTable(m):
    W, D = 1.6, 1.0
    legs(m, W, D, 0.8, 'wood_d', 0.09, 0.05)
    m.box((W, D, 0.08), (0, 0, 0.8), 'wood', bevel=0.02)
    m.box((W * 0.75, D * 0.7, 0.02), (0, 0, 0.88), 'map', rot=(0, 0, 3))
    for x, y, c in ((-0.3, -0.1, 'red'), (0.2, 0.15, 'blue'), (0.35, -0.15, 'green_p')): m.cone(0.035, 0.12, (x, y, 0.9), c, sides=5)
    m.box((0.3, 0.02, 0.02), (-0.05, 0.0, 0.905), 'red_d', rot=(0, 0, 25))
    m.cyl(0.07, 0.15, (-0.62, 0.32, 0.88), 'lamp', sides=6); m.cyl(0.08, 0.03, (-0.62, 0.32, 1.03), 'iron', sides=6)
    m.box((0.2, 0.15, 0.06), (0.62, 0.32, 0.88), 'leather'); m.cyl(0.02, 0.2, (0.55, -0.3, 0.9), 'metal_d', rot=(0, 90, 30), sides=5)

@reg
def Stash(m):
    # a big chest with a lean-to and sacks
    m.box((1.8, 1.8, 0.1), (0, 0, 0), 'wood_d')
    m.box((1.3, 0.8, 0.6), (0, 0.2, 0.1), 'wood', bevel=0.03)
    m.box((1.34, 0.84, 0.2), (0, 0.2, 0.7), 'wood_d', bevel=0.03, taper=(1, 0.8))
    for x in (-1, 1): m.box((0.06, 0.86, 0.85), (x * 0.45, 0.2, 0.08), 'iron')
    m.box((0.14, 0.04, 0.16), (0, -0.22, 0.55), 'gold')
    m.ball(0.3, (-0.6, -0.5, 0.35), 'canvas', scale=(1, 1, 1.1)); m.cone(0.08, 0.15, (-0.6, -0.5, 0.65), 'canvas_d', sides=6)
    m.ball(0.26, (-0.15, -0.6, 0.3), 'canvas_d', scale=(1, 1, 1.0))
    m.box((0.45, 0.4, 0.4), (0.6, -0.5, 0.1), 'plank', rot=(0, 0, 12), bevel=0.02)
    m.cyl(0.18, 0.5, (0.75, 0.75, 0.1), 'blue_d', sides=8)
    for x in (-0.8, 0.8): m.box((0.1, 0.1, 1.35), (x, 0.8, 0.0), 'wood_d')
    m.box((1.9, 1.0, 0.06), (0, 0.35, 1.2), 'canvas', rot=(-15, 0, 0))

@reg
def Anvil(m):
    m.cyl(0.4, 0.5, (0, 0, 0), 'wood', sides=10)
    for z in (0.08, 0.4): m.cyl(0.41, 0.05, (0, 0, z), 'iron', sides=10)
    m.cyl(0.32, 0.03, (0, 0, 0.5), 'wood_l', sides=10)
    m.box((0.3, 0.5, 0.12), (0, 0, 0.53), 'iron')
    m.box((0.18, 0.3, 0.12), (0, 0, 0.65), 'iron')
    m.box((0.36, 0.7, 0.16), (0, 0.05, 0.77), 'iron', bevel=0.02)
    m.cone(0.08, 0.3, (0, -0.3, 0.85), 'iron', rot=(90, 0, 0), sides=6)
    m.box((0.05, 0.3, 0.04), (0.12, 0.1, 0.93), 'wood_d', rot=(0, 0, 25)); m.box((0.1, 0.08, 0.06), (0.18, -0.03, 0.93), 'metal_d', rot=(0, 0, 25))

@reg
def CookingPot(m):
    top = (0, 0, 1.6)
    for a in (90, 210, 330):
        r = math.radians(a)
        m.beam((0.6 * math.cos(r), 0.6 * math.sin(r), 0), top, 0.07, 'wood_d')
    m.cyl(0.02, 0.6, (0, 0, 1.0), 'iron', sides=4)
    m.cyl(0.3, 0.36, (0, 0, 0.62), 'iron', sides=10, r2=0.34)
    m.cyl(0.35, 0.04, (0, 0, 0.98), 'dark', sides=10)
    m.cyl(0.31, 0.02, (0, 0, 0.97), 'orange', sides=10)
    m.beam((-0.32, 0, 0.98), (0, 0, 1.15), 0.025, 'iron'); m.beam((0.32, 0, 0.98), (0, 0, 1.15), 0.025, 'iron')
    for i in range(7):
        a = i * math.pi * 2 / 7
        m.rock(0.13, (0.42 * math.cos(a), 0.42 * math.sin(a), 0), 'stone', scale=(1, 1, 0.7))
    for a in (20, 100, 200):
        r = math.radians(a); m.beam((0.3 * math.cos(r), 0.3 * math.sin(r), 0.05), (-0.2 * math.cos(r), -0.2 * math.sin(r), 0.2), 0.09, 'bark')
    m.cone(0.15, 0.35, (0, 0, 0.12), 'orange', sides=5); m.cone(0.08, 0.25, (0.05, 0.0, 0.12), 'yellow', sides=5)

@reg
def Campfire(m):
    for i in range(9):
        a = i * math.pi * 2 / 9
        m.rock(0.15, (0.45 * math.cos(a), 0.45 * math.sin(a), 0), 'stone' if i % 2 else 'stone_d', scale=(1, 1, 0.7))
    m.cyl(0.35, 0.03, (0, 0, 0), 'coal', sides=9)
    for a in (0, 72, 144, 216, 288):
        with m.at((0, 0, 0.08), (0, 0, a)):
            m.box((0.55, 0.11, 0.11), (0.12, 0, 0), 'bark', rot=(0, -25, 0), base=False)
    m.cone(0.2, 0.5, (0, 0, 0.08), 'orange', sides=5)
    m.cone(0.12, 0.38, (0.03, 0.02, 0.1), 'yellow', sides=5)
    m.cone(0.08, 0.22, (-0.1, 0.06, 0.08), 'red_l', sides=5)

@reg
def Forge(m):
    # stone furnace with chimney, bellows, coal
    m.box((1.8, 1.0, 0.15), (0, 0, 0), 'stone_d')
    m.box((1.1, 0.9, 1.0), (-0.25, 0, 0.15), 'stone', bevel=0.04)
    for i in range(4):
        for j in range(3): m.box((0.26, 0.03, 0.22), (-0.65 + i * 0.27 + (j % 2) * 0.13, -0.46, 0.2 + j * 0.26), 'stone_l' if (i + j) % 2 else 'stone')
    m.box((0.5, 0.05, 0.4), (-0.25, -0.46, 0.35), 'dark'); m.box((0.42, 0.06, 0.3), (-0.25, -0.47, 0.37), 'orange')
    m.box((0.7, 0.6, 1.25), (-0.35, 0.1, 1.15), 'stone', taper=(0.7, 0.7))
    m.box((0.45, 0.4, 0.6), (-0.35, 0.1, 1.8), 'brick_d')
    m.box((0.52, 0.47, 0.08), (-0.35, 0.1, 2.38), 'stone_d')
    m.box((0.55, 0.6, 0.65), (0.55, 0, 0.15), 'wood_d', bevel=0.02)
    m.box((0.6, 0.65, 0.06), (0.55, 0, 0.8), 'wood', bevel=0.01)
    m.cyl(0.18, 0.06, (0.55, 0, 0.86), 'coal', sides=8); m.ball(0.12, (0.5, 0.05, 0.92), 'coal', jitter=0.25)
    with m.at((0.35, -0.2, 1.0), (0, 0, -20)):
        m.box((0.3, 0.45, 0.12), (0, 0, 0), 'leather', taper=(0.6, 1)); m.box((0.05, 0.3, 0.03), (0, 0.3, 0.06), 'wood_d')
    m.box((0.06, 0.5, 0.03), (0.75, -0.1, 0.89), 'metal_d', rot=(0, 0, 20))

@reg
def TanningRack(m):
    for x in (-0.85, 0.85): m.box((0.1, 0.1, 1.8), (x, 0, 0), 'wood_d', rot=(-8, 0, 0))
    for z in (0.3, 1.65): m.box((1.9, 0.08, 0.08), (0, 0.05 + (1.65 - z) * 0.0, z), 'wood_d')
    m.box((0.08, 0.8, 0.08), (0.85, 0.35, 0.0), 'wood_d', rot=(30, 0, 0)); m.box((0.08, 0.8, 0.08), (-0.85, 0.35, 0.0), 'wood_d', rot=(30, 0, 0))
    pts = [(-0.55, 0), (-0.65, 0.4), (-0.45, 0.6), (-0.5, 0.95), (-0.3, 1.15), (0.3, 1.15), (0.5, 0.95), (0.45, 0.6), (0.65, 0.4), (0.55, 0), (0.2, -0.1), (-0.2, -0.1)]
    m.poly(pts, 0.03, (0, 0.06, 0.45), 'leather', rot=(90 - 8, 0, 0))
    for x, z in ((-0.6, 0.5), (0.6, 0.5), (-0.4, 1.5), (0.4, 1.5), (0, 0.35)):
        m.box((0.02, 0.02, 0.15), (x * 1.1, 0.04, z), 'canvas_d', rot=(0, 30 if x > 0 else -30, 0))
    m.box((0.55, 0.4, 0.18), (0.6, -0.5, 0), 'leather_d' if False else 'wood', bevel=0.02); m.box((0.5, 0.35, 0.04), (0.6, -0.5, 0.18), 'leather')

@reg
def Tent(m):
    W, L, H = 2.2, 2.6, 1.9
    m.roof(W, L, H, (0, 0, 0), 'canvas', over=0.0)
    m.roof(W + 0.04, 0.3, H + 0.02, (0, L / 2 - 0.3, -0.01), 'canvas_d', over=0.0)
    m.roof(W + 0.04, 0.3, H + 0.02, (0, -L / 2 + 0.5, -0.01), 'canvas_d', over=0.0)
    m.poly([(-0.55, 0), (0.55, 0), (0, 1.3)], 0.02, (0, -L / 2 + 0.005, 0), 'dark', rot=(90, 0, 0))
    m.poly([(-0.75, 0), (-0.1, 0), (-0.05, 1.2)], 0.03, (0, -L / 2 - 0.12, 0), 'canvas_d', rot=(90, 0, -25))
    m.beam((0, -L / 2 - 0.05, 0), (0, -L / 2 - 0.05, H + 0.15), 0.07, 'wood_d'); m.beam((0, L / 2 + 0.05, 0), (0, L / 2 + 0.05, H + 0.15), 0.07, 'wood_d')
    m.beam((0, -L / 2 - 0.1, H), (0, L / 2 + 0.1, H), 0.06, 'wood_d')
    for y in (-L / 2, L / 2):
        for x in (-1, 1): m.beam((0, y, H + 0.1), (x * 1.4, y + (0.25 if y > 0 else -0.25), 0), 0.02, 'cloth')
    for x in (-1, 1): m.box((0.06, 0.06, 0.15), (x * 1.4, -L / 2 - 0.25, 0), 'wood_d'); m.box((0.06, 0.06, 0.15), (x * 1.4, L / 2 + 0.25, 0), 'wood_d')
    m.box((0.5, 0.4, 0.3), (1.35, -0.5, 0), 'wood', bevel=0.02); m.cyl(0.08, 0.2, (1.35, -0.5, 0.3), 'lamp', sides=6)

@reg
def Lab(m):
    # a small corrugated lab shack with antenna, tanks and a big window
    W, D, H = 3.2, 2.8, 2.3
    m.box((W + 0.2, D + 0.2, 0.2), (0, 0, 0), 'concrete')
    m.box((W, D, H), (0, 0, 0.2), 'white', bevel=0.03)
    for i in range(16): m.box((0.04, D + 0.02, H - 0.1), (-W / 2 + 0.1 + i * 0.2, 0, 0.25), 'metal_l')
    for i in range(14): m.box((W + 0.02, 0.04, H - 0.1), (0, 0, 0.25), 'metal_l') if False else None
    m.box((0.9, 0.06, 1.9), (-0.7, -D / 2 - 0.01, 0.2), 'teal'); m.box((0.06, 0.06, 0.06), (-0.4, -D / 2 - 0.05, 1.1), 'metal_l')
    m.box((1.2, 0.06, 0.8), (0.65, -D / 2 - 0.01, 1.1), 'glass_d'); m.box((1.3, 0.1, 0.08), (0.65, -D / 2 - 0.04, 1.05), 'metal_d')
    m.box((0.06, 0.07, 0.8), (0.65, -D / 2 - 0.03, 1.1), 'metal_d')
    m.box((W + 0.4, D + 0.4, 0.15), (0, 0, H + 0.2), 'roof_b', bevel=0.03, rot=(-4, 0, 0))
    m.box((0.8, 0.6, 0.35), (0.6, 0.4, H + 0.38), 'metal_d'); m.cyl(0.25, 0.1, (0.6, 0.4, H + 0.73), 'metal', sides=8)
    m.cyl(0.03, 1.4, (-1.1, 0.8, H + 0.3), 'metal_d', sides=5); m.ball(0.08, (-1.1, 0.8, H + 1.7), 'red_l')
    m.cyl(0.6, 0.12, (-0.9, 0.0, H + 0.6), 'white', rot=(-40, 0, 30), sides=10, r2=0.15)
    for x in (1.85, 1.85):
        m.cyl(0.25, 1.1, (x, 0.5, 0.2), 'blue_l', sides=8); m.cyl(0.25, 1.1, (x, -0.2, 0.2), 'yellow', sides=8)
        m.ball(0.25, (x, 0.5, 1.3), 'blue_l', scale=(1, 1, 0.6)); m.ball(0.25, (x, -0.2, 1.3), 'yellow', scale=(1, 1, 0.6))
    m.box((0.6, 0.04, 0.4), (-0.7, -D / 2 - 0.05, 1.6) , 'paper'); m.box((0.12, 0.045, 0.3), (-0.7, -D / 2 - 0.06, 1.65), 'cross'); m.box((0.3, 0.045, 0.1), (-0.7, -D / 2 - 0.06, 1.75), 'cross')
    m.box((0.6, 0.5, 0.4), (-1.9, -0.6, 0.2), 'olive', bevel=0.02); m.box((0.5, 0.45, 0.3), (-1.9, -0.5, 0.6), 'wood', bevel=0.02)

@reg
def RadioMast(m):
    H = 6.0
    m.box((2.2, 2.2, 0.25), (0, 0, 0), 'concrete')
    def c(x, y, z):  # corner at height z, tapering to 0.25 at the top
        s = 0.9 - 0.65 * z / H
        return (x * s, y * s, 0.25 + z)
    cs = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    for x, y in cs: m.beam(c(x, y, 0), c(x, y, H - 0.4), 0.09, 'metal_d')
    for i in range(7):
        z0, z1 = i * (H - 0.4) / 7, (i + 1) * (H - 0.4) / 7
        for k in range(4):
            (x0, y0), (x1, y1) = cs[k], cs[(k + 1) % 4]
            m.beam(c(x0, y0, z1), c(x1, y1, z1), 0.05, 'metal_l')
            m.beam(c(x0, y0, z0), c(x1, y1, z1), 0.04, 'metal') if i % 2 == 0 else m.beam(c(x1, y1, z0), c(x0, y0, z1), 0.04, 'metal')
    m.box((0.6, 0.6, 0.45), (0, 0, H - 0.2), 'metal', bevel=0.03)
    m.cyl(0.03, 1.0, (0, 0, H + 0.25), 'metal_d', sides=5); m.ball(0.08, (0, 0, H + 1.25), 'red_l')
    m.box((0.12, 0.6, 0.6), (0.45, 0, H - 1.3), 'white'); m.box((0.6, 0.12, 0.6), (0, -0.48, H - 2.1), 'white')
    m.box((0.7, 0.5, 0.8), (0.65, -0.65, 0.25), 'olive', bevel=0.03); m.box((0.5, 0.02, 0.2), (0.65, -0.91, 0.75), 'yellow')


# v0.44: Ruvim's workshop in the low-poly style (it was the last CellCog building at camp). A tin-roofed hut, open at the
# front (-y) with a long workbench, tools on the back wall, a radio, junk and a hanging lamp. Front = -y = Unity +z.
def _tin_roof(m, W, D, zf, zb, cols, over=0.25, y0=0.0):
    # corrugated sheets sloping from the back (zb) down to the front (zf)
    ang = math.degrees(math.atan2(zb - zf, D))
    n = len(cols); L = math.hypot(D, zb - zf) + over * 2
    for i, c in enumerate(cols):
        x = -W / 2 - over / 2 + (i + 0.5) * (W + over) / n
        with m.at((x, y0, (zf + zb) / 2), (ang, 0, 0)):
            m.box(((W + over) / n + 0.03, L, 0.05), (0, 0, 0), c, base=False)
            for k in range(3): m.box((0.03, L, 0.02), (-((W + over) / n) / 3 + k * ((W + over) / n) / 3, 0, 0.035), c if k % 2 else 'metal_d', base=False)

def _hut(m, W, D, Hf, Hb, roof_cols):
    m.box((W, D, 0.16), (0, 0, 0), 'wood_d')                                  # deck
    for i in range(int(W / 0.3)): m.box((0.28, D - 0.04, 0.02), (-W / 2 + 0.15 + i * 0.3, 0, 0.16), 'plank' if i % 3 else 'wood_l')
    for x in (-W / 2 + 0.08, W / 2 - 0.08):                                   # posts
        m.box((0.15, 0.15, Hf), (x, -D / 2 + 0.08, 0.16), 'wood_dd'); m.box((0.15, 0.15, Hb), (x, D / 2 - 0.08, 0.16), 'wood_dd')
    m.plank_wall(W - 0.1, Hb - 0.1, (0, D / 2 - 0.08, 0.16), 'plank', cols=['plank', 'wood', 'wood_l', 'plank'])   # back wall
    for s in (-1, 1):                                                          # side walls, the right one with a window
        h = Hf if s < 0 else Hf * 0.45
        m.plank_wall(D - 0.2, h, (s * (W / 2 - 0.08), 0, 0.16), 'wood', rot=(0, 0, 90), cols=['wood', 'plank', 'wood_d'])
    m.box((0.1, D - 0.2, 0.08), (W / 2 - 0.08, 0, 0.16 + Hf * 0.45), 'wood_dd')
    m.box((W + 0.1, 0.12, 0.12), (0, -D / 2 + 0.08, 0.16 + Hf - 0.06), 'wood_dd')     # front beam
    _tin_roof(m, W, D, 0.16 + Hf + 0.02, 0.16 + Hb + 0.02, roof_cols)

def _bench(m, W, D):
    y = -D / 2 + 0.55
    m.box((W - 0.5, 0.7, 0.08), (0, y, 0.95), 'wood_dd', bevel=0.01)
    for x in (-(W - 0.7) / 2, (W - 0.7) / 2):
        for dy in (-0.28, 0.28): m.box((0.08, 0.08, 0.79), (x, y + dy, 0.16), 'wood_d')
    m.box((W - 0.7, 0.05, 0.05), (0, y + 0.28, 0.45), 'wood_d')                     # shelf rail
    m.box((0.25, 0.2, 0.15), (-W / 2 + 0.55, y - 0.15, 1.03), 'iron', bevel=0.01); m.box((0.05, 0.3, 0.05), (-W / 2 + 0.55, y - 0.3, 1.1), 'metal')  # vise
    for k, (x, r) in enumerate(((-0.2, 0.12), (0.0, 0.08), (0.12, 0.06))):            # gears
        m.cyl(r, 0.04, (x, y + 0.05, 1.03 + k * 0.04), 'rust' if k % 2 == 0 else 'metal', sides=10)
    m.box((0.36, 0.22, 0.24), (W / 2 - 0.65, y + 0.1, 1.03), 'olive_d', bevel=0.02)  # Ruvim's radio
    m.cyl(0.04, 0.05, (W / 2 - 0.74, y - 0.02, 1.15), 'dark', rot=(90, 0, 0), sides=8); m.box((0.1, 0.02, 0.06), (W / 2 - 0.57, y - 0.02, 1.15), 'glow')
    m.beam((W / 2 - 0.55, y + 0.15, 1.27), (W / 2 - 0.45, y + 0.2, 1.85), 0.015, 'metal_l')
    m.box((0.5, 0.35, 0.03), (0.35, y + 0.05, 1.03), 'map')                           # plans
    m.box((0.35, 0.25, 0.18), (-0.5, y + 0.12, 0.2), 'blue_d', bevel=0.01)           # toolbox under the bench

def _wall_tools(m, W, D, z=1.45):
    y = D / 2 - 0.14
    m.box((1.3, 0.03, 0.75), (0.1, y, z - 0.35), 'wood_l')                             # pegboard
    m.box((0.08, 0.03, 0.45), (-0.35, y - 0.03, z - 0.2), 'metal'); m.cyl(0.07, 0.03, (-0.35, y - 0.03, z + 0.25), 'metal', rot=(90, 0, 0), sides=6)  # wrench
    m.box((0.45, 0.02, 0.14), (0.15, y - 0.03, z + 0.05), 'steel' if 'steel' in kit_pal() else 'metal_l'); m.box((0.14, 0.04, 0.1), (-0.12, y - 0.04, z + 0.05), 'wood_d')  # saw
    m.box((0.05, 0.03, 0.35), (0.55, y - 0.03, z - 0.25), 'wood_d'); m.box((0.16, 0.05, 0.07), (0.55, y - 0.04, z + 0.1), 'iron')  # hammer
    m.cyl(0.22, 0.03, (-0.9, y - 0.02, z + 0.4), 'yellow', rot=(90, 0, 0), sides=10)   # gear sign
    m.cyl(0.1, 0.04, (-0.9, y - 0.03, z + 0.4), 'dark', rot=(90, 0, 0), sides=8)

def kit_pal():
    import kit
    return kit.PAL

def _junk(m, W, D):
    # kept inside the hut's footprint (the model is sized to it, and nothing out here is solid)
    m.cyl(0.22, 0.75, (-W / 2 + 0.38, D / 2 - 0.42, 0.16), 'blue_d', sides=10); m.cyl(0.23, 0.04, (-W / 2 + 0.38, D / 2 - 0.42, 0.6), 'dark', sides=10)
    m.box((0.42, 0.38, 0.38), (W / 2 - 0.4, D / 2 - 0.42, 0.16), 'wood', bevel=0.02); m.box((0.34, 0.3, 0.3), (W / 2 - 0.42, D / 2 - 0.4, 0.54), 'wood_l', bevel=0.02, rot=(0, 0, 12))
    m.box((0.2, 0.13, 0.28), (W / 2 - 0.3, -D / 2 + 0.25, 0.16), 'can_r', bevel=0.02)    # gas can
    with m.at((-W / 2 + 0.3, -D / 2 + 0.45, 0.16), (0, 75, 0)): m.cyl(0.28, 0.11, (0, 0, 0), 'tire', sides=10)  # old tyre against the wall

def _lamp(m, x, y, z):
    m.beam((x, y, z), (x, y, z - 0.35), 0.015, 'dark')
    m.cyl(0.12, 0.1, (x, y, z - 0.45), 'metal_d', sides=8, r2=0.05); m.ball(0.06, (x, y, z - 0.47), 'lamp')

@reg
def Workshop(m):
    W, D = 2.8, 2.4
    _hut(m, W, D, 2.35, 2.75, ['rust', 'teal', 'red_d', 'metal', 'rust_l', 'teal'])
    _bench(m, W, D); _wall_tools(m, W, D); _junk(m, W, D); _lamp(m, 0.0, -0.1, 2.75)

@reg
def WorkshopUpgraded(m):
    W, D = 2.8, 2.4
    _hut(m, W, D, 2.35, 2.75, ['teal', 'metal', 'red', 'teal', 'metal_l', 'rust'])
    _bench(m, W, D); _wall_tools(m, W, D); _lamp(m, 0.0, -0.1, 2.75)
    # a lean-to on the left with a generator, a chimney, a dish and solar panel on the roof
    with m.at((-W / 2 - 0.65, 0.2, 0)):
        m.box((1.2, 1.8, 0.12), (0, 0, 0), 'concrete_d')
        for y in (-0.8, 0.8): m.box((0.1, 0.1, 1.7), (-0.52, y, 0.12), 'wood_dd')
        with m.at((0, 0, 1.9), (0, -14, 0)): m.box((1.35, 2.0, 0.05), (0, 0, 0), 'rust', base=False)
        m.box((0.75, 0.5, 0.55), (0.05, -0.3, 0.12), 'yellow_d', bevel=0.03); m.box((0.3, 0.52, 0.12), (-0.1, -0.3, 0.68), 'dark')
        m.cyl(0.06, 0.4, (0.25, -0.3, 0.67), 'metal_d', sides=6)
        m.box((0.5, 0.4, 0.4), (0.0, 0.5, 0.12), 'olive', bevel=0.02)
        m.beam((0.3, -0.3, 0.3), (0.62, -0.2, 0.9), 0.025, 'dark'); m.beam((0.62, -0.2, 0.9), (0.66, 0.0, 1.6), 0.025, 'dark')
    m.cyl(0.08, 0.6, (W / 2 - 0.4, D / 2 - 0.3, 2.7), 'metal_d', sides=8); m.cyl(0.13, 0.08, (W / 2 - 0.4, D / 2 - 0.3, 3.3), 'dark', sides=8)
    with m.at((0.4, 0.4, 3.0), (25, 0, 0)): m.box((0.9, 0.6, 0.04), (0, 0, 0), 'blue_d', base=False); m.box((0.92, 0.62, 0.02), (0, 0, -0.03), 'metal_l', base=False)
    m.beam((-0.7, D / 2 - 0.15, 2.85), (-0.7, D / 2 - 0.15, 3.15), 0.04, 'metal')
    with m.at((-0.7, D / 2 - 0.15, 3.15), (-35, 0, 20)): m.cyl(0.28, 0.1, (0, 0, 0), 'metal_l', sides=12, r2=0.06)
    m.box((0.9, 0.06, 0.3), (0, -D / 2 - 0.02, 2.3), 'wood_l'); m.cyl(0.11, 0.07, (-0.25, -D / 2 - 0.07, 2.45), 'dark', rot=(90, 0, 0), sides=8)
    m.box((0.42, 0.38, 0.38), (W / 2 - 0.4, D / 2 - 0.42, 0.16), 'wood', bevel=0.02); m.box((0.2, 0.13, 0.28), (W / 2 - 0.3, -D / 2 + 0.25, 0.16), 'can_r', bevel=0.02)

@reg
def WorkshopRuined(m):
    # what's left after the meteor (or a raid): a broken deck, two snapped posts, the roof sheets down, planks everywhere
    W, D = 2.8, 2.4
    m.box((W, D, 0.16), (0, 0, 0), 'wood_dd')
    for i in range(int(W / 0.3)):
        if i in (3, 6): continue
        m.box((0.28, D - 0.04 - (i % 3) * 0.4, 0.02), (-W / 2 + 0.15 + i * 0.3, (i % 3) * 0.2, 0.16), 'wood' if i % 3 else 'wood_d', rot=(0, (i % 2) * 3, 0))
    m.box((0.15, 0.15, 1.15), (-W / 2 + 0.08, D / 2 - 0.08, 0.16), 'wood_dd'); m.box((0.15, 0.15, 0.7), (W / 2 - 0.08, D / 2 - 0.08, 0.16), 'wood_dd', rot=(0, 9, 0))
    m.box((0.15, 0.15, 0.45), (W / 2 - 0.08, -D / 2 + 0.08, 0.16), 'wood_dd')
    for i in range(5): m.box((0.5 + (i % 2) * 0.3, 0.07, 0.18), (-0.9 + i * 0.32, D / 2 - 0.08, 0.16 + i * 0.0), 'plank' if i % 2 else 'wood_l', rot=(0, 0, 0)) if i < 3 else None
    m.plank_wall(1.1, 0.8, (-0.8, D / 2 - 0.08, 0.16), 'plank', cols=['plank', 'wood', 'wood_l'])
    # roof sheets lying about
    for k, (x, y, rx, ry, rz, c) in enumerate(((-0.5, -0.2, 8, -18, 20, 'rust'), (0.6, 0.3, -10, 22, -12, 'teal'), (0.1, -0.7, 4, 6, 70, 'red_d'), (1.2, -0.5, 30, 0, 40, 'metal'))):
        with m.at((x, y, 0.3 + k * 0.06), (rx, ry, rz)): m.box((0.62, 1.7, 0.05), (0, 0, 0), c, base=False)
    # the bench on its side, planks and junk
    with m.at((-0.2, -0.75, 0.45), (0, 80, 0)): m.box((0.65, 2.0, 0.08), (0, 0, 0), 'wood_dd', base=False)
    for k in range(6):
        m.box((1.2, 0.18, 0.05), (-1.6 + (k % 3) * 0.5, -1.4 + (k // 3) * 2.6, 0.03), 'plank' if k % 2 else 'wood', rot=(0, k * 7, k * 37))
    m.cyl(0.26, 0.85, (W / 2 + 0.2, D / 2 - 0.2, 0.26), 'blue_d', rot=(90, 0, 30), sides=10)
    m.cyl(0.12, 0.04, (0.4, 0.2, 0.2), 'rust', sides=10); m.cyl(0.08, 0.04, (0.55, 0.35, 0.2), 'metal', sides=10)
    m.box((0.36, 0.22, 0.24), (-1.0, 0.2, 0.18), 'olive_d', rot=(0, 30, 15), bevel=0.02)
