"""Dibuja el armario (assets/armario.png, 32 x 48). Solo necesita Python.

Uso: python armario.py [cristal | madera | doble] [archivo.png]
"""
import struct
import sys
import zlib
from pathlib import Path

W, H = 32, 48
MODELO = sys.argv[1] if len(sys.argv) > 1 else "madera"
px = {}
K = (38, 18, 12)
M = [(66, 34, 18), (94, 54, 26), (122, 74, 36), (156, 98, 48), (194, 124, 62), (232, 160, 92)]   # madera
A = [(30, 72, 68), (70, 114, 122), (88, 134, 136), (112, 156, 154), (164, 200, 192)]              # cristal
H0, H1, H2 = (30, 26, 36), (72, 66, 82), (176, 170, 184)                                         # hierro


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): px[x, y] = c


def espejo(x, y, c):
    px[x, y] = c; px[31 - x, y] = c


def cerco(x0, y0, x1, y1, luz, fondo, sombra, redondo=False):
    """Panel rehundido: moldura clara alrededor y sombra por dentro, arriba y a la izquierda."""
    rect(x0, y0, x1, y1, luz); rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fondo)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, sombra); rect(x0 + 1, y0 + 1, x0 + 1, y1 - 1, sombra)
    if redondo:
        for x, y in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)): px[x, y] = M[0]
        for x, y in ((x0 + 1, y0 + 1), (x1 - 1, y0 + 1), (x0 + 1, y1 - 1), (x1 - 1, y1 - 1)): px[x, y] = luz


def tirador(x, y):
    rect(x, y, x + 1, y + 2, H0); px[x, y] = H1; px[x + 1, y] = H2


# Tablero de arriba.
rect(1, 0, 30, 13, K); rect(2, 1, 29, 12, M[4]); rect(2, 1, 29, 1, M[5]); rect(2, 1, 2, 12, M[5]); rect(29, 2, 29, 12, M[3])
rect(4, 3, 27, 12, M[3]); rect(5, 4, 26, 12, M[4])

# Copete tallado: un arco escalonado con una concha en medio y dos volutas.
CIMA = [11, 10, 10, 9, 9, 8, 8, 8, 7, 7, 6, 6, 5, 5, 5, 5]
for x, y in enumerate(CIMA):
    for xx in (x, 31 - x):
        px[xx, y - 1] = K; px[xx, y] = M[5]; rect(xx, y + 1, xx, 13, M[1]); px[xx, y + 1] = M[2]
for y in range(7, 13):
    for x in range(10, 16):
        d = ((15.5 - x) ** 2 + (13 - y) ** 2 * 1.1) ** .5
        if d < 5.9: espejo(x, y, M[3] if d < 1.6 else M[0] if d < 2.4 else M[4] if d < 3.5 else M[0] if d < 4.4 else M[3])
for x, y in ((6, 10), (5, 11), (7, 11), (6, 12), (3, 12), (8, 12)): espejo(x, y, M[3])
espejo(6, 11, M[5]); espejo(5, 12, M[0]); espejo(7, 12, M[0]); espejo(9, 10, M[3]); espejo(2, 12, M[2])

# Moldura.
rect(0, 13, 31, 17, K); rect(1, 13, 30, 13, M[0]); rect(1, 14, 30, 14, M[4]); rect(1, 15, 30, 15, M[3]); rect(1, 16, 30, 16, M[2])
px[1, 14] = M[5]

# Cuerpo y zócalo.
rect(1, 17, 30, 45, K); rect(2, 18, 29, 44, M[1]); rect(2, 18, 2, 44, M[2]); rect(3, 18, 3, 42, M[0]); rect(28, 18, 28, 42, M[0]); rect(29, 18, 29, 44, M[1])
rect(0, 35, 31, 45, K); rect(1, 36, 30, 44, M[1]); rect(1, 36, 1, 44, M[4]); rect(30, 36, 30, 44, M[3]); rect(3, 35, 3, 42, M[0]); rect(28, 35, 28, 42, M[0]); rect(2, 35, 2, 43, M[2])
rect(1, 43, 30, 43, M[4]); rect(1, 44, 30, 44, M[3]); px[1, 43] = M[5]
rect(4, 18, 27, 42, M[0]); rect(4, 18, 27, 18, K)
rect(0, 45, 31, 45, K); rect(2, 46, 29, 46, K); rect(5, 47, 26, 47, (*K, 110))
for x in (1, 2, 3): espejo(x, 45, M[2])
espejo(1, 46, M[1]); espejo(2, 46, K); espejo(1, 47, K); espejo(2, 47, K); espejo(0, 46, K)

if MODELO == "cristal":
    for x0 in (4, 17):
        cerco(x0, 19, x0 + 10, 41, M[3], A[2], A[0]); rect(x0 + 9, 20, x0 + 9, 40, A[0]); rect(x0 + 1, 40, x0 + 9, 40, A[0])
        # Baldas que se adivinan detrás y un reflejo en diagonal.
        for y in (26, 33): rect(x0 + 2, y, x0 + 8, y + 1, A[1])
        for y in range(21, 40):
            for x in range(x0 + 2, x0 + 9):
                d = (x - x0) + (y - 21)
                if d in (7, 8, 9) or d == 11: px[x, y] = A[3]
        rect(x0 + 2, 21, x0 + 8, 21, A[3]); px[x0 + 2, 22] = A[4]; px[x0 + 2, 23] = A[4]; px[x0 + 3, 22] = A[4]
    rect(15, 18, 16, 42, K); tirador(13, 30); tirador(17, 30); px[17, 30], px[18, 30] = H2, H1
elif MODELO == "madera":
    for x0 in (4, 17): cerco(x0, 19, x0 + 10, 41, M[3], M[1], M[0], True)
    rect(15, 18, 16, 42, K); tirador(13, 30); tirador(17, 30); px[17, 30], px[18, 30] = H2, H1
else:
    rect(0, 25, 31, 34, K); rect(1, 26, 30, 34, M[1]); rect(1, 26, 1, 34, M[4]); rect(30, 26, 30, 34, M[3]); rect(3, 25, 28, 34, M[0])
    for x0 in (4, 17): cerco(x0, 19, x0 + 10, 30, M[3], M[1], M[0], True); cerco(x0, 35, x0 + 10, 41, M[3], M[1], M[0])
    rect(15, 18, 16, 42, K); rect(1, 31, 30, 34, K); rect(1, 32, 30, 32, M[4]); rect(1, 33, 30, 33, M[3])
    for y in (24, 37): tirador(12, y); tirador(18, y); px[18, y], px[19, y] = H2, H1


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


def color(x, y):
    c = px.get((x, y), (0, 0, 0, 0))
    return bytes(c if len(c) == 4 else (*c, 255))


filas = b"".join(b"\0" + b"".join(color(x, y) for x in range(W)) for y in range(H))
destino = Path(sys.argv[2]) if len(sys.argv) > 2 else Path(__file__).parent.parent / "assets" / "armario.png"
destino.write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
                    + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
