"""Dibuja el móvil: objeto, iconos de las apps, marco y fondos de pantalla de cada estación."""
import math
import os
import random

from lienzo import Lienzo, border

SALIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets")

PAL = {
    "#": (58, 34, 46), "w": (255, 250, 236), "W": (222, 208, 190), "k": (150, 130, 128),
    "r": (222, 70, 62), "R": (164, 40, 50), "p": (255, 150, 138),
    "y": (255, 208, 84), "Y": (222, 146, 44), "g": (112, 196, 84), "G": (58, 136, 66),
    "b": (92, 186, 232), "B": (46, 118, 190), "c": (190, 236, 250),
    "n": (190, 122, 66), "N": (134, 78, 44), "o": (240, 178, 112),
    "s": (178, 186, 204), "S": (116, 122, 150), "v": (178, 120, 226), "V": (112, 66, 170), "l": (226, 190, 252),
}

# Mismo orden que AppList en Apps/Home.cs. Cada una: color de la casilla y dibujo de 16 x 16.
APPS = [
    ("Tienda", (66, 134, 214), [
        "................", ".....######.....", "....#......#....", "....#......#....", "..############..", "..#wwwwwwwwww#..",
        "..#wwwwwwwwww#..", "..#wwwwyywwww#..", "..#wwwwyywwww#..", "..#wyyyyyyyyw#..", "..#wwyyyyyyww#..", "..#wwwyyyywww#..",
        "..#WWyYWWYyWW#..", "..#WWWWWWWWWW#..", "..############..", "................"]),
    ("Notas", (222, 92, 70), [
        "................", "..##########....", "..#YwwwwwwwW#...", "..#YwwwwwwwW#.##", "..#YwkkkkkwW##p#", "..#YwwwwwwwW#yy#",
        "..#YwkkkkkW#yy#.", "..#Ywwwwww#yY#..", "..#Ywkkkw#yY#...", "..#Ywwwww#Y##...", "..#Ywkkkw##W#...", "..#YwwwwwwwW#...",
        "..#YWWWWWWWW#...", "..##########....", "................", "................"]),
    ("Calendario", (238, 150, 56), [
        "................", "....#......#....", "...#s#....#s#...", "..##s######s##..", "..#rsrrrrrrsr#..", "..#rrrrrrrrrr#..",
        "..#RRRRRRRRRR#..", "..#wwwwwwwwww#..", "..#wkwkwkwkww#..", "..#wwwwwwwwww#..", "..#wkwkwrrwkw#..", "..#wwwwwrrwww#..",
        "..#WkWkWWWWWW#..", "..#WWWWWWWWWW#..", "..############..", "................"]),
    ("Horarios", (136, 104, 204), [
        "................", ".....######.....", "...##wwwwww##...", "..#wwww##wwww#..", "..#wwwwwwwwww#..", ".#wwwww##wwwww#.",
        ".#wwwww##wwwww#.", ".##wwww##wwww##.", ".##wwww####ww##.", ".#wwwwww###www#.", ".#wwwwwwwwwwwW#.", "..#wwwwwwwwwW#..",
        "..#WwwwwwwwWW#..", "...##WWWWWW##...", ".....######.....", "................"]),
    ("Carpinteria", (110, 158, 84), [
        "................", "....#######.....", "...#sssssss##...", "..#sswsssssSS#..", "..#sSSSSSSSSS#..", "...###SSS##SS#..",
        "......#no#.##...", "......#no#......", "......#nN#......", "......#no#......", "......#no#......", "......#nN#......",
        "......#rR#......", "......#rR#......", ".......##.......", "................"]),
    ("Iptv", (76, 84, 118), [
        "...#........#...", "....#......#....", ".....#....#.....", "..############..", ".#nnnnnnnnnnnn#.", ".#n#########oN#.",
        ".#n#bbwbbbb#yN#.", ".#n#bbwwbbb#oN#.", ".#n#bbwwwbb#yN#.", ".#n#BBwwBBB#oN#.", ".#n#BBwBBBB#oN#.", ".#n#########NN#.",
        ".#NNNNNNNNNNNN#.", "..############..", "...##......##...", "................"]),
    ("Agricultura", (222, 178, 96), [
        "................", "..###......###..", ".#yggg#..#gggy#.", "#ygggGg##gGgggy#", "#ggGGggGGggGGgg#", ".#gggGGGGGGggG#.",
        "..####GggG####..", "......#gG#......", "......#gG#......", "......#gG#......", "...####gG####...", "..#onnngGnnnN#..",
        ".#onnnnnnnnnNN#.", ".#nnNnnNnnNnNN#.", "..#NNNNNNNNNN#..", "...##########..."]),
    ("Combate", (158, 62, 66), [
        "...........####.", "..........#wws#.", ".........#wwsS#.", "........#wwsS#..", ".......#wwsS#...", "......#wwsS#....",
        "..##.#wwsS#.....", "..#y#wwsS#......", "..#yywsS#.......", "...#yyY#........", "...#nyyY#.......", "..#nN#yyY#......",
        ".#nN#.####......", "#rN#............", "#rR#............", ".##............."]),
    ("Equipo", (92, 124, 168), [
        "................", "......####......", ".....#lwvv#.....", "....#lwvvvV#....", "....#vvvvVV#....", ".....#vvVV#.....",
        "....##yVVY##....", "...#yy####yY#...", "..#yy#....#yY#..", "..#yy#....#YY#..", "..#yy#....#YY#..", "..#yY#....#YY#..",
        "...#yY####YY#...", "....#yYYYYY#....", ".....######.....", "................"]),
    ("Cocina", (88, 184, 146), [
        "................", ".....w...w......", "....w...w...w...", ".....w...w...w..", "....w...w...w...", "................",
        "..############..", ".#ssrrssggssoS#.", "##############.#", "#S#rRRRRRRRR#S##", ".##rrRRRRRRR##..", "..#rrRRRRRRR#...",
        "..#rrRRRRRRR#...", "...#RRRRRRR#....", "....#######.....", "................"]),
    ("Peces", (56, 164, 190), [
        "................", "................", "......#####.....", ".....#yyyyY#....", "....##########..", "##.#ooyyyyyyyy#.",
        "#Y#oYoyYyyyy#yy#", "#yYyyyYyyYyy#yy#", "#yYyyYyyYyyyyyy#", "#Y#oyyyYyyyyoo#.", "##.#oooooooow#..", "....#########...",
        "......#YY#......", ".......##.......", "................", "................"]),
    ("Minerales", (92, 78, 148), [
        "................", "................", "...##########...", "..#lwlvvvvvVV#..", ".#lwlvlvvvvVVV#.", "#lwlvlllvvvvVVV#",
        "################", "#vllv#lllv#VVVV#", ".#vll#llvv#VVV#.", "..#vl#lvvv#VV#..", "...#v#lvvv#V#...", "....#v#vv#V#....",
        ".....##vv##.....", "......#VV#......", ".......##.......", "................"]),
    ("Vecinos", (240, 132, 158), [
        "................", "................", "...###....###...", "..#rrr#..#rrr#..", ".#rpprr##rrrrr#.", ".#pwprrrrrrrrR#.",
        ".#pprrrrrrrrrR#.", ".#rrrrrrrrrrrR#.", "..#rrrrrrrrrR#..", "...#rrrrrrrR#...", "....#rrrrrR#....", ".....#rrrR#.....",
        "......#rR#......", ".......##.......", "................", "................"]),
]

TELEFONO = [
    "...##########...", "..#OOOOOOOOOO#..", "..#OdddkkdddC#..", "..#OaaaaaaaaC#..", "..#OrraggayyC#..", "..#ORRaGGaYYC#..",
    "..#OaaaaaaaaC#..", "..#OvvabbappC#..", "..#OVVaBBaPPC#..", "..#OaaaaaaaaC#..", "..#OmmmmmmmmC#..", "..#OggmmmgggC#..",
    "..#OGGGgGGGGC#..", "..#OdddwwdddC#..", "..#CCCCCCCCCC#..", "...##########...",
]
PAL_TELEFONO = {
    "#": (62, 28, 34), "O": (246, 170, 104), "C": (190, 102, 62), "d": (52, 44, 70), "k": (132, 122, 156), "w": (236, 230, 244),
    "a": (196, 236, 246), "m": (132, 168, 208), "r": (240, 92, 76), "R": (190, 54, 60), "g": (116, 204, 84), "G": (54, 140, 72),
    "y": (255, 212, 84), "Y": (232, 152, 48), "v": (178, 124, 230), "V": (120, 72, 180), "b": (86, 164, 236), "B": (48, 108, 196), "p": (250, 140, 170), "P": (214, 84, 130),
}


def mezcla(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def casilla(n):
    """Casilla de n x n con las esquinas redondeadas."""
    corte = {0: 3, 1: 2, 2: 1}
    out = set()
    for y in range(n):
        c = corte.get(min(y, n - 1 - y), 0)
        out |= {(x, y) for x in range(c, n - c)}
    return out


def icono(color, filas):
    im = Lienzo(24, 24)
    forma = casilla(24); filo = border(forma)
    for x, y in forma:
        im.dot(x, y, mezcla(mezcla(color, (255, 255, 255), .22), mezcla(color, (40, 20, 70), .16), min(1, max(0, (y - 2) // 4 / 4))))
    dentro = border(forma - filo)
    for x, y in dentro:
        if y <= 2 or (x == 1 and y < 14): im.dot(x, y, mezcla(color, (255, 255, 255), .55))
        elif y >= 21 or (x == 22 and y > 9): im.dot(x, y, mezcla(color, (40, 20, 70), .38))
    im.fill(filo, mezcla(color, (40, 16, 40), .68))
    # Sombra del dibujo sobre la casilla.
    for j, fila in enumerate(filas):
        for i, ch in enumerate(fila):
            if ch != "." and (4 + i, 5 + j) in forma - filo: im.dot(4 + i, 5 + j, mezcla(color, (40, 20, 70), .42))
    im.stamp(4, 4, filas, PAL)
    return im


def marco():
    """Marco de cobre de 32 x 32 que se estira por el centro. Cada píxel se ve como 4 x 4."""
    im = Lienzo(32, 32)
    n = 32
    def dentro(x, y, r, m):
        x0, y0 = min(x, n - 1 - x) - m, min(y, n - 1 - y) - m
        if x0 < 0 or y0 < 0: return False
        return x0 >= r or y0 >= r or (r - .5 - x0) ** 2 + (r - .5 - y0) ** 2 <= r * r
    capas = [(9, 0, (54, 26, 34)), (8, 1, None), (7, 2, (150, 78, 52)), (7, 3, (44, 36, 58)), (5, 5, "hueco")]
    for y in range(n):
        for x in range(n):
            for r, m, c in capas:
                if not dentro(x, y, r, m): break
                if c is None: c = (250, 180, 112) if x + y < n - 6 else (196, 108, 68)
                im.dot(x, y, None if c == "hueco" else c)
    return im


CIELOS = {
    "primavera": [(104, 186, 232), (160, 216, 238), (216, 240, 232), (255, 236, 212)],
    "verano": [(60, 150, 226), (110, 194, 240), (176, 228, 244), (238, 248, 224)],
    "otono": [(120, 122, 186), (206, 150, 172), (246, 184, 138), (255, 222, 158)],
    "invierno": [(110, 148, 198), (156, 188, 222), (200, 218, 236), (236, 240, 246)],
}
TIERRAS = {
    "primavera": dict(lejos=(142, 176, 210), medio=(110, 160, 170), nieve=(244, 250, 252), colina=[(128, 196, 108), (96, 172, 86), (66, 142, 74)], arbol=[(40, 104, 72), (60, 134, 80), (96, 168, 92)], copa=[(206, 104, 142), (240, 150, 178), (255, 196, 208)], flor=[(255, 236, 130), (255, 170, 196), (255, 255, 255)]),
    "verano": dict(lejos=(120, 168, 206), medio=(84, 146, 158), nieve=(240, 250, 252), colina=[(116, 196, 84), (76, 168, 70), (44, 132, 66)], arbol=[(24, 88, 66), (40, 120, 72), (74, 156, 78)], copa=[(40, 122, 62), (72, 164, 70), (124, 200, 86)], flor=[(255, 214, 70), (250, 112, 92), (150, 170, 255)]),
    "otono": dict(lejos=(172, 130, 160), medio=(142, 100, 120), nieve=(255, 238, 226), colina=[(216, 164, 84), (190, 128, 64), (150, 92, 58)], arbol=[(86, 70, 62), (112, 92, 66), (146, 118, 74)], copa=[(176, 66, 44), (222, 106, 50), (248, 160, 66)], flor=[(196, 74, 50), (240, 166, 60), (150, 74, 100)]),
    "invierno": dict(lejos=(150, 172, 206), medio=(124, 146, 188), nieve=(255, 255, 255), colina=[(238, 244, 252), (214, 226, 242), (186, 204, 230)], arbol=[(50, 82, 110), (70, 108, 130), (226, 238, 248)], copa=[(60, 92, 118), (120, 156, 180), (240, 246, 252)], flor=[(255, 255, 255), (232, 240, 250), (206, 220, 240)]),
}


def pino(im, x, y, h, c):
    """Pino con la base en (x, y)."""
    im.rect(x, y - 2, x, y, (90, 58, 48))
    for k in range(h):
        w = (k % 4) + k // 4 + (k > 0)
        for i in range(-w, w + 1): im.dot(x + i, y - 2 - h + k, c[2] if i < 0 and k % 4 < 2 else c[0] if i > w // 3 or k % 4 == 3 else c[1])


def arbol(im, x, y, r, c):
    """Árbol de copa redonda con la base en (x, y)."""
    im.rect(x - 1, y - r, x + 1, y, (110, 70, 52)); im.rect(x + 1, y - r, x + 1, y, (78, 48, 44))
    bolas = [(-r * .7, 0, r * .72), (r * .7, 0, r * .72), (0, -r * .6, r * .85), (0, r * .2, r * .8)]
    copa = {(x + i, y - r - r // 2 + j) for i in range(-2 * r, 2 * r + 1) for j in range(-2 * r, 2 * r + 1) if any((i - a) ** 2 + (j - b) ** 2 <= q * q for a, b, q in bolas)}
    for a, b in copa:
        luz = (a - x) + (b - (y - 1.5 * r))
        im.dot(a, b, c[2] if luz < -r * .8 or (luz < -r * .4 and (a + b) % 2) else c[0] if luz > r * .8 or (luz > r * .4 and (a + b) % 2) else c[1])


def fondo(nombre):
    W, H = 128, 184
    im = Lienzo(W, H); cielo = CIELOS[nombre]; t = TIERRAS[nombre]
    for y in range(H):
        p = min(y / 118, .999) * (len(cielo) - 1); k = int(p); f = p - k
        for x in range(W):
            # Bandas de color con una fila de transición punteada.
            q = math.floor(f * 5) / 5 + (.2 if f * 5 % 1 > .7 and (x + y) % 2 else 0)
            im.dot(x, y, mezcla(cielo[k], cielo[k + 1], min(q, 1)))
    # Nubes de base plana.
    for cx, cy, s in ((22, 50, 9), (100, 34, 12), (66, 68, 7)):
        forma = {(cx + i, cy + j) for i in range(-3 * s, 3 * s) for j in range(-s, 1) for a, b, q in ((-s, 0, s * .5), (0, -s * .2, s * .72), (s * .9, 0, s * .55), (s * 1.7, 0, s * .3), (-s * 1.6, 0, s * .28)) if (i - a) ** 2 + (j - b) ** 2 <= q * q}
        for x, y in forma: im.dot(x, y, (255, 255, 255) if y < cy - 1 else mezcla(cielo[1], (255, 255, 255), .6))
    # Montañas.
    for base, alto, paso, c, fase in ((112, 40, 46, t["lejos"], 10), (118, 26, 34, t["medio"], 34)):
        for x in range(W):
            d = (x + fase) % paso; pico = abs(d - paso / 2) / (paso / 2)
            alt = alto * (.62 + .38 * (((x + fase) // paso * 5) % 3) / 2)
            cima = round(base - alt * (1 - pico) + (d * 7 % 3 - 1) * .8)
            for y in range(cima, base + 14):
                nieve = c == t["lejos"] and y - (base - alt) < alt * .3 + (x * 5 % 4)
                sombra = d > paso / 2 + (y * 3 % 4) - 1
                im.dot(x, y, mezcla(t["nieve"], c, .35) if nieve and sombra else t["nieve"] if nieve else mezcla(c, (60, 60, 110), .16) if sombra else c)
    # Colinas, con pinos sobre la primera y árboles delante.
    colinas = [(122, 5, 40, .4), (138, 7, 58, 2.2), (160, 6, 72, 4.4)]
    alto = lambda k, x: round(colinas[k][0] + colinas[k][1] * math.sin(x / colinas[k][2] * 2 * math.pi + colinas[k][3]))
    for k, c in enumerate(t["colina"]):
        if k == 1:
            for x in (6, 14, 21, 84, 93, 99, 108, 117, 124): pino(im, x, alto(0, x) + 5 + x % 3, 12 + x * 5 % 7, t["arbol"])
        if k == 2:
            # Granja con su huerto, a media ladera.
            hx, hy = 46, alto(1, 46) + 8
            muro, tejado = (232, 206, 164), (176, 72, 62)
            im.rect(hx - 8, hy - 8, hx + 8, hy, muro); im.rect(hx + 5, hy - 8, hx + 8, hy, mezcla(muro, (90, 60, 90), .25))
            for j in range(7): im.rect(hx - 11 + j, hy - 9 - j, hx + 11 - j, hy - 9 - j, mezcla(tejado, (60, 20, 50), .25) if j % 2 else tejado)
            if nombre == "invierno":
                for j in range(3, 7): im.rect(hx - 11 + j, hy - 9 - j, hx + 11 - j, hy - 9 - j, (246, 250, 255))
            im.rect(hx + 4, hy - 19, hx + 6, hy - 14, (140, 110, 110)); im.rect(hx - 2, hy - 5, hx + 1, hy, (120, 70, 50))
            im.rect(hx - 6, hy - 5, hx - 4, hy - 3, (120, 196, 226)); im.rect(hx + 4, hy - 5, hx + 6, hy - 3, (100, 160, 200))
            for j in range(3):
                for i in range(0, 22, 1):
                    im.dot(64 + i, hy - 1 + j * 3, mezcla(c, (110, 66, 50), .8) if nombre != "invierno" else (196, 210, 232))
                    if i % 3 == 1 and nombre != "invierno": im.rect(64 + i, hy - 3 + j * 3, 64 + i, hy - 2 + j * 3, t["copa"][1] if j == 1 else t["arbol"][2])
            arbol(im, 14, alto(1, 14) + 12, 9, t["copa"]); arbol(im, 108, alto(1, 108) + 13, 10, t["copa"])
        for x in range(W):
            y0 = alto(k, x)
            for y in range(y0, H):
                im.dot(x, y, mezcla(c, (255, 255, 230), .35) if y == y0 else mezcla(c, (30, 40, 90), .12) if y - y0 > 9 and (x + y * 2) % 9 < 1 else c)
    return im


def primer_plano(im, nombre):
    """Flores y matas en la parte baja, sin repetir patrones."""
    rnd = random.Random(3); t = TIERRAS[nombre]; c = t["colina"][2]
    for _ in range(46):
        x, y = rnd.randrange(2, 126), rnd.randrange(168, 183)
        im.dot(x, y, mezcla(c, (20, 40, 60), .3)); im.dot(x + 1, y - 1, mezcla(c, (255, 255, 220), .25))
    for _ in range(20):
        x, y = rnd.randrange(3, 125), rnd.randrange(169, 182); f = rnd.choice(t["flor"])
        for a, b in ((0, -1), (-1, 0), (1, 0), (0, 1)): im.dot(x + a, y + b, f)
        im.dot(x, y, mezcla(f, (150, 90, 40), .5))


if __name__ == "__main__":
    hoja = Lienzo(24 * len(APPS), 24)
    for i, (_, color, filas) in enumerate(APPS):
        assert len(filas) == 16 and all(len(f) == 16 for f in filas), _
        hoja.paste(icono(color, filas), i * 24, 0)
    hoja.save(os.path.join(SALIDA, "movil_apps.png"))
    marco().save(os.path.join(SALIDA, "movil_marco.png"))
    assert all(len(f) == 16 for f in TELEFONO)
    tel = Lienzo(16, 16); tel.stamp(0, 0, TELEFONO, PAL_TELEFONO); tel.save(os.path.join(SALIDA, "movil_objeto.png"))
    fondos = Lienzo(128 * 4, 184)
    for i, nombre in enumerate(CIELOS):
        f = fondo(nombre); primer_plano(f, nombre); fondos.paste(f, i * 128, 0)
    fondos.save(os.path.join(SALIDA, "movil_fondos.png"))
