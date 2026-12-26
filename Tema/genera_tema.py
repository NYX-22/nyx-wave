#!/usr/bin/env python3
"""Genera i due temi NYX (Chiaro e Scuro) per iPod Video 320x240.
Uso: genera_tema.py <cartella .rockbox> <icons/tango_icons.16x16.bmp>"""
import os, struct, sys

# fondo, testo, secondario, accento, binario, mini-player, riquadro senza copertina, logo nel riquadro, toni icone (min, max)
TEMI = {
    'Scuro':  ('000000', 'FFFFFF', '98989D', 'FF375F', '3A3A3C', '18181B', '28282C', '8E8E93', 120, 255),
    'Chiaro': ('FFFFFF', '000000', '6E6E73', 'FA2D55', 'D6D6D6', 'EFEFEF', 'E7E7E7', 'A0A0A6', 40, 130),
}
ART, MINI = 144, 28

SBS = '''%wd
%Fl(2,12-Inter-SemiBold.fnt)
%Fl(3,18-Inter-Bold.fnt)
%Fl(4,12-Inter-Medium.fnt)
%?mp<%VI(full)|%VI(mini)%Vd(bar)|%VI(mini)%Vd(bar)|%VI(mini)%Vd(bar)|%VI(mini)%Vd(bar)>
%?mp<|%?C<%Vd(art)|%Vd(noart)>|%?C<%Vd(art)|%Vd(noart)>|%?C<%Vd(art)|%Vd(noart)>|%?C<%Vd(art)|%Vd(noart)>>
# Titolo grande, ora e batteria
%V(12,5,204,22,3)%Vf(@TXT)%Vb(@BG)
%s%al%?if(%cs, =, 1)<NYX Wave|%Lt>
%V(218,9,92,15,2)%Vf(@DIM)%Vb(@BG)
%ar%?mh<HOLD  >%cH:%cM  %bl%%
# Elenchi: a tutto schermo, o sopra il mini-player
%Vi(full,6,31,308,209,1)%Vf(@TXT)%Vb(@BG)
%Vi(mini,6,31,308,168,1)%Vf(@TXT)%Vb(@BG)
# Mini-player
%Vl(bar,6,201,308,37,-)%Vf(@TXT)%Vb(@BG)
%x(M,barra.bmp,0,0)
%Vl(art,11,205,28,28,-)%Vf(@TXT)%Vb(@BAR)
%Cl(0,0,28,28,c,c)
%Cd
%Vl(noart,11,205,28,28,-)%Vf(@TXT)%Vb(@BAR)
%x(L,mini.bmp,0,0)
%Vl(bar,47,204,206,15,2)%Vf(@TXT)%Vb(@BAR)
%s%al%?it<%it|%fn>
%Vl(bar,47,219,206,15,4)%Vf(@DIM)%Vb(@BAR)
%s%al%?ia<%ia|%?iA<%iA|%d(2)>>
%Vl(bar,256,212,48,15,4)%Vf(@DIM)%Vb(@BAR)
%ar%?mp<|-%pr|%Sx(Pause)|-%pr|-%pr>
'''
WPS = '''%wd
%Fl(2,12-Inter-SemiBold.fnt)
%Fl(3,18-Inter-Bold.fnt)
%Fl(5,14-Inter-SemiBold.fnt)
%Fl(6,12-Inter-Medium.fnt)
%?C<%Vd(art)|%Vd(noart)>
%V(14,9,150,15,2)%Vf(@DIM)%Vb(@BG)
%al%?mp<|%pp / %pe|%Sx(Pause)|%pp / %pe|%pp / %pe>
%V(188,9,122,15,2)%Vf(@DIM)%Vb(@BG)
%ar%?mh<HOLD  >%cH:%cM  %bl%%
%Vl(art,14,34,144,144,-)%Vf(@TXT)%Vb(@BG)
%Cl(0,0,144,144,c,c)
%Cd
%Vl(noart,14,34,144,144,-)%Vf(@TXT)%Vb(@BG)
%x(L,logo.bmp,0,0)
%V(170,33,140,22,3)%Vf(@TXT)%Vb(@BG)
%s%al%?it<%it|%fn>
%V(170,56,140,17,5)%Vf(@ACC)%Vb(@BG)
%s%al%?ia<%ia|%?iA<%iA|%d(2)>>
%V(170,75,140,15,6)%Vf(@DIM)%Vb(@BG)
%s%al%?id<%id|%d(1)>
# Da 170,98 a 310,178 disegna il firmware (nyx_playing.c): prossimo brano e comandi
%V(14,194,296,6,-)%Vf(@TXT)%Vb(@BG)
%xl(T,binario.bmp,0,0)
%pb(0,0,296,6,riempi.bmp,backdrop,T)
%V(14,205,296,15,6)%Vf(@DIM)%Vb(@BG)
%al%pc%ac%pv dB%ar-%pr
'''
CFG = '''# Tema NYX @VER
wps: /.rockbox/wps/NYX-@VER.wps
sbs: /.rockbox/wps/NYX-@VER.sbs
font: /.rockbox/fonts/14-Inter-Medium.fnt
statusbar: off
backdrop: -
iconset: /.rockbox/icons/nyx_@VER.bmp
viewers iconset: -
show icons: on
scrollbar: right
scrollbar width: 4
list padding: 11
list separator height: off
selector type: bar (color)
foreground color: @TXT
background color: @BG
line selector start color: @ACC
line selector end color: @ACC
line selector text color: FFFFFF
ui viewport: -
'''

def rgb(c): return tuple(int(c[i:i+2], 16) for i in (0, 2, 4))
def misto(a, b, k): return tuple(round(x * k + y * (1 - k)) for x, y in zip(a, b))

def icone_grigie(src, dst, lo, hi):
    """Icone di serie in toni di grigio tra lo e hi, stessa trasparenza."""
    b = bytearray(open(src, 'rb').read())
    off = struct.unpack_from('<I', b, 10)[0]; w, h = struct.unpack_from('<ii', b, 18)
    assert struct.unpack_from('<H', b, 28)[0] == 32
    for i in range(off, off + w * abs(h) * 4, 4):
        g = (b[i] * 11 + b[i+1] * 59 + b[i+2] * 30) // 100
        b[i] = b[i+1] = b[i+2] = lo + g * (hi - lo) // 255
    open(dst, 'wb').write(b)

def bmp(dst, w, h, punto):
    """BMP a 24 bit; punto(x, y) -> (r, g, b)"""
    px = bytearray()
    for y in reversed(range(h)):
        riga = b''.join(bytes(punto(x, y)[::-1]) for x in range(w))
        px += riga + bytes(-len(riga) % 4)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    open(dst, 'wb').write(b'BM' + struct.pack('<IHHIIiiHHIIiiII', 54 + len(px), 0, 0, 54, 40, w, h, 1, 24, 0, len(px), 2835, 2835, 0, 0) + px)

def tondo(w, h, r, dx=True):
    """Quanto un punto sta dentro il rettangolo dagli angoli tondi (0-1)"""
    def f(x, y):
        cx = max(r - x - .5, x + .5 - (w - r) if dx else 0, 0); cy = max(r - y - .5, y + .5 - (h - r), 0)
        return min(1, max(0, r + .5 - (cx * cx + cy * cy) ** .5)) if cx and cy else 1
    return f

_raw = None
def riquadro(dst, n, r, bg, tile, segno, quota):
    """Riquadro per i brani senza copertina, con il logo NYX al centro"""
    global _raw
    _raw = _raw or open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Grafica/logo_alpha_110x110.raw'), 'rb').read()
    m = round(n * quota); k = 110 / m; o = (n - m) // 2; dentro = tondo(n, n, r)
    def a(x, y):
        x -= o; y -= o
        if not (0 <= x < m and 0 <= y < m): return 0
        return sum(_raw[int((y + (v + .5) / 5) * k) * 110 + int((x + (u + .5) / 5) * k)] for v in range(5) for u in range(5)) / 6375
    bmp(dst, n, n, lambda x, y: misto(misto(segno, tile, a(x, y)), bg, dentro(x, y)))

def main(rb, ico):
    for d in ('wps', 'themes', 'icons'): os.makedirs(os.path.join(rb, d), exist_ok=True)
    for ver, (bg, txt, dim, acc, track, bar, tile, segno, lo, hi) in TEMI.items():
        icone_grigie(ico, os.path.join(rb, f'icons/nyx_{ver}.bmp'), lo, hi)
        base = f'NYX-{ver}'; d = os.path.join(rb, 'wps', base); B = rgb(bg)
        riquadro(d + '/logo.bmp', ART, 10, B, rgb(tile), rgb(segno), .62)
        riquadro(d + '/mini.bmp', MINI, 5, rgb(bar), rgb(tile), rgb(segno), .8)
        for nome, w, h, r, c, dx in (('barra', 308, 37, 11, bar, True), ('binario', 296, 6, 3, track, True), ('riempi', 296, 6, 3, acc, True)):
            t = tondo(w, h, r, dx); bmp(f'{d}/{nome}.bmp', w, h, lambda x, y: misto(rgb(c), B, t(x, y)))
        sub = {'@ACC': acc, '@BG': bg, '@TXT': txt, '@DIM': dim, '@BAR': bar, '@VER': ver}
        for t, p in ((SBS, f'wps/{base}.sbs'), (WPS, f'wps/{base}.wps'), (CFG, f'themes/{base}.cfg')):
            for k, v in sub.items(): t = t.replace(k, v)
            open(os.path.join(rb, p), 'w', newline='\n').write(t)

if __name__ == '__main__': main(*sys.argv[1:3])
