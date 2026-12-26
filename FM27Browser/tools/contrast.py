# Which texts are hard to read? contrast.py <limit> <picture.png> [more.png ...]; next to every picture lies <name>.txt, the answer of the debug command "letters".
# Compares the colour of a text with the ground behind it (the median of its place), grouped by colour and kind of element.
import sys, re, numpy as np
from PIL import Image
sys.stdout.reconfigure(encoding='utf-8'); limit = float(sys.argv[1]); groups = {}
def linear(v): return np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4)
def lum(v): return linear(v) @ np.array([0.2126, 0.7152, 0.0722])
for f in sys.argv[2:]:
    im = np.asarray(Image.open(f).convert('RGB')).astype(float) / 255; H, W, _ = im.shape; name = re.split(r'[\\/]', f)[-1][:-4]
    for line in open(f[:-4] + '.txt', encoding='utf-8-sig'):
        p = line.rstrip('\n').split('\t')
        if len(p) < 8: continue
        x, y, w, h = (float(v) for v in p[:4]); a, b, c, d = int(x * W), int(y * H), int((x + w) * W), int((y + h) * H)
        if a < 0 or b < 0 or c > W or d > H * 0.925 or c - a < 4 or d - b < 6: continue
        q = im[b:d, a:c].reshape(-1, 3); bg = np.median(q, axis=0); m = re.search(r'<color="?#([0-9A-Fa-f]{6})', p[7]); col = (m.group(1) + p[4][6:]) if m else p[4]
        t = np.array([int(col[i:i + 2], 16) / 255 for i in (0, 2, 4)]); al = int(col[6:8], 16) / 255; t = t * al + bg * (1 - al); lt, lb = lum(t), lum(bg); r = (max(lt, lb) + .05) / (min(lt, lb) + .05)
        if r >= limit: continue
        ls = lum(q); k = max(2, q.shape[0] // 80); s = np.sort(ls); seen = max((s[-k] + .05) / (lb + .05), (lb + .05) / (s[k] + .05))
        g = groups.setdefault((col, p[6].split('/')[-2] if '/' in p[6] else '', p[5]), []); g.append((r, seen, name, re.sub('<[^>]*>', '', p[7])[:24], a, b, '#%02x%02x%02x' % tuple(int(v * 255) for v in bg), p[6]))
for k, g in sorted(groups.items(), key=lambda z: -len(z[1])):
    g.sort(); r = g[0]; print(f"{len(g):3} x {k[0]} on {r[6]} contrast {r[0]:.2f} (seen {r[1]:.2f}) {r[2]} @{r[4]},{r[5]} [{r[3]}] {r[7][-80:]}{k[2]}")
