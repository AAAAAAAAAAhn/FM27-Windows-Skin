"""Makes the resource skin: a folder the game reads by itself (Documents\\Sports Interactive\\Football Manager 27\\skins), no plugin needed.

    python FM27Resource/build.py            -> FM27Resource/out/FM Windows Blue, Light and Dark (or only those named)
    python FM27Resource/build.py colours    first reads the game's own colours and its white pictures again from tools/out/sheets.txt and signs.txt
                                            (debug commands "sheets" and "signs" with every skin off), after an update of the game

The looks come from the same source as the plugin, FM27Theme/art/skin.css. Left out: rules for things only the plugin draws
(classes fmw-...) and the fonts. With the word "font" they come along and look as with the plugin, but then the GAME CRASHES when the
player goes straight from one skin with fonts to another (Blue to Dark, or to a skin of somebody else); by way of "no skin" it works.
Light needs FM27Native/install.py install as well: the game writes the names of players and clubs with a white of its own, which a skin folder cannot
change; that turns it off in the game's text style, and the names take the colour of the letters around them.
"""
import json, os, re, shutil, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
ART = os.path.join(ROOT, 'FM27Theme', 'art'); LIST = os.path.join(HERE, 'game-colours.txt'); SIGNS = os.path.join(HERE, 'game-signs.txt'); OUT = os.path.join(HERE, 'out')
SCOPE = '#MainUIDocument-container '
ACCENT = (0x1E, 0x8B, 0xFF)
THEMES = {'Blue': '블루', 'Light': '라이트', 'Dark': '다크'}; THEME = 'Blue'
BRIGHT = ('--continue-button-default-border', '--continue-button-default-background-secondary')


def lerp(a, b, t): return tuple(round(x + (y - x) * t) for x, y in zip(a, b))
def rgb(v): return (v >> 16 & 255, v >> 8 & 255, v & 255)


def colour_map():
    """The same table as Map() in FM27Theme/src/Theme.cs."""
    a = ACCENT; black = (0, 0, 0); white = (255, 255, 255)
    deep, light, pale = lerp(a, black, .24), lerp(a, white, .30), lerp(a, white, .68); m = {}
    for k in (0xA300DB, 0x6E0FD7, 0x8B3FDF, 0x882DF0, 0x641EAA, 0x570DA8, 0xA40FC7, 0x126658): m[k] = deep
    for k in (0xC20FFF, 0xC7005A, 0xFA0070, 0xE50F51, 0x8959C5, 0x7871F7, 0x188B78): m[k] = a
    for k in (0xDA71FE, 0xAF78FF, 0xC299FF, 0xEB85FF, 0xD493F5, 0xF23670, 0x1DA68F): m[k] = light
    m[0xF2CCFF] = pale; m[0x6F5282] = lerp(deep, rgb(0x3A4454), .55)
    for k, v in {0xE6E6FA: 0xE6EDF7, 0xD2C8F5: 0xC9D6E8, 0x321450: 0x14366F, 0x190A28: 0x0C2350, 0x0F1025: 0x0A1D45, 0x15122C: 0x102A5C,
                 0x0A0F1E: 0x0A1A3C, 0x232735: 0x1D3F7A, 0x16181D: 0x0E2350, 0x0D0E11: 0x081735, 0x1C202F: 0x15336A, 0x0E1219: 0x0A1A3C,
                 0x1E2129: 0x11295A, 0x2E3138: 0x1B3D78, 0x252931: 0x17356C, 0x0C433A: 0x11295A, 0x072722: 0x0C2350, 0x051A16: 0x0A1A3C,
                 0x0E4740: 0x17356C, 0x32755D: 0x3D6199}.items(): m[k] = rgb(v)
    return m


# ---- The same sums as in FM27Theme/src/Theme.cs. Colours are (r, g, b, a), 0 to 1.
def hsl(c):
    r, g, b = c[:3]; a, z = max(r, g, b), min(r, g, b); d = a - z; l = (a + z) / 2
    if d < .0001: return 0, 0, l
    h = 60 * ((g - b) / d + 6 if a == r else (b - r) / d + 2 if a == g else (r - g) / d + 4); return h % 360, d / (1 - abs(2 * l - 1)), l
def from_hsl(h, s, l, a=1.):
    k = (1 - abs(2 * l - 1)) * s; x = k * (1 - abs(h / 60 % 2 - 1)); m = l - k / 2
    v = ((k, x, 0), (x, k, 0), (0, k, x), (0, x, k), (x, 0, k), (k, 0, x))[int(h / 60) % 6]; return tuple(q + m for q in v) + (a,)
def bright(c): r, g, b = (q / 12.92 if q <= .04045 else ((q + .055) / 1.055) ** 2.4 for q in c[:3]); return .2126 * r + .7152 * g + .0722 * b

def ash(c):
    h, s, l = hsl(c)
    if c[3] < .35 or h < 185 or h > 285 or s < .08 or s > .55 and .40 < l < .80: return c
    return from_hsl(220, min(s, .12), l, c[3]) if l > .55 else from_hsl(220, .09, .03 + l * .52, c[3])
def flip(c):
    a = c[3]; h, s, l = hsl(c)
    if a <= 0: return c
    if a < .3 and l > .9: return .16, .42, .76, a
    blue = 195 <= h <= 265; plain = s < .25 or blue and (l > .72 or l < .32) or l > .97 or l < .03
    if l > .62: return c if blue and s > .6 and l < .72 else from_hsl(215, .46, .16 + (1 - l) * .72, a) if plain else from_hsl(h, min(s, .85), .27 if 40 < h < 185 else .40, a)
    if l < .30 or s < .25 and l < .48: return from_hsl(211, .50, .945 - l * .28, a) if plain else from_hsl(h, min(s, .5), .83, a)
    if not plain and 38 < h < 185 and l > .40: return from_hsl(h, min(s, .85), .30, a)
    if not plain and 15 <= h <= 38 and l > .45: return from_hsl(h, s, .40, a)
    return c
def letter(c):
    if c[3] <= 0: return c
    a = max(c[3], .66); c = flip(c[:3] + (1.,)); h, s, l = hsl(c)
    for _ in range(40):
        if bright(c) < .125: break
        l *= .96; c = from_hsl(h, s, l)
    return c[:3] + (a,)
def edge(c):
    h, s, l = hsl(c); return c if c[3] <= 0 else from_hsl(212, .62, .62, min(1, c[3] * .9)) if 195 <= h <= 265 or l > .9 else flip(c)

def one(hexa): return tuple(int(hexa[i:i + 2], 16) / 255 for i in (0, 2, 4)) + ((int(hexa[6:8], 16) if len(hexa) == 8 else 255) / 255,)
def show(c): return css(tuple(round(q * 255) for q in c[:3]), round(c[3] * 255))


def css(c, alpha):
    return 'rgb(%d, %d, %d)' % c if alpha == 255 else 'rgba(%d, %d, %d, %s)' % (*c, ('%.3f' % (alpha / 255)).rstrip('0').rstrip('.'))


def read_colours():
    """Keeps the lines of the game that set a colour: selector, property, colour, or $name where letters or a name take it from another name."""
    sheet = sel = None; lines = []
    for raw in open(os.path.join(ROOT, 'FM27Browser', 'tools', 'out', 'sheets.txt'), encoding='utf-8'):
        f = raw.rstrip('\n').split('\t')
        if f[0] == 'S': sheet = f[1]
        elif f[0] == 'R': sel = f[1]
        elif sheet != 'AlwaysAppliedStyleSheet': continue
        elif len(f) == 3 and f[2].startswith('Color|'): lines.append('\t'.join((sel, f[1], f[2][7:])))
        elif len(f) == 5 and f[2] == 'Function|Var' and (f[1] == 'color' or f[1].endswith('tint-color') or f[1].startswith('--')): lines.append('\t'.join((sel, f[1], '$' + f[4].split('|')[1])))
    if len(lines) < 1000: sys.exit('The list of colours is too short: was the skin off?')
    open(LIST, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n'); print(len(lines), 'colours of the game'); shutil.copy(os.path.join(ROOT, 'FM27Browser', 'tools', 'out', 'signs.txt'), SIGNS)


def game_part():
    m = colour_map(); rules = []; lines = [l.rstrip('\n').split('\t') for l in open(LIST, encoding='utf-8')]
    def now(h): k = int(h[:6], 16); return tuple(q / 255 for q in m[k]) + (int(h[6:8], 16) / 255,) if k in m else one(h)
    def unity(sel, prop): return re.split(r'[ >]+', sel.split(',')[0])[-1].startswith('.unity-') or prop.startswith('--unity-') or prop.startswith('--theme-') and not prop.startswith('--theme-co')  # its own controls are light already
    if THEME == 'Light':  # the game's white pictures become dark; first of all, so that every rule of the game with a colour of its own for one still counts
        rules += [('.' + n, ['  -unity-background-image-tint-color: #16263C;']) for n in open(SIGNS, encoding='utf-8').read().split()]
    names = {}
    for sel, prop, c in lines:
        if prop.startswith('--'): names[prop] = None if prop in names and names[prop] != c else c  # None: it depends on the place
    def find(c):
        for _ in range(8):
            if not c or c[0] != '$': break
            c = names.get(c[1:])
        return c if c and c[0] != '$' else None
    for sel, prop, c in lines:
        if THEME != 'Light':
            if c[0] == '$' or int(c[:6], 16) not in m and prop not in BRIGHT: continue
            v = now(c) if prop not in BRIGHT else tuple(q / 255 for q in lerp(ACCENT, (255, 255, 255), .3)) + (int(c[6:8], 16) / 255,)
            if THEME == 'Dark' and prop not in BRIGHT: v = ash(v)
        elif unity(sel, prop):
            if c[0] == '$' or int(c[:6], 16) not in m: continue
            v = now(c)
        elif prop == 'color':  # letters: deep enough to read, except dark ones, which lie on bright signs
            c = find(c)
            if not c: continue
            v = now(c); h, s, l = hsl(v); v = flip(v) if v[3] <= 0 or l < .30 and (s < .25 or 195 <= h <= 265 or l < .03) else letter(v)
        elif c[0] == '$' and prop.startswith('--') and sel != ':root':  # a name taken from another name: written again, or a plain rule of the same weight turned light above wins over it (the kinds of training)
            if c[1:] not in names: continue
            v = None
        elif c[0] == '$':
            c = find(c) if prop.endswith('tint-color') else None
            if not c: continue
            v = flip(now(c))
        else: v = tuple(q / 255 for q in lerp(ACCENT, (255, 255, 255), .3)) + (int(c[6:8], 16) / 255,) if prop in BRIGHT else flip(now(c))
        v = '  %s: var(%s);' % (prop, c[1:]) if v is None else '  %s: %s;' % (prop, show(v))
        if rules and rules[-1][0] == sel: rules[-1][1].append(v)
        else: rules.append((sel, [v]))
    return rules


def picture(p, to):
    """Ui.Tex() of the plugin: the light theme has pictures of its own, the dark one takes the blue out of the drawn grounds."""
    if p.startswith('m_'):  # the bookmarks in the sidebar, make-marks.py
        if THEME != 'Light' or p.startswith('m_foot'): shutil.copy(os.path.join(HERE, 'img', p), to); return
        im = np.asarray(Image.open(os.path.join(HERE, 'img', p)).convert('RGBA')).copy(); im[im.shape[0] * 31 // 48:, :, :3] = (22, 38, 60); Image.fromarray(im).save(to); return  # their word
    src = os.path.join(ART, 'img', p)
    if p.startswith('t_') and THEME != 'Blue':  # Ui.Tile(): the tiles of the start screen keep only a breath of their colour
        q = np.asarray(Image.open(src).convert('RGBA')).astype(float); m, to_ = (.80, (238, 245, 254)) if THEME == 'Light' else (.84, (27, 29, 33)); a = q[..., 3]
        q[..., :3] += (np.array(to_) - q[..., :3]) * m; q[..., 3] = np.where(a < 8, a, np.maximum(a, 236)); Image.fromarray(q.astype(np.uint8)).save(to); return
    if THEME == 'Light':
        own = 'l_wallpaper.jpg' if p == 'wallpaper.jpg' else 'l_' + p[2:] if p.startswith('s_') else p
        if os.path.exists(os.path.join(ART, 'img', own)): src = os.path.join(ART, 'img', own)
    if THEME != 'Dark' or not (p.startswith('s_') or p == 'wallpaper.jpg') or p.startswith('s_btn') or p in ('s_pref.png', 's_green.png', 's_grass.png'): shutil.copy(src, to); return
    im = Image.open(src); q = np.asarray(im.convert('RGBA')).astype(float); rgb_ = q[..., :3]; hi, lo = rgb_.max(-1), rgb_.min(-1); l = (hi + lo) / 510
    k = np.where(l > .55, 1, .52 + .48 * np.clip((l - .25) / .30, 0, 1)); v = (.03 * (1 - l) + l * k) * 255
    out = np.where((q[..., 2] >= hi)[..., None], np.minimum(255, v[..., None] * (.95, .98, 1.06)), rgb_); q[..., :3] = out
    im = Image.fromarray(q.astype(np.uint8)); (im.convert('RGB') if to.endswith('.jpg') else im).save(to, **({'quality': 93} if to.endswith('.jpg') else {}))


SIDES = ('top', 'right', 'bottom', 'left'); CORNERS = ('top-left', 'top-right', 'bottom-right', 'bottom-left')
def expand(n):
    if n == 'border-radius': return ['border-%s-radius' % c for c in CORNERS]
    if n in ('border-width', 'border-color'): return ['border-%s-%s' % (s, n[7:]) for s in SIDES]
    if n in ('padding', 'margin'): return [n + '-' + s for s in SIDES]
    return [n]


def value(v, pics, name=''):
    if v.startswith('#'):
        mark = v[-1]; c = one(v.rstrip('!~^*')[1:])  # ! stays as written, ~ too in our own themes, ^ is what can be read on the accent
        if mark == '^': c = (1., 1., 1., 1.)
        elif THEME == 'Light' and mark not in '!~': c = (edge if name.startswith('border') else letter if name == 'color' else flip)(c)
        elif THEME == 'Dark' and mark != '!': c = ash(c)
        return show(c)
    if v.startswith('img('):
        p = v[4:-1]; p = 'wallpaper.jpg' if p == 'wallpaper' else p; pics.add(p); return 'url("img/%s")' % p
    return v


FONT = False; fonts = set()
def skin_part(pics, *files):
    text = re.sub(r'/\*.*?\*/', '', ''.join(open(f, encoding='utf-8').read() for f in files), flags=re.S); rules = []; left = 0
    for sels, body in re.findall(r'([^{}]+)\{([^{}]*)\}', text):
        sels = sels.replace('.fmw-player', '#PlayerReport.panel')  # the plugin's mark on the overview of a player; on his other pages something else has this name, without the class
        keep = [SCOPE + s.strip() for s in sels.split(',') if 'fmw-' not in s and 'fm27-personal' not in s]; left += len(sels.split(',')) - len(keep)
        out = []; props = [tuple(x.strip() for x in l.split(':', 1)) for l in body.split(';') if ':' in l]; whole = dict(props).get('background-size') == 'auto 1050px'
        given = dict(props); a, b = given.get('border-color', ''), given.get('border-top-color', '')
        if len(a) == len(b) == 9 and a[7:] != '00' != b[7:]:  # a bright upper edge breaks off at the corners: one tone between the two all round
            x, y = int(a[1:], 16), int(b[1:], 16); mid = '#' + ''.join('%02X' % (((x >> k & 255) + (y >> k & 255)) // 2) for k in (24, 16, 8, 0))
            props = [(n, mid if n == 'border-color' else v) for n, v in props if n != 'border-top-color']
        for n, v in props:
            if v.startswith('font('):  # a font read from a folder works only with the older way of setting text
                if not FONT: continue
                fonts.add(v[5:-1]); out += ['  %s: var(--fm-windows-%s);' % (n, v[5:-5].lower()), '  -unity-text-generator: standard;']; continue
            if whole:  # the plugin measures the screen; here the picture covers whatever it lies on, for every shape of screen
                if n == 'background-size': v = 'cover'
                elif 'top' in v: v = 'center'
            v = value(v, pics, n); out += ['  %s: %s;' % (p, v) for p in expand(n)]
        if keep and out: rules.append((',\n'.join(keep), out))
    return rules, left


def make():
    pics = set(); game = game_part(); light, own = ([os.path.join(d, 'light.css')] * (THEME == 'Light') for d in (ART, HERE))
    skin, left = skin_part(pics, os.path.join(ART, 'skin.css'), *light, os.path.join(HERE, 'extra.css'), *own); side, _ = skin_part(pics, os.path.join(HERE, 'sidebar.css'), *own); to = os.path.join(OUT, 'FM Windows ' + THEME)
    if os.path.isdir(to): shutil.rmtree(to)
    os.makedirs(os.path.join(to, 'img'))
    def write(name, rules, head='', mark='skin'):  # the first rules are the marks by which the plugin knows our sheets and their theme (Aside.cs)
        with open(os.path.join(to, name), 'w', encoding='utf-8', newline='\n') as f: f.write('/* FM Windows: made by FM27Resource/build.py, do not edit */\n.fm-windows-%s {\n  --fm-windows: 1;\n}\n.fm-windows-%s {\n  --fm-windows: 1;\n}\n' % (mark, THEME.lower()) + head + '\n'.join('%s {\n%s\n}' % (s, '\n'.join(b)) for s, b in rules) + '\n')
    write('colours.uss', game); write('skin.uss', skin, ':root {\n%s}\n' % ''.join('  --fm-windows-%s: url("fonts/%s");\n' % (f[:-4].lower(), f) for f in sorted(fonts)) if fonts else ''); write('sidebar.uss', side, '', 'side')  # the plugin takes the side bar away while its taskbar stands. Fonts are named once: the game makes a font anew for every place that names the file
    json.dump({'Name': 'FM Windows ' + THEMES[THEME], 'Sheets': ['colours.uss', 'skin.uss', 'sidebar.uss']}, open(os.path.join(to, 'skin.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
    for p in pics: picture(p, os.path.join(to, 'img', p))
    if fonts: os.makedirs(os.path.join(to, 'fonts'))
    for f in sorted(fonts) + ['LICENSE.txt'] * bool(fonts): shutil.copy(os.path.join(ART, 'font', f), os.path.join(to, 'fonts', f))
    print('%s: %d + %d rules, %d pictures, %d selectors left to the plugin' % (THEME, len(game), len(skin) + len(side), len(pics), left))


def main():
    global THEME, FONT
    args = sys.argv[1:]
    if 'colours' in args: read_colours()
    FONT = 'font' in args
    for THEME in [t for t in THEMES if t in args] or list(THEMES): make()


main()
