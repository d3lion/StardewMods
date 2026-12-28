"""Dibuja la cocina exterior (assets/cocina.png). Uso: python cocina.py. Solo necesita Python.

La cocina mide 80 x 96 y ocupa 5 x 2 casillas: las dos filas de abajo. El resto es el tejado, que tapa a quien pasa por detrás.
A su derecha van las animaciones: cuatro fotogramas del fuego (12 x 9) y ocho del humo (16 x 24).
"""
import random
import struct
import zlib
from pathlib import Path

W, H = 208, 96
px = {}
azar = random.Random(7)

# Contornos y sombras tiran a morado y las luces a amarillo, como en el juego.
K, K2 = (62, 24, 32), (92, 38, 34)
M = [(92, 38, 34), (128, 56, 32), (166, 80, 34), (200, 110, 44), (230, 150, 66), (250, 192, 104)]    # madera
T = [(84, 20, 44), (128, 28, 48), (172, 44, 48), (208, 72, 52), (236, 112, 68), (252, 160, 100)]     # tejas
P0 = (52, 42, 68)
P = [(76, 66, 92), (106, 98, 120), (138, 132, 148), (170, 166, 174), (202, 200, 200), (232, 230, 222)]  # piedra y metal
Q = [(104, 36, 44), (150, 60, 48), (190, 88, 60), (220, 124, 80)]                                    # ladrillo
O = [(108, 44, 36), (168, 76, 40), (216, 116, 56), (248, 172, 96), (255, 226, 164)]                  # cobre
N0 = (24, 62, 82)
N = [(40, 104, 116), (64, 148, 148), (104, 188, 176), (156, 220, 200), (214, 246, 228)]              # nevera
C = [(176, 140, 128), (214, 188, 164), (240, 222, 190), (255, 248, 224)]                             # loza
V = [(24, 72, 56), (40, 112, 56), (80, 160, 56), (144, 208, 80)]                                     # hojas
ORO, ORO2 = (255, 220, 96), (212, 140, 40)


def punto(x, y, c):
    if 0 <= x < W and 0 <= y < H: px[x, y] = c


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): punto(x, y, c)


def marco(x0, y0, x1, y1, borde, base, luz, sombra):
    """Pieza con la luz arriba a la izquierda y las esquinas del contorno matadas."""
    rect(x0, y0, x1, y1, borde)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, base)
    rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, luz); rect(x0 + 1, y0 + 1, x0 + 1, y1 - 1, luz)
    rect(x0 + 2, y1 - 1, x1 - 1, y1 - 1, sombra); rect(x1 - 1, y0 + 2, x1 - 1, y1 - 1, sombra)


def letras(x, y, filas, pal):
    for j, fila in enumerate(filas):
        for i, c in enumerate(fila):
            if c != ".": punto(x + i, y + j, pal[c])


def piedras(x0, y0, x1, y1):
    """Mampostería: cada piedra con su luz, su sombra y la junta oscura."""
    rect(x0, y0, x1, y1, P0)
    y, fila = y0, 0
    while y <= y1:
        alto = min(5, y1 - y + 1)
        x = x0 - (4 if fila % 2 else 0)
        while x <= x1:
            ancho = azar.choice((6, 7, 8)); t = azar.choice((1, 2, 2, 3))
            for j in range(alto - 1):
                for i in range(ancho - 1):
                    if x0 <= x + i <= x1 and (i, j) not in ((0, 0), (ancho - 2, 0), (0, alto - 2), (ancho - 2, alto - 2)):
                        punto(x + i, y + j, P[t + 1] if j == 0 or i == 0 else P[t - 1] if j == alto - 2 or i == ancho - 2 else P[t])
            x += ancho
        y += 5; fila += 1


# Suelo de losas y sombra bajo los muebles.
marco(1, 90, 78, 95, P0, P[3], P[5], P[1])
for x in (12, 25, 39, 52, 66): rect(x, 91, x, 94, P[1]); rect(x + 1, 92, x + 1, 93, P[4])
rect(3, 90, 76, 90, P0)

# Pared de tablas, más oscura cuanto más cerca del tejado.
rect(3, 32, 76, 66, K)
for i, x in enumerate(range(4, 76, 8)):
    fin = min(x + 7, 75)
    for y in range(33, 67):
        s = 1 if y < 39 else 2
        for xx in range(x, fin + 1): punto(xx, y, M[s])
        punto(x, y, M[s + 1]); punto(fin, y, M[s - 1])
    for _ in range(4):
        vx, vy = azar.randrange(x + 2, max(x + 3, fin - 1)), azar.randrange(41, 60)
        rect(vx, vy, vx, vy + azar.randrange(2, 5), M[1])
    punto(x + 3, 40, M[0])

# Estante con tarros y platos.
marco(30, 47, 59, 50, K, M[3], M[5], M[1]); rect(31, 51, 58, 51, M[0])
for x in (33, 55): rect(x, 50, x + 1, 53, K)
letras(31, 40, [".mmm.", "KmmmK", "KrRrK", "KRrrK", "KrrrK", "KrrdK", ".KKK."], {"m": M[4], "K": K, "r": T[3], "R": T[5], "d": T[1]})
letras(37, 41, [".mmm.", "KmmmK", "KyYyK", "KYyyK", "KyydK", ".KKK."], {"m": M[4], "K": K, "y": ORO2, "Y": ORO, "d": M[2]})
letras(43, 40, [".ggg.", "KgGgK", "KvVvK", "KVvvK", "KvvvK", "KvvdK", ".KKK."], {"g": P[3], "G": P[5], "K": K, "v": V[2], "V": V[3], "d": V[1]})
letras(50, 39, ["..KKKK..", ".KaaaaK.", "KaAbbbaK", "KabccbaK", "KabccbaK", "KabbbbaK", ".KaaaaK.", "..KKKK.."],
       {"K": K, "a": C[2], "A": C[3], "b": (112, 168, 200), "c": C[3]})

# Utensilios colgados bajo el estante.
for x in (37, 43, 49): punto(x, 51, P[5])
letras(35, 52, ["..P..", "..P..", ".KKK.", "KoOoK", "KooqK", ".KKK."], {"P": P[3], "K": K, "O": O[3], "o": O[2], "q": O[1]})
letras(42, 52, [".P.", ".P.", ".P.", "PLP", "PpP", ".P."], {"P": P[3], "p": P[1], "L": P[5]})
letras(48, 52, ["mMm", ".M.", "PLp", "PLp", "PLp", ".L."], {"m": M[1], "M": M[4], "L": P[5], "P": P[4], "p": P[2]})

# Chimenea de cobre sobre el horno.
marco(9, 30, 18, 50, K, O[2], O[3], O[1]); rect(11, 31, 11, 49, O[4]); rect(10, 41, 17, 41, O[1]); rect(10, 42, 17, 42, O[4])
for i in range(8):
    a, b = 8 - i // 2, 19 + i // 2
    rect(a, 46 + i, b, 46 + i, K); rect(a + 1, 46 + i, b - 1, 46 + i, O[2]); rect(a + 1, 46 + i, a + 3, 46 + i, O[3]); punto(a + 4, 46 + i, O[4]); rect(b - 3, 46 + i, b - 1, 46 + i, O[1])
marco(3, 53, 24, 56, K, O[3], O[4], O[1])

# Horno de piedra con arco de ladrillo.
rect(3, 65, 28, 91, P0); piedras(4, 68, 26, 90)
rect(4, 88, 26, 90, P[0])
marco(2, 63, 28, 68, P0, P[4], P[5], P[2])
for x in (10, 19): rect(x, 64, x, 67, P[2])
ARCO = [(11, 19), (9, 21), (8, 22), (7, 23), (7, 23), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24), (6, 24)]
for i, (a, b) in enumerate(ARCO): rect(a, 71 + i, b, 71 + i, P0)
for i, (a, b) in enumerate(ARCO[:-1]):
    for x in range(a + 1, b):
        # Dovelas: una junta cada cuatro píxeles siguiendo el arco.
        d = (x + 71 + i) % 4 if 9 < x < 21 and i < 5 else i % 4
        punto(x, 71 + i, Q[0] if d == 0 else Q[3] if d == 1 else Q[2])
HUECO = [(12, 18), (10, 20), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21), (9, 21)]
for i, (a, b) in enumerate(HUECO):
    rect(a, 75 + i, b, 75 + i, (40, 14, 28)); punto(a, 75 + i, Q[0]); punto(b, 75 + i, Q[0])
marco(5, 86, 25, 89, P0, P[4], P[5], P[2])

# Olla de cobre y tetera sobre los fogones.
letras(5, 55, ["....KK....", "..KKooKK..", ".KoOOoooK.", "KKKKKKKKKK", "KOoooooqqK", "KOLooooqqK", "KoOoooqqqK", "KoooooqqqK", ".KKKKKKKK."],
       {"K": K, "o": O[2], "O": O[3], "L": O[4], "q": O[1]})
letras(17, 56, ["...KKK...", "..K...K..", "..KKKKK..", ".KnLnnmK.", "KKnLnnmKK", "KnLnnnmmK", ".KnnnmmK.", "..KKKKK.."],
       {"K": P0, "n": N[1], "L": N[4], "m": N[0]})

# Encimera: tabla gruesa, fregadero de loza y cajas de verdura.
rect(29, 68, 61, 91, K); rect(30, 69, 60, 90, M[2]); rect(30, 69, 60, 70, M[0])
for x in (30, 45, 60): rect(x, 71, x, 90, M[3] if x == 30 else M[1])
marco(28, 63, 62, 68, K, M[4], M[5], M[2])
for x, y, n in ((30, 65, 6), (46, 66, 7), (55, 65, 4), (48, 65, 3)): rect(x, y, x + n, y, M[3])
# Fregadero con el frente a la vista.
marco(31, 63, 44, 74, K, C[2], C[3], C[0]); rect(33, 64, 42, 66, P[1]); rect(33, 65, 42, 66, N[2]); rect(34, 65, 37, 65, N[4]); rect(32, 67, 43, 67, C[3])
letras(36, 57, [".KKKK.", "KOoooK", "KOKKoK", "KoK.KK", "KoK...", "KoK...", "KoK..."], {"K": K, "O": O[4], "o": O[3]})
# Puertas bajo el fregadero.
for x0, x1 in ((31, 37), (38, 44)):
    marco(x0, 76, x1, 89, K, M[3], M[5], M[1]); rect(x0 + 2, 78, x1 - 2, 87, M[1]); rect(x0 + 3, 79, x1 - 2, 87, M[2])
punto(36, 82, ORO); punto(36, 83, ORO2); punto(39, 82, ORO); punto(39, 83, ORO2)
# Dos cajas: tomates arriba y mazorcas y hojas abajo.
rect(47, 70, 59, 89, K)
for y in (76, 86):
    rect(47, y - 6, 59, y - 1, (48, 18, 28))
for x in (47, 51, 55): letras(x, 71, [".vv.", "TttT", "tLtd", "tttd", ".dd."], {"v": V[2], "T": T[3], "t": T[3], "L": T[5], "d": T[1]})
for i, x in enumerate((47, 50, 53, 56)): letras(x, 81, [".v.", "vVv", "yYy", "yYo", "yyo"] if i % 2 == 0 else ["V.V", "VvV", "vVv", "vvw", ".v."], {"v": V[1], "V": V[3], "w": V[0], "y": ORO, "Y": (255, 244, 176), "o": ORO2})
for y in (75, 85): marco(46, y, 60, y + 4, K, M[4], M[5], M[2]); punto(48, y + 2, K2); punto(58, y + 2, K2)
# Tabla de cortar con pan y cuchillo.
marco(46, 62, 60, 65, K, M[3], M[4], M[1])
letras(47, 57, ["..KKKKK..", ".KyYyYyK.", "KyLyLyLoK", "KyyyyyooK", "KKKKKKKKK"], {"K": K, "y": M[4], "Y": (255, 224, 156), "L": (255, 224, 156), "o": M[2]})
letras(56, 58, ["...K", "..KM", ".KMK", "KLK.", "LK.."], {"K": K, "M": M[2], "L": P[5]})

# Nevera de estilo antiguo, con las esquinas redondeadas.
NX0, NX1, NY0, NY1 = 62, 77, 44, 91
for y in range(NY0, NY1 + 1):
    m = {0: 3, 1: 1, 2: 1}.get(y - NY0, 0)
    rect(NX0 + m, y, NX1 - m, y, N0)
    if y in (NY0, NY1): continue
    m = {1: 3, 2: 2, 3: 1}.get(y - NY0, 1)
    for x in range(NX0 + m, NX1 - m + 1):
        d = x - NX0
        punto(x, y, N[3] if d <= 2 else N[2] if d <= 10 else N[1] if d <= 13 else N[0])
rect(66, 45, 73, 45, N[4]); rect(64, 47, 64, 56, N[4]); rect(64, 63, 64, 70, N[4]); punto(65, 47, N[4])
rect(63, 59, 76, 59, N0); rect(63, 60, 76, 60, N[3]); rect(63, 58, 76, 58, N[0])
rect(63, 87, 76, 87, N[0]); rect(63, 88, 76, 90, P0)
for x in range(64, 76, 2): punto(x, 89, P[2])
for y0, y1 in ((50, 55), (63, 71)):
    rect(65, y0, 67, y1, N0); rect(66, y0 + 1, 66, y1 - 1, P[5]); punto(66, y1 - 1, P[2])
letras(70, 48, ["ooo", "oOo", "ooo"], {"o": ORO2, "O": ORO})
# Un dibujo y dos imanes en la puerta.
letras(69, 64, [".r....", "cccccc", "cbbbbc", "cbybbc", "cvvvvc", "cccccd"], {"r": T[3], "c": C[3], "b": (136, 200, 232), "y": ORO, "v": V[2], "d": C[1]})
letras(70, 74, ["rr.", "rr.", "..."], {"r": T[4]}); punto(73, 76, ORO); punto(74, 76, ORO); punto(73, 77, ORO2); punto(74, 77, ORO2)

# Postes delanteros con su basa de piedra.
for x in (0, 76):
    marco(x, 30, x + 3, 91, K, M[3], M[5], M[1]); marco(x, 88, x + 3, 95, P0, P[3], P[5], P[1])
    punto(x + 2, 45, M[1]); rect(x + 2, 60, x + 2, 63, M[2])

# Tejado de tejas a cuatro aguas.
rect(5, 32, 74, 35, K2)
TY0, TY1 = 7, 31
for y in range(TY0, TY1 + 1):
    m = max(0, (TY1 - 3 - y) * 8 // 22)
    fila, j = divmod(y - TY0, 5)
    for x in range(m, 80 - m):
        i = (x + (4 if fila % 2 else 0)) % 8
        tono = (3, 2, 3, 4, 2, 3, 3, 2, 4, 3)[((x + (4 if fila % 2 else 0)) // 8 * 7 + fila * 3) % 10]
        c = T[tono]
        if j == 0: c = T[1]
        elif i == 7: c = T[1]
        elif j == 1: c = T[tono - 1]
        elif i == 0: c = T[tono + 1]
        elif j == 4: c = T[min(5, tono + 1)]
        if j == 4 and i in (0, 7): c = T[1]
        punto(x, y, c)
    punto(m, y, T[0]); punto(79 - m, y, T[0])
    if m + 1 < 40: punto(m + 1, y, T[4])
rect(0, 32, 79, 32, T[0])
for x in range(80):
    if x % 8 not in (0, 7): punto(x, 32, T[2]); punto(x, 33, T[0])
# Cumbrera.
marco(7, 5, 72, 9, K, M[4], M[5], M[2])
for x in range(16, 70, 11): rect(x, 6, x, 8, M[2]); punto(x + 1, 7, M[5])

# Alero de madera con farolillos.
marco(1, 34, 78, 37, K, M[4], M[5], M[2])
for x in (14, 39, 63): punto(x, 35, M[1]); punto(x + 1, 36, M[1])
for x in (27, 61): letras(x - 2, 38, ["..K..", ".KKK.", "KyWyK", "KyWoK", ".KKK."], {"K": K, "y": ORO, "W": (255, 250, 208), "o": (244, 160, 56)})

# Ristra de ajos y guindillas en el poste derecho de la pared.
letras(22, 38, [".K..", ".cC.", "cCCd", ".cC.", "cCCd", ".cd.", "..v."], {"K": K, "c": C[2], "C": C[3], "d": C[0], "v": V[2]})
letras(4, 38, [".v..", "rRr.", ".Rrr", "rR.r", ".rr.", ".r.."], {"v": V[2], "r": T[2], "R": T[4]})

# Enredadera que sube por el poste y cuelga del tejado.
def hoja(x, y, t):
    letras(x, y, [".ab.", "abbc", "bccd", ".cd."], {"a": V[min(3, t + 1)], "b": V[t], "c": V[max(0, t - 1)], "d": V[0]})


for x, y, t in [(75, 80, 1), (77, 75, 2), (75, 70, 2), (76, 64, 1), (74, 58, 2), (77, 53, 2), (75, 48, 1), (76, 42, 2), (74, 37, 2), (77, 34, 2), (71, 35, 1), (73, 32, 2), (68, 33, 2),
                (76, 29, 2), (72, 28, 1), (75, 25, 2), (69, 30, 2), (65, 34, 1), (72, 24, 2), (76, 21, 1)]:
    if x + 3 < 81: hoja(min(x, 76), y, t)
for x, y in ((74, 60), (70, 33), (75, 27), (77, 46)): letras(x, y, [".f.", "fyf", ".f."], {"f": (255, 236, 244), "y": ORO})

# Chimenea que atraviesa el tejado, con sombrerete.
marco(9, 5, 18, 21, K, O[2], O[3], O[1]); rect(11, 6, 11, 20, O[4]); rect(10, 13, 17, 13, O[1]); rect(10, 14, 17, 14, O[4])
marco(7, 19, 20, 22, K, P[2], P[4], P[0]); marco(7, 3, 20, 7, K, O[3], O[4], O[1]); rect(10, 2, 17, 3, K); rect(11, 3, 16, 3, (40, 14, 28))

# Fuego: cuatro fotogramas, con la leña debajo.
ROJO, NAR, AMA, CLA = (208, 52, 28), (248, 124, 28), (255, 200, 64), (255, 246, 176)
LLAMAS = [(2, 4, 3, 5, 7, 6, 8, 5, 4, 5, 2), (3, 5, 4, 4, 6, 8, 6, 5, 6, 4, 2), (2, 3, 5, 6, 5, 7, 7, 8, 5, 3, 3), (3, 4, 6, 5, 8, 6, 5, 6, 6, 5, 2)]
for f, alturas in enumerate(LLAMAS):
    for i, h in enumerate(alturas):
        for j in range(h):
            q = j / h
            punto(80 + f * 12 + i, 8 - j, CLA if q < .3 and 2 < i < 8 else AMA if q < .5 and 0 < i < 10 else NAR if q < .8 else ROJO)
    letras(80 + f * 12, 7, [".KmMmKmMmK.", "KmMmKKKmMmK"], {"K": K, "m": M[1], "M": M[4]})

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
                    px[x0 + x, y0 + y] = (*((244, 240, 236) if (x - cx) + (y - cy) < 0 else (204, 200, 212)), a)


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
