"""UnityFS: reads a bundle into its files, and writes one back uncompressed."""
import struct, lzma
def lz4(src, n):
    out = bytearray(); i = 0; L = len(src)
    while i < L:
        t = src[i]; i += 1; k = t >> 4
        if k == 15:
            while True:
                b = src[i]; i += 1; k += b
                if b != 255: break
        out += src[i:i + k]; i += k
        if i >= L: break
        d = src[i] | src[i + 1] << 8; i += 2; m = t & 15
        if m == 15:
            while True:
                b = src[i]; i += 1; m += b
                if b != 255: break
        m += 4; p = len(out) - d
        if d >= m: out += out[p:p + m]
        else:
            q = bytes(out[p:]); out += (q * (m // d + 1))[:m]
    assert len(out) == n, (len(out), n); return bytes(out)
def unpack(kind, b, n):
    if kind == 0: return b
    if kind in (2, 3): return lz4(b, n)
    p = b[0]; d = struct.unpack('<I', b[1:5])[0]; return lzma.LZMADecompressor(lzma.FORMAT_RAW, filters=[{'id': lzma.FILTER_LZMA1, 'dict_size': d, 'lc': p % 9, 'lp': p // 9 % 5, 'pb': p // 45}]).decompress(b[5:], n)
def read(path):
    b = open(path, 'rb').read(); assert b[:8] == b'UnityFS\0'; at = 8; ver = struct.unpack('>I', b[8:12])[0]; at = 12; s = []
    for _ in range(2): e = b.index(0, at); s.append(b[at:e].decode()); at = e + 1
    size, ci, ui, fl = struct.unpack('>QIII', b[at:at + 20]); at += 20
    if ver >= 7: at = (at + 15) & ~15
    if fl & 0x80: info = b[-ci:]
    else: info = b[at:at + ci]; at += ci
    info = unpack(fl & 63, info, ui)
    if fl & 0x200: at = (at + 15) & ~15
    p = 16; nb = struct.unpack('>I', info[p:p + 4])[0]; p += 4; blocks = []
    for _ in range(nb): blocks.append(struct.unpack('>IIH', info[p:p + 10])); p += 10
    nn = struct.unpack('>I', info[p:p + 4])[0]; p += 4; nodes = []
    for _ in range(nn):
        o, z, f = struct.unpack('>QQI', info[p:p + 20]); p += 20; e = info.index(0, p); nodes.append((o, z, f, info[p:e].decode())); p = e + 1
    data = bytearray()
    for u, c, f in blocks: data += unpack(f & 63, b[at:at + c], u); at += c
    return dict(ver=ver, names=s, flags=fl, hash=info[:16], blocks=blocks, nodes=nodes, data=bytes(data))


class Bundle:
    """A bundle with one file of objects in it. Changed objects are put behind the others and only their entries in the list are turned to them, so every block that was
    not touched stays as the game (or another mod) packed it: quick, small, and nothing else changes."""
    def __init__(self, path):
        self.raw = open(path, 'rb').read(); r = read(path); self.r = r; self.d = bytearray(r['data']); d = self.d; assert len(r['nodes']) == 1, 'more than one file in the bundle'
        ver, = struct.unpack('>I', d[8:12]); assert ver == 22 and d[16] == 0, 'another version of the format'
        self.size, self.base = struct.unpack('>QQ', d[24:40]); p = d.index(0, 48) + 1; p += 4; assert d[p] == 1; p += 1; nt, = struct.unpack('<i', d[p:p + 4]); p += 4; self.types = []
        def tree(p, ref):
            cid, strip, script = struct.unpack('<iBh', d[p:p + 7]); p += 7
            if ref and script >= 0 or not ref and cid == 114: p += 16
            p += 16; n, sb = struct.unpack('<ii', d[p:p + 8]); p += 8; nodes = d[p:p + 32 * n]; p += 32 * n; text = d[p:p + sb]; p += sb
            if ref:
                names = []
                for _ in range(3): e = d.index(0, p); names.append(d[p:e].decode()); p = e + 1
                return p, (cid, nodes, text, names)
            k, = struct.unpack('<i', d[p:p + 4]); return p + 4 + 4 * k, (cid, nodes, text, None)
        for _ in range(nt): p, t = tree(p, False); self.types.append(t)
        n, = struct.unpack('<i', d[p:p + 4]); p += 4; self.obj = []
        for _ in range(n):
            p = (p + 3) & ~3; pid, at, sz, ty = struct.unpack('<qqIi', d[p:p + 24]); self.obj.append([pid, at, sz, ty, p]); p += 24
        n, = struct.unpack('<i', d[p:p + 4]); p += 4
        for _ in range(n): p = ((p + 4 + 3) & ~3) + 8   # scripts
        n, = struct.unpack('<i', d[p:p + 4]); p += 4
        for _ in range(n): p = d.index(0, p) + 1 + 20; p = d.index(0, p) + 1   # other files
        n, = struct.unpack('<i', d[p:p + 4]); p += 4; self.refs = {}
        for _ in range(n): p, t = tree(p, True); self.refs[tuple(t[3])] = Tree(t)
        self.trees = [Tree(t) for t in self.types]; self.new = {}
    def open(self, o): return Reader(self.get(o), self.refs).all(self.trees[o[3]])
    def close(self, o, v): self.put(o, Writer(self.refs).all(self.trees[o[3]], v))
    def get(self, o): return self.new.get(o[0]) or bytes(self.d[self.base + o[1]:self.base + o[1] + o[2]])
    def put(self, o, b): self.new[o[0]] = b
    def name(self, o):
        b = self.get(o); n, = struct.unpack('<I', b[28:32]) if len(b) > 32 else (0,); return b[32:32 + n].decode('utf-8', 'replace') if 0 < n < 200 else ''
    def save(self, path):
        d = self.d; old = len(d)
        for o in self.obj:
            if o[0] not in self.new: continue
            b = self.new[o[0]]; d += bytes(-len(d) % 16); at = len(d) - self.base; d += b; d[o[4] + 8:o[4] + 20] = struct.pack('<qI', at, len(b))
        d[24:32] = struct.pack('>Q', len(d)); src = self.r['data']; raw = self.raw
        # the packed blocks, with those that changed left unpacked
        r = self.r; fl = r['flags']; at = 12
        for _ in range(2): at = raw.index(0, at) + 1
        at += 20; at = (at + 15) & ~15 if r['ver'] >= 7 else at; top = at; front = not fl & 0x80   # front: the list of blocks stands before them
        if front: at += struct.unpack('>I', raw[q0(raw) + 8:q0(raw) + 12])[0]
        if fl & 0x200: at = (at + 15) & ~15
        out = []; blocks = []; u0 = 0; c0 = at
        for u, c, f in r['blocks']:
            now = bytes(d[u0:u0 + u])
            if now == src[u0:u0 + u]: out.append(raw[c0:c0 + c]); blocks.append((u, c, f))
            else: out.append(now); blocks.append((u, u, f & ~63))
            u0 += u; c0 += c
        assert u0 == old
        while u0 < len(d): x = bytes(d[u0:u0 + 131072]); out.append(x); blocks.append((len(x), len(x), 0)); u0 += len(x)
        o, z, f, nm = r['nodes'][0]; info = r['hash'] + struct.pack('>I', len(blocks)) + b''.join(struct.pack('>IIH', *b) for b in blocks) + struct.pack('>I', 1) + struct.pack('>QQI', o, len(d), f) + nm.encode() + b'\0'
        head = bytearray(raw[:top if front else at]); q = q0(raw); body = b''.join(out)
        if front:
            lead = info + (bytes(-(top + len(info)) % 16) if fl & 0x200 else b''); head[q:q + 20] = struct.pack('>QIII', top + len(lead) + len(body), len(info), len(info), fl & ~63); open(path, 'wb').write(bytes(head) + lead + body); return
        head[q:q + 20] = struct.pack('>QIII', at + len(body) + len(info), len(info), len(info), fl & ~63); open(path, 'wb').write(bytes(head) + body + info)


def q0(raw):
    """Where the sizes stand in the head: behind the two names."""
    q = 12
    for _ in range(2): q = raw.index(0, q) + 1
    return q


def swap(b, old, new, times=None):
    """Changes a text in an object: length, letters, filling up to four."""
    def pack(s): s = s.encode(); return struct.pack('<I', len(s)) + s + bytes(-len(s) % 4)
    a = pack(old); n = b.count(a); assert n and (times is None or n == times), (old, n); return b.replace(a, pack(new))


class Tree:
    """The layout of a type. Names out of Unity's own list of common words are kept as numbers; only a few of them matter here."""
    ARRAY, STRING, LONG, INT, BYTE = '~49', '~840', '~814', '~222', '~81'
    def __init__(self, t):
        raw, text = t[1], bytes(t[2]); flat = []
        for i in range(0, len(raw), 32):
            v, lv, fl, to, no, sz, ix, mf, h = struct.unpack('<HBBIIiiiQ', raw[i:i + 32]); w = lambda o: '~%d' % (o & 0x7fffffff) if o >> 31 else text[o:text.index(0, o)].decode()
            flat.append((lv, w(to), w(no), sz, bool(mf & 0x4000), []))
        up = [flat[0]] if flat else []
        for n in flat[1:]:
            while up[-1][0] >= n[0]: up.pop()
            up[-1][5].append(n); up.append(n)
        self.root = flat[0] if flat else None
        if self.root and t[3]: self.root[5][:] = [k for k in self.root[5] if k[1] != 'ManagedReferencesRegistry']  # the list of references stands once, in the object itself


class Reader:
    def __init__(self, b, refs): self.b, self.p, self.refs = b, 0, refs
    def all(self, t): v = self.fields(t.root); assert self.p == len(self.b), (self.p, len(self.b)); return v
    def fields(self, n): return [(k[2], self.one(k)) for k in n[5]]
    def one(self, n):
        lv, ty, nm, sz, al, kids = n
        if ty == 'ManagedReferencesRegistry': return self.registry()
        if kids and kids[0][1] == Tree.ARRAY:
            a = kids[0]; c, = struct.unpack('<i', self.b[self.p:self.p + 4]); self.p += 4; e = a[5][1]
            if ty == Tree.STRING or e[3] == 1 and not e[5]: v = self.b[self.p:self.p + c]; self.p += c; v = v.decode('utf-8', 'surrogateescape') if ty == Tree.STRING else v
            else: v = [self.one(e) for _ in range(c)]
            if al or a[4]: self.p = (self.p + 3) & ~3
        elif kids: v = self.fields(n)
        else: v = self.b[self.p:self.p + sz]; assert len(v) == sz; self.p += sz
        if al and not (kids and kids[0][1] == Tree.ARRAY): self.p = (self.p + 3) & ~3
        return v
    def text(self): c, = struct.unpack('<i', self.b[self.p:self.p + 4]); v = self.b[self.p + 4:self.p + 4 + c].decode(); self.p = (self.p + 4 + c + 3) & ~3; return v
    def registry(self):
        ver, c = struct.unpack('<ii', self.b[self.p:self.p + 8]); assert ver == 2, ver; self.p += 8; r = []
        for _ in range(c):
            rid, = struct.unpack('<q', self.b[self.p:self.p + 8]); self.p += 8; k = (self.text(), self.text(), self.text()); r.append((rid, k, self.fields(self.refs[k].root) if k[0] else None))
        return r


class Writer:
    def __init__(self, refs): self.b, self.refs = bytearray(), refs
    def all(self, t, v): self.fields(t.root, v); return bytes(self.b)
    def fields(self, n, v):
        assert len(n[5]) == len(v)
        for k, (nm, x) in zip(n[5], v): self.one(k, x)
    def fill(self): self.b += bytes(-len(self.b) % 4)
    def one(self, n, v):
        lv, ty, nm, sz, al, kids = n
        if ty == 'ManagedReferencesRegistry':
            self.b += struct.pack('<ii', 2, len(v))
            for rid, k, x in v:
                self.b += struct.pack('<q', rid)
                for w in k: w = w.encode(); self.b += struct.pack('<i', len(w)) + w; self.fill()
                if k[0]: self.fields(self.refs[k].root, x)
            return
        if kids and kids[0][1] == Tree.ARRAY:
            a = kids[0]; e = a[5][1]; w = v.encode('utf-8', 'surrogateescape') if ty == Tree.STRING else v; self.b += struct.pack('<i', len(w))
            if isinstance(w, (bytes, bytearray)): self.b += w
            else:
                for x in w: self.one(e, x)
            if al or a[4]: self.fill()
        elif kids: self.fields(n, v)
        else: self.b += v
        if al and not (kids and kids[0][1] == Tree.ARRAY): self.fill()
