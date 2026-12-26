#!/usr/bin/env python3
"""Converte Inter (licenza SIL OFL) nei caratteri sfumati (.fnt RB12, 4 bit) di Rockbox.
Uso: genera_caratteri.py <cartella fonts>   (serve libfreetype.so.6, nessun altro pacchetto)"""
import ctypes as C, os, struct, sys
SRC = '/usr/share/fonts/opentype/inter/'
# nome del file: (sorgente, dimensione, sopra la base, sotto la base)
TAGLI = {
    '10-Inter-Medium':    ('Inter-Medium', 10, 10, 3),
    '12-Inter-Medium':    ('Inter-Medium', 12, 12, 3),
    '12-Inter-SemiBold':  ('Inter-SemiBold', 12, 12, 3),
    '14-Inter-Medium':    ('Inter-Medium', 14, 14, 3),
    '14-Inter-SemiBold':  ('Inter-SemiBold', 14, 14, 3),
    '18-Inter-Bold':      ('InterDisplay-Bold', 19, 18, 4),
    '26-Inter-Bold':      ('InterDisplay-Bold', 27, 26, 6),
}
CARATTERI = [*range(0x20, 0x7F), *range(0xA0, 0x180), 0x192, *range(0x218, 0x21C), *range(0x386, 0x3CF),
             *range(0x400, 0x460), 0x1E9E, *range(0x2010, 0x2016), *range(0x2018, 0x201F), 0x2020, 0x2022, 0x2026,
             0x2032, 0x2033, 0x2039, 0x203A, 0x20AC, 0x2116, 0x2122]
VUOTO = 0x7F        # qui sta il segno per i caratteri che mancano

L, P, I, U, S, H = C.c_long, C.c_void_p, C.c_int, C.c_uint, C.c_short, C.c_ushort
class Bitmap(C.Structure):
    _fields_ = [('rows', U), ('width', U), ('pitch', I), ('buffer', P), ('grays', H), ('mode', C.c_ubyte), ('pm', C.c_ubyte), ('pal', P)]
class Slot(C.Structure):
    _fields_ = [('lib', P), ('face', P), ('next', P), ('index', U), ('gen', P * 2), ('metrics', L * 8), ('lin', L * 2),
                ('advance', L * 2), ('format', I), ('bitmap', Bitmap), ('left', I), ('top', I)]
class Face(C.Structure):
    _fields_ = [('a', L * 5), ('family', C.c_char_p), ('style', C.c_char_p), ('nfix', I), ('sizes', P), ('ncm', I), ('cms', P),
                ('gen', P * 2), ('bbox', L * 4), ('upem', H), ('asc', S), ('desc', S), ('h', S), ('maw', S), ('mah', S),
                ('up', S), ('ut', S), ('glyph', C.POINTER(Slot))]
ft = C.CDLL('libfreetype.so.6'); lib = P(); assert ft.FT_Init_FreeType(C.byref(lib)) == 0
ft.FT_New_Face.argtypes = [P, C.c_char_p, L, C.POINTER(C.POINTER(Face))]
ft.FT_Get_Char_Index.argtypes = [P, C.c_ulong]; ft.FT_Load_Glyph.argtypes = [P, U, C.c_int32]; ft.FT_Set_Pixel_Sizes.argtypes = [P, U, U]
RENDER, LIGHT = 4, 1 << 16

def converti(dst, sorgente, px, su, giu):
    face = C.POINTER(Face)(); assert ft.FT_New_Face(lib, (SRC + sorgente + '.otf').encode(), 0, C.byref(face)) == 0
    assert ft.FT_Set_Pixel_Sizes(face, 0, px) == 0
    alto, dati, dove = su + giu, bytearray(), {}
    for code in [VUOTO] + CARATTERI:
        gi = 0 if code == VUOTO else ft.FT_Get_Char_Index(face, code)
        if code != VUOTO and not gi: continue
        assert ft.FT_Load_Glyph(face, gi, RENDER | LIGHT) == 0
        g = face.contents.glyph.contents; b = g.bitmap
        sx = max(g.left, 0); w = max((g.advance[0] + 32) >> 6, sx + b.width, 1)
        celle = bytearray(b'\x0f' * (w * alto))         # 15 = trasparente, 0 = pieno
        src = C.string_at(b.buffer, b.rows * b.pitch) if b.rows else b''
        for r in range(b.rows):
            y = su - g.top + r
            if 0 <= y < alto:
                for x in range(b.width): celle[y * w + sx + x] = 15 - (src[r * b.pitch + x] + 8) // 17
        if len(celle) & 1: celle.append(15)
        dove[code] = (len(dati), w)
        dati += bytes(celle[k] | celle[k + 1] << 4 for k in range(0, len(celle), 2))
    primo, n = 0x20, max(dove) - 0x20 + 1
    tab = [dove.get(primo + k, dove[VUOTO]) for k in range(n)]
    lungo = len(dati) >= 0xFFDB
    with open(dst, 'wb') as f:
        f.write(b'RB12' + struct.pack('<4H6I', max(w for _, w in tab), alto, su, 1, primo, VUOTO, n, len(dati), n, n))
        f.write(dati + bytes(-len(dati) % (4 if lungo else 2)))
        f.write(struct.pack(f'<{n}{"I" if lungo else "H"}', *(o for o, _ in tab)) + bytes(w for _, w in tab))
    print(os.path.basename(dst), len(dove), 'segni', os.path.getsize(dst), 'byte')

os.makedirs(sys.argv[1], exist_ok=True)
for nome, t in TAGLI.items(): converti(os.path.join(sys.argv[1], nome + '.fnt'), *t)
open(os.path.join(sys.argv[1], 'Inter-LICENZA.txt'), 'w').write(open('/usr/share/doc/fonts-inter/copyright').read())
