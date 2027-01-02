"""Dibuja el ascensor atascado, el arreglado y el icono (assets/ascensor.png, 64 x 48). Uso: python ascensor.py. Solo necesita Python."""
import struct
import zlib
from pathlib import Path

W, H = 64, 48
px = {}
K, D, B, M, L, S = (40, 18, 20), (84, 42, 28), (128, 70, 32), (172, 106, 40), (214, 152, 66), (246, 206, 122)  # madera
k, d, m, l, s = (34, 24, 26), (84, 66, 62), (128, 104, 90), (172, 144, 116), (216, 194, 160)                     # metal
HUESO, HUECO = (232, 214, 178), (70, 40, 44)
CALAVERA = [".hhhhh.", "hhhhhhh", "hoohooh", "hoohooh", "hhhohhh", ".hhhhh.", ".hohoh."]


def caja(x, y, w, h, c):
    for j in range(h):
        for i in range(w): px[x + i, y + j] = c


def calavera(x, y, hueso, hueco):
    for j, fila in enumerate(CALAVERA):
        for i, c in enumerate(fila):
            if c != ".": px[x + i, y + j] = hueso if c == "h" else hueco


def ascensor(o, roto):
    # Lámpara sobre el dintel: apagada o encendida.
    caja(o + 9, 1, 6, 1, K); caja(o + 8, 2, 8, 1, K); caja(o + 9, 2, 6, 1, M); caja(o + 7, 3, 10, 1, K); caja(o + 8, 3, 8, 1, B)
    luz = [(88, 78, 84), (122, 110, 112), (88, 78, 84)] if roto else [(255, 214, 112), (255, 250, 214), (255, 226, 140)]
    for j, c in enumerate(luz):
        caja(o + 8, 4 + j, 8, 1, K); caja(o + 9, 4 + j, 6, 1, c)
    if not roto: caja(o + 11, 5, 2, 1, (255, 255, 255))
    # Dintel de madera con clavos.
    caja(o, 7, 24, 7, K); caja(o + 1, 8, 22, 1, L); caja(o + 1, 9, 22, 3, M); caja(o + 1, 12, 22, 1, D)
    for i in (4, 5, 9, 15, 20): px[o + i, 10] = B
    for i in (2, 21): px[o + i, 9] = S; px[o + i, 11] = D
    # Postes.
    for x in (0, 20):
        caja(o + x, 14, 4, 28, K); caja(o + x + 1, 14, 1, 28, L); caja(o + x + 2, 14, 1, 28, B)
        for y in (19, 27, 35): px[o + x + 1, y] = M; px[o + x + 2, y] = D
    # Dos puertas de metal.
    caja(o + 4, 14, 16, 28, k)
    for x, ancho in ((4, 7), (12, 7)):
        caja(o + x + (x > 4), 15, ancho, 26, m)
        caja(o + x + (x > 4), 15, 1, 26, l); caja(o + x + (x > 4) + ancho - 1, 15, 1, 26, d)
        caja(o + x + (x > 4), 15, ancho, 1, d); caja(o + x + (x > 4), 39, ancho, 2, d)
        for y in (30, 34): caja(o + x + (x > 4) + 1, y, ancho - 2, 1, d); caja(o + x + (x > 4) + 1, y + 1, ancho - 2, 1, l)
    calavera(o + 8, 19, HUESO if not roto else (150, 132, 118), HUECO)
    # Escalón.
    caja(o, 42, 24, 6, K); caja(o + 1, 43, 22, 1, L); caja(o + 1, 44, 22, 1, B); caja(o + 1, 46, 22, 1, D)
    if roto:
        # Dos tablones cruzados, polvo y óxido.
        for t in range(22):
            for (x, y) in ((1 + t, 18 + t * 15 // 21), (1 + t, 33 - t * 15 // 21)):
                px[o + x, y - 1] = K; px[o + x, y] = S if t % 7 == 3 else L; px[o + x, y + 1] = M; px[o + x, y + 2] = B; px[o + x, y + 3] = K
        for (x, y) in ((2, 20), (21, 34), (2, 34), (21, 20)): px[o + x, y] = s
    else:
        # Panel de botones en el poste derecho.
        caja(o + 20, 22, 4, 8, K); caja(o + 21, 23, 2, 6, d)
        px[o + 21, 24] = (110, 226, 150); px[o + 22, 24] = (64, 150, 104); px[o + 21, 27] = (246, 150, 70); px[o + 22, 27] = (176, 84, 44)


ascensor(0, True)
ascensor(24, False)
# Icono de la tienda: la puerta con su calavera.
x = 48
caja(x + 1, 0, 14, 16, K); caja(x + 2, 1, 12, 1, S); caja(x + 2, 2, 12, 1, M)
caja(x + 2, 3, 1, 12, L); caja(x + 13, 3, 1, 12, B); caja(x + 3, 3, 10, 11, k); caja(x + 2, 14, 12, 1, M)
caja(x + 4, 4, 8, 10, m); caja(x + 4, 4, 1, 10, l); caja(x + 11, 4, 1, 10, d); caja(x + 4, 13, 8, 1, d)
calavera(x + 4, 5, HUESO, HUECO)

filas = b"".join(b"\0" + b"".join(bytes(px[i, j]) + b"\xff" if (i, j) in px else b"\0\0\0\0" for i in range(W)) for j in range(H))
trozo = lambda t, c: struct.pack(">I", len(c)) + t + c + struct.pack(">I", zlib.crc32(t + c))
destino = Path(__file__).resolve().parent.parent / "assets" / "ascensor.png"
destino.write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0)) + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))