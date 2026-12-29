"""Changes a screen template of the game: finds elements, adds texts of our own bound to the game's values."""
import struct, copy, zlib

WHEN = 'd52cf0b2ba55c764b9ecda52092aa257'   # the game's function that compares a whole number
IS, AT_LEAST = 2, 3
TEXT = 'aeb3536b8c3b6e64b8690d740a14587c'   # the game's function that writes a text with values in it


def num(b): return int.from_bytes(b, 'little', signed=True)
def i32(n): return struct.pack('<i', n)
def i64(n): return struct.pack('<q', n)
def field(x, name): return next(v for n, v in x if n == name)
def put(x, name, v):
    for i, (n, old) in enumerate(x):
        if n == name: x[i] = (n, v); return
    raise KeyError(name)


def arg(kind, body): k = kind.encode(); b = bytes([len(k)]) + k + body; return struct.pack('<I', len(b)) + b
def word(s): s = s.encode(); assert len(s) < 128; return bytes([len(s)]) + s
def written(form, path, kind):
    """The arguments of TEXT: the text and the value that goes into it, or a list of paths for several of one kind (#1, #2)."""
    all = path if isinstance(path, list) else [path]
    return b'\x02' + arg('SI.VisualScripting.StringVisualArg', b'\x01' + word(form)) + arg('SI.VisualScripting.StructListVisualArg`1[SI.Bindable.TranslationArg]', bytes([len(all)]) + b''.join(b'\x01' + word(p) + b'\x01' + word(str(i + 1)) + b'\x01' + word(kind) + b'\0' for i, p in enumerate(all)))


class Template:
    def __init__(self, bundle, name, at=None):
        found = [at] if at else [o for o in bundle.obj if bundle.name(o) == name]; assert len(found) == 1, (name, len(found)); self.b, self.o, self.name = bundle, found[0], name; self.v = bundle.open(self.o); self.refs = field(self.v, 'references'); self.by = {r[0]: r for r in self.refs}
    def data(self, name):
        """The element whose own name this is."""
        f = [r for r in self.refs if r[2] and r[1][0].endswith('/UxmlSerializedData') and any(n == 'name' and x == name for n, x in r[2])]; assert len(f) == 1, (name, len(f))
        return next(r for r in self.refs if r[1][0] in ('VisualElementAsset', 'TemplateAsset') and num(field(field(r[2], 'm_SerializedData'), 'rid')) == f[0][0])
    def kind(self, full): return next(r for r in self.refs if r[1][0] == 'VisualElementAsset' and field(r[2], 'm_FullTypeName') == full and num(field(field(r[2], 'm_SerializedData'), 'rid')) > 0)
    def add(self, parent, full, name, classes, before=None, like_in=None, called=None, like=None):
        """A new element like the first of its kind here, or in another template (like_in)."""
        there = like_in or self; like = like or there.kind(full); own = there.by[num(field(field(like[2], 'm_SerializedData'), 'rid'))]; at = max(self.by) + 1; key = zlib.crc32((self.name + '/' + name).encode()) & 0x7fffffff
        assert all(num(field(r[2], 'm_Id')) != key for r in self.refs if r[1][0] in ('VisualElementAsset', 'TemplateAsset', 'UxmlObjectAsset'))
        a, d = copy.deepcopy(like[2]), copy.deepcopy(own[2])
        for n, v in (('m_Id', i32(key)), ('m_Parent', [('rid', i64(parent[0]))]), ('m_Children', []), ('m_RuleIndex', i32(-1)), ('m_Properties', []), ('m_Classes', list(classes)), ('m_SerializedData', [('rid', i64(at + 1))])): put(a, n, v)
        put(d, 'uxmlAssetId', i32(key)); put(d, 'name', called or name); put(d, 'name_UxmlAttributeFlags', b'\x01')
        x, y = (at, like[1], a), (at + 1, own[1], d); self.refs += [x, y]; self.by[x[0]] = x; self.by[y[0]] = y
        kids = field(parent[2], 'm_Children'); w = [num(k[0][1]) for k in kids]; kids.insert(w.index(before[0]) if before else len(kids), [('rid', i64(at))]); return x
    def box(self, parent, name, classes=(), before=None): return self.add(parent, 'UnityEngine.UIElements.VisualElement', name, classes, before)
    def use(self, donor, alias):
        """Lets this template take in another one, by the name and number a donor knows it by. The game looks names up in order."""
        mine = field(self.v, 'm_Usings')
        if not any(field(u, 'alias') == alias for u in mine): mine.append(copy.deepcopy(next(u for u in field(donor.v, 'm_Usings') if field(u, 'alias') == alias))); mine.sort(key=lambda u: field(u, 'alias').encode())
    def picture(self, parent, name, path, faces, before=None):
        """The game's own picture of a person (packs of faces work in it), for the person at this path."""
        e = self.add(parent, 'SI.Bindable.BindingRemapper', name, [], before, faces); m = field(self.values(e), 'Mappings'); assert len(m) == 1 and field(m[0], 'from') == 'person'; put(field(m[0], 'to'), 'm_path', path)
        like = next(r for r in faces.refs if r[1][0] == 'TemplateAsset' and field(r[2], 'm_TemplateAlias') == 'PersonPicture'); self.use(faces, 'PersonPicture'); self.add(e, '', name + 'Picture', [], None, faces, 'PersonPicture', like); return e
    def badge(self, parent, name, path, donor):
        """A value in the game's own badge for attributes, which takes the colours the player of the game chose in the settings."""
        e = self.add(parent, 'SI.Bindable.BindingRemapper', name, [], None, donor); m = field(self.values(e), 'Mappings'); assert sorted(field(x, 'from') for x in m) == ['minValue', 'propertyValue']
        for x in m: put(field(x, 'to'), 'm_path', path)
        like = next(r for r in donor.refs if r[1][0] == 'TemplateAsset' and field(r[2], 'm_TemplateAlias') == 'AttributeBadge'); self.use(donor, 'AttributeBadge'); self.add(e, '', name + 'Badge', [], None, donor, 'AttributeBadge', like); return e
    def values(self, e): return self.by[num(field(field(e[2], 'm_SerializedData'), 'rid'))][2]
    def move(self, e, to):
        """Takes an element out of its parent and puts it into another."""
        old = self.by[num(field(field(e[2], 'm_Parent'), 'rid'))]; kids = field(old[2], 'm_Children'); kids[:] = [k for k in kids if num(k[0][1]) != e[0]]; put(e[2], 'm_Parent', [('rid', i64(to[0]))]); field(to[2], 'm_Children').append([('rid', i64(e[0]))])
    def text(self, parent, name, classes, form=None, path=None, kind=None, like_in=None):
        """form with path: a text with the value in it; path alone: the value as the game gives it."""
        e = self.add(parent, 'SI.Bindable.SIText', name, classes, None, like_in); d = self.values(e); put(d, 'DebugDisplay', ''); put(d, 'TextBinding_UxmlAttributeFlags', b'\x01'); t = field(d, 'TextBinding'); f = field(t, 'm_visualFunction')
        put(t, 'm_kind', i32(2 if form else 1)); put(field(t, 'm_direct'), 'Path', [('m_path', '' if form else path)])
        put(field(f, 'm_target'), 'm_guid', TEXT if form else ''); put(field(field(f, 'm_inputs'), 'm_variable'), 'm_argumentBytes', written(form, path or 'Person.Height', kind or 'number') if form else b''); return e
    def when(self, parent, name, classes, path, how, number, like, donor):
        """A box that shows only while the number at the path is equal to (IS), or not below (AT_LEAST), this one. like: an SIVisible of the donor."""
        e = self.add(parent, '', name, classes, None, donor, like=like); d = self.values(e); put(d, 'pickingMode', i32(1)); put(d, 'InvertDirectBinding', b'\0'); put(d, 'StyleClassToApplyOnVisible', ''); b = field(d, 'Binding'); f = field(b, 'm_visualFunction')
        put(b, 'm_kind', i32(2)); put(field(b, 'm_direct'), 'Path', [('m_path', '')]); put(field(f, 'm_target'), 'm_guid', WHEN)
        put(field(field(f, 'm_inputs'), 'm_variable'), 'm_argumentBytes', b'\x04' + arg('SI.VisualScripting.EnumVisualArg`1[SI.VisualScripting.GeneralVisualFunction+ComparisonOperator]', i32(how)) + arg('SI.VisualScripting.Int32VisualArg', i32(number))
            + arg('SI.Bindable.BindingKeyVisualArg', b'\0') + arg('SI.VisualScripting.GenericVisualArg`1[SI.Bindable.BindingPath]', b'\x01' + word(path))); return e
    def done(self): self.b.close(self.o, self.v)
