# places and buildings. front/door = -y
from regi import reg
import math

def window(m, x, y, z, w=0.7, h=0.8, face='y', frame='white', glass='glass_d', shutter=None):
    if face == 'y':
        m.box((w + 0.12, 0.06, h + 0.12), (x, y, z - 0.06), frame); m.box((w, 0.08, h), (x, y, z), glass)
        m.box((0.05, 0.09, h), (x, y, z), frame); m.box((w + 0.2, 0.12, 0.07), (x, y - 0.03 * (1 if y < 0 else -1), z - 0.1), frame)
        if shutter:
            for s in (-1, 1): m.box((w * 0.45, 0.05, h + 0.1), (x + s * (w / 2 + w * 0.25 + 0.08), y, z - 0.05), shutter)
    else:
        m.box((0.06, w + 0.12, h + 0.12), (x, y, z - 0.06), frame); m.box((0.08, w, h), (x, y, z), glass)
        m.box((0.09, 0.05, h), (x, y, z), frame); m.box((0.12, w + 0.2, 0.07), (x, y, z - 0.1), frame)

def door(m, x, y, z=0, w=0.9, h=1.9, col='wood_d', frame='wood_dd'):
    m.box((w + 0.16, 0.06, h + 0.1), (x, y, z), frame); m.box((w, 0.1, h), (x, y, z), col)
    for i in range(3): m.box((w - 0.2, 0.11, 0.04), (x, y, z + 0.4 + i * 0.6), frame)
    m.box((0.06, 0.13, 0.06), (x + w / 2 - 0.15, y, z + h * 0.5), 'gold')

def log_walls(m, W, D, H, col='wood', col2='wood_d', r=0.13):
    n = int(H / (r * 1.8))
    for i in range(n):
        z = r + i * r * 1.8
        c = col if i % 2 else col2
        m.cyl(r, W + 0.35, (-W / 2 - 0.17, -D / 2, z), c, rot=(0, 90, 0), sides=6)
        m.cyl(r, W + 0.35, (-W / 2 - 0.17, D / 2, z), c, rot=(0, 90, 0), sides=6)
        m.cyl(r, D + 0.35, (-W / 2, -D / 2 - 0.17, z + r * 0.9), c, rot=(-90, 0, 0), sides=6)
        m.cyl(r, D + 0.35, (W / 2, -D / 2 - 0.17, z + r * 0.9), c, rot=(-90, 0, 0), sides=6)
    m.box((W, D, H), (0, 0, 0), col2)  # fill

def shingle_roof(m, W, D, eave, rh, col, col2, over=0.3, ridge='x'):
    # gable roof; ridge along y (front/back gables) by default 'y', or along x
    if ridge == 'y':
        m.roof(W, D, rh, (0, 0, eave), col, over=over, stripes=6, col2=col2)
    else:
        m.roof(D, W, rh, (0, 0, eave), col, rot=(0, 0, 90), over=over, stripes=6, col2=col2)
    # gable infill
    if ridge == 'y':
        for s in (-1, 1): m.poly([(-W / 2, 0), (W / 2, 0), (0, rh)], 0.05, (0, s * D / 2 + (0.05 if s < 0 else 0), eave), 'wood_d', rot=(90, 0, 0))
    else:
        for s in (-1, 1): m.poly([(-D / 2, 0), (D / 2, 0), (0, rh)], 0.05, (s * W / 2 - (0.05 if s > 0 else 0), 0, eave), 'wood_d', rot=(90, 0, 90))

def cabin(m, W, D, E, RH, walls='wood', walls2='wood_d', roof='roof_g', roof2='green_d', chimney=None, logs=True, ridge='x'):
    m.box((W + 0.3, D + 0.3, 0.25), (0, 0, 0), 'stone_d')
    with m.at((0, 0, 0.25)):
        if logs: log_walls(m, W, D, E - 0.25, walls, walls2)
        else:
            m.box((W, D, E - 0.25), (0, 0, 0), walls)
            for i in range(int((E - 0.25) / 0.3)): m.box((W + 0.04, D + 0.04, 0.04), (0, 0, i * 0.3 + 0.25), walls2)
            for x in (-1, 1):
                for y in (-1, 1): m.box((0.16, 0.16, E - 0.25), (x * W / 2, y * D / 2, 0), walls2)
    shingle_roof(m, W, D, E, RH, roof, roof2, over=0.35, ridge=ridge)
    if chimney:
        cx, cy = chimney
        m.box((0.6, 0.6, E + RH * 0.9), (cx, cy, 0), 'stone'); m.box((0.7, 0.7, 0.12), (cx, cy, E + RH * 0.9), 'stone_d')

@reg
def RangerCabin(m):
    W, D, E, RH = 4.2, 3.95, 2.1, 1.5
    cabin(m, W, D, E, RH, 'wood', 'wood_d', 'roof_g', 'green_d', chimney=(1.3, 0.9))
    door(m, 0, -D / 2 - 0.05, 0.25, 0.95, 1.65)
    for x in (-1.3, 1.3): window(m, x, -D / 2 - 0.08, 1.05, 0.7, 0.65, frame='wood_l', shutter='green_d')
    for y in (-0.6, 0.8): window(m, W / 2 + 0.08, y, 1.05, 0.7, 0.65, 'x', frame='wood_l'); window(m, -W / 2 - 0.08, y, 1.05, 0.7, 0.65, 'x', frame='wood_l')
    m.box((1.4, 0.06, 0.4), (0, -D / 2 - 0.12, 2.0), 'wood_l'); m.box((1.0, 0.07, 0.12), (0, -D / 2 - 0.14, 2.12), 'green_d')
    m.box((0.6, 0.5, 0.5), (-1.6, -D / 2 - 0.45, 0), 'wood', bevel=0.02); m.cyl(0.18, 0.5, (-1.0, -D / 2 - 0.4, 0), 'blue_d', sides=8)

@reg
def HunterCabin(m):
    W, D, E, RH = 4.45, 4.6, 2.3, 1.7
    cabin(m, W, D, E, RH, 'wood_d', 'wood_dd', 'wood_dd', 'bark', chimney=(-1.4, 1.2))
    door(m, 0, -D / 2 - 0.05, 0.25, 1.0, 1.75, 'wood')
    for x in (-1.4, 1.4): window(m, x, -D / 2 - 0.08, 1.1, 0.7, 0.65, frame='wood', shutter='wood_dd')
    for y in (-1.0, 1.0): window(m, W / 2 + 0.08, y, 1.1, 0.7, 0.65, 'x', frame='wood'); window(m, -W / 2 - 0.08, y, 1.1, 0.7, 0.65, 'x', frame='wood')
    # antlers over the door
    with m.at((0, -D / 2 - 0.12, 2.35)):
        m.box((0.3, 0.08, 0.25), (0, 0, 0), 'cream')
        for s in (-1, 1):
            m.beam((s * 0.1, 0, 0.15), (s * 0.55, 0, 0.55), 0.05, 'cream'); m.beam((s * 0.35, 0, 0.35), (s * 0.3, 0, 0.7), 0.04, 'cream')
            m.beam((s * 0.5, 0, 0.5), (s * 0.75, 0, 0.75), 0.04, 'cream')
    m.box((0.06, 0.06, 1.3), (1.6, -D / 2 - 0.5, 0), 'wood_d'); m.box((0.06, 0.06, 1.3), (2.3, -D / 2 - 0.5, 0), 'wood_d')
    m.box((0.8, 0.06, 0.06), (1.95, -D / 2 - 0.5, 1.25), 'wood_d'); m.poly([(-0.25, 0), (0.25, 0), (0.3, 0.6), (0, 0.8), (-0.3, 0.6)], 0.03, (1.95, -D / 2 - 0.48, 0.45), 'leather', rot=(90, 0, 0))

@reg
def CampCabin(m):
    W, D, E, RH = 6.0, 5.6, 2.6, 2.0
    cabin(m, W, D, E, RH, 'wood', 'wood_d', 'roof_r', 'brick_d', chimney=(2.0, 1.6), ridge='x')
    door(m, 0, -D / 2 - 0.05, 0.25, 1.0, 1.9)
    for x in (-1.8, 1.8): window(m, x, -D / 2 - 0.08, 1.3, 0.9, 0.8, frame='cream', shutter='red_d')
    # porch
    m.box((W * 0.7, 1.2, 0.25), (0, -D / 2 - 0.75, 0), 'plank')
    for x in (-1.9, 1.9): m.box((0.14, 0.14, 2.2), (x, -D / 2 - 1.25, 0.25), 'wood_d')
    m.box((W * 0.75, 1.5, 0.1), (0, -D / 2 - 0.7, 2.45), 'roof_r', rot=(-12, 0, 0))
    m.box((1.0, 0.5, 0.15), (0, -D / 2 - 1.55, 0), 'stone')
    m.box((0.8, 0.4, 0.45), (-1.4, -D / 2 - 0.8, 0.25), 'wood_l', bevel=0.02)

@reg
def Farmhouse(m):
    # red barn + white farmhouse + silo on a grassy lot
    m.box((11.5, 11.5, 0.15), (0, 0, 0), 'grass')
    with m.at((-2.6, 1.0, 0.15)):  # barn
        W, D, E = 5.0, 6.0, 3.0
        m.box((W, D, E), (0, 0, 0), 'red')
        for i in range(12): m.box((0.06, D + 0.02, E), (-W / 2 + 0.2 + i * 0.4, 0, 0), 'red_d') if False else None
        for y in (-1, 1):
            for i in range(13): m.box((0.05, 0.05, E - 0.1), (-W / 2 + 0.15 + i * 0.39, y * (D / 2 + 0.01), 0.05), 'red_d')
        m.roof(W, D, 2.2, (0, 0, E), 'roof_b', over=0.3, stripes=6, col2='blue_d')
        m.poly([(-W / 2, 0), (W / 2, 0), (0, 2.2)], 0.05, (0, -D / 2, E), 'red', rot=(90, 0, 0))
        m.box((2.2, 0.08, 2.3), (0, -D / 2 - 0.02, 0), 'white')
        m.box((1.95, 0.1, 2.1), (0, -D / 2 - 0.03, 0.0), 'red_d')
        m.beam((-0.95, -D / 2 - 0.09, 0.05), (0.95, -D / 2 - 0.09, 2.05), 0.1, 'white'); m.beam((0.95, -D / 2 - 0.09, 0.05), (-0.95, -D / 2 - 0.09, 2.05), 0.1, 'white')
        m.box((0.9, 0.08, 0.7), (0, -D / 2 - 0.02, 3.4), 'white'); m.box((0.7, 0.1, 0.5), (0, -D / 2 - 0.04, 3.5), 'hay')
    with m.at((3.0, -1.5, 0.15)):  # house
        W, D, E = 4.2, 4.0, 2.8
        m.box((W, D, E), (0, 0, 0), 'cream')
        for i in range(9): m.box((W + 0.04, D + 0.04, 0.04), (0, 0, 0.3 + i * 0.3), 'beige')
        m.roof(W, D, 1.8, (0, 0, E), 'roof_r', rot=(0, 0, 90), over=0.3, stripes=5, col2='red_d')
        for s in (-1, 1): m.poly([(-D / 2, 0), (D / 2, 0), (0, 1.8)], 0.05, (s * W / 2 - (0.05 if s > 0 else 0), 0, E), 'cream', rot=(90, 0, 90))
        door(m, 0, -D / 2 - 0.05, 0, 0.9, 1.9, 'blue_d', 'white')
        for x in (-1.3, 1.3): window(m, x, -D / 2 - 0.06, 1.2, 0.7, 0.8, shutter='blue_d')
        m.box((0.6, 0.6, 1.6), (1.4, 0.9, 3.2), 'brick')
        m.box((W, 1.2, 0.1), (0, -D / 2 - 0.6, 2.4), 'roof_r', rot=(-10, 0, 0))
        for x in (-1.9, 1.9): m.box((0.12, 0.12, 2.4), (x, -D / 2 - 1.1, 0), 'white')
    with m.at((-0.5, 4.5, 0.15)):  # silo
        m.cyl(1.0, 5.2, (0, 0, 0), 'metal_l', sides=12)
        for z in (1.2, 2.4, 3.6): m.cyl(1.03, 0.08, (0, 0, z), 'metal', sides=12)
        m.ball(1.0, (0, 0, 5.2), 'roof_b', scale=(1.02, 1.02, 0.6), sub=2, flat_bottom=True)
    for i in range(8): m.box((0.12, 0.12, 1.0), (-5.5 + i * 1.5, -5.5, 0.15), 'wood_d')
    m.box((11, 0.08, 0.1), (0, -5.5, 0.85), 'wood'); m.box((11, 0.08, 0.1), (0, -5.5, 0.45), 'wood')
    for x, y in ((3.5, 3.5), (4.3, 2.6)): m.cyl(0.6, 0.9, (x, y, 0.15), 'hay', rot=(0, 90, 0), sides=10)

@reg
def HarborHouse(m):
    W, D, E, RH = 5.0, 5.4, 3.6, 2.0
    m.box((W + 0.6, D + 0.6, 0.4), (0, 0, 0), 'wood_d')
    for x in (-1, 1):
        for y in (-1, 1): m.cyl(0.18, 1.0, (x * (W / 2 + 0.1), y * (D / 2 + 0.1), -0.6), 'wood_dd', sides=6)
    with m.at((0, 0, 0.4)):
        m.box((W, D, E), (0, 0, 0), 'blue_l')
        for i in range(int(E / 0.25)): m.box((W + 0.04, D + 0.04, 0.03), (0, 0, 0.2 + i * 0.25), 'blue')
        for x in (-1, 1):
            for y in (-1, 1): m.box((0.15, 0.15, E), (x * W / 2, y * D / 2, 0), 'white')
        door(m, -0.8, -D / 2 - 0.05, 0, 1.0, 2.0, 'red_d', 'white')
        window(m, 1.2, -D / 2 - 0.08, 1.3, 1.0, 0.9); window(m, 0, -D / 2 - 0.08, 2.8, 0.7, 0.6)
        for y in (-1.2, 1.2): window(m, W / 2 + 0.08, y, 1.4, 0.8, 0.8, 'x'); window(m, -W / 2 - 0.08, y, 1.4, 0.8, 0.8, 'x')
    m.roof(W, D, RH, (0, 0, E + 0.4), 'roof_r', rot=(0, 0, 0), over=0.35, stripes=6, col2='red_d')
    for s in (-1, 1): m.poly([(-W / 2, 0), (W / 2, 0), (0, RH)], 0.05, (0, s * D / 2 + (0.05 if s < 0 else 0), E + 0.4), 'blue_l', rot=(90, 0, 0))
    m.ball(0.3, (1.4, -D / 2 - 0.05, 3.2), 'white', scale=(1, 0.25, 1)); m.ball(0.2, (1.4, -D / 2 - 0.1, 3.2), 'red', scale=(1, 0.25, 1))
    for i in range(3): m.cyl(0.25, 0.5, (W / 2 + 0.4, -1.5 + i * 0.55, 0.4), 'blue_d', sides=8)
    m.box((0.9, 0.08, 0.7), (-W / 2 - 0.05, 0.5, 1.6), 'cream', rot=(0, 0, 90)) if False else None
    m.box((0.05, 1.5, 1.2), (-W / 2 - 0.06, 0.3, 1.4), 'cloth', rot=(0, 0, 0))

@reg
def NetShed(m):
    W, D, E, RH = 4.8, 4.4, 2.5, 1.3
    m.box((W + 0.8, D + 1.0, 0.3), (0, -0.3, 0), 'wood_d')
    with m.at((0, 0, 0.3)):
        m.box((W, D, E), (0, 0, 0), 'wood')
        for i in range(int(W / 0.35)): m.box((0.05, D + 0.02, E), (-W / 2 + 0.15 + i * 0.35, 0, 0), 'wood_d') if False else None
        for y in (-1, 1):
            for i in range(int(W / 0.35)): m.box((0.06, 0.04, E), (-W / 2 + 0.15 + i * 0.35, y * (D / 2 + 0.01), 0), 'wood_d')
        m.box((1.8, 0.08, 2.0), (0, -D / 2 - 0.03, 0), 'dark')
    m.roof(W, D, RH, (0, 0, E + 0.3), 'rust', over=0.3, stripes=7, col2='rust_l')
    for s in (-1, 1): m.poly([(-W / 2, 0), (W / 2, 0), (0, RH)], 0.05, (0, s * D / 2 + (0.05 if s < 0 else 0), E + 0.3), 'wood', rot=(90, 0, 0))
    for i in range(5): m.box((0.3, 0.06, RH * 0.9 + 0.3), (-W / 2 + 0.6 + i * 0.95, 0.4, E + 0.3), 'rust_l', rot=(0, 0, 0)) if False else None
    # nets hanging on poles outside
    for x in (-2.0, -0.6):
        m.box((0.1, 0.1, 2.4), (x, -D / 2 - 0.6, 0.3), 'wood_d')
    m.box((1.6, 0.06, 0.08), (-1.3, -D / 2 - 0.6, 2.6), 'wood_d')
    m.box((1.3, 0.04, 1.6), (-1.3, -D / 2 - 0.6, 0.9), 'cream')
    for i in range(5): m.box((0.03, 0.05, 1.6), (-1.85 + i * 0.27, -D / 2 - 0.62, 0.9), 'canvas_d')
    for i in range(4): m.box((1.3, 0.05, 0.03), (-1.3, -D / 2 - 0.62, 1.0 + i * 0.4), 'canvas_d')
    for i in range(3): m.ball(0.12, (-1.8 + i * 0.5, -D / 2 - 0.62, 0.95), 'orange', scale=(1, 0.6, 1))
    m.box((0.8, 0.6, 0.5), (1.6, -D / 2 - 0.5, 0.3), 'wood_l', bevel=0.02); m.cyl(0.25, 0.5, (1.0, -D / 2 - 0.5, 0.3), 'blue', sides=8)

@reg
def RuinedHouse(m):
    W, D, E = 4.0, 3.6, 2.6
    m.box((W + 0.3, D + 0.3, 0.25), (0, 0, 0), 'stone_d')
    with m.at((0, 0, 0.25)):
        m.box((W, 0.25, E), (0, D / 2, 0), 'brick')
        m.poly([(-W / 2, 0), (W / 2, 0), (W / 2, E * 0.6), (0.6, E * 0.9), (-0.4, E * 0.7), (-W / 2, E)], 0.25, (0, -D / 2 + 0.25, 0), 'brick', rot=(90, 0, 0))
        m.box((1.0, 0.3, 1.8), (-0.6, -D / 2 + 0.12, 0), 'dark')
        m.poly([(-D / 2, 0), (D / 2, 0), (D / 2, E), (0, E * 0.75), (-D / 2, E * 0.4)], 0.25, (W / 2 - 0.25, 0, 0), 'brick_d', rot=(90, 0, 90))
        m.box((0.25, D * 0.5, E * 0.4), (-W / 2 + 0.12, 0.6, 0), 'brick_d')
        for x in (0.9,): window(m, x, -D / 2, 1.0, 0.7, 0.7, glass='dark', frame='wood_d')
        for i in range(6): m.box((0.3, 0.27, 0.12), (-1.5 + i * 0.55, D / 2, 0.4 + (i % 3) * 0.6), 'brick_d')
    # broken roof beams and a slumped section
    m.beam((-W / 2, D / 2, E + 0.25), (0.5, 0, E + 1.4), 0.14, 'wood_d'); m.beam((W / 2, D / 2, E + 0.25), (0.5, 0, E + 1.4), 0.14, 'wood_d')
    m.box((2.2, 1.6, 0.08), (0.8, 0.9, E + 0.6), 'roof_r', rot=(35, 0, 0))
    for i in range(6): m.rock(0.25, (-1.5 + i * 0.6, -D / 2 - 0.5 + (i % 2) * 0.3, 0), 'brick' if i % 2 else 'brick_d', scale=(1.2, 0.9, 0.6))
    m.ball(0.6, (-W / 2 - 0.3, -1.0, 0.2), 'leaf_d', scale=(1, 1, 0.8), jitter=0.2); m.ball(0.45, (W / 2 + 0.2, 1.2, 0.2), 'leaf', jitter=0.2)
    m.box((0.4, 0.3, E * 0.4), (W / 2 - 0.5, D / 2 - 0.1, E * 0.4 + 0.25), 'leaf_d')

@reg
def ApartmentRuin(m):
    W, D, F = 7.6, 6.6, 3
    m.box((W + 0.4, D + 0.4, 0.3), (0, 0, 0), 'concrete_d')
    fh = 2.4
    for f in range(F):
        z = 0.3 + f * fh
        cut = f == F - 1
        m.box((W if not cut else W * 0.6, D, fh - 0.2), ((0 if not cut else -W * 0.2), 0, z), 'concrete' if f % 2 else 'beige')
        m.box((W + 0.1 if not cut else W * 0.62, D + 0.1, 0.2), ((0 if not cut else -W * 0.2), 0, z + fh - 0.2), 'concrete_d')
        for i in range(4):
            x = -W / 2 + 1.0 + i * 1.85
            if cut and x > W * 0.05: continue
            broken = (f * 3 + i) % 4 == 1
            window(m, x, -D / 2 - 0.04, z + 0.6, 1.0, 1.1, glass='dark' if broken else 'glass_d', frame='concrete_d')
            window(m, x if False else W / 2 + 0.04, -D / 2 + 1.2 + i * 1.4, z + 0.6, 0.9, 1.1, 'x', glass='dark' if (f + i) % 3 == 0 else 'glass_d', frame='concrete_d') if not cut else None
    m.box((1.6, 0.12, 2.2), (0, -D / 2 - 0.02, 0.3), 'dark')
    m.box((2.2, 1.0, 0.12), (0, -D / 2 - 0.5, 2.5), 'concrete_d')
    for i in range(8): m.rock(0.4, (W * 0.15 + (i % 4) * 0.8, -D / 2 + (i // 4) * 2.5 + 0.5, 0.3 + 2 * fh), 'concrete' if i % 2 else 'concrete_d', scale=(1.2, 1, 0.6))
    for i in range(5): m.beam((W * 0.12 + i * 0.6, -D / 2, 0.3 + 3 * fh - 0.3), (W * 0.15 + i * 0.6, -D / 2 + 0.3, 0.3 + 3 * fh + 0.6), 0.06, 'rust')
    for i in range(7): m.rock(0.5, (-W / 2 - 0.3 + i * 1.3, -D / 2 - 0.8 - (i % 2) * 0.4, 0), 'concrete_d', scale=(1.1, 1, 0.5))
    m.ball(1.0, (W / 2 + 0.2, D / 2 - 1.0, 0.6), 'leaf_d', scale=(0.6, 1.4, 1.4), jitter=0.2)

@reg
def CityBuilding(m):
    W, D, H = 10.0, 10.0, 13.5
    m.box((W + 0.3, D + 0.3, 1.2), (0, 0, 0), 'concrete_d')
    m.box((W, D, H - 1.2), (0, 0, 1.2), 'concrete')
    m.box((W + 0.4, D + 0.4, 0.35), (0, 0, H), 'concrete_d')
    for f in range(5):
        z = 1.8 + f * 2.4
        for s in ('y', 'x'):
            for i in range(5):
                c = -W / 2 + 1.0 + i * 2.0
                broken = (f * 7 + i * 3 + (s == 'x')) % 6 == 0
                g = 'dark' if broken else 'glass_d'
                if s == 'y': window(m, c, -D / 2 - 0.04, z, 1.2, 1.3, glass=g, frame='concrete_d')
                else:
                    window(m, W / 2 + 0.04, c, z, 1.2, 1.3, 'x', glass=g, frame='concrete_d'); window(m, -W / 2 - 0.04, c, z, 1.2, 1.3, 'x', glass=g, frame='concrete_d')
        m.box((W + 0.08, D + 0.08, 0.12), (0, 0, z - 0.45), 'concrete_d')
    m.box((2.4, 0.15, 2.6), (0, -D / 2 - 0.05, 0), 'dark'); m.box((3.2, 1.2, 0.15), (0, -D / 2 - 0.6, 2.7), 'concrete_d')
    m.box((2.0, 1.6, 1.4), (2.5, 2.0, H + 0.35), 'metal_d'); m.cyl(0.6, 1.2, (-2.5, 2.5, H + 0.35), 'metal', sides=8)
    m.box((0.1, 3.0, 2.0), (W / 2 + 0.08, -2.0, 4.0), 'leaf_d', rot=(0, 0, 0))
    for i in range(4): m.ball(0.6, (W / 2 + 0.1, -3.2 + i * 0.8, 3.5 + (i % 2) * 1.2), 'leaf' if i % 2 else 'leaf_d', scale=(0.4, 1, 1.2))

@reg
def Hospital(m):
    W, D, H = 10.6, 9.6, 7.2
    m.box((W + 0.4, D + 0.4, 0.3), (0, 0, 0), 'concrete_d')
    m.box((W, D, H), (0, 0, 0.3), 'white')
    m.box((W + 0.3, D + 0.3, 0.3), (0, 0, H + 0.3), 'concrete')
    m.box((W + 0.04, D + 0.04, 0.6), (0, 0, 0.3), 'blue_l')
    for f in range(3):
        z = 1.3 + f * 2.2
        for i in range(6):
            c = -W / 2 + 0.9 + i * 1.76
            if f == 0 and abs(c) < 1.5: continue
            window(m, c, -D / 2 - 0.04, z, 1.1, 1.0, glass='dark' if (f + i) % 5 == 0 else 'glass', frame='concrete')
            window(m, W / 2 + 0.04, -D / 2 + 1.0 + i * 1.5, z, 1.0, 1.0, 'x', glass='glass', frame='concrete')
            window(m, -W / 2 - 0.04, -D / 2 + 1.0 + i * 1.5, z, 1.0, 1.0, 'x', glass='dark' if i % 3 == 0 else 'glass', frame='concrete')
    m.box((2.6, 0.12, 2.4), (0, -D / 2 - 0.02, 0.3), 'glass_d'); m.box((0.08, 0.14, 2.4), (0, -D / 2 - 0.03, 0.3), 'metal')
    m.box((3.6, 2.0, 0.2), (0, -D / 2 - 1.0, 2.9), 'concrete')
    for x in (-1.6, 1.6): m.box((0.2, 0.2, 2.6), (x, -D / 2 - 1.85, 0.3), 'concrete')
    m.box((1.6, 0.1, 1.6), (0, -D / 2 - 0.05, 5.6), 'white'); m.box((0.45, 0.14, 1.3), (0, -D / 2 - 0.08, 5.75), 'cross'); m.box((1.3, 0.14, 0.45), (0, -D / 2 - 0.08, 6.15), 'cross')
    m.cyl(1.4, 0.1, (2.8, 1.5, H + 0.6), 'concrete_d', sides=10); m.box((1.0, 0.25, 0.02), (2.8, 1.5, H + 0.7), 'white'); m.box((0.25, 1.0, 0.02), (2.5, 1.5, H + 0.7), 'white') if False else None
    m.box((0.2, 1.0, 0.02), (2.4, 1.5, H + 0.7), 'white'); m.box((0.2, 1.0, 0.02), (3.2, 1.5, H + 0.7), 'white')
    m.box((1.8, 2.8, 1.8), (-W / 2 - 1.2, 2.0, 0.3), 'white', bevel=0.05); m.box((0.1, 1.8, 0.4), (-W / 2 - 2.15, 2.0, 1.1), 'red') if False else None
    m.box((2.0, 3.0, 0.12), (-W / 2 - 1.2, 2.0, 2.1), 'concrete_d')

@reg
def GasStation(m):
    m.box((6.2, 7.8, 0.12), (0, 0, 0), 'asphalt')
    with m.at((0, 2.0, 0.12)):  # shop at the back
        m.box((5.0, 3.0, 2.8), (0, 0, 0), 'cream')
        m.box((5.1, 3.1, 0.4), (0, 0, 2.8), 'red')
        m.box((2.8, 0.1, 1.4), (-0.8, -1.53, 0.9), 'glass_d'); door(m, 1.4, -1.55, 0, 0.9, 2.0, 'glass_d', 'metal')
        m.box((0.8, 0.12, 0.5), (1.9, -1.56, 2.2), 'paper') if False else None
    for x in (-2.2, 2.2):
        m.box((0.3, 0.3, 3.2), (x, -1.6, 0.12), 'white')
    m.box((5.6, 3.6, 0.45), (0, -1.6, 3.3), 'red', bevel=0.05)
    m.box((5.62, 3.62, 0.15), (0, -1.6, 3.28), 'white')
    m.box((2.6, 0.1, 0.45), (0, -3.42, 3.32), 'yellow')
    for x in (-1.0, 1.0):
        m.box((0.6, 1.2, 0.2), (x, -1.6, 0.12), 'concrete')
        with m.at((x, -1.6, 0.32)):
            m.box((0.5, 0.35, 1.3), (0, 0, 0), 'red', bevel=0.04); m.box((0.52, 0.37, 0.2), (0, 0, 1.3), 'white', bevel=0.03)
            m.box((0.3, 0.38, 0.25), (0, 0, 0.9), 'glass_d')
    m.box((0.25, 0.25, 4.0), (2.8, -3.5, 0.12), 'metal_d'); m.box((1.2, 0.2, 1.0), (2.8, -3.5, 4.0), 'red'); m.box((0.9, 0.22, 0.5), (2.8, -3.5, 4.25), 'yellow')
    m.box((0.6, 0.4, 0.7), (-2.6, 0.2, 0.12), 'metal', bevel=0.03)
    for i in range(3): m.cyl(0.18, 0.12, (-2.7 + i * 0.3, 3.4, 0.12), 'tire', rot=(0, 0, 0), sides=10)
    m.box((0.02, 6, 0.02), (0, -0.5, 0.125), 'yellow') if False else None
    for y in (-3.0, -0.2): m.box((0.1, 1.2, 0.01), (-2.0, y, 0.12), 'yellow'); m.box((0.1, 1.2, 0.01), (2.0, y, 0.12), 'yellow')

@reg
def Checkpoint(m):
    m.box((9.0, 8.5, 0.12), (0, 0, 0), 'asphalt')
    with m.at((3.0, 1.5, 0.12)):  # guard hut
        m.box((2.2, 2.2, 2.4), (0, 0, 0), 'olive')
        m.box((2.5, 2.5, 0.2), (0, 0, 2.4), 'olive_d')
        m.box((1.6, 0.08, 0.8), (0, -1.12, 1.2), 'glass_d'); m.box((0.08, 1.6, 0.8), (-1.12, 0, 1.2), 'glass_d')
        door(m, 1.12, 0.3, 0, 0.8, 1.9, 'olive_d', 'iron') if False else None
    # boom barrier
    m.box((0.5, 0.5, 1.0), (1.4, -2.0, 0.12), 'yellow'); m.box((0.5, 0.52, 0.25), (1.4, -2.0, 0.7), 'dark')
    for i in range(6): m.box((0.6, 0.15, 0.15), (0.8 - i * 0.6, -2.0, 0.95), 'red' if i % 2 else 'white')
    m.box((0.3, 0.3, 0.8), (-2.8, -2.0, 0.12), 'yellow')
    # sandbag walls
    for side in (-1, 1):
        for r in range(2):
            for i in range(5):
                m.ball(0.3, (side * 3.5 + (i - 2) * 0.12 * 0, -3.8 + i * 0.55 + (0.27 if r else 0), 0.12 + 0.2 + r * 0.32), 'canvas' if (i + r) % 2 else 'canvas_d', scale=(1.3, 0.85, 0.55))
    for i in range(4):
        x = -3.0 + i * 1.4
        m.box((0.9, 0.9, 0.9), (x, 3.0, 0.12), 'concrete', taper=(0.6, 0.6)) if i != 3 else None
    # watchtower
    with m.at((-3.2, 2.8, 0.12)):
        for x in (-0.7, 0.7):
            for y in (-0.7, 0.7): m.box((0.15, 0.15, 3.6), (x, y, 0), 'wood_d')
        m.box((1.8, 1.8, 0.15), (0, 0, 3.0), 'plank')
        for s in (-1, 1): m.box((1.8, 0.08, 0.7), (0, s * 0.85, 3.15), 'wood'); m.box((0.08, 1.8, 0.7), (s * 0.85, 0, 3.15), 'wood')
        m.roof(2.0, 2.0, 0.7, (0, 0, 3.75), 'olive_d', over=0.15)
        m.beam((-0.7, -0.7, 0.2), (0.7, -0.7, 2.8), 0.08, 'wood'); m.beam((0.7, 0.7, 0.2), (-0.7, 0.7, 2.8), 0.08, 'wood')
    m.box((0.08, 0.08, 1.5), (4.0, -3.5, 0.12), 'metal_d'); m.box((0.9, 0.05, 0.6), (4.0, -3.53, 1.3), 'red'); m.box((0.7, 0.06, 0.15), (4.0, -3.55, 1.5), 'white')

@reg
def RadioStation(m):
    m.box((7.4, 7.4, 0.15), (0, 0, 0), 'concrete_d')
    with m.at((-1.2, 0.8, 0.15)):
        m.box((4.0, 3.6, 2.8), (0, 0, 0), 'concrete')
        m.box((4.2, 3.8, 0.25), (0, 0, 2.8), 'concrete_d')
        door(m, -0.8, -1.85, 0, 0.9, 2.0, 'metal_d', 'concrete_d')
        window(m, 0.9, -1.84, 1.4, 1.4, 0.8, frame='concrete_d')
        window(m, 2.04, 0, 1.4, 1.2, 0.8, 'x', frame='concrete_d')
        m.box((1.2, 1.0, 0.6), (0.8, 0.6, 3.05), 'metal_d'); m.cyl(0.4, 0.15, (0.8, 0.6, 3.65), 'metal', sides=8)
    # lattice mast
    with m.at((2.3, 1.6, 0.15)):
        H = 6.6
        def c(x, y, z): s = 0.6 - 0.45 * z / H; return (x * s, y * s, z)
        cs = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
        for x, y in cs: m.beam(c(x, y, 0), c(x, y, H), 0.08, 'red')
        for i in range(6):
            z0, z1 = i * H / 6, (i + 1) * H / 6
            for k in range(4):
                (x0, y0), (x1, y1) = cs[k], cs[(k + 1) % 4]
                m.beam(c(x0, y0, z1), c(x1, y1, z1), 0.05, 'white' if i % 2 else 'red')
                m.beam(c(x0, y0, z0), c(x1, y1, z1), 0.035, 'metal_l')
        m.ball(0.12, (0, 0, H + 0.1), 'red_l')
        m.cyl(0.5, 0.15, (0.0, -0.3, H - 1.2), 'white', rot=(-80, 0, 0), sides=10)
    m.box((1.2, 0.7, 1.0), (-1.8, -2.6, 0.15), 'olive', bevel=0.03); m.box((1.0, 0.72, 0.15), (-1.8, -2.6, 0.7), 'olive_d')
    for i in range(4): m.box((0.12, 0.12, 1.2), (-3.5 + i * 2.3, -3.6, 0.15), 'metal_d')
    m.box((7.0, 0.04, 0.04), (0, -3.6, 1.1), 'metal_l'); m.box((7.0, 0.04, 0.04), (0, -3.6, 0.7), 'metal_l')

@reg
def Lighthouse(m):
    m.cyl(1.7, 0.8, (0, 0, 0), 'stone_d', sides=10)
    for i in range(6):
        z = 0.8 + i * 1.0
        r = 1.3 - i * 0.09
        m.cyl(r, 1.0, (0, 0, z), 'red' if i % 2 == 0 else 'white', sides=10, r2=r - 0.09)
    m.cyl(1.05, 0.15, (0, 0, 6.8), 'dark', sides=10)
    for i in range(10):
        a = i * math.pi / 5
        m.box((0.05, 0.05, 0.6), (1.0 * math.cos(a), 1.0 * math.sin(a), 6.95), 'dark')
    m.cyl(1.0, 0.05, (0, 0, 7.5), 'dark', sides=10)
    m.cyl(0.6, 1.0, (0, 0, 6.95), 'glass', sides=8)
    m.cyl(0.35, 0.6, (0, 0, 7.15), 'glow', sides=8)
    m.cone(0.75, 0.8, (0, 0, 7.95), 'red_d', sides=10); m.ball(0.12, (0, 0, 8.8), 'dark')
    m.cyl(0.65, 0.12, (0, 0, 7.95), 'dark', sides=10)
    door(m, 0, -1.3, 0.8, 0.7, 1.5, 'blue_d', 'white')
    for z in (3.0, 5.0): window(m, 0, -1.25 + (z - 3) * 0.09, z, 0.4, 0.5, frame='white')
    m.box((1.0, 0.8, 0.3), (0, -1.6, 0.0), 'stone'); m.box((0.8, 0.5, 0.25), (0, -1.75, 0.3), 'stone_l') if False else None

@reg
def Dock(m):
    L = 4.2
    for x in (-0.85, 0.85):
        for i in range(4): m.cyl(0.13, 1.6, (x, -L / 2 + 0.3 + i * 1.2, -0.3), 'wood_dd', sides=6)
    for i in range(14): m.box((2.0, 0.27, 0.1), (0, -L / 2 + 0.15 + i * 0.3, 1.0), 'plank' if i % 3 else 'wood_l', rot=(0, (i % 2) * 1.5, 0))
    for x in (-0.95, 0.95): m.box((0.1, L, 0.14), (x, 0, 0.9), 'wood_d')
    m.cyl(0.14, 0.4, (0.85, L / 2 - 0.3, 1.0), 'wood_dd', sides=6); m.cyl(0.16, 0.05, (0.85, L / 2 - 0.3, 1.4), 'canvas', sides=8)
    m.box((0.4, 0.35, 0.3), (-0.5, 1.0, 1.1), 'wood', bevel=0.02); m.cyl(0.12, 0.35, (-0.6, 0.5, 1.1), 'blue_d', sides=8)

@reg
def Pier(m):
    L = 2.8
    for x in (-0.75, 0.75):
        for y in (-L / 2 + 0.2, L / 2 - 0.2): m.cyl(0.12, 1.5, (x, y, -0.1), 'wood_dd', sides=6)
    for i in range(10): m.box((1.7, 0.26, 0.1), (0, -L / 2 + 0.14 + i * 0.28, 1.2), 'plank' if i % 3 else 'wood_l')
    for x in (-0.8, 0.8): m.box((0.1, L, 0.14), (x, 0, 1.1), 'wood_d')

@reg
def ShipWreck(m):
    pts = [(0, -3.2), (0.9, -2.4), (1.5, -1.0), (1.6, 1.0), (1.4, 2.6), (-1.4, 2.6), (-1.6, 1.0), (-1.5, -1.0), (-0.9, -2.4)]
    with m.at((0, 0, -0.3), (0, 12, 0)):
        m.poly([(x * 0.6, y * 0.95) for x, y in pts], 0.6, (0, 0, 0), 'wood_dd')
        m.poly(pts, 1.4, (0, 0, 0.6), 'wood_d')
        m.poly([(x * 0.95, y * 0.97) for x, y in pts], 0.08, (0, 0, 1.9), 'wood_l')
        for i in range(6): m.box((3.2, 0.06, 1.3), (0, -2.0 + i * 0.8, 0.6), 'wood') if False else None
        for i in range(5): m.box((0.08, 0.2, 1.5), (1.55, -1.5 + i * 0.8, 0.55), 'bark')
        m.box((1.2, 1.0, 0.9), (0, 1.5, 1.9), 'wood', bevel=0.03); m.box((1.3, 1.1, 0.1), (0, 1.5, 2.8), 'wood_dd')
        m.beam((0, -0.6, 1.9), (0.8, -0.3, 4.2), 0.16, 'wood_d', True)
        m.beam((0.3, -0.5, 3.4), (1.6, -0.2, 3.0), 0.08, 'wood_d')
        m.box((0.04, 1.0, 1.0), (1.0, -0.3, 2.6), 'cloth', rot=(0, 15, 0))
        m.box((1.0, 1.6, 0.2), (-0.8, -1.0, 1.3), 'dark', rot=(0, 60, 0))
    for i in range(5): m.rock(0.5, (-2.3 + i * 1.1, -2.0 + (i % 2) * 3.6, 0), 'sand', scale=(1.4, 1, 0.4))
    m.box((0.6, 0.6, 0.5), (2.2, -1.6, 0), 'wood', rot=(0, 20, 30), bevel=0.02); m.cyl(0.25, 0.6, (-2.3, 1.2, 0.25), 'wood_d', rot=(90, 0, 40), sides=8)

@reg
def CaveEntrance(m):
    # rocky arch with a dark opening at -y and wooden supports
    for i in range(9):
        a = math.radians(-10 + i * 25)
        x, z = 1.6 * math.cos(a), 1.6 * math.sin(a)
        m.rock(0.75, (x, 0, max(0, z - 0.3)), 'rock' if i % 2 else 'rock_d', scale=(1.1, 1.4, 1.0))
    m.rock(1.5, (0, 0.9, 0), 'rock', scale=(1.6, 0.9, 1.2))
    m.rock(1.0, (-1.9, 0.6, 0), 'rock_d', scale=(1.0, 1.2, 1.0)); m.rock(1.0, (1.9, 0.6, 0), 'rock', scale=(1.0, 1.2, 1.1))
    m.poly([(-1.0, 0), (1.0, 0), (1.0, 1.4), (0.6, 2.0), (0, 2.2), (-0.6, 2.0), (-1.0, 1.4)], 0.2, (0, -0.35, 0), 'black', rot=(90, 0, 0))
    for x in (-1.05, 1.05): m.box((0.18, 0.18, 2.0), (x, -0.55, 0), 'wood_d')
    m.box((2.4, 0.2, 0.2), (0, -0.55, 2.0), 'wood_d')
    m.cyl(0.07, 0.25, (0.95, -0.7, 1.5), 'lamp', sides=6)
    m.ball(0.5, (-1.5, -0.6, 2.2), 'leaf_d', scale=(1.2, 0.6, 0.5), jitter=0.3)

@reg
def MetroEntrance(m):
    m.box((3.0, 3.2, 0.15), (0, 0, 0), 'concrete')
    m.box((1.8, 2.4, 0.05), (0, 0.2, 0.15), 'black')
    for i in range(5): m.box((1.6, 0.4, 0.04), (0, -0.5 + i * 0.35, 0.15 - i * 0.0), 'concrete_d') if False else None
    for x in (-1, 1):
        m.box((0.25, 2.6, 0.9), (x * 1.0, 0.2, 0.15), 'concrete_d')
        m.box((0.06, 2.4, 0.06), (x * 1.0, 0.2, 1.1), 'metal_l')
        for y in (-0.9, 0.2, 1.3): m.box((0.05, 0.05, 0.4), (x * 1.0, y, 0.75), 'metal_l')
    m.box((0.12, 0.12, 2.6), (-1.3, -1.4, 0.15), 'metal_d'); m.box((0.12, 0.12, 2.6), (1.3, -1.4, 0.15), 'metal_d')
    m.box((2.8, 0.25, 0.5), (0, -1.4, 2.6), 'green_d', bevel=0.03); m.box((1.4, 0.27, 0.3), (0, -1.42, 2.7), 'white'); m.box((0.3, 0.28, 0.24), (-0.4, -1.43, 2.73), 'red') if False else None
    m.box((0.6, 0.28, 0.24), (0, -1.43, 2.73), 'cream')
    m.box((3.0, 3.0, 0.08), (0, 0.2, 2.6), 'glass_d', rot=(0, 0, 0)) if False else None
    m.ball(0.5, (1.2, 1.4, 0.4), 'leaf_d', jitter=0.3, scale=(1, 1, 0.8))

@reg
def MineEntrance(m):
    # hillside with a timbered adit and rails
    m.rock(3.6, (0, 1.4, 0), 'rock', scale=(1.0, 0.8, 0.9))
    m.rock(2.0, (-2.4, 0.4, 0), 'rock_d', scale=(1, 1, 0.9)); m.rock(2.0, (2.4, 0.6, 0), 'rock_d', scale=(1, 1, 0.9))
    m.box((2.2, 1.2, 2.4), (0, -1.9, 0), 'black')
    for x in (-1.15, 1.15): m.box((0.3, 0.3, 2.6), (x, -2.4, 0), 'wood_d')
    m.box((3.0, 0.35, 0.35), (0, -2.4, 2.5), 'wood_d')
    m.box((2.2, 0.08, 0.5), (0, -2.6, 2.9), 'wood_l'); m.box((1.8, 0.09, 0.15), (0, -2.62, 3.05), 'dark')
    for x in (-0.4, 0.4): m.box((0.08, 3.0, 0.08), (x, -3.5, 0.08), 'metal_d')
    for i in range(6): m.box((1.1, 0.15, 0.08), (0, -2.2 - i * 0.5, 0.0), 'wood_dd')
    with m.at((0.0, -4.2, 0.16)):
        m.box((1.0, 1.2, 0.6), (0, 0, 0.15), 'rust', taper=(1.15, 1.1))
        for x in (-0.4, 0.4):
            for y in (-0.4, 0.4): m.cyl(0.15, 0.08, (x - (0.08 if x > 0 else 0), y, 0.15), 'iron', rot=(0, 90, 0), sides=8)
        m.rock(0.35, (0, 0, 0.75), 'coal', scale=(1.2, 1.3, 0.5))
    m.cyl(0.07, 0.3, (1.0, -2.6, 1.9), 'lamp', sides=6)
    m.ball(0.6, (-2.8, -0.8, 1.9), 'leaf_d', jitter=0.3, scale=(1, 1, 0.6))

@reg
def StairsDown(m):
    m.box((1.8, 1.8, 0.12), (0, 0, 0), 'concrete_d')
    m.box((1.2, 1.5, 0.13), (0, 0.05, 0), 'black')
    for i in range(5): m.box((1.2, 0.28, 0.08), (0, -0.55 + i * 0.28, 0.0 - 0.0), 'concrete' if i % 2 else 'stone_l') if False else None
    for i in range(4): m.box((1.2, 0.28, 0.08), (0, -0.55 + i * 0.28, 0.12 - i * 0.025 - 0.08), 'concrete')
    for x in (-1, 1):
        m.box((0.24, 1.6, 0.5), (x * 0.75, 0.0, 0), 'concrete_d')
        m.box((0.05, 1.4, 0.05), (x * 0.75, 0.0, 0.85), 'metal_l')
        for y in (-0.6, 0.6): m.box((0.05, 0.05, 0.4), (x * 0.75, y, 0.5), 'metal_l')
    m.box((0.6, 0.05, 0.3), (0, 0.85, 0.3), 'yellow'); m.box((0.2, 0.06, 0.1), (0, 0.83, 0.4), 'dark')

@reg
def VaultDoor(m):
    W, D, H = 2.8, 0.6, 2.6
    m.box((W, D, H), (0, 0, 0), 'concrete_d')
    m.box((W - 0.5, 0.1, H - 0.35), (0, -D / 2 - 0.02, 0.05), 'metal_d', bevel=0.03)
    m.box((W - 0.7, 0.12, H - 0.55), (0, -D / 2 - 0.05, 0.15), 'metal', bevel=0.03)
    for i in range(5): m.box((W - 0.8, 0.13, 0.06), (0, -D / 2 - 0.07, 0.3 + i * 0.42), 'metal_d')
    for x in (-1, 1):
        for i in range(6): m.box((0.12, 0.2, 0.25), (x * (W / 2 - 0.12), -D / 2 - 0.04, 0.1 + i * 0.4), 'yellow' if i % 2 else 'dark')
    m.cyl(0.35, 0.15, (0, -D / 2 - 0.08, 1.2), 'metal_l', rot=(90, 0, 0), sides=10)
    for a in (0, 60, 120): m.box((0.9, 0.06, 0.06), (0, -D / 2 - 0.26, 1.2), 'iron', rot=(0, a, 0), base=False)
    m.box((0.16, 0.08, 0.24), (W / 2 - 0.35, -D / 2 - 0.1, 1.3), 'dark'); m.box((0.1, 0.09, 0.06), (W / 2 - 0.35, -D / 2 - 0.11, 1.42), 'green_p')
    m.box((W + 0.1, D + 0.1, 0.2), (0, 0, H - 0.1), 'concrete')

@reg
def TravelTower(m):
    # wooden watch tower with a signal flag
    for x in (-0.9, 0.9):
        for y in (-0.9, 0.9): m.beam((x, y, 0), (x * 0.7, y * 0.7, 4.3), 0.18, 'wood_d')
    for z in (1.2, 2.5):
        s = 0.9 - 0.2 * z / 4.3
        for k in ((1, 1, -1, 1), (-1, -1, 1, -1), (1, 1, 1, -1), (-1, -1, -1, 1)):
            m.beam((k[0] * s, k[1] * s, z), (k[2] * s, k[3] * s, z + 1.2), 0.08, 'wood')
    m.box((2.2, 2.2, 0.18), (0, 0, 4.2), 'plank')
    for s in (-1, 1): m.box((2.2, 0.1, 0.6), (0, s * 1.05, 4.38), 'wood'); m.box((0.1, 2.2, 0.6), (s * 1.05, 0, 4.38), 'wood')
    for x in (-0.95, 0.95):
        for y in (-0.95, 0.95): m.box((0.1, 0.1, 1.3), (x, y, 4.38), 'wood_d')
    m.roof(2.4, 2.4, 0.9, (0, 0, 5.65), 'roof_r', over=0.2)
    m.box((0.08, 0.08, 1.3), (1.1, 1.1, 6.0), 'wood_d'); m.box((0.04, 0.7, 0.45), (1.1, 1.45, 6.8), 'orange')
    for i in range(8): m.box((0.6, 0.1, 0.05), (0, -1.1, 0.4 + i * 0.5), 'wood_l')
    for x in (-0.3, 0.3): m.box((0.07, 0.07, 4.3), (x, -1.1, 0), 'wood_d')
    m.cyl(0.08, 0.25, (0.6, -0.6, 4.4), 'lamp', sides=6)

@reg
def HeartPillar(m):
    for i in range(6):
        a = i * math.pi / 3
        m.rock(0.7, (1.4 * math.cos(a), 1.4 * math.sin(a), 0), 'stone_d' if i % 2 else 'rock_d', scale=(1, 1, 0.7))
    m.cyl(1.1, 0.4, (0, 0, 0), 'stone', sides=6)
    m.cyl(0.6, 3.6, (0, 0, 0.4), 'stone_l', sides=6, r2=0.45)
    for z in (1.2, 2.4, 3.6): m.cyl(0.62 - z * 0.04, 0.12, (0, 0, z), 'crystal_d', sides=6)
    m.cone(0.55, 1.2, (0, 0, 4.0), 'crystal_l', sides=6)
    for a in (30, 150, 270):
        r = math.radians(a)
        m.cone(0.22, 1.1, (0.7 * math.cos(r), 0.7 * math.sin(r), 0.3), 'crystal', sides=5, rot=(math.sin(r) * -25, math.cos(r) * 25, 0))

@reg
def StormRift(m):
    m.cyl(1.9, 0.15, (0, 0, 0), 'rock_d', sides=10)
    m.cyl(1.4, 0.2, (0, 0, 0.0), 'purple', sides=10)
    m.cyl(0.9, 0.22, (0, 0, 0.0), 'crystal_l', sides=10)
    for i in range(10):
        a = i * math.pi / 5
        r = math.radians(i * 37)
        m.cone(0.25, 0.8 + (i % 3) * 0.5, (1.5 * math.cos(a), 1.5 * math.sin(a), 0.1), 'crystal' if i % 2 else 'crystal_d', sides=5, rot=(math.sin(a) * -30, math.cos(a) * 30, 0))
    for i in range(6):
        a = i * math.pi / 3 + 0.3
        m.rock(0.45, (1.85 * math.cos(a), 1.85 * math.sin(a), 0), 'rock_d', scale=(1.2, 1, 0.6))

@reg
def RadarDome(m):
    m.box((6.4, 6.6, 0.3), (0, 0, 0), 'concrete_d')
    m.cyl(2.8, 2.0, (0, 0.3, 0.3), 'concrete', sides=12)
    m.ball(2.9, (0, 0.3, 2.3), 'white', sub=2, flat_bottom=True, scale=(1, 1, 1.0))
    m.parts.pop()
    m.ball(2.9, (0, 0.3, 2.3), 'white', sub=2)
    m.box((1.2, 0.2, 1.9), (0, -2.55, 0.3), 'metal_d')
    m.box((0.8, 0.8, 0.8), (2.6, -2.6, 0.3), 'olive', bevel=0.03)
    m.box((6.3, 0.05, 0.05), (0, -3.2, 1.0), 'metal_l'); m.box((6.3, 0.05, 0.05), (0, -3.2, 0.6), 'metal_l')
    for i in range(4): m.box((0.1, 0.1, 1.1), (-3.1 + i * 2.06, -3.2, 0.3), 'metal_d')
    for i in range(3): m.ball(0.9, (-2.5 + i * 2.5, 3.0, 0.4), 'snow', scale=(1.2, 0.8, 0.5))

@reg
def IceHole(m):
    m.cyl(0.95, 0.12, (0, 0, 0), 'ice', sides=10)
    m.cyl(0.55, 0.14, (0, 0, 0), 'water', sides=10)
    for i in range(7):
        a = i * math.pi * 2 / 7
        m.rock(0.2, (0.75 * math.cos(a), 0.75 * math.sin(a), 0.05), 'snow' if i % 2 else 'ice_d', scale=(1.2, 1, 0.6))
    m.box((0.06, 0.06, 0.9), (0.5, 0.6, 0.1), 'wood_d', rot=(25, 0, 0)); m.box((0.02, 0.02, 0.7), (0.5, 0.25, 0.5), 'white')
    m.box((0.4, 0.3, 0.3), (-0.8, 0.4, 0.05), 'wood', bevel=0.02); m.box((0.3, 0.2, 0.1), (-0.85, -0.3, 0.05), 'blue_d') if False else None
    m.ball(0.1, (-0.6, -0.5, 0.15), 'blue_l', scale=(2, 0.7, 0.6))

@reg
def Crater(m):
    m.cyl(1.7, 0.4, (0, 0, 0), 'dirt', sides=12, r2=1.3)
    m.cyl(1.25, 0.42, (0, 0, 0.0), 'dirt_d', sides=12, r2=0.9)
    m.cyl(0.75, 0.44, (0, 0, 0), 'dark', sides=10)
    for i in range(12):
        a = i * math.pi / 6
        m.rock(0.35, (1.55 * math.cos(a), 1.55 * math.sin(a), 0.1), 'rock_d' if i % 2 else 'dirt_d', scale=(1.3, 1, 0.6))
    m.parts[2:3] = []
    m.cyl(0.6, 0.05, (0, 0, 0.0), 'coal', sides=10)
    m.rock(0.25, (0.2, -0.1, 0.0), 'crystal', scale=(1, 1, 1.4))

@reg
def WolfDen(m):
    m.rock(2.8, (0, 0.6, 0), 'rock', scale=(1.1, 0.95, 0.75))
    m.rock(1.4, (-2.2, -0.6, 0), 'rock_d', scale=(1, 1, 0.8)); m.rock(1.4, (2.2, -0.4, 0), 'rock_d', scale=(1, 1, 0.8))
    m.poly([(-1.0, 0), (1.0, 0), (0.8, 1.0), (0, 1.4), (-0.8, 1.0)], 0.2, (0, -1.4, 0), 'black', rot=(90, 0, 0))
    m.ball(1.2, (1.0, 1.0, 2.2), 'leaf_d', scale=(1.5, 1.2, 0.5), jitter=0.2); m.ball(0.9, (-1.3, 0.6, 1.9), 'leaf', scale=(1.4, 1.2, 0.5), jitter=0.2)
    for i in range(4): m.box((0.5, 0.08, 0.08), (-1.2 + i * 0.7, -2.4 - (i % 2) * 0.3, 0.02), 'cream', rot=(0, 0, i * 47))
    m.ball(0.12, (0.6, -2.6, 0.08), 'cream', scale=(1.2, 1, 1)); m.box((0.3, 0.3, 0.02), (-0.4, -2.0, 0.0), 'dirt_d')

@reg
def GrottoArch(m):
    # natural stone arch with crystals
    pts = []
    for i in range(9):
        a = math.radians(i * 22.5)
        pts.append((2.3 * math.cos(a), 0, 0.2 + 3.0 * math.sin(a)))
    for i in range(8):
        p0, p1 = pts[i], pts[i + 1]
        m.beam(p0, p1, 1.0 - 0.25 * math.sin(math.radians((i + 0.5) * 22.5)), 'rock' if i % 2 else 'stone')
        m.rock(0.55, ((p0[0] + p1[0]) / 2, 0.35, (p0[2] + p1[2]) / 2 - 0.3), 'rock_d', scale=(1, 0.8, 0.8))
    for x in (-2.5, 2.5): m.rock(1.1, (x, 0.2, 0), 'rock_d', scale=(1.1, 1.3, 1.0))
    m.ball(0.7, (0.4, 0.1, 3.3), 'leaf_d', scale=(1.4, 1, 0.4), jitter=0.2)
    for i, (x, y) in enumerate(((-1.4, -1.2), (1.6, -1.0), (-2.4, 1.2), (2.1, 1.6), (0.3, 1.8))):
        m.cone(0.3, 1.2 + (i % 2) * 0.5, (x, y, 0), 'crystal' if i % 2 else 'crystal_l', sides=5, rot=(10 * (i - 2), 8 * (2 - i), 0))
        m.cone(0.18, 0.7, (x + 0.3, y + 0.1, 0), 'crystal_d', sides=5, rot=(0, 25, 0))
    m.cyl(1.1, 0.06, (0, 0.2, 0), 'water', sides=10)

@reg
def JunkStack(m):
    m.cyl(3.2, 0.2, (0, 0, 0), 'dirt_d', sides=10)
    # stacked crushed cars
    colors = ['red_d', 'blue_d', 'olive', 'rust', 'teal', 'cream']
    for i, (x, y, z, r) in enumerate(((-1.0, 0.0, 0.2, 10), (1.2, 0.5, 0.2, -15), (0.0, 0.2, 1.0, 30), (-0.6, -0.2, 1.75, -10), (2.0, -1.8, 0.2, 60))):
        with m.at((x, y, z), (0, (i % 2) * 4 - 2, r)):
            m.box((1.7, 3.2, 0.7), (0, 0, 0), colors[i], bevel=0.05)
            m.box((1.5, 1.4, 0.12), (0, 0.2, 0.7), colors[i], bevel=0.03)
            m.box((1.4, 0.05, 0.4), (0, -1.6, 0.15), 'glass_d') if i % 2 else m.box((0.6, 0.8, 0.02), (0.3, 0.5, 0.71), 'rust')
            m.box((0.04, 1.0, 0.3), (0.86, 0.6, 0.25), 'rust')
    for i in range(6):
        a = i * 1.1
        m.cyl(0.3, 0.2, (2.4 * math.cos(a), 2.4 * math.sin(a), 0.2), 'tire', rot=(80, 0, i * 30), sides=10)
    for i in range(5): m.box((0.12, 1.6, 0.12), (-2.5 + i * 0.9, 2.3, 0.2), 'rust', rot=(0, 30, i * 40))
    m.cyl(0.4, 1.0, (-2.4, -1.6, 0.2), 'blue_d', sides=8); m.cyl(0.4, 1.0, (-1.6, -2.2, 0.2), 'rust', sides=8, rot=(90, 0, 20))
    m.box((0.08, 0.08, 4.0), (2.6, 1.6, 0.2), 'metal_d'); m.beam((2.6, 1.6, 4.0), (0.6, 0.6, 3.5), 0.1, 'yellow_d'); m.beam((0.6, 0.6, 3.5), (0.6, 0.6, 2.7), 0.03, 'dark')

@reg
def Quarry(m):
    # terraced stone pit with a crane and cut blocks
    for i, (r, h) in enumerate(((2.1, 0.5), (1.7, 1.0), (1.2, 1.4))):
        pass
    m.box((4.2, 4.2, 0.4), (0, 0, 0), 'stone_d')
    m.box((3.2, 3.2, 0.45), (0, 0, 0.0), 'stone') if False else None
    for i, (x, y, s) in enumerate(((-1.4, 1.4, 1.2), (0.2, 1.5, 1.6), (1.5, 1.2, 1.0), (-1.6, -0.2, 0.9), (1.5, -0.4, 1.3))):
        m.box((s, s * 0.8, s * 0.8), (x, y, 0.4), 'stone_l' if i % 2 else 'stone', bevel=0.04)
    for i in range(4): m.box((0.6, 0.6, 0.6), (-0.9 + i * 0.6, -1.4, 0.4), 'stone_l' if i % 2 else 'stone', rot=(0, 0, i * 7), bevel=0.03)
    m.box((0.6, 0.6, 0.6), (-0.6, -1.4, 1.0), 'stone', bevel=0.03)
    with m.at((1.6, -1.5, 0.4)):
        for x in (-0.25, 0.25): m.beam((x, 0, 0), (0, 0, 3.4), 0.12, 'wood_d')
        m.beam((0, 0, 3.4), (-2.0, 0.6, 3.0), 0.12, 'wood_d'); m.beam((0, 0.4, 0), (0, 0, 3.4), 0.1, 'wood_d')
        m.beam((-1.9, 0.6, 3.0), (-1.9, 0.6, 1.5), 0.03, 'canvas_d'); m.box((0.5, 0.5, 0.4), (-1.9, 0.6, 1.1), 'stone_l')
        m.cyl(0.25, 0.3, (-0.15, 0.4, 0.5), 'wood', rot=(0, 90, 0), sides=8)
    m.box((0.5, 0.4, 0.3), (-1.7, -1.6, 0.4), 'wood', bevel=0.02); m.box((0.06, 0.8, 0.06), (-1.2, -1.7, 0.45), 'metal_d', rot=(0, 0, 30))

@reg
def CargoPlane(m):
    # crashed cargo plane: fuselage, one wing, tail, broken nose
    with m.at((0, 0, 0), (0, 0, 0)):
        m.cyl(1.4, 7.5, (0, 3.6, 1.2), 'white', rot=(90, 0, 0), sides=10)
        m.cyl(1.4, 1.2, (0, -3.9, 1.2), 'white', rot=(90, 0, 0), sides=10, r2=0.9)
        m.cyl(0.9, 0.2, (0, -5.1, 1.2), 'dark', rot=(90, 0, 0), sides=10)
        m.cyl(1.35, 2.6, (0, 6.2, 1.4), 'white', rot=(90, 0, 0), sides=10, r2=0.5)
        m.box((0.2, 1.6, 2.4), (0, 6.5, 2.0), 'white', taper=(1, 0.6)); m.box((0.22, 0.7, 0.7), (0, 6.7, 3.4), 'red')
        m.box((3.6, 1.0, 0.12), (0, 6.6, 2.0), 'white')
        m.box((5.4, 2.2, 0.25), (-3.6, -0.5, 1.9), 'metal_l', rot=(0, -6, 0))
        m.box((2.2, 1.6, 0.25), (2.6, -0.8, 1.2), 'metal_l', rot=(0, 25, 15))
        m.cyl(0.5, 1.4, (-3.0, -0.0, 1.5), 'metal_d', rot=(90, 0, 0), sides=8)
        m.cyl(0.5, 0.05, (-3.0, -1.45, 1.5), 'dark', rot=(90, 0, 0), sides=8) if False else None
        m.box((2.8, 0.06, 0.25), (0, -1.0, 1.2), 'blue') if False else None
        for x in (-1, 1): m.box((0.05, 5.0, 0.35), (x * 1.38, 1.0, 1.4), 'blue_d')
        for i in range(4): window(m, -1.42, -3.0 + i * 0.5, 1.9, 0.3, 0.3, 'x', frame='white', glass='glass_d')
        m.box((0.06, 1.8, 1.6), (1.42, 2.0, 0.4), 'dark')
    for i in range(6): m.rock(0.4, (-2 + i * 0.8, -5.6 + (i % 2) * 0.4, 0), 'dirt_d', scale=(1.3, 1, 0.5))
    m.box((0.8, 0.8, 0.7), (2.2, 2.8, 0), 'olive', bevel=0.03, rot=(0, 0, 20)); m.box((0.7, 0.7, 0.6), (2.0, 3.7, 0), 'wood', rot=(0, 0, -10))
    m.box((0.9, 0.9, 0.7), (-2.4, 2.6, 0), 'olive_d', bevel=0.03, rot=(0, 0, 40))

@reg
def Backyard(m):
    m.box((3.8, 3.8, 0.08), (0, 0, 0), 'grass')
    for i in range(10): m.box((0.12, 0.12, 0.9), (-1.85 + i * 0.41, 1.85, 0), 'wood_l' if i % 2 else 'plank')
    for i in range(10): m.box((0.12, 0.12, 0.9), (1.85, -1.85 + i * 0.41, 0), 'wood_l' if i % 2 else 'plank')
    m.box((3.8, 0.06, 0.1), (0, 1.8, 0.65), 'wood_d'); m.box((0.06, 3.8, 0.1), (1.8, 0, 0.65), 'wood_d')
    # swing
    for x in (-1.5, -0.3):
        m.beam((x, 0.6, 0), (x, 0.2, 2.0), 0.08, 'red_d'); m.beam((x, -0.2, 0), (x, 0.2, 2.0), 0.08, 'red_d')
    m.beam((-1.6, 0.2, 2.0), (-0.2, 0.2, 2.0), 0.09, 'red_d')
    for x in (-1.1, -0.7): m.beam((x, 0.2, 2.0), (x, 0.2, 0.6), 0.02, 'metal_l')
    m.box((0.5, 0.2, 0.05), (-0.9, 0.2, 0.55), 'yellow')
    m.box((1.2, 0.9, 0.3), (0.9, -0.9, 0.08), 'wood', bevel=0.02); m.box((1.1, 0.8, 0.05), (0.9, -0.9, 0.35), 'sand')
    m.ball(0.12, (0.7, -0.8, 0.45), 'red'); m.box((0.18, 0.12, 0.12), (1.1, -1.0, 0.4), 'blue')
    m.ball(0.45, (1.4, 1.3, 0.3), 'leaf', jitter=0.2); m.ball(0.35, (-1.5, -1.5, 0.25), 'leaf_d', jitter=0.2)
    for i in range(4): m.ball(0.07, (-1.3 + i * 0.18, -1.0, 0.15), ('flower_y', 'flower_p', 'flower_w', 'red_l')[i])
