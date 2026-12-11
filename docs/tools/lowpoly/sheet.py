import sys, os
from PIL import Image, ImageDraw
keys = sys.argv[2:]; out = sys.argv[1]
S = 256; cols = 8; rows = (len(keys) + cols - 1) // cols
im = Image.new('RGB', (cols * S, rows * (S + 14)), 'white'); d = ImageDraw.Draw(im)
for i, k in enumerate(keys):
    p = os.path.join(os.environ.get('LP_PREV', '/tmp/lowpoly/prev'), k + '.png')
    if not os.path.exists(p): continue
    x, y = (i % cols) * S, (i // cols) * (S + 14)
    im.paste(Image.open(p).convert('RGB'), (x, y)); d.text((x + 4, y + S), k, fill='black')
im.save(out)
