"""Dibuja el armario (assets/armario.png, 32 x 48). Uso: python armario.py. Solo necesita Python."""
import struct
import zlib
from pathlib import Path

W, H = 32, 48
px = {}
# Madera de cerezo: contornos y sombras tiran a morado y las luces a amarillo, como en el juego.
K = (62, 24, 32)
M = [(92, 38, 34), (128, 56, 32), (166, 80, 34), (200, 110, 44), (230, 150, 66), (250, 192, 104)]
ORO, ORO1, ORO2 = (255, 240, 160), (252, 204, 80), (200, 124, 40)
A = [(60, 92, 148), (92, 148, 196), (144, 200, 228), (200, 236, 244), (244, 255, 252)]
R = [(112, 24, 52), (168, 40, 60), (216, 76, 76), (244, 136, 112)]
C = [(188, 140, 112), (228, 196, 148), (252, 232, 188)]


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): px[x, y] = c


def marco(x0, y0, x1, y1, borde, base, luz, sombra):
    """Pieza con la luz arriba a la izquierda."""
    rect(x0, y0, x1, y1, borde)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, base)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, luz); rect(x0 + 1, y0 + 1, x0 + 1, y1 - 1, luz)
    rect(x0 + 2, y1 - 1, x1 - 1, y1 - 1, sombra); rect(x1 - 1, y0 + 2, x1 - 1, y1 - 1, sombra)


def letras(x, y, filas, pal):
    for j, fila in enumerate(filas):
        for i, c in enumerate(fila):
            if c != ".": px[x + i, y + j] = pal[c]


# Sombrerera con lazo y sombrero de paja sobre el armario.
letras(3, 0, ["...RR.RR...", "..KKKRKKKK.", ".KcCCRCCbbK", ".KKKKKKKKKK", "..KcCRCbbK.", "..KcCRCbbK.", "..KcCRCbbK."],
       {"K": K, "R": R[2], "c": C[2], "C": C[1], "b": C[0]})
letras(16, 0, ["....KKKKK....", "...KyYyyoK...", "...KyYyyoK...", "...KrRrrdK...", ".KKKyyyyoKKK.", "KyYYyyyyyyooK"],
       {"K": K, "y": M[4], "Y": (255, 224, 140), "o": M[3], "r": R[1], "R": R[2], "d": R[0]})

# Cornisa en dos molduras.
marco(0, 6, 31, 9, K, M[4], M[5], M[2]); marco(1, 9, 30, 11, K, M[3], M[3], M[3])
for x in range(3, 29, 3): px[x, 10] = M[1]
# Cuerpo, con el lado derecho en sombra.
rect(1, 12, 30, 43, K); rect(2, 12, 29, 42, M[2]); rect(2, 12, 2, 42, M[4]); rect(28, 12, 29, 42, M[1]); rect(2, 12, 29, 12, M[0])

# Dos puertas con el panel rematado en arco: la izquierda tallada, la derecha con espejo.
for x0 in (3, 16):
    marco(x0, 12, x0 + 12, 33, K, M[3], M[5], M[1])
    for y in range(14, 32):
        m = {14: 3, 15: 1}.get(y, 0)
        a, b = x0 + 2 + m, x0 + 10 - m
        rect(a, y, b, y, M[0] if x0 == 3 else K)
        if y in (14, 31): continue
        for x in range(a + 1, b):
            if x0 == 3: px[x, y] = M[1] if x == a + 1 else M[3] if x == b - 1 else M[2]
            else:
                d = (x - 18) + (y - 14)
                px[x, y] = A[4] if d in (7, 8) else A[3] if d in (6, 9, 14) else A[2] if d < 6 or d in (10, 13, 15) else A[1] if d < 20 else A[0]
# Talla: una flor con tallo y hojas.
letras(5, 17, ["...L...", "..LGL..", ".LGOGL.", "..LGL..", "...L...", ".D.L.D.", ".LDLDL.", "..LLL..", "...L...", "...L...", "..DLD..", "...D..."],
       {"L": M[4], "G": ORO1, "O": R[2], "D": M[0]})
# Tiradores y bisagras de latón.
for x in (13, 18): px[x, 22] = ORO; px[x, 23] = ORO1; px[x, 24] = ORO2; px[x, 25] = K
for y in (15, 29):
    for x in (3, 28): px[x, y] = ORO1; px[x, y + 1] = ORO2

# Un pañuelo que asoma entre las puertas y un cajón.
for x0, x1 in ((3, 15), (16, 28)):
    marco(x0, 34, x1, 41, K, M[3], M[5], M[1]); rect(x0 + 2, 36, x1 - 2, 39, M[2]); rect(x0 + 2, 36, x1 - 2, 36, M[1])
    c = (x0 + x1) // 2
    letras(c - 2, 37, ["OooOo", ".qqq."], {"O": ORO, "o": ORO1, "q": ORO2})
letras(23, 33, ["rRrd", "RrRd", "rRd.", ".r.."], {"r": R[2], "R": R[3], "d": R[0]})

# Zócalo y patas torneadas.
marco(0, 41, 31, 45, K, M[3], M[5], M[1])
for x in range(12, 20): px[x, 43] = M[1]
for x in range(13, 19): px[x, 44] = K
for x in (1, 26): letras(x, 44, ["KmMdK", "KmMdK", ".KMK.", ".KKK."], {"K": K, "m": M[4], "M": M[2], "d": M[1]})


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


filas = b"".join(b"\0" + b"".join(bytes((*px[x, y], 255)) if (x, y) in px else b"\0\0\0\0" for x in range(W)) for y in range(H))
destino = Path(__file__).parent.parent / "assets"
destino.mkdir(exist_ok=True)
(destino / "armario.png").write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
                                      + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
