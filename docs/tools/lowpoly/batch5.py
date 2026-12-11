# held tools and weapons: stood upright, handle at the bottom (z=0), heads along x
from regi import reg
import math

def handle(m, L, col='wood', r=0.025, grip=None, glen=0.2):
    m.cyl(r, L, (0, 0, 0), col, sides=6)
    if grip: m.cyl(r * 1.25, glen, (0, 0, 0.02), grip, sides=6)
    m.cyl(r * 1.4, 0.03, (0, 0, 0), 'wood_d' if col != 'wood_d' else 'dark', sides=6)

@reg
def StoneAxe(m):
    handle(m, 0.8, 'wood', 0.028)
    m.box((0.06, 0.06, 0.16), (0, 0, 0.58), 'canvas_d')
    m.poly([(0.0, -0.07), (0.26, -0.11), (0.3, 0.0), (0.26, 0.11), (0.0, 0.07), (-0.08, 0.0)], 0.07, (0, 0.035, 0.68), 'stone', rot=(90, 0, 0))

@reg
def IronAxe(m):
    handle(m, 0.8, 'wood', 0.026, 'leather')
    m.box((0.08, 0.06, 0.12), (0.0, 0, 0.66), 'iron')
    m.poly([(0.02, -0.05), (0.18, -0.11), (0.24, 0.0), (0.18, 0.13), (0.02, 0.06)], 0.035, (0, 0.0175, 0.66), 'metal', rot=(90, 0, 0))
    m.poly([(0.17, -0.1), (0.21, -0.09), (0.25, 0.0), (0.21, 0.12), (0.17, 0.12)], 0.037, (0, 0.0185, 0.66), 'metal_l', rot=(90, 0, 0))

@reg
def ScrapAxe(m):
    handle(m, 0.78, 'metal_d', 0.026, 'red_d', 0.25)
    m.poly([(0.0, -0.08), (0.26, -0.13), (0.3, 0.02), (0.22, 0.12), (0.0, 0.08)], 0.04, (0, 0.02, 0.62), 'rust', rot=(90, 0, 0))
    for z in (0.62, 0.72): m.box((0.08, 0.05, 0.03), (0, 0, z), 'dark')

@reg
def FighterAxe(m):
    handle(m, 0.94, 'wood_d', 0.028, 'leather', 0.25)
    for s in (-1, 1):
        m.poly([(0.03, -0.1), (0.22, -0.16), (0.27, 0.02), (0.2, 0.15), (0.03, 0.08)], 0.035, (0, 0.0175, 0.7), 'metal_l', rot=(90, 0, 0 if s > 0 else 180))
    m.cone(0.03, 0.08, (0, 0, 0.94), 'metal_d', sides=5)

@reg
def StonePickaxe(m):
    handle(m, 0.8, 'wood', 0.026)
    m.box((0.06, 0.06, 0.12), (0, 0, 0.66), 'canvas_d')
    m.beam((-0.3, 0, 0.66), (0.0, 0, 0.74), 0.07, 'stone'); m.beam((0.0, 0, 0.74), (0.3, 0, 0.66), 0.07, 'stone')

@reg
def IronPickaxe(m):
    handle(m, 0.82, 'wood', 0.026, 'leather')
    m.box((0.08, 0.07, 0.09), (0, 0, 0.7), 'iron')
    m.beam((-0.36, 0, 0.64), (0.0, 0, 0.75), 0.05, 'metal'); m.beam((0.0, 0, 0.75), (0.36, 0, 0.64), 0.05, 'metal')
    m.cone(0.03, 0.06, (0.36, 0, 0.64), 'metal_l', rot=(0, 107, 0), sides=4); m.cone(0.03, 0.06, (-0.36, 0, 0.64), 'metal_l', rot=(0, -107, 0), sides=4)

@reg
def ScrapPickaxe(m):
    handle(m, 0.82, 'metal_d', 0.026, 'blue_d', 0.25)
    m.box((0.1, 0.08, 0.1), (0, 0, 0.7), 'rust')
    m.beam((-0.32, 0, 0.66), (0.0, 0, 0.76), 0.06, 'rust_d'); m.beam((0.0, 0, 0.76), (0.32, 0, 0.68), 0.06, 'rust')

@reg
def BaseballBat(m):
    m.cyl(0.022, 0.25, (0, 0, 0), 'wood_d', sides=6)
    m.cyl(0.025, 0.7, (0, 0, 0.22), 'wood_l', sides=8, r2=0.045)
    m.cyl(0.045, 0.04, (0, 0, 0.92), 'wood_l', sides=8, r2=0.03)
    m.cyl(0.03, 0.02, (0, 0, 0), 'wood_d', sides=6)

@reg
def MetalBat(m):
    m.cyl(0.024, 0.28, (0, 0, 0), 'black', sides=6)
    m.cyl(0.026, 0.85, (0, 0, 0.26), 'metal_l', sides=8, r2=0.05)
    m.cyl(0.05, 0.03, (0, 0, 1.11), 'metal', sides=8)
    m.box((0.002, 0.05, 0.2), (0.04, 0, 0.7), 'blue') if False else None

@reg
def NailBat(m):
    BaseballBat(m)
    for i in range(10):
        a = i * 2.2; z = 0.6 + (i % 5) * 0.06
        m.beam((0.03 * math.cos(a), 0.03 * math.sin(a), z), (0.12 * math.cos(a), 0.12 * math.sin(a), z + 0.02), 0.012, 'metal_l')
    m.box((0.1, 0.1, 0.04), (0, 0, 0.5), 'canvas_d')

@reg
def Machete(m):
    handle(m, 0.18, 'dark', 0.022)
    m.box((0.08, 0.03, 0.025), (0, 0, 0.18), 'metal_d')
    m.poly([(-0.025, 0), (0.035, 0), (0.06, 0.55), (0.02, 0.68), (-0.025, 0.6)], 0.012, (0, 0.006, 0.2), 'metal_l', rot=(90, 0, 0))

@reg
def Sword(m):
    handle(m, 0.2, 'leather', 0.022)
    m.ball(0.035, (0, 0, 0.0), 'gold', sub=1)
    m.box((0.28, 0.05, 0.04), (0, 0, 0.2), 'gold', bevel=0.01)
    m.poly([(-0.035, 0), (0.035, 0), (0.035, 0.95), (0, 1.1), (-0.035, 0.95)], 0.014, (0, 0.007, 0.24), 'metal_l', rot=(90, 0, 0))
    m.box((0.012, 0.018, 0.85), (0, 0, 0.26), 'metal')

@reg
def CrystalSword(m):
    handle(m, 0.2, 'purple', 0.022)
    m.box((0.3, 0.05, 0.05), (0, 0, 0.2), 'metal_d', bevel=0.01)
    m.ball(0.04, (0, -0.02, 0.22), 'crystal_l', sub=1)
    m.poly([(-0.05, 0), (0.05, 0), (0.06, 0.6), (0.03, 0.9), (0, 1.08), (-0.04, 0.85), (-0.06, 0.55)], 0.03, (0, 0.015, 0.25), 'crystal', rot=(90, 0, 0))
    m.poly([(-0.02, 0.05), (0.02, 0.05), (0.02, 0.8), (0, 0.95), (-0.02, 0.8)], 0.035, (0, 0.0175, 0.25), 'crystal_l', rot=(90, 0, 0))

@reg
def Dagger(m):
    handle(m, 0.14, 'leather', 0.02)
    m.box((0.12, 0.04, 0.03), (0, 0, 0.14), 'metal_d')
    m.poly([(-0.03, 0), (0.03, 0), (0.02, 0.32), (0, 0.42), (-0.02, 0.32)], 0.012, (0, 0.006, 0.17), 'metal_l', rot=(90, 0, 0))

@reg
def WarSpear(m):
    m.cyl(0.025, 1.9, (0, 0, 0), 'wood', sides=6)
    m.box((0.07, 0.07, 0.15), (0, 0, 1.86), 'leather')
    m.poly([(-0.06, 0), (0.06, 0), (0.03, 0.22), (0, 0.36), (-0.03, 0.22)], 0.02, (0, 0.01, 1.92), 'metal_l', rot=(90, 0, 0))
    m.box((0.03, 0.02, 0.18), (0.06, 0, 1.75), 'red', rot=(0, -20, 0)); m.box((0.03, 0.02, 0.15), (-0.05, 0, 1.76), 'red', rot=(0, 20, 0))
    m.cone(0.03, 0.05, (0, 0, 0), 'metal_d', rot=(180, 0, 0), sides=5)

def bow(m, L, bulge, col, col2, string='cloth', recurve=False):
    n = 6
    pts = []
    for i in range(n + 1):
        t = i / n
        z = t * L
        x = bulge * math.sin(math.pi * t) - (0.03 if recurve and (i in (0, n)) else 0)
        pts.append((x, 0, z))
    for i in range(n): m.beam(pts[i], pts[i + 1], 0.035 if i in (2, 3) else 0.028, col if i in (2, 3) else col2)
    m.box((0.05, 0.045, 0.14), (bulge, 0, L / 2 - 0.07), 'leather')
    m.beam(pts[0], pts[-1], 0.006, string)

@reg
def WoodenBow(m): bow(m, 1.2, 0.2, 'wood', 'wood_l')
@reg
def HuntingBow(m): bow(m, 1.15, 0.18, 'wood_d', 'wood', recurve=True)
@reg
def Longbow(m): bow(m, 1.5, 0.22, 'wood', 'wood_d')

@reg
def CompoundBow(m):
    bow(m, 1.35, 0.22, 'dark', 'metal_d', 'metal_l')
    for z in (0.0, 1.35): m.cyl(0.05, 0.02, (0.0, -0.01, z), 'metal_l', rot=(90, 0, 0), sides=8)
    m.box((0.04, 0.03, 0.2), (0.17, 0, 0.6), 'olive')

@reg
def Pistol(m):
    # muzzle up, grip at the bottom angled back (-y)
    m.box((0.035, 0.06, 0.3), (0, 0.04, 0.05), 'dark', bevel=0.005)
    m.box((0.032, 0.05, 0.28), (0, 0.04, 0.06), 'metal_d')
    m.cyl(0.008, 0.02, (0, 0.04, 0.35), 'black', sides=5)
    with m.at((0, 0.0, 0.1), (-20, 0, 0)):
        m.box((0.034, 0.13, 0.06), (0, -0.05, 0), 'wood_d', bevel=0.005)
    m.box((0.01, 0.05, 0.05), (0, -0.01, 0.18), 'dark')
