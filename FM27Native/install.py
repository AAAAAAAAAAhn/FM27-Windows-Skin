"""Puts the changed screen files into the game, or the game's own ones back.
   install.py install | dark | restore | status  [folder of the game]
   dark: without the change to names, which the light skin needs. Names then keep the white of the game, and the colours for the own club and players without the plugin.
   Keeps what was there in FMWindowsBackup/<build of the game>; the change is always made on that copy, so it can be repeated."""
import hashlib, json, os, re, shutil, subprocess, sys, tempfile, zlib
from bundle import Bundle
from patch import LIGHT, SCREENS, WORK, build, file, stands

GAME = os.environ.get('FM27_DIR') or 'C:/Program Files (x86)/Steam/steamapps/common/Football Manager 27'
HERE = 'fm_Data/StreamingAssets/aa'


def seal(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for x in iter(lambda: f.read(1 << 20), b''): h.update(x)
    return h.hexdigest()
def running(): return b'fm.exe' in subprocess.run(['tasklist', '/fi', 'imagename eq fm.exe'], capture_output=True).stdout.lower()
def swap(new, old):
    """Copied beside the old file first, then put in its place in one step."""
    shutil.copy2(new, old + '.fmw'); assert seal(new) == seal(old + '.fmw'); os.replace(old + '.fmw', old)


class Place:
    def __init__(self, game):
        self.game = game; m = re.search(r'"buildid"\s+"(\d+)"', open(os.path.join(game, '../../appmanifest_%s.acf' % self.app()), encoding='utf-8').read()); self.build = m.group(1)
        self.keep = os.path.join(game, 'FMWindowsBackup', self.build); self.note = os.path.join(self.keep, 'installed.json')
        self.live = {k: os.path.join(game, HERE, 'StandaloneWindows64', file(k)) for k in WORK}; self.kept = {k: os.path.join(self.keep, file(k)) for k in WORK}
        self.catalog, self.catalog_kept = os.path.join(game, HERE, 'catalog.bin'), os.path.join(self.keep, 'catalog.bin')
        self.put = json.load(open(self.note)) if os.path.exists(self.note) else {}
    def app(self):
        root = os.path.join(self.game, '../..')
        for n in os.listdir(root):
            if n.startswith('appmanifest_') and '"%s"' % os.path.basename(os.path.normpath(self.game)) in open(os.path.join(root, n), encoding='utf-8', errors='replace').read(): return n[12:-4]
        raise SystemExit('Steam does not know this folder of the game.')
    def ours(self, k):
        if k == 'tiles': return stands(Bundle(self.live[k]))
        s = inside(self.live[k]); return b'</color>' in s if k in LIGHT else b'FMWNumber' in s or b'FMWFace' in s


def inside(path): b = Bundle(path); return b''.join(b.get(o) for o in b.obj if b.name(o) in ('PlayerReportFootednessBlock', 'PlayerNameButton', 'PlayerConditionIconCell', 'EmbeddedDataStyleSheet'))


def dark(p): install(p, False)
def install(p, light=True):
    want = [k for k in WORK if light or k in SCREENS]
    os.makedirs(p.keep, exist_ok=True)
    for k in WORK:   # anything that is not ours is the state to go back to: the game's own file, or one with another mod's changes
        if not p.ours(k): shutil.copy2(p.live[k], p.kept[k]); print('kept', k)
        elif not os.path.exists(p.kept[k]): raise SystemExit('%s is changed already but its copy is missing. Let Steam check the files of the game first.' % k)
    if not os.path.exists(p.catalog_kept): shutil.copy2(p.catalog, p.catalog_kept)
    for k in LIGHT:
        if not light and p.ours(k): swap(p.kept[k], p.live[k]); print('back:', k)
    with tempfile.TemporaryDirectory() as d:
        build(p.keep, d, light); table = bytearray(open(p.catalog, 'rb').read()); had = bytes(table)
        for k in want:   # the game compares each file with a number in its catalog; 0 means it does not compare
            c = zlib.crc32(Bundle(p.kept[k]).d).to_bytes(4, 'little'); n = table.count(c)
            if n == 1: at = table.index(c); table[at:at + 4] = bytes(4); print('check off for', k)
            elif n: raise SystemExit('The number of %s stands %d times in the catalog; nothing was changed.' % (k, n))
            else: print('no check to turn off for', k)
        for k in want: swap(os.path.join(d, file(k)), p.live[k])
        if bytes(table) != had:
            with open(os.path.join(d, 'catalog.bin'), 'wb') as f: f.write(table)
            swap(os.path.join(d, 'catalog.bin'), p.catalog)
    json.dump({**{k: seal(p.live[k]) for k in WORK}, 'catalog': seal(p.catalog)}, open(p.note, 'w'), indent=1); print('installed for build', p.build)


def restore(p):
    for k in WORK:
        if not os.path.exists(p.kept[k]): print('no copy of', k); continue
        if p.ours(k): swap(p.kept[k], p.live[k]); print('back:', k)
        else: print('not ours, left alone:', k)
    if p.put.get('catalog') and p.put['catalog'] == seal(p.catalog): swap(p.catalog_kept, p.catalog); print('back: catalog')
    if os.path.exists(p.note): os.remove(p.note)


def status(p):
    print('build', p.build)
    for k in WORK: print(k, 'changed by us' if p.ours(k) else 'not ours', '| copy kept' if os.path.exists(p.kept[k]) else '| no copy', '' if not p.put else '| as installed' if p.put.get(k) == seal(p.live[k]) else '| not what was installed')


if __name__ == '__main__':
    do = {'install': install, 'dark': dark, 'restore': restore, 'status': status}[sys.argv[1]]
    if do is not status and running(): raise SystemExit('The game is running. Close it first.')
    do(Place(sys.argv[2] if len(sys.argv) > 2 else GAME))
