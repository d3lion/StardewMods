"""Dibuja el armario (assets/armario.png, 32 x 48). Uso: python armario.py. Solo necesita Python."""
import struct
import zlib
from pathlib import Path

W, H = 32, 48
px = {}
# Madera del juego: contorno, sombra, base, luz y brillo.
K, D, B, L, S = (76, 32, 28), (124, 54, 26), (172, 86, 32), (212, 126, 48), (244, 176, 88)
ORO, ORO2 = (255, 214, 92), (196, 128, 40)
VIDRIO = [(84, 140, 172), (116, 180, 204), (170, 220, 232), (226, 248, 250)]


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px[x, y] = c


def marco(x0, y0, x1, y1, borde, base, luz, sombra):
    """Pieza de madera con la luz arriba a la izquierda."""
    rect(x0, y0, x1, y1, borde)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, base)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, luz)
    rect(x0 + 1, y0 + 1, x0 + 1, y1 - 1, luz)
    rect(x0 + 2, y1 - 1, x1 - 1, y1 - 1, sombra)
    rect(x1 - 1, y0 + 2, x1 - 1, y1 - 1, sombra)


# Copete curvo con una percha dorada.
for i, (a, b) in enumerate([(12, 19), (9, 22), (6, 25), (4, 27)]):
    rect(a, 1 + i, b, 1 + i, K)
    if i: rect(a + 1, 1 + i, b - 1, 1 + i, S if i == 1 else L)
for x, y in [(15, 2), (16, 2), (16, 3)]: px[x, y] = ORO
for x in range(12, 20): px[x, 4] = ORO2
# Cornisa, cuerpo y patas.
marco(0, 5, 31, 9, K, L, S, B)
rect(1, 10, 30, 43, K)
rect(2, 10, 29, 42, D)
rect(2, 10, 29, 10, (92, 40, 26))
marco(0, 41, 31, 45, K, B, L, D)
for x in (1, 27): rect(x, 45, x + 3, 47, K); rect(x + 1, 45, x + 2, 46, D)
# Puerta izquierda: dos paneles de madera con vetas.
marco(3, 11, 15, 33, K, B, L, D)
for y0, y1 in ((13, 21), (23, 31)):
    rect(5, y0, 13, y1, D); rect(6, y0 + 1, 13, y1, L); rect(6, y0 + 1, 12, y1 - 1, B)
    for x, y in [(8, y0 + 2), (8, y0 + 3), (8, y0 + 4), (10, y0 + 5), (10, y0 + 6), (11, y0 + 3)]: px[x, y] = D
# Puerta derecha: espejo de cuerpo entero.
marco(16, 11, 28, 33, K, B, L, D)
rect(18, 13, 26, 31, K)
for y in range(14, 31):
    for x in range(19, 26):
        d = (x - 19) + (y - 14)
        px[x, y] = VIDRIO[3] if d in (5, 6, 14) else VIDRIO[2] if d in (4, 7, 13, 15) else VIDRIO[1] if d < 12 else VIDRIO[0]
# Tiradores.
for x in (14, 17):
    px[x, 22] = ORO; px[x, 23] = ORO; px[x, 24] = ORO2
# Dos cajones.
for x0, x1 in ((3, 15), (16, 28)):
    marco(x0, 34, x1, 40, K, B, L, D)
    c = (x0 + x1) // 2
    rect(c - 1, 37, c + 1, 37, ORO); rect(c - 1, 38, c + 1, 38, ORO2)


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


filas = b"".join(b"\0" + b"".join(bytes((*px[x, y], 255)) if (x, y) in px else b"\0\0\0\0" for x in range(W)) for y in range(H))
destino = Path(__file__).parent.parent / "assets"
destino.mkdir(exist_ok=True)
(destino / "armario.png").write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
                                      + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
