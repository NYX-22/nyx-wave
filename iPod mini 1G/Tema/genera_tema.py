#!/usr/bin/env python3
"""Genera i due temi NYX (Chiaro e Scuro) per iPod mini 1G, 138x110 a 4 grigi.
Lo scuro e' il chiaro con lo schermo invertito dal suo controllore.
Uso: genera_tema.py <cartella .rockbox>"""
import os, struct, sys

SBS = '''%wd
%Fl(2,10-Inter-Medium.fnt)
%Fl(3,12-Inter-SemiBold.fnt)
# Titolo, batteria e riga
%V(4,0,100,15,3)%Vf(0)%Vb(3)
%s%al%?if(%cs, =, 1)<NYX Wave|%Lt>
%V(104,2,32,13,2)%Vf(0)%Vb(3)
%ar%?mh<HOLD|%bl%%>
%V(0,15,138,1,-)%Vf(0)%Vb(3)
%dr(0,0,138,1,0)
# Elenchi
%Vi(-,1,17,137,93,1)%Vf(0)%Vb(3)
'''
WPS = '''%wd
%Fl(2,10-Inter-Medium.fnt)
%Fl(3,12-Inter-SemiBold.fnt)
%Fl(5,11-Inter-SemiBold.fnt)
%?C<%Vd(art)|%Vd(noart)>
%V(4,2,70,13,2)%Vf(0)%Vb(3)
%al%?mp<|%pp / %pe|%Sx(Pause)|%pp / %pe|%pp / %pe>
%V(74,2,62,13,2)%Vf(0)%Vb(3)
%ar%?mh<HOLD  >%bl%%
%V(0,15,138,1,-)%Vf(0)%Vb(3)
%dr(0,0,138,1,0)
%Vl(art,4,21,56,56,-)%Vf(0)%Vb(3)
%Cl(0,0,56,56,c,c)
%Cd
%Vl(noart,4,21,56,56,-)%Vf(0)%Vb(3)
%x(L,logo.bmp,0,0)
%V(65,18,72,15,3)%Vf(0)%Vb(3)
%s%al%?it<%it|%fn>
%V(65,33,72,14,5)%Vf(0)%Vb(3)
%s%al%?ia<%ia|%?iA<%iA|%d(2)>>
%V(65,46,72,13,2)%Vf(1)%Vb(3)
%s%al%?id<%id|%d(1)>
# Da 64,61 a 137,81 disegna il firmware (nyx_playing.c): i comandi
%V(4,88,130,6,-)%Vf(0)%Vb(3)
%xl(T,binario.bmp,0,0)
%pb(0,0,130,6,riempi.bmp,backdrop,T)
%V(4,96,130,13,2)%Vf(0)%Vb(3)
%al%pc%ac%pv%ar-%pr
'''
CFG = '''# Tema NYX @VER
wps: /.rockbox/wps/NYX-@VER.wps
sbs: /.rockbox/wps/NYX-@VER.sbs
font: /.rockbox/fonts/11-Inter-Medium.fnt
statusbar: off
iconset: -
viewers iconset: -
show icons: on
scrollbar: right
scrollbar width: 3
list padding: 1
list separator height: off
selector type: bar (inverse)
invert: @INV
ui viewport: -
'''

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

NERO, BIANCO = (0, 0, 0), (255, 255, 255)

def riquadro(dst, n):
    """Per i brani senza copertina: un bordo con il logo NYX al centro"""
    raw = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Firmware/Grafica/logo_alpha_110x110.raw'), 'rb').read()
    m = round(n * .68); k = 110 / m; o = (n - m) // 2
    def f(x, y):
        if x in (0, n - 1) or y in (0, n - 1): return NERO
        x -= o; y -= o
        if not (0 <= x < m and 0 <= y < m): return BIANCO
        a = sum(raw[int((y + (v + .5) / 5) * k) * 110 + int((x + (u + .5) / 5) * k)] for v in range(5) for u in range(5)) / 6375
        return NERO if a > .5 else BIANCO
    bmp(dst, n, n, f)

def main(rb):
    for d in ('wps', 'themes'): os.makedirs(os.path.join(rb, d), exist_ok=True)
    fuori, dentro = tondo(130, 6, 3), tondo(128, 4, 2)
    def riempi(x, y): return NERO if fuori(x, y) >= .5 else BIANCO
    def binario(x, y): return BIANCO if 0 < x < 129 and 0 < y < 5 and dentro(x - 1, y - 1) >= .5 else riempi(x, y)
    for ver, inv in (('Chiaro', 'off'), ('Scuro', 'on')):
        base = f'NYX-{ver}'; d = os.path.join(rb, 'wps', base)
        riquadro(d + '/logo.bmp', 56); bmp(d + '/binario.bmp', 130, 6, binario); bmp(d + '/riempi.bmp', 130, 6, riempi)
        for t, p in ((SBS, f'wps/{base}.sbs'), (WPS, f'wps/{base}.wps'), (CFG, f'themes/{base}.cfg')):
            open(os.path.join(rb, p), 'w', newline='\n').write(t.replace('@VER', ver).replace('@INV', inv))

if __name__ == '__main__': main(sys.argv[1])
