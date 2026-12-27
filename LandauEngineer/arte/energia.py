"""Dibuja los generadores (energia.png) y las piezas de las cintas (piezas.png)."""
import math
import os

from lienzo import Lienzo, border, oval

SALIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets")
# Una letra por color: K contorno; d c l h cobre; i m n o hierro; a b e g madera; x blanco roto
TINTA = {"K": (56, 28, 46), "d": (132, 56, 50), "c": (190, 94, 56), "l": (234, 146, 82), "h": (255, 212, 146),
         "i": (62, 62, 94), "m": (98, 106, 140), "n": (144, 156, 184), "o": (208, 220, 232),
         "a": (94, 46, 46), "b": (146, 82, 50), "e": (192, 124, 68), "g": (232, 176, 104),
         "x": (255, 246, 222), "r": (222, 62, 54), "R": (150, 34, 52), "y": (255, 206, 88), "G": (120, 228, 104)}
K = TINTA["K"]
FUEGO = [(168, 40, 40), (232, 98, 40), (255, 176, 64), (255, 240, 168)]
AGUA = [(38, 78, 158), (58, 126, 206), (108, 184, 236), (222, 246, 252)]


def caja(x0, y0, x1, y1):
    return {(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)}


MOTOR = """
.........KKKKK..
.........KonmK..
.........KKKKK..
..........KniK..
....KKKKKKKniK..
..KKllhhlcKniK..
.KllhhllcccKKcK.
.KlhhllccccccdK.
.KlhlKKKKKccddK.
.KhlKxxxxxKcddK.
.KllKxxxxxKcddK.
.KllKxxxxxKcddK.
.KlccKKKKKccddK.
KKKKKKKKKKKKKKKK
KonnonnonnonnmmK
KKKKKKKKKKKKKKKK
.KnmmmmmmmmmmiK.
.KnmKKKKKKKKmiK.
.KnmKffffffKmiK.
.KnmKffffffKmiK.
.KnmKffffffKmiK.
.KnmKffffffKmiK.
.KnmKKKKKKKKmiK.
KKKKKKKKKKKKKKKK
KonmK......KnmiK
KKKKK......KKKKK
""".split()


def motor(k, encendido=True):
    im = Lienzo(16, 32)
    for i in range(3 if encendido else 0):                                    # humo
        h = (i * 4 + k) % 12 / 2
        r = 1 + h * .28
        im.fill(oval(11.5 + math.sin(h * 1.4) * 1.1, 5 - h, r, r * .85), (238, 232, 240, int(225 - h * 30)))
    im.stamp(0, 6, MOTOR, {**TINTA, "f": (58, 26, 42)})
    sube = 1 if encendido and k % 2 else 0                                    # válvula de latón
    im.rect(4, 8 - sube, 7, 10, K); im.rect(5, 9 - sube, 6, 10, TINTA["y"]); im.dot(6, 10, TINTA["l"])
    # Manómetro: la aguja tiembla mientras hay fuego
    punta = ((6, 15), (7, 15), (8, 15), (7, 15))[k] if encendido else (5, 17)
    im.line(7, 17, *punta, TINTA["r"]); im.dot(9, 17, TINTA["n"]); im.dot(9, 15, TINTA["r"])
    if encendido:
        for x in range(5, 11):
            alto = (2, 3, 4, 3, 4, 2)[(x - 5 + k * 2) % 6]
            for j in range(4):
                im.dot(x, 27 - j, FUEGO[3] if j == 0 and 5 < x < 10 else FUEGO[2] if j < alto - 1 else FUEGO[1] if j < alto else FUEGO[0])
        im.rect(5, 28, 10, 28, FUEGO[0]); im.rect(3, 24, 3, 27, TINTA["l"]); im.rect(12, 24, 12, 27, TINTA["l"])
    return im


PLACA = [(28, 42, 104), (42, 72, 158), (66, 116, 206), (124, 184, 238)]


def solar(k):
    im = Lienzo(16, 32)
    im.rect(6, 22, 9, 29, K); im.rect(7, 22, 7, 29, TINTA["g"]); im.rect(8, 22, 8, 29, TINTA["b"])     # poste
    im.stamp(1, 26, ("KKKKKKKKKKKKKK", "KhllllllllllcK", "KlccccccccccdK", "KcddddddddddaK", "KKKKKKKKKKKKKK"), TINTA)      # batería
    im.rect(3, 28, 5, 28, K); im.dot(3 + k % 3, 28, TINTA["G"]); im.dot(11, 28, TINTA["y"]); im.dot(12, 28, TINTA["y"])
    for y in range(7, 25):                                                    # panel inclinado: más estrecho arriba
        mete = (24 - y) // 9
        for x in range(mete, 16 - mete):
            borde = x in (mete, 15 - mete) or y in (7, 24)
            marco = x in (mete + 1, 14 - mete) or y in (8, 23)
            if borde: c = K
            elif marco: c = TINTA["o"] if y == 8 or x == mete + 1 else TINTA["m"] if y == 23 else TINTA["n"]
            else:
                fila, dentro = divmod(y - 9, 5)
                col = (x - 2) // 4
                if dentro == 4 or x in (5, 10): c = PLACA[0]
                else:
                    c = PLACA[2] if dentro == 0 or (x - 1) % 5 == 1 and dentro < 2 else PLACA[1]
                    paso = (x + y) - 10 - k * 8
                    if 0 <= paso < 2: c = (230, 248, 255)
                    elif 2 <= paso < 4: c = PLACA[3]
            im.dot(x, y, c)
    return im


def eolico(k):
    """Molino de granja: torre de madera y rueda de aspas."""
    im = Lienzo(16, 32)
    for y in range(11, 30):                                                   # patas
        d = 1.2 + (y - 11) * .27
        for lado in (-1, 1):
            x = round(7.5 + lado * d)
            im.rect(x - 1, y, x + 1, y, K)
    for y0, y1 in ((16, 21), (21, 27)):                                       # riostras
        a, b = 1.2 + (y0 - 11) * .27, 1.2 + (y1 - 11) * .27
        im.line(round(7.5 - a), y0, round(7.5 + b), y1, TINTA["b"]); im.line(round(7.5 + a), y0, round(7.5 - b), y1, TINTA["b"])
    for y in range(11, 30):
        d = 1.2 + (y - 11) * .27
        im.dot(round(7.5 - d), y, TINTA["g"]); im.dot(round(7.5 + d), y, TINTA["e"])
    im.stamp(0, 27, ("KKKKKKKKKKKKKKKK", "KonnnnnnnnnnnnmK", "KnmmmmmmmmmmmmiK", "KKKKKKKKKKKKKKKK"), TINTA)
    im.rect(6, 25, 9, 28, K); im.rect(7, 26, 8, 27, TINTA["y" if k % 2 else "G"])
    aspas = {}
    for x in range(16):
        for y in range(17):
            dx, dy = x - 7.5, y - 7.8
            r = math.hypot(dx, dy)
            giro = (math.degrees(math.atan2(dy, dx)) - k * 15) % 60
            if 1.6 < r <= 7.4 and giro < 36:
                aspas[x, y] = TINTA["r" if giro < 22 else "R"] if r > 5.7 else TINTA["x"] if giro < 20 else (206, 196, 204)
    for x, y in aspas:                                                        # contorno
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + a, y + b) not in aspas: im.dot(x + a, y + b, K)
    for p, c in aspas.items(): im.dot(*p, c)
    im.fill(oval(7.5, 7.5, 2.2, 2.2), K); im.rect(7, 7, 8, 8, TINTA["l"]); im.dot(7, 7, TINTA["h"])
    return im


def rueda(k):
    im = Lienzo(16, 32)
    cx, cy = 7.5, 19.5
    for r in range(6):                                                        # palas
        a = math.radians(r * 60 + k * 15)
        for grueso, c in ((1.5, K), (.6, TINTA["g"])):
            for x in range(16):
                for y in range(9, 31):
                    dx, dy = x - cx, y - cy
                    largo, ancho = dx * math.cos(a) + dy * math.sin(a), abs(dy * math.cos(a) - dx * math.sin(a))
                    if 6 < largo < (8.6 if c == K else 7.9) and ancho < grueso: im.dot(x, y, c)
    for x in range(16):
        for y in range(10, 30):
            dx, dy = x - cx, y - cy
            r = math.hypot(dx, dy)
            if r <= 7: im.dot(x, y, K if r > 6.3 else TINTA["g"] if r > 5.1 and dx + dy < -2 else TINTA["e"] if r > 5.1 and dx + dy < 5 else TINTA["b"] if r > 5.1 else (74, 40, 52))
            if r <= 5.1:                                                      # radios
                ang = (math.degrees(math.atan2(dy, dx)) - k * 15) % 60
                if math.radians(min(ang, 60 - ang)) * r < .56: im.dot(x, y, TINTA["e"])
    im.fill(oval(cx, cy, 1.6, 1.6), K); im.rect(7, 19, 8, 20, TINTA["l"]); im.dot(7, 19, TINTA["h"])
    # Dinamo de cobre con su correa
    im.rect(7, 12, 8, 16, K)
    im.stamp(3, 6, ("KKKKKKKKKK", "KhlKllKlcK", "KlcKccKcdK", "KlcKccKcdK", "KcdKddKddK", "KKKKKKKKKK"), TINTA)
    im.rect(7, 4, 8, 5, K); im.dot(7, 5, TINTA["y"]); im.dot(8, 5, TINTA["G" if k % 2 else "y"])
    for x in range(16):                                                       # agua
        cresta = 26 + ((x + k * 2) % 8 in (0, 1, 2, 7))
        for y in range(cresta, 32):
            hondo = y - cresta
            im.dot(x, y, AGUA[3] if hondo == 0 else AGUA[2] if hondo == 1 else AGUA[1] if hondo < 4 else AGUA[0])
        if (x * 3 + k * 4) % 16 < 3: im.dot(x, 29, AGUA[2])
    for x, y in ((1, 24), (14, 23), (13, 25)):                                # salpicaduras
        im.dot(x, y - (k + x) % 3, AGUA[3])
    return im


GOMA = [(44, 36, 58), (64, 56, 80), (84, 76, 102)]


def cinta(k):
    """Avanza hacia arriba; el juego la gira."""
    im = Lienzo(16, 16)
    for y in range(16):
        v = (y + k * 2) % 8                                                   # tablillas de goma
        im.rect(2, y, 13, y, GOMA[2] if v == 0 else GOMA[0] if v == 7 else GOMA[1])
        for d in range(4):                                                    # flecha
            if v - 2 - d in (0, 1): c = TINTA["y"] if v - 2 - d == 0 else TINTA["c"]; im.dot(7 - d, y, c); im.dot(8 + d, y, c)
        for x, c in ((0, "K"), (1, "l"), (14, "l"), (15, "K")): im.dot(x, y, TINTA[c])
        im.dot(2, y, GOMA[0]); im.dot(13, y, GOMA[0])
        if y % 8 == 4: im.dot(1, y, TINTA["h"]); im.dot(14, y, TINTA["h"])
        if y % 8 == 5: im.dot(1, y, TINTA["d"]); im.dot(14, y, TINTA["d"])
    return im


ICONO_CINTA = """
.....KKKKKK.....
....KggyygeK....
....KggyygeK....
....KbbccbaK....
....KeeeeebK....
.KKKKeeeeebKKKK.
KppppKKKKKKppppK
KpqqpqyqqyqqppqK
KpqqpqqyqqyqpqqK
KpqqpqyqqyqqpqqK
KKKKKKKKKKKKKKKK
KhllllllllllllcK
KlcKdccccccdKcdK
KKKoKKKKKKKKoKKK
..KnmK....KnmK..
..KKKK....KKKK..
""".split()

FILTRO = """
.KKKKKKKKKKKKKK.
KhllllllllllllcK
KlnonononononodK
KKnmnmnmnmnmnmKK
.KKKKKKKKKKKKKK.
..KhlcccccccdK..
...KhlccccddK...
....KhlcccdK....
.....KhlcdK.....
.....KKKKKK.....
.....KonmiK.....
.....KKKKKK.....
......KlcK......
......KlcK......
......KKKK......
.......yy.......
""".split()


def icono_cinta():
    im = Lienzo(16, 16)
    im.stamp(0, 0, ICONO_CINTA, {**TINTA, "p": GOMA[1], "q": GOMA[2]})
    return im


def marco_filtro():
    """Placa sobre la cinta donde se ve lo que deja pasar."""
    im = Lienzo(16, 16)
    forma = caja(2, 2, 13, 13) - {(2, 2), (13, 2), (2, 13), (13, 13)}
    im.fill(forma, TINTA["l"]); im.fill(border(forma), K)
    im.rect(4, 12, 12, 12, TINTA["d"]); im.rect(12, 4, 12, 12, TINTA["d"]); im.rect(3, 3, 11, 3, TINTA["h"])
    im.rect(4, 4, 11, 11, TINTA["x"]); im.rect(4, 4, 11, 4, (226, 200, 168)); im.rect(4, 4, 4, 11, (226, 200, 168))
    return im


if __name__ == "__main__":
    hoja = Lienzo(64, 160)
    for fila, dibujo in enumerate((motor, solar, eolico, rueda)):
        for k in range(4): hoja.paste(dibujo(k).crop(0, 0, 16, 32), k * 16, fila * 32)
    hoja.paste(motor(0, False), 0, 128)
    hoja.save(os.path.join(SALIDA, "energia.png"))
    piezas = Lienzo(64, 64)
    piezas.paste(icono_cinta(), 0, 0)
    piezas.stamp(16, 0, FILTRO, TINTA)
    piezas.paste(marco_filtro(), 32, 0)
    for k in range(4): piezas.paste(cinta(k), k * 16, 16)
    piezas.save(os.path.join(SALIDA, "piezas.png"))