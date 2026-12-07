"""Cut Veniamin's Gemini icon sheets into one transparent 128 px PNG per item (Assets/Resources/Icons/<key>.png)."""
import sys, os
from collections import deque
from PIL import Image, ImageFilter

UP = '/mnt/user-data/uploads/'
OUT = sys.argv[1] if len(sys.argv) > 1 else 'out'
os.makedirs(OUT, exist_ok=True)

SHEETS = [
    ('3ded8a7c', 4, 4, ['res_Wood', 'res_Stone', 'res_Scrap', 'res_Fiber', 'res_Crystal', 'res_Iron', 'res_Copper', 'res_Coal',
                        'res_Gold', 'IronBar', 'CopperWire', 'GoldIngot', 'Cloth', 'Hide', 'Leather', 'SpareParts']),
    ('c0f22dee', 4, 3, ['StoneAxe', 'StonePickaxe', 'MetalAxe', 'MetalPickaxe', 'IronAxe', 'IronPickaxe', 'FishingRod', 'MinersLamp',
                        'CrystalLantern', 'HuntingKnife', 'Backpack', 'BigBackpack']),
    ('3015a091', 4, 4, ['bat_0', 'bat_1', 'bat_2', 'bat_3', 'bat_4', 'bat_5', 'bat_6', 'bat_7',
                        'CrystalBlade', 'bat_8', 'bow_0', 'bow_1', 'bow_2', 'bow_3', 'Pistol', 'CrystalRifle']),
    ('cd14cfd2', 4, 4, ['Berries', 'CannedFood', 'RawMeat', 'CookedMeat', 'Stew', 'MeatSkewer', 'BerryJuice', 'BerryPie',
                        'Fish', 'BigFish', 'GrilledFish', 'FishStew', 'VeggieSoup', 'PumpkinPie', 'HerbalTea', 'Carrot']),
    ('a939449f', 3, 3, ['Potato', 'Corn', 'Pumpkin', 'Cotton', 'Flax', 'Herb', 'Bandage', 'Medkit', 'Tonic']),
    ('022714ae', 4, 3, ['Arrow', 'FireArrow', 'PoisonArrow', 'Bullet', 'CrystalBullet', 'CrystalCell', 'Scope', 'Grip',
                        'CrystalEdge', 'KeycardRed', 'KeycardGreen', 'KeycardBlue']),
    ('1e63a2f1', 4, 4, ['Nails', 'SteelPipe', 'AxeHead', 'SwordBlade', 'Sinew', 'YewStave', 'PulleySet', 'SawBlade',
                        'SteelRod', 'CrystalCore', 'HelperRobot', 'HaulerBot', 'GuardBot', 'coins', 'DiaryPage', 'SupplyCrate']),
    ('66996bfc', 4, 3, ['WoolCap', 'PaddedJacket', 'WrappedBoots', 'LeatherCap', 'LeatherVest', 'LeatherBoots',
                        'IronHelmet', 'IronChestplate', 'IronBoots', 'CrystalCirclet', 'CrystalArmor', 'CrystalGreaves']),
    ('70d1ac3f', 7, 2, ['r_walkman', 'r_robot', 'r_photo', 'r_globe', 'r_duck', 'r_vinyl', 'r_cart',
                        'r_watch', 'r_teddy', 'r_lava', 'r_camera', 'r_gnome', 'r_earth', 'r_phone']),
    ('3c24ea29', 5, 4, ['decor_%d' % i for i in range(19)] + ['Workbench']),
]

SIZE, PAD = 128, 6


def whiteness(p):
    return min(p[0], p[1], p[2])


def cut(cell):
    """flood-fill the white background from the border, fade the edge, crop to the item"""
    im = cell.convert('RGB')
    w, h = im.size
    px = im.load()
    bg = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    while q:
        x, y = q.popleft()
        i = y * w + x
        if bg[i] or whiteness(px[x, y]) < 232:
            continue
        bg[i] = 1
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))
    a = Image.new('L', (w, h), 255)
    ap = a.load()
    for y in range(h):
        for x in range(w):
            if bg[y * w + x]:
                ap[x, y] = 0
            else:
                # soft halo (glows, anti-aliased edges): the closer to white, the more see-through
                m = whiteness(px[x, y])
                if m > 200:
                    ap[x, y] = max(0, min(255, int((255 - m) * 255 / 55)))
    a = a.filter(ImageFilter.GaussianBlur(0.6))
    rgba = im.convert('RGBA'); rgba.putalpha(a)
    # crop to what's left, ignoring stray specks
    box = a.point(lambda v: 255 if v > 40 else 0).getbbox()
    if box is None:
        return None
    rgba = rgba.crop(box)
    s = max(rgba.size) + 2 * PAD * max(rgba.size) // SIZE
    sq = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    sq.paste(rgba, ((s - rgba.size[0]) // 2, (s - rgba.size[1]) // 2))
    return sq.resize((SIZE, SIZE), Image.LANCZOS)


n = 0
for sid, cols, rows, keys in SHEETS:
    sheet = Image.open(UP + sid + '-image.jpg')
    W, H = sheet.size
    for k, key in enumerate(keys):
        c, r = k % cols, k // cols
        cell = sheet.crop((int(c * W / cols), int(r * H / rows), int((c + 1) * W / cols), int((r + 1) * H / rows)))
        cell.thumbnail((400, 400))
        ic = cut(cell)
        if ic is None:
            print('EMPTY', sid, key); continue
        ic.save(os.path.join(OUT, key + '.png'), optimize=True)
        n += 1
print(n, 'icons')
