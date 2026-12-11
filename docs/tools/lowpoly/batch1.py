# vehicles, street props, camp yard bits. Blender axes: x right, -y = front (Unity +z), z up, base at 0
from regi import reg
import math

def wheel(m, x, y, r=0.36, w=0.26, col='tire', hub='metal_l'):
    st = x - w if x > 0 else x
    m.cyl(r, w, (st, y, r), col, rot=(0, 90, 0), sides=10)
    m.cyl(r * 0.5, 0.04, (x if x > 0 else x - 0.04, y, r), hub, rot=(0, 90, 0), sides=6)

def post(m, x, y, h, col='wood_d', t=0.14, z=0):
    m.box((t, t, h), (x, y, z), col)

@reg
def PickupTruck(m, paint='red', paint_d='red_d', junk=True):
    W = 1.6
    for x in (-W / 2, W / 2):
        for y in (-1.15, 1.2): wheel(m, x, y, 0.36, 0.28)
    m.box((W * 0.9, 3.6, 0.25), (0, 0, 0.32), 'dark')
    m.box((W, 1.3, 0.5), (0, -1.25, 0.5), paint, bevel=0.06)
    m.box((W * 0.96, 0.05, 0.34), (0, -1.91, 0.52), 'metal_d')
    for x in (-0.55, 0.55): m.box((0.24, 0.05, 0.14), (x, -1.92, 0.72), 'glow')
    m.box((W * 1.04, 0.16, 0.16), (0, -1.94, 0.36), 'metal_l', bevel=0.03)
    m.box((W, 1.05, 0.62), (0, -0.15, 0.5), paint, bevel=0.06)
    m.box((W * 0.92, 0.95, 0.52), (0, -0.1, 1.1), paint, bevel=0.07, taper=(0.98, 0.86))
    m.box((W * 0.82, 0.04, 0.38), (0, -0.56, 1.16), 'glass', rot=(-12, 0, 0))
    for x in (-1, 1): m.box((0.04, 0.6, 0.32), (x * W * 0.465, -0.1, 1.18), 'glass')
    m.box((W, 1.55, 0.12), (0, 1.17, 0.48), paint_d)
    for x in (-1, 1): m.box((0.1, 1.55, 0.5), (x * (W / 2 - 0.05), 1.17, 0.6), paint, bevel=0.03)
    m.box((W, 0.1, 0.5), (0, 1.9, 0.6), paint, bevel=0.03)
    for x in (-0.6, 0.6): m.box((0.14, 0.05, 0.12), (x, 1.96, 0.85), 'red_l')
    m.box((0.5, 0.02, 0.22), (0.45, -0.66, 0.7), 'rust'); m.box((0.02, 0.4, 0.2), (W / 2 + 0.005, 1.3, 0.85), 'rust')
    m.box((0.3, 0.4, 0.02), (-0.4, -1.4, 1.0), 'rust_l')
    for x in (-1, 1):
        m.box((0.12, 0.9, 0.14), (x * (W / 2 + 0.0), -1.15, 0.62), paint_d)
        m.box((0.12, 0.8, 0.14), (x * (W / 2 + 0.0), 1.2, 0.62), paint_d)
    if junk:
        m.box((0.5, 0.4, 0.3), (-0.3, 1.0, 0.54), 'wood_l', rot=(0, 0, 8), bevel=0.02)
        m.cyl(0.18, 0.45, (0.35, 1.4, 0.54), 'blue_d', sides=8)

@reg
def RustyCar(m):
    W = 1.45
    for x in (-W / 2, W / 2):
        for y in (-0.95, 0.95): wheel(m, x, y, 0.3, 0.22, hub='rust_d')
    m.box((W, 3.1, 0.55), (0, 0, 0.3), 'blue_d', bevel=0.08)
    m.box((W * 0.88, 1.5, 0.45), (0, 0.15, 0.85), 'blue_d', bevel=0.09, taper=(0.92, 0.78))
    m.box((W * 0.78, 0.04, 0.32), (0, -0.52, 0.98), 'glass_d', rot=(-30, 0, 0))
    m.box((W * 0.78, 0.04, 0.3), (0, 0.85, 0.98), 'glass_d', rot=(30, 0, 0))
    for x in (-1, 1): m.box((0.04, 1.1, 0.26), (x * W * 0.43, 0.15, 0.95), 'glass_d')
    m.box((W * 1.02, 0.14, 0.14), (0, -1.58, 0.36), 'rust', bevel=0.03)
    m.box((W * 1.02, 0.14, 0.14), (0, 1.58, 0.36), 'rust', bevel=0.03)
    for x in (-0.48, 0.48): m.box((0.22, 0.04, 0.12), (x, -1.56, 0.62), 'metal_l')
    # rust patches, missing hood paint, flat tyre look
    m.box((0.7, 0.8, 0.02), (0.1, -1.05, 0.85), 'rust'); m.box((0.3, 0.3, 0.02), (-0.3, -0.8, 0.86), 'rust_d')
    m.box((0.02, 0.8, 0.3), (W / 2 + 0.002, 0.7, 0.45), 'rust'); m.box((0.02, 0.5, 0.2), (-W / 2 - 0.002, -0.6, 0.5), 'rust_l')
    m.box((0.5, 0.6, 0.02), (0.2, 0.3, 1.3), 'rust_d')
    m.ball(0.22, (-0.3, 0.9, 1.33), 'leaf_d', scale=(1.4, 1, 0.5), jitter=0.2)  # moss on the roof

@reg
def Boxcar(m):
    L, W = 7.2, 2.3
    for y in (-2.6, 2.6):
        m.box((W * 0.85, 1.5, 0.35), (0, y, 0.35), 'dark')
        for x in (-0.75, 0.75):
            for dy in (-0.45, 0.45): m.cyl(0.36, 0.16, (x - (0.08 if x > 0 else -0.08) * 0 + (0.0), y + dy, 0.36), 'iron', rot=(0, 90, 0), sides=10)
    m.box((W * 0.95, L, 0.25), (0, 0, 0.72), 'iron')
    m.box((W, L * 0.97, 2.5), (0, 0, 0.95), 'rust', bevel=0.05)
    m.box((W * 1.04, L * 0.99, 0.12), (0, 0, 3.45), 'rust_d', bevel=0.03)
    for i in range(-6, 7):  # ribs
        if abs(i) in (0, 1): continue
        for x in (-1, 1): m.box((0.06, 0.1, 2.5), (x * (W / 2 + 0.02), i * 0.52, 0.95), 'rust_d')
    for x in (-1, 1):
        m.box((0.05, 1.6, 2.2), (x * (W / 2 + 0.04), 0, 1.05), 'rust_l')  # sliding door
        m.box((0.06, 1.7, 0.08), (x * (W / 2 + 0.06), 0, 3.25), 'iron')
        m.box((0.03, 1.0, 0.4), (x * (W / 2 + 0.065), -1.7, 2.0), 'cream')  # faded lettering
    m.box((0.6, 0.1, 0.06), (0, -L / 2 - 0.05, 1.2), 'iron')
    m.box((0.3, 0.3, 0.12), (0, -L / 2 - 0.15, 0.85), 'iron')

@reg
def Container(m):
    L, W, H = 4.4, 2.3, 2.5
    m.box((W, L, H), (0, 0, 0), 'blue_d', bevel=0.04)
    for i in range(-7, 8):
        for x in (-1, 1): m.box((0.05, 0.14, H * 0.9), (x * (W / 2 + 0.01), i * 0.28, H * 0.05), 'roof_b')
    for x in (-1, 1):
        for y in (-1, 1): m.box((0.16, 0.16, H + 0.02), (x * (W / 2 - 0.06), y * (L / 2 - 0.06), 0), 'iron')
    for x in (-0.5, 0.5): m.box((W * 0.48, 0.05, H * 0.9), (x * W * 0.5, -L / 2 - 0.01, H * 0.05), 'blue')  # doors
    for x in (-0.25, -0.1, 0.1, 0.25): m.box((0.04, 0.06, H * 0.88), (x, -L / 2 - 0.04, H * 0.06), 'metal_l')
    m.box((0.6, 0.02, 0.5), (0.7, -L / 2 - 0.035, 1.5), 'rust'); m.box((0.02, 1.2, 0.5), (W / 2 + 0.04, 0.6, 0.3), 'rust')
    m.box((W * 0.9, L * 0.8, 0.02), (0, 0.2, H), 'rust_d')

@reg
def CaravanWagon(m):
    for x in (-0.95, 0.95):
        for y in (-1.3, 1.2):
            m.cyl(0.45, 0.1, (x - (0.1 if x > 0 else 0), y, 0.45), 'wood_d', rot=(0, 90, 0), sides=12)
            m.cyl(0.12, 0.14, (x - (0.12 if x > 0 else -0.02), y, 0.45), 'iron', rot=(0, 90, 0), sides=6)
    m.box((1.6, 3.5, 0.14), (0, 0, 0.62), 'wood_d')
    m.box((1.6, 3.3, 0.5), (0, 0, 0.76), 'wood', bevel=0.03)
    for i in range(5):
        y = -1.4 + i * 0.7
        m.box((1.66, 0.08, 0.08), (0, y, 2.0), 'wood_d', rot=(0, 0, 0))
    m.cyl(1.0, 3.2, (0, 1.6, 1.2), 'canvas', rot=(90, 0, 0), sides=12)  # canvas tunnel
    m.box((2.2, 3.4, 1.2), (0, 0, 0.0), 'canvas').__class__  # placeholder trimmed below
    m.parts.pop()
    m.box((0.5, 0.04, 0.9), (0, -1.62, 1.2), 'canvas_d')
    m.box((0.08, 1.4, 0.08), (0.35, -2.3, 0.6), 'wood_d', rot=(15, 0, 0)); m.box((0.08, 1.4, 0.08), (-0.35, -2.3, 0.6), 'wood_d', rot=(15, 0, 0))
    m.box((0.5, 0.4, 0.35), (0.4, 1.5, 0.9), 'wood_l', bevel=0.02); m.cyl(0.2, 0.4, (-0.4, 1.5, 0.9), 'wood_d', sides=8)

@reg
def FishingBoat(m):
    pts = [(0, -3.1), (0.7, -2.2), (1.1, -0.8), (1.15, 1.8), (1.0, 3.0), (-1.0, 3.0), (-1.15, 1.8), (-1.1, -0.8), (-0.7, -2.2)]
    m.poly([(x * 0.75, y) for x, y in pts], 0.35, (0, 0, 0), 'red_d')
    m.poly(pts, 0.75, (0, 0, 0.35), 'white')
    m.poly([(x * 1.02, y * 1.01) for x, y in pts], 0.12, (0, 0, 1.08), 'blue_d')
    m.poly([(x * 0.9, y * 0.95) for x, y in pts], 0.06, (0, 0, 0.95), 'wood_l')
    m.box((1.4, 1.6, 1.3), (0, 0.9, 1.0), 'white', bevel=0.05)
    m.box((1.55, 1.8, 0.12), (0, 0.9, 2.3), 'blue_d', bevel=0.03)
    for x in (-1, 1): m.box((0.04, 1.2, 0.45), (x * 0.71, 0.9, 1.6), 'glass')
    m.box((1.1, 0.04, 0.45), (0, 0.09, 1.6), 'glass')
    m.cyl(0.06, 2.2, (0, -1.0, 1.0), 'wood_d', sides=6)
    m.box((1.4, 0.06, 0.06), (0, -1.0, 2.6), 'wood_d', rot=(0, 15, 0))
    m.box((0.02, 0.8, 0.9), (0.55, -1.5, 1.7), 'cream', rot=(0, 0, 20))  # net
    for x in (-1, 1): m.cyl(0.14, 0.4, (x * 1.12, 0.5, 0.65), 'orange', rot=(90, 0, 0), sides=6)
    m.box((0.5, 0.5, 0.3), (-0.4, -0.3, 1.0), 'wood', bevel=0.02)

@reg
def Barrel(m):
    m.cyl(0.42, 0.95, (0, 0, 0), 'blue_d', sides=10, r2=0.42)
    m.cyl(0.38, 0.97, (0, 0, -0.01), 'blue_d', sides=10)
    for z in (0.1, 0.45, 0.82): m.cyl(0.44, 0.07, (0, 0, z), 'metal_d', sides=10)
    m.cyl(0.3, 0.02, (0, 0, 0.95), 'metal_d', sides=10)
    m.cyl(0.06, 0.04, (0.18, 0.05, 0.95), 'metal_l', sides=6)
    m.box((0.3, 0.02, 0.25), (0.2, -0.41, 0.52), 'rust', rot=(0, 0, 25))
    m.box((0.2, 0.02, 0.12), (0.1, -0.415, 0.62), 'yellow')

@reg
def Crate(m):
    S = 0.8
    m.box((S * 0.94, S * 0.94, S * 0.94), (0, 0, 0.02), 'plank')
    for x in (-1, 1):
        for y in (-1, 1): m.box((0.1, 0.1, S), (x * (S / 2 - 0.05), y * (S / 2 - 0.05), 0), 'wood_d')
    for z in (0.02, S - 0.1):
        for x in (-1, 1): m.box((0.08, S, 0.08), (x * (S / 2 - 0.04), 0, z), 'wood_d')
        for y in (-1, 1): m.box((S, 0.08, 0.08), (0, y * (S / 2 - 0.04), z), 'wood_d')
    for y in (-1, 1): m.box((0.07, 0.04, S * 1.1), (0, y * (S / 2 + 0.0), 0.06), 'wood_d', rot=(0, 45, 0))
    for x in (-1, 1): m.box((0.04, 0.07, S * 1.1), (x * (S / 2 + 0.0), 0, 0.06), 'wood_d', rot=(45, 0, 0))

@reg
def LootCrate(m):
    S, H = 0.8, 0.5
    m.group('body')
    m.box((S, S * 0.9, H), (0, 0, 0), 'olive', bevel=0.03)
    for x in (-1, 1): m.box((0.06, S * 0.92, H * 0.96), (x * (S / 2 - 0.12), 0, 0.01), 'olive_d')
    for x in (-1, 1): m.box((0.06, 0.1, 0.18), (x * (S / 2 + 0.0), 0, 0.2), 'metal_d')
    m.box((0.12, 0.04, 0.1), (0, -S * 0.45 - 0.01, H - 0.12), 'yellow')
    m.box((0.3, 0.02, 0.14), (0, -S * 0.45 - 0.005, 0.12), 'cream')
    m.group('lid')
    m.box((S * 1.03, S * 0.93, 0.18), (0, 0, H), 'olive', bevel=0.04)
    m.box((S * 0.5, S * 0.7, 0.03), (0, 0, H + 0.18), 'olive_d')

@reg
def SupplyDrop(m):
    m.box((1.1, 1.0, 0.8), (0, 0, 0), 'olive', bevel=0.04)
    for x in (-1, 1): m.box((0.08, 1.04, 0.84), (x * 0.3, 0, -0.02), 'olive_d')
    m.box((1.14, 0.08, 0.84), (0, 0, -0.02), 'olive_d')
    m.box((0.4, 0.02, 0.3), (0, -0.51, 0.3), 'cream')
    m.box((0.08, 0.025, 0.2), (0, -0.52, 0.35), 'red'); m.box((0.2, 0.025, 0.08), (0, -0.52, 0.41), 'red')
    # parachute crumpled on top
    m.ball(0.5, (0.1, 0.1, 0.9), 'orange', scale=(1.1, 0.9, 0.35), jitter=0.25)
    m.ball(0.35, (-0.25, -0.15, 0.92), 'white', scale=(1, 1, 0.4), jitter=0.25)
    for x in (-0.4, 0.4): m.box((0.02, 0.02, 0.5), (x, 0.3, 0.75), 'cream', rot=(0, 30 * x, 0))

@reg
def Barricade(m):
    for x in (-0.38, 0.38):
        m.box((0.08, 0.5, 0.06), (x, 0, 0), 'wood_d')
        m.box((0.07, 0.07, 1.0), (x, -0.05, 0), 'wood_d', rot=(-8, 0, 0)); m.box((0.07, 0.07, 1.0), (x, 0.05, 0), 'wood_d', rot=(8, 0, 0))
    for z in (0.55, 0.82):
        m.box((0.92, 0.05, 0.18), (0, -0.1, z), 'white', bevel=0.01)
        for i in range(4): m.box((0.11, 0.055, 0.18), (-0.33 + i * 0.22, -0.1, z), 'orange', rot=(0, 0, 0))
    m.box((0.08, 0.06, 0.12), (0, -0.12, 0.98), 'yellow')

@reg
def BusStop(m):
    m.box((1.8, 3.3, 0.1), (0, 0, 0), 'concrete')
    for y in (-1.5, -0.5, 0.5, 1.5): m.box((0.08, 0.08, 2.4), (0.75, y, 0.1), 'metal_d')
    for y in (-1.5, 1.5): m.box((0.08, 0.08, 2.4), (-0.6, y, 0.1), 'metal_d')
    for y in (-1.0, 0.0, 1.0): m.box((0.03, 0.92, 1.5), (0.76, y, 0.7), 'glass_d')
    for y in (-1, 1):
        m.box((1.3, 0.03, 1.5), (0.08, y * 1.5, 0.7), 'glass_d')
        m.box((1.35, 0.08, 0.08), (0.08, y * 1.5, 2.2), 'metal_d')
    m.box((1.95, 3.45, 0.12), (0.05, 0, 2.5), 'green_d', bevel=0.03)
    m.box((1.95, 0.05, 0.25), (0.05, -1.75, 2.4), 'yellow')
    m.box((0.45, 2.0, 0.08), (0.45, 0, 0.5), 'wood'); m.box((0.06, 2.0, 0.35), (0.7, 0, 0.6), 'wood')
    for y in (-0.8, 0.8): m.box((0.06, 0.06, 0.42), (0.45, y, 0.1), 'metal_d')
    m.box((0.04, 0.8, 1.2), (0.74, 1.0, 0.8), 'cream'); m.box((0.045, 0.7, 0.4), (0.735, 1.0, 1.3), 'red')
    m.box((0.06, 0.06, 2.6), (-0.85, -1.5, 0.1), 'metal_d'); m.box((0.05, 0.45, 0.45), (-0.85, -1.5, 2.3), 'blue')
    m.box((0.06, 0.3, 0.3), (-0.85, -1.5, 2.38), 'white')

@reg
def Hydrant(m):
    m.cyl(0.24, 0.08, (0, 0, 0), 'red_d', sides=8)
    m.cyl(0.17, 0.52, (0, 0, 0.08), 'red', sides=8)
    m.cyl(0.21, 0.07, (0, 0, 0.5), 'red_d', sides=8)
    m.cyl(0.15, 0.14, (0, 0, 0.57), 'red', sides=8, r2=0.06)
    m.cyl(0.05, 0.06, (0, 0, 0.71), 'red_d', sides=6)
    for x in (-1, 1): m.cyl(0.07, 0.12, (x * 0.15, 0, 0.36), 'red_d', rot=(0, 90 * x, 0), sides=6)
    m.cyl(0.09, 0.1, (0, -0.15, 0.32), 'red_d', rot=(90, 0, 0), sides=6)
    m.box((0.1, 0.02, 0.12), (0.05, -0.17, 0.2), 'rust')

@reg
def Mailbox(m):
    m.box((0.08, 0.08, 0.9), (0, 0.05, 0), 'wood_d')
    m.box((0.28, 0.5, 0.22), (0, 0, 0.88), 'blue', bevel=0.03)
    m.cyl(0.14, 0.5, (0, 0.25, 1.1), 'blue', rot=(90, 0, 0), sides=10)
    m.box((0.26, 0.03, 0.34), (0, -0.25, 0.88), 'blue_d')
    m.box((0.02, 0.04, 0.22), (0.15, 0.1, 1.05), 'red'); m.box((0.02, 0.12, 0.05), (0.15, 0.12, 1.24), 'red')

@reg
def TrafficLight(m):
    m.cyl(0.18, 0.12, (0, 0, 0), 'metal_d', sides=8)
    m.cyl(0.07, 3.0, (0, 0, 0.1), 'metal_d', sides=8)
    m.box((0.9, 0.08, 0.08), (-0.4, 0, 2.9), 'metal_d')
    for x, tilt in ((-0.75, 0),):
        m.box((0.32, 0.3, 0.9), (x, 0, 2.15), 'yellow_d', bevel=0.03)
        for i, c in enumerate(('red', 'yellow', 'green_p')):
            m.cyl(0.09, 0.05, (x, -0.16, 2.8 - i * 0.28), c if i != 1 else 'dark', rot=(90, 0, 0), sides=8)
            m.box((0.24, 0.12, 0.03), (x, -0.2, 2.86 - i * 0.28), 'yellow_d', rot=(-30, 0, 0))
    m.box((0.22, 0.22, 0.5), (0.1, -0.05, 1.2), 'dark')
    m.box((0.18, 0.03, 0.18), (0.1, -0.165, 1.45), 'red')

def lamp_head(m, x, y, z, col='lamp', frame='iron'):
    m.box((0.3, 0.3, 0.05), (x, y, z), frame)
    m.box((0.22, 0.22, 0.3), (x, y, z - 0.3), col)
    for dx in (-1, 1):
        for dy in (-1, 1): m.box((0.03, 0.03, 0.32), (x + dx * 0.11, y + dy * 0.11, z - 0.31), frame)
    m.box((0.26, 0.26, 0.04), (x, y, z - 0.33), frame)
    m.cone(0.2, 0.15, (x, y, z + 0.05), frame, sides=4, rot=(0, 0, 45))

@reg
def LampPost(m):
    m.box((0.36, 0.36, 0.2), (-0.35, 0, 0), 'stone')
    m.cyl(0.06, 2.8, (-0.35, 0, 0.2), 'iron', sides=8)
    m.box((0.5, 0.06, 0.06), (-0.15, 0, 2.92), 'iron')
    m.box((0.04, 0.04, 0.3), (-0.27, 0, 2.65), 'iron', rot=(0, -40, 0))
    m.box((0.02, 0.02, 0.18), (0, 0, 2.75), 'iron')
    lamp_head(m, 0, 0, 2.72)

@reg
def StreetLamp(m):
    m.cyl(0.18, 0.2, (-0.85, 0, 0), 'concrete_d', sides=8)
    m.cyl(0.08, 3.6, (-0.85, 0, 0.2), 'metal_d', sides=8, r2=0.06)
    m.box((1.0, 0.08, 0.08), (-0.4, 0, 3.75), 'metal_d', rot=(0, -8, 0))
    m.box((0.5, 0.26, 0.1), (0.15, 0, 3.75), 'metal_d', bevel=0.03)
    m.box((0.42, 0.2, 0.03), (0.15, 0, 3.72), 'glow')

@reg
def VineStreetlight(m):
    StreetLamp(m)
    for i in range(7):
        z = 0.3 + i * 0.5
        m.ball(0.14, (-0.85 + 0.09 * math.cos(i * 1.7), 0.09 * math.sin(i * 1.7), z), 'leaf' if i % 2 else 'leaf_d', scale=(1, 1, 1.3), jitter=0.25)
    for x in (-0.6, -0.2, 0.1): m.ball(0.13, (x, 0.02, 3.62), 'leaf', scale=(1.3, 1, 0.8), jitter=0.3)
    m.ball(0.09, (-0.4, 0.0, 3.45), 'flower_p', jitter=0.2)

@reg
def CrystalLampPost(m):
    m.box((0.34, 0.34, 0.16), (0, 0, 0), 'stone_d')
    m.cyl(0.06, 2.1, (0, 0, 0.16), 'iron', sides=6)
    for a in (0, 120, 240): m.box((0.03, 0.03, 0.4), (0.08 * math.cos(math.radians(a)), 0.08 * math.sin(math.radians(a)), 2.15), 'iron', rot=(0, 20, a))
    m.cone(0.14, 0.35, (0, 0, 2.2), 'crystal_l', sides=5, r2=0.0)
    m.cone(0.14, 0.18, (0, 0, 2.21), 'crystal', sides=5, rot=(180, 0, 0), r2=0)
    m.parts.pop(); m.cone(0.14, 0.18, (0, 0, 2.2), 'crystal', sides=5, rot=(180, 0, 0))

@reg
def Signpost(m):
    m.box((0.12, 0.12, 2.0), (0, 0, 0), 'wood_d')
    m.box((0.18, 0.18, 0.06), (0, 0, 1.98), 'wood_dd')
    m.box((0.9, 0.05, 0.22), (0.3, 0, 1.6), 'wood_l', rot=(0, 0, 18)); m.cone(0.16, 0.2, (0.78, -0.03, 1.6), 'wood_l', rot=(0, 90, 18), sides=3)
    m.box((0.8, 0.05, 0.2), (-0.25, 0.02, 1.25), 'wood', rot=(0, 0, -25)); m.cone(0.14, 0.18, (-0.62, 0.0, 1.27), 'wood', rot=(0, -90, -25), sides=3)
    m.box((0.7, 0.05, 0.18), (0.2, 0.0, 0.92), 'plank', rot=(0, 0, 60))
    m.rock(0.18, (0.1, -0.1, 0), 'stone', scale=(1, 1, 0.6))

@reg
def GasPump(m):
    m.box((0.9, 0.55, 0.1), (0, 0, 0), 'concrete_d')
    m.box((0.6, 0.42, 1.35), (0, 0, 0.1), 'red', bevel=0.05)
    m.box((0.66, 0.46, 0.25), (0, 0, 1.45), 'cream', bevel=0.05)
    m.box((0.42, 0.03, 0.3), (0, -0.22, 1.05), 'white'); m.box((0.36, 0.035, 0.12), (0, -0.225, 1.12), 'dark')
    m.box((0.3, 0.03, 0.16), (0, -0.225, 0.6), 'yellow')
    m.box((0.12, 0.15, 0.3), (0.34, 0.0, 0.7), 'dark')
    m.cyl(0.03, 0.8, (0.38, 0.0, 0.25), 'black', sides=5)
    m.box((0.3, 0.02, 0.3), (-0.1, -0.215, 0.25), 'rust')

@reg
def Bench(m):
    for x in (-0.5, 0.5):
        m.box((0.08, 0.45, 0.42), (x, 0, 0), 'iron'); m.box((0.08, 0.08, 0.5), (x, 0.2, 0.42), 'iron', rot=(-12, 0, 0))
    for i in range(3): m.box((1.2, 0.13, 0.05), (0, -0.15 + i * 0.15, 0.42), 'wood' if i % 2 else 'wood_l', bevel=0.01)
    for i in range(2): m.box((1.2, 0.05, 0.13), (0, 0.24 + 0.03 * i, 0.6 + i * 0.17), 'wood', rot=(-12, 0, 0), bevel=0.01)

@reg
def PicnicTable(m):
    for x in (-0.7, 0.7):
        m.box((0.1, 0.1, 0.85), (x, -0.25, 0), 'wood_d', rot=(-28, 0, 0)); m.box((0.1, 0.1, 0.85), (x, 0.25, 0), 'wood_d', rot=(28, 0, 0))
        m.box((0.1, 1.5, 0.08), (x, 0, 0.36), 'wood_d')
    for i in range(4): m.box((1.8, 0.18, 0.06), (0, -0.28 + i * 0.19, 0.72), 'wood_l' if i % 2 else 'wood', bevel=0.01)
    for y in (-0.62, 0.62):
        for i in range(2): m.box((1.8, 0.14, 0.05), (0, y + (i - 0.5) * 0.15, 0.42), 'wood', bevel=0.01)

@reg
def FlagPole(m):
    m.box((0.5, 0.5, 0.2), (0, 0, 0), 'stone')
    m.cyl(0.05, 3.8, (0, 0, 0.2), 'metal_l', sides=6)
    m.ball(0.07, (0, 0, 4.02), 'gold', sub=1)
    m.box((0.03, 0.9, 0.55), (0, 0.48, 3.35), 'red', rot=(0, 0, -8))
    m.box((0.035, 0.3, 0.2), (0, 0.25, 3.5), 'cream', rot=(0, 0, -8))

@reg
def GatePosts(m):
    for x in (-1.8, 1.8):
        m.box((0.5, 0.5, 2.6), (x, 0, 0), 'wood_d')
        m.box((0.6, 0.6, 0.12), (x, 0, 2.6), 'wood_dd')
        m.cone(0.25, 0.3, (x, 0, 2.72), 'wood_d', sides=4, rot=(0, 0, 45))
        m.box((0.56, 0.56, 0.4), (x, 0, 0), 'stone_d')
    m.box((4.1, 0.3, 0.3), (0, 0, 2.45), 'wood', bevel=0.03)
    m.box((1.8, 0.06, 0.4), (0, -0.18, 2.05), 'plank'); m.box((1.5, 0.07, 0.08), (0, -0.2, 2.15), 'wood_dd')
    for x in (-1.2, 1.2): m.box((0.04, 0.04, 0.5), (x * 0.5, -0.18, 2.1), 'canvas_d')
    for x in (-1, 1): m.box((0.06, 0.06, 1.0), (x * 1.5, -0.18, 1.85), 'wood_d', rot=(0, x * 45, 0))

@reg
def Fence(m):
    for x in (-0.95, 0.95):
        m.box((0.16, 0.16, 1.1), (x, 0, 0), 'wood_d'); m.box((0.2, 0.2, 0.06), (x, 0, 1.1), 'wood_dd')
    for z in (0.25, 0.7): m.box((1.9, 0.06, 0.1), (0, -0.06, z), 'leather')
    for i in range(6):
        h = 0.85 + (i % 2) * 0.06; x = -0.7 + i * 0.28
        m.box((0.16, 0.04, h), (x, -0.11, 0), 'wood_l' if i % 2 else 'plank')
        m.box((0.113, 0.04, 0.113), (x, -0.11, h - 0.056), 'wood_l' if i % 2 else 'plank', rot=(0, 45, 0))

@reg
def Wall(m):
    for i in range(-2, 3):
        h = 1.6 + ((i + 5) % 3) * 0.12
        c = 'wood' if i % 2 == 0 else 'wood_d'
        m.cyl(0.21, h, (i * 0.45, 0, 0), c, sides=7)
        m.cone(0.21, 0.25, (i * 0.45, 0, h), 'beige', sides=7)
    for z in (0.5, 1.2): m.box((2.3, 0.08, 0.14), (0, -0.22, z), 'wood_dd')
    for i in range(-2, 3): m.box((0.08, 0.06, 0.2), (i * 0.45, -0.25, 1.17), 'hay')

@reg
def ElectricFence(m):
    for x in (-0.95, 0.95):
        m.box((0.14, 0.14, 1.35), (x, 0, 0), 'metal_d'); m.box((0.2, 0.2, 0.06), (x, 0, 1.35), 'iron')
        for z in (0.35, 0.7, 1.05): m.box((0.08, 0.08, 0.06), (x, -0.1, z), 'yellow')
    for z in (0.35, 0.7, 1.05): m.box((1.9, 0.02, 0.02), (0, -0.1, z), 'metal_l')
    m.box((0.3, 0.03, 0.2), (0, -0.11, 0.9), 'yellow'); m.box((0.06, 0.035, 0.12), (0, -0.12, 0.9), 'dark', rot=(0, 20, 0))

@reg
def SpikeTrap(m):
    m.box((1.3, 0.9, 0.12), (0, 0, 0), 'wood_d', bevel=0.02)
    for i in range(5):
        for j in range(3):
            x, y = -0.5 + i * 0.25, -0.28 + j * 0.28
            m.cone(0.06, 0.38, (x, y, 0.12), 'beige' if (i + j) % 2 else 'wood_l', sides=4, rot=(s := (i * 7 + j * 3) % 5 - 2, s, 0))
    for y in (-0.42, 0.42): m.box((1.3, 0.06, 0.06), (0, y, 0.12), 'wood_dd')

@reg
def Turret(m):
    for a in (45, 135, 225, 315):
        r = math.radians(a)
        m.box((0.08, 0.08, 0.75), (0.35 * math.cos(r), 0.35 * math.sin(r), 0), 'metal_d', rot=(0, 0, a))
    m.cyl(0.3, 0.3, (0, 0, 0.55), 'olive_d', sides=8)
    m.box((0.6, 0.7, 0.4), (0, 0, 0.82), 'olive', bevel=0.05)
    m.box((0.66, 0.08, 0.5), (0, -0.4, 0.78), 'metal', bevel=0.02)
    m.cyl(0.06, 0.9, (0, -0.35, 1.0), 'dark', rot=(90, 0, 0), sides=6)
    m.cyl(0.08, 0.15, (0, -1.2, 1.0), 'iron', rot=(90, 0, 0), sides=6)
    m.box((0.25, 0.35, 0.2), (0.38, 0.1, 0.85), 'olive_d'); m.box((0.15, 0.05, 0.08), (0, -0.44, 1.08), 'red_l')

@reg
def SolarPanel(m):
    m.box((0.12, 0.12, 0.8), (0, 0.15, 0), 'metal_d')
    m.box((0.5, 0.5, 0.08), (0, 0.15, 0), 'concrete_d')
    with m.at((0, 0, 0.92), (-30, 0, 0)):
        m.box((1.75, 1.05, 0.06), (0, 0, -0.03), 'metal_l')
        for i in range(3):
            for j in range(2): m.box((0.54, 0.47, 0.03), (-0.57 + i * 0.57, -0.25 + j * 0.5, 0.02), 'roof_b')
        m.box((0.08, 0.9, 0.08), (0, 0, -0.1), 'metal_d')

@reg
def Generator(m):
    for y in (-0.25, 0.25): m.box((1.1, 0.08, 0.08), (0, y, 0), 'iron')
    m.box((0.9, 0.55, 0.6), (0, 0, 0.08), 'red', bevel=0.05)
    m.box((0.92, 0.57, 0.12), (0, 0, 0.68), 'red_d', bevel=0.03)
    m.cyl(0.22, 0.6, (-0.2, 0, 0.3), 'dark', rot=(0, 90, 0), sides=10)
    for i in range(4): m.box((0.03, 0.02, 0.35), (0.1 + i * 0.07, -0.29, 0.22), 'dark')
    m.box((0.2, 0.06, 0.15), (-0.22, -0.29, 0.45), 'metal_l'); m.cyl(0.04, 0.3, (0.35, 0.15, 0.8), 'metal_d', sides=6)
    m.box((0.08, 0.6, 0.08), (0.48, 0, 0.62), 'iron'); m.box((0.08, 0.6, 0.08), (-0.48, 0, 0.62), 'iron')
    m.box((0.25, 0.02, 0.12), (0.25, -0.285, 0.55), 'yellow')

@reg
def SatDish(m):
    m.box((1.6, 1.6, 0.4), (0, 0, 0), 'concrete', bevel=0.05)
    m.cyl(0.25, 2.6, (0, 0, 0.4), 'metal_l', sides=8)
    m.box((0.6, 0.6, 0.6), (0, 0, 2.9), 'metal', bevel=0.05)
    m.cyl(2.1, 0.8, (0, -0.6, 3.6), 'white', rot=(-60, 0, 0), sides=12, r2=0.5)
    m.cyl(0.08, 1.6, (0, -0.9, 3.9), 'metal_d', rot=(-60, 0, 0), sides=6)
    m.ball(0.16, (0, -2.1, 4.6), 'metal_d')
    m.box((0.6, 0.6, 0.4), (0.6, 0.6, 0.4), 'snow', bevel=0.1)

@reg
def Well(m):
    for i in range(8):
        a = i * math.pi / 4
        m.box((0.48, 0.34, 0.75), (0.62 * math.cos(a), 0.62 * math.sin(a), 0), 'stone' if i % 2 else 'stone_l', rot=(0, 0, math.degrees(a) + 90), bevel=0.03)
    m.cyl(0.45, 0.6, (0, 0, 0.1), 'water', sides=8)
    for x in (-0.85, 0.85): m.box((0.12, 0.12, 1.7), (x, 0, 0.5), 'wood_d')
    m.cyl(0.08, 1.9, (-0.95, 0, 1.6), 'wood', rot=(0, 90, 0), sides=6)
    m.roof(2.0, 1.3, 0.55, (0, 0, 2.15), 'roof_r', over=0.08)
    m.cyl(0.04, 0.5, (0, 0, 1.15), 'canvas_d', sides=4); m.cyl(0.13, 0.2, (0, 0, 0.95), 'wood', sides=8)
    m.box((0.06, 0.2, 0.04), (0.95, 0, 1.6), 'wood_d'); m.box((0.04, 0.04, 0.25), (1.0, 0, 1.45), 'wood_d')

@reg
def Doghouse(m):
    m.box((1.0, 1.3, 0.12), (0, 0, 0), 'wood_d')
    m.box((0.95, 1.25, 0.7), (0, 0, 0.1), 'red_d', bevel=0.02)
    for i in range(4): m.box((0.97, 1.27, 0.03), (0, 0, 0.18 + i * 0.17), 'brick_d')
    m.roof(1.0, 1.25, 0.45, (0, 0, 0.8), 'roof_b', rot=(0, 0, 0), over=0.1)
    m.box((0.4, 0.04, 0.48), (0, -0.63, 0.12), 'black')
    m.box((0.36, 0.03, 0.1), (0, -0.64, 0.68), 'wood_l')
    m.cyl(0.16, 0.08, (0.35, -0.85, 0), 'metal', sides=8); m.ball(0.06, (0.32, -0.85, 0.08), 'wood_l', scale=(1.6, 0.6, 0.6))

@reg
def DogBed(m):
    m.cyl(0.55, 0.3, (0, 0, 0), 'wood_l', sides=10)
    for i in range(10):
        a = math.radians(i * 36)
        m.box((0.05, 0.36, 0.3), (0.55 * math.cos(a), 0.55 * math.sin(a), 0.0), 'wood' if i % 2 else 'wood_d', rot=(0, 0, i * 36))
    m.cyl(0.46, 0.08, (0, 0, 0.26), 'cloth_r', sides=10)
    m.cyl(0.3, 0.04, (0, 0, 0.34), 'cloth', sides=10)
    m.box((0.3, 0.07, 0.06), (0.12, 0.08, 0.34), 'cream', rot=(0, 0, 30))

@reg
def Scarecrow(m):
    m.box((0.08, 0.08, 1.75), (0, 0, 0), 'wood_d')
    m.box((1.3, 0.07, 0.07), (0, 0, 1.25), 'wood_d')
    m.box((0.5, 0.3, 0.6), (0, 0, 0.85), 'cloth_r', bevel=0.04, taper=(1.1, 1.0))
    for x in (-1, 1): m.box((0.35, 0.18, 0.18), (x * 0.4, 0, 1.17), 'cloth_r', bevel=0.03)
    for x in (-1, 1): m.box((0.1, 0.06, 0.25), (x * 0.62, -0.02, 1.05), 'hay')
    m.box((0.3, 0.06, 0.2), (0, -0.0, 0.7), 'hay')
    m.ball(0.17, (0, 0, 1.6), 'canvas', scale=(1, 0.9, 1))
    m.cyl(0.33, 0.04, (0, 0, 1.73), 'hay', sides=10); m.cyl(0.17, 0.2, (0, 0, 1.75), 'hay', sides=10, r2=0.12)
    m.box((0.1, 0.02, 0.03), (0, -0.16, 1.55), 'dark'); m.box((0.04, 0.02, 0.04), (-0.06, -0.16, 1.64), 'dark'); m.box((0.04, 0.02, 0.04), (0.06, -0.16, 1.64), 'dark')
    m.box((0.36, 0.33, 0.05), (0.06, 0, 0.55), 'blue_d')

@reg
def TargetBoard(m):
    for x in (-0.35, 0.35): m.box((0.08, 0.08, 1.4), (x, 0.25, 0), 'wood_d', rot=(-15, 0, 0))
    m.box((0.08, 0.08, 1.2), (0, 0.5, 0), 'wood_d', rot=(25, 0, 0))
    for r, c in ((0.55, 'hay'), (0.46, 'white'), (0.36, 'red'), (0.26, 'white'), (0.16, 'red'), (0.07, 'yellow')):
        m.cyl(r, 0.1 + (0.55 - r) * 0.06, (0, 0.1, 0.95), c, rot=(90 - 15, 0, 0), sides=12)
    m.cyl(0.015, 0.4, (0.12, -0.2, 1.05), 'wood_dd', rot=(70, 0, 15), sides=4)

@reg
def Planter(m):
    m.box((1.35, 1.2, 0.45), (0, 0, 0), 'wood', bevel=0.02)
    for z in (0.15, 0.3): m.box((1.37, 1.22, 0.02), (0, 0, z), 'wood_d')
    m.box((1.25, 1.1, 0.05), (0, 0, 0.42), 'dirt_d')
    for i in range(3):
        for j in range(2):
            m.ball(0.14, (-0.4 + i * 0.4, -0.25 + j * 0.5, 0.55), 'leaf' if (i + j) % 2 else 'leaf_l', scale=(1, 1, 0.8), jitter=0.2)

@reg
def VeggieGarden(m):
    m.box((1.15, 1.55, 0.3), (0, 0, 0), 'wood_d', bevel=0.02)
    m.box((1.05, 1.45, 0.05), (0, 0, 0.27), 'dirt')
    for i in range(4):
        for j in range(3):
            x, y = -0.32 + j * 0.32, -0.55 + i * 0.36
            if i % 2: m.cone(0.05, 0.12, (x, y, 0.32), 'orange', rot=(180, 0, 0), sides=5); m.parts.pop(); m.ball(0.06, (x, y, 0.33), 'orange', scale=(1, 1, 0.8))
            for k in range(3): m.box((0.04, 0.04, 0.22), (x, y, 0.32), 'leaf_l' if k % 2 else 'leaf', rot=(25, 0, k * 120))

@reg
def WoodPile(m):
    for row, n in ((0, 4), (1, 3), (2, 2)):
        for i in range(n):
            x = (i - (n - 1) / 2) * 0.27
            m.cyl(0.13, 1.0, (x, -0.5, 0.13 + row * 0.235), 'bark', rot=(-90, 0, 0), sides=7)
            m.cyl(0.1, 0.02, (x, -0.51, 0.13 + row * 0.235), 'wood_l', rot=(90, 0, 0), sides=7)
    for x in (-0.6, 0.6): m.box((0.06, 0.06, 0.7), (x, 0, 0), 'wood_d')

@reg
def Snowman(m):
    m.ball(0.5, (0, 0, 0.42), 'snow', scale=(1, 1, 0.9), sub=2)
    m.ball(0.36, (0, 0, 0.98), 'snow', sub=2)
    m.ball(0.25, (0, 0, 1.38), 'snow', sub=2)
    m.cone(0.05, 0.25, (0, -0.2, 1.38), 'orange', rot=(90, 0, 0), sides=5)
    for x in (-0.08, 0.08): m.ball(0.035, (x, -0.21, 1.46), 'black', sub=1)
    for z in (0.92, 1.06): m.ball(0.035, (0, -0.35, z), 'black', sub=1)
    m.cyl(0.36, 0.1, (0, 0, 1.18), 'red', sides=10)
    m.box((0.1, 0.05, 0.35), (0.15, -0.3, 0.92), 'red')
    for x in (-1, 1): m.box((0.5, 0.04, 0.04), (x * 0.52, 0, 1.08), 'wood_d', rot=(0, x * -25, 0))
    m.cyl(0.2, 0.05, (0, 0, 1.56), 'dark', sides=8); m.cyl(0.13, 0.22, (0, 0, 1.6), 'dark', sides=8)

@reg
def GunsmithStall(m):
    W, D = 2.8, 2.2
    m.box((W, D, 0.1), (0, 0, 0), 'wood_d')
    for x in (-W / 2 + 0.1, W / 2 - 0.1):
        for y in (-D / 2 + 0.1, D / 2 - 0.1): m.box((0.14, 0.14, 2.2 if y < 0 else 2.0), (x, y, 0.1), 'wood_d')
    # counter at the front
    m.box((W - 0.2, 0.6, 0.95), (0, -D / 2 + 0.4, 0.1), 'wood', bevel=0.02)
    for i in range(6): m.box((0.42, 0.02, 0.85), (-1.05 + i * 0.42, -D / 2 + 0.095, 0.15), 'plank' if i % 2 else 'wood_l')
    m.box((W - 0.1, 0.7, 0.07), (0, -D / 2 + 0.4, 1.05), 'wood_dd')
    # back wall with weapons
    m.box((W - 0.2, 0.08, 1.8), (0, D / 2 - 0.1, 0.1), 'plank')
    for i, c in enumerate(('dark', 'iron', 'wood_d')):
        m.box((0.1, 0.04, 0.8), (-0.8 + i * 0.6, D / 2 - 0.16, 0.9), c, rot=(0, 20, 0))
    m.box((0.8, 0.04, 0.12), (0.2, D / 2 - 0.16, 1.5), 'dark'); m.box((0.1, 0.04, 0.2), (-0.1, D / 2 - 0.16, 1.4), 'wood_d')
    # striped awning, sloping to the front
    for i in range(7):
        x = -W / 2 - 0.1 + (i + 0.5) * (W + 0.2) / 7
        m.box(((W + 0.2) / 7 + 0.005, D + 0.4, 0.06), (x, -0.1, 2.12), 'cloth_r' if i % 2 == 0 else 'cream', rot=(-11, 0, 0))
        m.box(((W + 0.2) / 7 + 0.005, 0.05, 0.3), (x, -D / 2 - 0.3, 1.88), 'cloth_r' if i % 2 == 0 else 'cream')
    # goods on the counter
    m.box((0.5, 0.3, 0.25), (-0.7, -D / 2 + 0.4, 1.12), 'olive', bevel=0.02)
    m.box((0.6, 0.12, 0.1), (0.2, -D / 2 + 0.35, 1.12), 'dark'); m.box((0.15, 0.12, 0.18), (0.4, -D / 2 + 0.35, 1.12), 'wood_d')
    m.cyl(0.05, 0.15, (0.8, -D / 2 + 0.45, 1.12), 'gold', sides=6); m.cyl(0.05, 0.15, (0.9, -D / 2 + 0.38, 1.12), 'gold', sides=6)
    m.box((0.9, 0.04, 0.3), (0, -D / 2 - 0.34, 1.6), 'wood_l'); m.box((0.25, 0.045, 0.12), (0, -D / 2 - 0.36, 1.68), 'dark')
