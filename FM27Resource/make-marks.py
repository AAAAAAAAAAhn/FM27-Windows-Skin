"""Draws the pictures of the bookmarks in the sidebar: our icon with its word below, in one picture. The game writes the name of a bookmark only
into the tip that comes with the mouse, so a skin folder can show it in no other way; the words are Korean, like the names of the skins.
Run it again after changing a word or an icon. The icons come from FM27Theme/art/img; those missing there are drawn here.
"""
import os
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '..', 'FM27Theme', 'art'); OUT = os.path.join(HERE, 'img')
K = 4; W, H = 67 * K, 48 * K; ICON = 28 * K
WORDS = {'msg': '메시지', 'first': '1군', 'players': '선수 검색', 'transfers': '이적', 'competitions': '대회', 'site': '구단 사이트', 'data': '데이터 허브', 'cal': '일정', 'news': '뉴스', 'shortlist': '영입 명단',
         'staffsearch': '', 'training': '훈련', 'youth': '유소년', 'planner': '계획표', 'focus': '영입 집중', 'scout': '스카우트', 'staff': '스탭', 'setpiece': '세트피스', 'trin': 'TR 영입', 'trout': 'TR 방출',
         'window': '이적 시장', 'tasks': '임무', 'stafftransfers': '스탭 이적', 'budget': '영입 예산', 'jobs': '구직', 'finances': '재정'}
FROM = {'site': 'app5', 'training': 'app4', 'cal': 'cal'}
w = (255, 255, 255, 255)


def tile(a, b, glyph):
    n = 512; s = n / 128; im = Image.new('RGBA', (n, n)); g = Image.new('RGBA', (1, n)); h = lambda c: tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)); a, b = h(a), h(b)
    for y in range(n): g.putpixel((0, y), tuple(round(p + (q - p) * y / n) for p, q in zip(a, b)) + (255,))
    m = Image.new('L', (n, n)); ImageDraw.Draw(m).rounded_rectangle([6 * s, 6 * s, 122 * s, 122 * s], 30 * s, 255); im.paste(g.resize((n, n)), (0, 0), m); d = ImageDraw.Draw(im)
    class P:
        def box(_, x, y, x2, y2, r=0, c=w): d.rounded_rectangle([x * s, y * s, x2 * s, y2 * s], r * s, c)
        def oval(_, x, y, r, c=w): d.ellipse([(x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s], c)
        def ring(_, x, y, r, t, c=w): d.ellipse([(x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s], None, c, round(t * s))
        def poly(_, *p, c=w): d.polygon([(p[i] * s, p[i + 1] * s) for i in range(0, len(p), 2)], c)
        def line(_, t, *p, c=w):
            q = [(p[i] * s, p[i + 1] * s) for i in range(0, len(p), 2)]; d.line(q, c, round(t * s), 'curve')
            for x, y in q: d.ellipse([x - t * s / 2, y - t * s / 2, x + t * s / 2, y + t * s / 2], c)
    glyph(P(), b + (255,)); return im


def planner(p, c):
    p.box(26, 28, 102, 100, 9)
    for y in range(3):
        for x in range(3): p.box(34 + x * 22, 38 + y * 20, 50 + x * 22, 51 + y * 20, 4, c if x <= 2 - y else c[:3] + (90,))
def focus(p, c): p.ring(64, 64, 36, 7); p.ring(64, 64, 19, 7); p.oval(64, 64, 7)
def scout(p, c): p.oval(44, 80, 19); p.oval(84, 80, 19); p.poly(33, 38, 50, 38, 58, 74, 28, 72); p.poly(78, 38, 95, 38, 100, 72, 70, 74); p.box(56, 54, 72, 68, 3); p.oval(44, 80, 10, c); p.oval(84, 80, 10, c)
def trin(p, c): p.line(8, 64, 28, 64, 72); p.line(8, 46, 56, 64, 74, 82, 56); p.line(8, 30, 76, 30, 98, 98, 98, 98, 76)
def trout(p, c): p.line(8, 64, 74, 64, 30); p.line(8, 46, 48, 64, 30, 82, 48); p.line(8, 30, 76, 30, 98, 98, 98, 98, 76)
def window(p, c): p.ring(64, 64, 37, 7); p.line(7, 64, 42, 64, 65, 80, 74)
def tasks(p, c):
    p.box(32, 30, 96, 102, 9); p.box(50, 23, 78, 38, 5)
    for y in (52, 69, 86): p.line(4, 41, y, 45, y + 4, 52, y - 4, c=c); p.line(5, 61, y, 86, y, c=c)
def jobs(p, c): p.box(24, 46, 104, 98, 9); p.line(7, 50, 45, 50, 33, 78, 33, 78, 45); p.box(24, 67, 104, 72, 0, c); p.box(57, 62, 71, 78, 4, c)
OWN = {'planner': ('5CC8E8', '1C6FA8', planner), 'focus': ('FF7A8A', 'B8264A', focus), 'scout': ('F2A65A', 'B5561B', scout), 'trin': ('46C98B', '14704A', trin), 'trout': ('8E9BB3', '46536E', trout),
       'window': ('7C8CF8', '3A3FB0', window), 'tasks': ('E8B84A', 'A86F10', tasks), 'jobs': ('A98AF0', '5A37AE', jobs)}

os.makedirs(OUT, exist_ok=True); font = ImageFont.truetype(os.path.join(ART, 'font', 'Pretendard-Medium.ttf'), round(12.5 * K))
for name, word in WORDS.items():
    if name in OWN: icon = tile(*OWN[name])
    else:
        f = FROM.get(name, 'b_' + name); icon = Image.open(os.path.join(ART, 'img', f + '.png')).convert('RGBA')
    im = Image.new('RGBA', (W, H)); i = icon.resize((ICON, ICON), Image.LANCZOS); im.alpha_composite(i, ((W - ICON) // 2, K if word else (H - ICON) // 2))
    d = ImageDraw.Draw(im); size = 12.5; f = font
    while d.textlength(word, f) > W - 2 * K: size -= .5; f = ImageFont.truetype(font.path, round(size * K))
    d.text((W / 2, 38.5 * K), word, (235, 240, 248, 255), f, 'mm'); im.save(os.path.join(OUT, 'm_%s.png' % name))

# The soles beside the numbers of the feet on a player's page: the left one, and the same turned over.
n = 384; im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); c = (125, 182, 255, 255); e = lambda x, y, r, q: d.ellipse([(x - r) * 3, (y - q) * 3, (x + r) * 3, (y + q) * 3], c)
e(60, 58, 27, 27); e(65, 98, 19, 22); d.polygon([(33 * 3, 60 * 3), (87 * 3, 60 * 3), (84 * 3, 98 * 3), (46 * 3, 98 * 3)], c)
for x, y, r, q in ((82, 18, 11, 13), (61, 17, 7.5, 9), (46, 23, 6.5, 8), (34, 32, 6, 7), (26, 43, 5, 6)): e(x, y, r, q)
im = im.resize((96, 96), Image.LANCZOS); im.save(os.path.join(OUT, 'm_footl.png')); im.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(OUT, 'm_footr.png'))
