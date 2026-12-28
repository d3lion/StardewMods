"""Dibuja la cocina exterior (assets/cocina.png, 80 x 80). Uso: python cocina.py. Solo necesita Python.

Ocupa 5 x 2 casillas: las dos filas de abajo. El resto es el toldo, que tapa a quien pasa por detrás.
"""
import struct
import zlib
from pathlib import Path

W, H = 80, 80
px = {}
K, D, B, L, S = (76, 32, 28), (124, 54, 26), (172, 86, 32), (212, 126, 48), (244, 176, 88)
P0, P1, P2, P3, P4 = (58, 50, 70), (104, 98, 116), (144, 140, 152), (184, 182, 188), (220, 220, 220)
R0, R1, R2, R3 = (104, 24, 40), (176, 40, 48), (220, 72, 60), (244, 124, 92)
C0, C1, C2 = (168, 136, 120), (232, 212, 180), (255, 244, 220)
A0, A1, A2 = (36, 84, 120), (72, 148, 188), (168, 224, 236)
F1, F2, F3 = (232, 88, 24), (255, 164, 40), (255, 232, 120)
V1, V2 = (48, 120, 48), (100, 180, 64)


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < W and 0 <= y < H: px[x, y] = c


def marco(x0, y0, x1, y1, borde, base, luz, sombra):
    rect(x0, y0, x1, y1, borde)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, base)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, luz)
    rect(x0 + 1, y0 + 1, x0 + 1, y1 - 1, luz)
    rect(x0 + 2, y1 - 1, x1 - 1, y1 - 1, sombra)
    rect(x1 - 1, y0 + 2, x1 - 1, y1 - 1, sombra)


def letras(x, y, filas, pal):
    for j, fila in enumerate(filas):
        for i, c in enumerate(fila):
            if c != ".": px[x + i, y + j] = pal[c]


# Pared de tablas al fondo, bajo el toldo.
rect(4, 26, 75, 58, K)
for i, x in enumerate(range(5, 75, 7)):
    rect(x, 27, min(x + 5, 74), 57, B if i % 2 else (160, 78, 32)); rect(x, 27, x, 57, L); rect(min(x + 6, 74), 27, min(x + 6, 74), 57, D)
rect(5, 27, 74, 30, D)
# Barra con utensilios colgados.
rect(26, 34, 50, 34, P0)
letras(28, 35, ["P", "P", "P", "P", "P", "KKK", "KPK", "KKK"], {"P": P3, "K": P0})
px[28, 35] = P3
letras(34, 35, ["..P..", "..P..", "KKKKK", "KpPpK", "KpppK", ".KKK."], {"P": P4, "K": P0, "p": P2})
letras(42, 35, [".P.", ".P.", ".P.", "PPP", "P.P", "PPP"], {"P": P3})
letras(47, 35, [".v.", "vVv", "VvV", ".V."], {"v": V2, "V": V1})

# Postes delanteros.
for x in (2, 74): marco(x, 22, x + 3, 79, K, B, L, D)

# Horno de piedra con chimenea (izquierda).
marco(9, 6, 16, 30, P0, P2, P3, P1)
marco(7, 3, 18, 7, P0, P3, P4, P2)
marco(6, 40, 27, 78, P0, P2, P3, P1)
for x, y, w in [(8, 44, 6), (16, 46, 5), (22, 43, 4), (8, 49, 3), (23, 50, 3), (8, 70, 5), (20, 72, 5), (14, 74, 4)]:
    rect(x, y, x + w - 1, y, P1); rect(x, y + 1, x + w - 1, y + 1, P3)
marco(5, 48, 28, 53, P0, P3, P4, P1)
for i, (a, b) in enumerate([(13, 20), (11, 22), (10, 23)]): rect(a, 56 + i, b, 56 + i, P0)
rect(10, 59, 23, 70, P0)
rect(11, 59, 22, 69, (52, 20, 24)); rect(13, 58, 20, 58, (52, 20, 24))
letras(12, 61, ["....f.....", "...ff..f..", ".f.fFf.ff.", ".ffFFfffF.", "ffFYFFfFFf", "fFYYYFFYFf", "fFYYYYYYFf"], {"f": F1, "F": F2, "Y": F3})
rect(12, 68, 21, 69, D); rect(13, 68, 20, 68, L)
# Olla sobre el horno.
letras(11, 41, ["....KK....", ".KKKKKKKK.", "KpPPpppppK", "KKKKKKKKKK", "KpPpppppdK", "KpPpppppdK", ".KKKKKKKK."], {"K": P0, "p": P2, "P": P4, "d": P1})

# Encimera con fregadero y tabla de cortar (centro).
marco(28, 54, 60, 78, K, B, L, D)
marco(27, 49, 61, 55, K, C1, C2, C0)
for x0, x1 in ((30, 43), (45, 58)):
    marco(x0, 58, x1, 75, K, B, S, D); rect(x0 + 3, 61, x1 - 3, 72, D); rect(x0 + 4, 62, x1 - 3, 72, L); rect(x0 + 4, 62, x1 - 4, 71, B)
rect(41, 65, 42, 67, S); rect(46, 65, 47, 67, S)
rect(30, 50, 41, 53, P0); rect(31, 50, 40, 52, A1); rect(32, 50, 36, 50, A2)
letras(34, 44, [".PPP", "PP.P", "P...", "P...", "P...", "P..."], {"P": P4})
for y in range(45, 50): px[33, y] = P0
rect(45, 51, 55, 53, D); rect(45, 50, 55, 52, S)
letras(46, 47, [".v.", "rRr", "rRr", ".r."], {"v": V2, "r": R1, "R": R3})
letras(51, 47, ["....K", "..PPK", ".PPP.", "PPP.."], {"K": K, "P": P4})

# Nevera azul (derecha).
marco(61, 36, 75, 78, A0, A1, A2, (52, 112, 152))
rect(62, 51, 74, 51, A0)
rect(64, 42, 64, 48, P4); rect(65, 42, 65, 48, P1); rect(64, 54, 64, 61, P4); rect(65, 54, 65, 61, P1)
letras(69, 40, ["yy", "yy"], {"y": F3}); letras(69, 56, ["ccc", "crc", "ccc"], {"c": C2, "r": R2})

# Toldo de rayas con volante.
for y in range(12, 30):
    m = max(0, (20 - y) // 2)
    for x in range(m, W - m):
        raya = ((x - 40) * 40 // (40 - m) + 40) // 8 % 2
        px[x, y] = (R3 if y < 15 else R2 if y < 24 else R1) if raya else (C2 if y < 20 else C1)
    px[m, y] = px[W - 1 - m, y] = R0
rect(4, 11, 75, 11, R0)
rect(5, 12, 74, 12, (255, 180, 150))
rect(0, 24, 79, 24, R0)
for x in range(W):
    raya, k = x // 8 % 2, x % 8
    fin = 30 if k in (0, 7) else 32 if k in (1, 6) else 33
    for y in range(25, fin): px[x, y] = (R2 if y < 28 else R1) if raya else (C2 if y < 28 else C1)
    px[x, fin] = R0
# La chimenea atraviesa el toldo.
marco(9, 4, 16, 17, P0, P2, P3, P1); marco(7, 1, 18, 5, P0, P3, P4, P2)


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


filas = b"".join(b"\0" + b"".join(bytes((*px[x, y], 255)) if (x, y) in px else b"\0\0\0\0" for x in range(W)) for y in range(H))
destino = Path(__file__).parent.parent / "assets"
destino.mkdir(exist_ok=True)
(destino / "cocina.png").write_bytes(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0))
                                     + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
