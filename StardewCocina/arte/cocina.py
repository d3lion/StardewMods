"""Dibuja la cocina exterior (assets/cocina.png). Uso: python cocina.py. Solo necesita Python.

La cocina mide 80 x 96 y ocupa 5 x 2 casillas: las dos filas de abajo.
A su derecha van las animaciones: cuatro fotogramas del fuego (11 x 8) y ocho del humo (16 x 24).
"""
import struct
import zlib
from pathlib import Path

W, H = 208, 96
px = {}

K = (36, 18, 42)
F = [(74, 50, 88), (100, 70, 114), (128, 90, 136), (166, 134, 162), (198, 170, 190), (240, 226, 234)]  # hierro
R = [(108, 24, 56), (160, 36, 62), (206, 56, 68), (240, 108, 88)]                                       # olla
G = [(84, 40, 60), (132, 72, 72), (184, 120, 96)]                                                      # guiso
L = [(66, 28, 50), (96, 42, 62), (128, 60, 70), (176, 96, 78), (212, 138, 98)]                         # leña
B = [(44, 84, 128), (84, 144, 184), (148, 204, 224), (232, 250, 255)]                                  # hielo


def punto(x, y, c):
    if 0 <= x < W and 0 <= y < H: px[x, y] = c


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): punto(x, y, c)


def letras(x, y, filas, pal):
    for j, fila in enumerate(filas):
        for i, c in enumerate(fila):
            if c != ".": punto(x + i, y + j, pal[c])


def puerta(x0, y0, x1, y1, bisagra):
    """Puerta de hierro: contorno hundido, canto con luz arriba y dos bisagras o el cierre a cada lado."""
    rect(x0, y0, x1, y1, F[0]); rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, F[2])
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, F[3])
    b = x0 - 1 if bisagra < 0 else x1 - 1
    for y in (y0 + 2, y1 - 4): rect(b, y, b + 2, y + 2, F[0]); rect(b, y, b + 2, y, F[3]); rect(b, y + 1, b + 2, y + 1, F[2])


def mueble(x0, x1, y0, patas=True):
    """Cuerpo de hierro con tablero, zócalo y patas. El tablero va de y0 a y0 + 17."""
    rect(x0 + 1, y0 + 16, x1 - 1, 89, K); rect(x0 + 2, y0 + 18, x1 - 2, 88, F[2])
    rect(x0 + 2, y0 + 18, x0 + 2, 88, F[3]); rect(x1 - 2, y0 + 18, x1 - 2, 88, F[1]); rect(x0 + 2, y0 + 18, x1 - 2, y0 + 18, F[0])
    rect(x0, 84, x1, 90, K); rect(x0 + 1, 85, x1 - 1, 86, F[3]); rect(x0 + 1, 87, x1 - 1, 89, F[0]); rect(x0 + 1, 87, x1 - 1, 87, F[1])
    for x, d in ((x0 + 1, 1), (x1 - 1, -1)):
        for i, n in enumerate((5, 4, 3)):
            for k in range(n + 1): punto(x + d * k, 90 + i, K if k in (0, n) else F[1] if k == 1 else F[0])
        for k in range(4): punto(x + d * k, 93, K)
    # Tablero en perspectiva, con el canto brillante.
    rect(x0 + 1, y0, x1 - 1, y0, K); rect(x0, y0 + 1, x1, y0 + 16, K); rect(x0 + 1, y0 + 17, x1 - 1, y0 + 17, K)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 16, F[3]); rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, F[4])
    rect(x0 + 1, y0 + 14, x1 - 1, y0 + 14, F[4]); rect(x0 + 1, y0 + 15, x1 - 1, y0 + 16, F[2]); punto(x0 + 1, y0 + 14, F[5])


# Sombra en el suelo.
for y, m in ((91, 0), (92, 0), (93, 1), (94, 3)):
    rect(1 + m, y, 78 - m, y, (*K, 90))

# Chimenea de hierro, con su collar y el remate redondeado.
rect(21, 27, 30, 53, K); rect(22, 25, 29, 52, F[2]); rect(22, 24, 29, 24, K); punto(22, 25, K); punto(29, 25, K)
rect(21, 26, 21, 30, K); rect(30, 26, 30, 30, K); rect(22, 26, 29, 31, F[3]); rect(23, 25, 28, 25, F[3]); rect(24, 28, 27, 29, F[5]); rect(23, 28, 23, 28, F[4])
rect(22, 32, 23, 52, F[3]); rect(28, 32, 29, 52, F[1]); rect(22, 41, 29, 42, F[0])
rect(20, 35, 31, 41, K); rect(21, 36, 30, 40, F[2]); rect(21, 36, 24, 40, F[3]); rect(29, 36, 30, 40, F[1]); rect(22, 39, 29, 39, F[4]); rect(21, 40, 30, 40, F[1])

# Cocina grande.
mueble(0, 47, 51)
for x in (18, 32):
    letras(x, 55, ["...ooooooo...", ".ooLLLLLLLoo.", "ooLLLLLLLLLoo", "oLLLLLLLLLLLo", "ooLLwwwwwLLoo", ".ooLLLLLLLoo.", "...ooooooo..."], {"o": F[2], "L": F[4], "w": F[5]})
puerta(6, 71, 19, 83, -1); rect(9, 74, 17, 81, F[0]); rect(10, 75, 16, 80, F[2]); rect(10, 80, 16, 80, F[3])
puerta(24, 71, 41, 83, 1); rect(26, 73, 38, 82, F[0]); rect(27, 74, 37, 81, K)
for y in (73, 76, 79, 82): punto(22, y, F[0])
# Olla roja con el guiso.
letras(2, 48, ["....KKKKKKKK....",
               "..KKrRRRRRRrKK..",
               ".KrRgGGgbGgGRrK.",
               ".KRgGbbGGgGbgRK.",
               "KKRdgGgGbbGgdRKK",
               "KrKRddddddddRKrK",
               "KrKrRRRRRRRRrKrK",
               "KKKrrrrrrrrrrKKK",
               "..KRrrrrrrrrdK..",
               "..KRRrrrrrrddK..",
               "..KrRrrrrrrddK..",
               "...KrrrrrrddK...",
               "....KdddddDK....",
               ".....KKKKKK....."],
       {"K": K, "r": R[2], "R": R[3], "d": R[1], "D": R[0], "g": G[0], "G": G[1], "b": G[2]})

# Leña apilada: dos troncos delante y otro encima, con la corteza hacia atrás.
for x0, x1, y0 in ((49, 55, 72), (56, 62, 72)):
    rect(x0, y0 + 1, x1, 92, K); rect(x0 + 1, y0, x1 - 1, y0, K); rect(x0 + 1, y0 + 1, x1 - 1, 86, L[1]); rect(x0 + 1, y0 + 1, x0 + 1, 86, L[2]); rect(x0 + 4, y0 + 3, x0 + 4, 76, L[0])
rect(52, 68, 59, 85, K); rect(53, 67, 58, 67, K); rect(54, 66, 57, 66, K)
rect(53, 68, 58, 80, L[2]); rect(54, 67, 57, 67, L[2]); rect(53, 68, 53, 80, L[3]); rect(58, 68, 58, 80, L[1])
for x, y, n in ((55, 69, 3), (57, 72, 2), (54, 74, 2), (56, 76, 1)): rect(x, y, x, y + n, L[0])
TRONCO = ["KKKKKKK", "KKooOKK", "KoaaaoK", "KoabaoK", "KoaaaoK", "KKdodKK", ".KKKKK."]
for x, y in ((49, 87), (56, 87), (52, 80)): letras(x, y, TRONCO, {"K": K, "o": L[3], "O": L[4], "a": L[2], "b": L[1], "d": L[2]})

# Nevera de hielo, del mismo hierro: una ventanita helada arriba y la puerta grande abajo.
rect(64, 40, 79, 89, K); punto(64, 40, (0, 0, 0, 0)); punto(79, 40, (0, 0, 0, 0))
rect(65, 41, 78, 47, F[3]); rect(65, 41, 78, 41, F[4]); rect(65, 46, 78, 46, F[4]); rect(65, 47, 78, 47, F[2]); rect(65, 48, 78, 48, K); punto(65, 46, F[5])
rect(65, 49, 78, 88, F[2]); rect(65, 49, 65, 88, F[3]); rect(78, 49, 78, 88, F[1]); rect(65, 49, 78, 49, F[0])
for y0, y1 in ((51, 64), (66, 83)):
    rect(67, y0, 76, y1, F[0]); rect(68, y0 + 1, 75, y1 - 1, F[2]); rect(68, y0 + 1, 75, y0 + 1, F[3]); rect(68, y0 + 1, 68, y1 - 1, F[3])
    for y in (y0 + 2, y1 - 4): rect(75, y, 77, y + 2, F[0]); rect(75, y, 77, y, F[4])
letras(69, 54, ["BBBBBB", "BcddcB", "BdwcdB", "BcdwcB", "BdccdB", "BwddwB", "BWwwWB", "BBBBBB"], {"B": B[0], "c": B[1], "d": B[2], "w": B[3], "W": (255, 255, 255)})
rect(68, 71, 69, 77, K); rect(68, 72, 68, 76, F[5]); punto(69, 74, F[4])
letras(71, 72, ["b.b.", ".b..", "b.b."], {"b": B[2]})
rect(64, 84, 79, 90, K); rect(65, 85, 78, 86, F[3]); rect(65, 87, 78, 89, F[0]); rect(65, 87, 78, 87, F[1])
for x, d in ((65, 1), (78, -1)):
    for i, n in enumerate((4, 3, 2)):
        for k in range(n + 1): punto(x + d * k, 90 + i, K if k in (0, n) else F[1])
    for k in range(3): punto(x + d * k, 93, K)
# Escarcha en el canto.
for x, n in ((67, 1), (68, 2), (71, 1), (74, 2), (75, 1)): rect(x, 47, x, 46 + n, B[3])

# Fuego tras la rejilla: cuatro fotogramas.
ROJO, NAR, AMA, CLA = (190, 48, 64), (238, 104, 84), (250, 176, 112), (255, 232, 176)
LLAMAS = [(5, 6, 5, 7, 6, 5), (6, 5, 7, 6, 5, 6), (5, 7, 6, 5, 7, 5), (6, 6, 5, 6, 6, 7)]
for f, alturas in enumerate(LLAMAS):
    x0 = 80 + f * 11
    rect(x0, 0, x0 + 10, 7, (92, 24, 50))
    for i, h in enumerate(alturas):
        for j in range(8):
            punto(x0 + i * 2, 7 - j, ROJO if j == 0 or j > h else NAR if j in (1, h) else CLA if (i + f + j) % 4 == 0 else AMA)

# Humo: tres volutas que suben, crecen y se deshacen en ocho fotogramas.
for f in range(8):
    x0, y0 = 80 + f * 16, 24
    for n in range(3):
        t = (f + n * 8) / 24
        cx, cy, r = 7.5 + (0, 1, 2, 2, 1, 0)[int(t * 6)] - 1 + t * 2, 22 - t * 20, 1.6 + t * 2.6
        for y in range(24):
            for x in range(16):
                d = ((x - cx) ** 2 + (y - cy) ** 2) ** .5
                if d <= r and not (t > .7 and (x + y) % 2):
                    a = int(210 * (1 - t) + 40)
                    px[x0 + x, y0 + y] = (*((240, 226, 234) if (x - cx) + (y - cy) < 0 else (198, 180, 200)), a)


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


def color(x, y):
    c = px.get((x, y), (0, 0, 0, 0))
    return bytes(c if len(c) == 4 else (*c, 255))


filas = b"".join(b"\0" + b"".join(color(x, y) for x in range(W)) for y in range(H))
destino = Path(__file__).parent.parent / "assets"
destino.mkdir(exist_ok=True)
(destino / "cocina.png").write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
                                     + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
