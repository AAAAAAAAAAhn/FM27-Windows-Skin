"""Looks into the game's screen files; changes nothing.
   look.py find <word> ...                  which templates hold a word (a class, a name, a path such as PlayerCurrentAbility)
   look.py tree <file> <template> [depth]   the elements of one template; <file>: gameworld, global, match ...
   Reads the files the game uses now. With our changes installed they show too; restore first to see the game's own."""
import glob, os, sys
from bundle import Bundle
from install import GAME, HERE
from patch import FILE
from template import Template, field, num

DIR = os.path.join(GAME, HERE, 'StandaloneWindows64')


def say(x):
    if isinstance(x, (bytes, bytearray)): return str(int.from_bytes(x, 'little', signed=True)) if len(x) in (1, 4, 8) else x.hex()
    if isinstance(x, list):
        if x and isinstance(x[0], tuple) and len(x[0]) == 2: return '{' + ', '.join(n + '=' + say(v) for n, v in x if say(v) not in ('0', '', '[]', '{}', '{rid=-2}')) + '}'
        return '[' + ', '.join(map(say, x)) + ']'
    return str(x)


def find(words):
    for f in sorted(glob.glob(os.path.join(DIR, FILE % '*'))):
        b = Bundle(f)
        for o in b.obj:
            if b.types[o[3]][0] != 114: continue
            raw = b.get(o); hit = [w for w in words if w.encode() in raw]
            if hit: print(os.path.basename(f)[len(FILE.split('%s')[0]):-len(FILE.split('%s')[1])], b.name(o), *hit)


def tree(which, name, depth=99):
    t = Template(Bundle(os.path.join(DIR, FILE % which)), name); print('uses', [field(u, 'alias') for u in field(t.v, 'm_Usings')])
    def go(r, d):
        if d > depth: return
        x = dict(r[2]); made = r[1][0] == 'UxmlObjectAsset'; q = None if made else t.by.get(num(field(x['m_SerializedData'], 'rid')))
        v = [(n, y) for n, y in q[2] if not n.endswith('Flags') and n not in ('uxmlAssetId', 'DebugDisplay', 'Preview')] if q and q[2] else x.get('m_Properties', []) if made else []
        print('  ' * d + str(r[0]), x.get('m_FullTypeName', '').split('.')[-1] or r[1][0], x.get('m_TemplateAlias', ''), '.'.join(x.get('m_Classes', [])), say(v)[:260])
        for k in x.get('m_Children', []): go(t.by[num(k[0][1])], d + 1)
    go(next(r for r in t.refs if r[1][0] == 'VisualElementAsset'), 0)


if __name__ == '__main__':
    if sys.argv[1:2] == ['find'] and len(sys.argv) > 2: find(sys.argv[2:])
    elif sys.argv[1:2] == ['tree'] and len(sys.argv) > 3: tree(sys.argv[2], sys.argv[3], *map(int, sys.argv[4:5]))
    else: raise SystemExit(__doc__)
