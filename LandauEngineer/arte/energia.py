"""Dibuja los generadores (energia.png) y las piezas de las cintas (piezas.png)."""
import math
import os

from lienzo import Lienzo, border, oval, solid

SALIDA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets")
LINEA = (52, 34, 48)
COBRE = [LINEA, (142, 74, 52), (200, 112, 70), (244, 164, 104)]
ACERO = [LINEA, (92, 98, 128), (142, 152, 178), (198, 208, 224)]
MADERA = [LINEA, (112, 66, 44), (160, 102, 60), (204, 146, 90)]
AZUL = (44, 72, 142)


def caja(x0, y0, x1, y1):
    return {(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)}


def motor(k, encendido=True):
    im = Lienzo(16, 32)
    solid(im, caja(10, 6, 13, 15), ACERO, depth=1, dither=False)            # chimenea
    im.rect(9, 5, 14, 6, LINEA); im.rect(10, 5, 13, 5, ACERO[3])
    for i in range(3 if encendido else 0):                                    # humo
        h = (i * 2 + k) % 6
        if h < 5: im.fill(oval(11.5 + (h % 2), 4 - h * .8, .8 + h * .25, .8 + h * .15), (226, 222, 232, 220 - h * 35))
    sube = (0, 1, 2, 1)[k]
    solid(im, caja(2, 9 + sube, 7, 14 + sube), COBRE, depth=1, dither=False)  # pistón
    im.rect(3, 11 + sube, 6, 11 + sube, COBRE[1])
    solid(im, caja(1, 14, 14, 29), ACERO, depth=2)                            # bloque
    im.rect(2, 16, 13, 16, ACERO[1])
    for x in (3, 12):
        for y in (18, 27): im.dot(x, y, LINEA); im.dot(x, y - 1, ACERO[3])
    im.fill(oval(7.5, 22, 4.2, 4.2), LINEA)                                   # hogar
    fuego = [(196, 62, 40), (240, 128, 48), (255, 214, 96)]
    im.fill(oval(7.5, 22, 3.2, 3.2), (92, 32, 40))
    for x in range(5, 11) if encendido else ():
        alto = 2 + (x * 3 + k * 2) % 4
        for j in range(alto): im.dot(x, 24 - j, fuego[2] if j == 0 else fuego[1] if j < alto - 1 else fuego[0])
    im.rect(2, 30, 4, 31, LINEA); im.rect(11, 30, 13, 31, LINEA)
    return im


def solar(k):
    im = Lienzo(16, 32)
    im.rect(7, 23, 8, 29, ACERO[1]); im.rect(6, 23, 6, 29, LINEA); im.rect(9, 23, 9, 29, LINEA)
    solid(im, caja(3, 28, 12, 31), ACERO, depth=1, dither=False)
    panel = {(x, y) for y in range(9, 25) for x in range(16) if (24 - y) // 8 <= x <= 15 - (24 - y) // 8}
    im.fill(panel, LINEA); dentro = panel - border(panel)
    for x, y in dentro:
        c = (74, 118, 200) if (x + y) % 9 < 3 else AZUL
        if x in (5, 10) or y in (13, 17, 21): c = (150, 172, 214)
        if 0 <= (x + y - 12 - k * 7) < 2: c = (210, 236, 255)                 # brillo que cruza la placa
        im.dot(x, y, c)
    im.rect(1, 24, 14, 24, ACERO[2])
    return im


def eolico(k):
    im = Lienzo(16, 32)
    for y in range(9, 30):
        w = 1 if y < 20 else 2
        im.rect(8 - w, y, 7 + w, y, LINEA)
        im.rect(8 - w + (w > 1), y, 7 + w - (w > 1), y, (232, 236, 244)); im.dot(8 if w == 1 else 9, y, (178, 188, 208))
        if w == 1: im.dot(6, y, LINEA); im.dot(9, y, LINEA)
    solid(im, caja(3, 28, 12, 31), ACERO, depth=1, dither=False)
    for aspa in range(3):
        a = math.radians(aspa * 120 + k * 30 - 90)
        for r in range(1, 9):
            x, y = 7.5 + math.cos(a) * r * .86, 9 + math.sin(a) * r
            grueso = 1 if r > 5 else 1.5
            for px, py in oval(x, y, grueso, grueso): im.dot(px, py, LINEA)
    for aspa in range(3):
        a = math.radians(aspa * 120 + k * 30 - 90)
        for r in range(2, 8): im.dot(round(7.5 + math.cos(a) * r * .86), round(9 + math.sin(a) * r), (255, 255, 255) if r < 6 else (232, 88, 72))
    im.fill(oval(7.5, 9, 1.6, 1.6), LINEA); im.dot(7, 9, COBRE[3]); im.dot(8, 9, COBRE[2])
    return im


def rueda(k):
    im = Lienzo(16, 32)
    cx, cy = 7.5, 20
    im.fill(oval(cx, cy, 7.6, 8.4) - oval(cx, cy, 5.2, 6), LINEA)
    im.fill(oval(cx, cy, 6.7, 7.5) - oval(cx, cy, 5.8, 6.6), MADERA[2])
    for r in range(8):
        a = math.radians(r * 45 + k * 11.25)
        for d in range(1, 8): im.dot(round(cx + math.cos(a) * d * .82), round(cy + math.sin(a) * d * .92), MADERA[1] if d < 6 else MADERA[3])
        x, y = cx + math.cos(a) * 6.8, cy + math.sin(a) * 7.6
        im.dot(round(x), round(y), MADERA[3])
    im.fill(oval(cx, cy, 2.2, 2.2), LINEA); im.fill(oval(cx, cy, 1.2, 1.2), COBRE[2])
    for x in range(16):                                                       # agua
        y = 28 + (1 if (x + k) % 4 < 2 else 0)
        for j in range(y, 32): im.dot(x, j, (210, 240, 250) if j == y else (70, 150, 214) if j < 31 else (44, 102, 176))
    for i in range(3): im.dot((i * 5 + k * 3) % 15, 26 + (i + k) % 2, (210, 240, 250))
    solid(im, caja(5, 9, 10, 13), COBRE, depth=1, dither=False)               # dinamo
    im.rect(7, 14, 8, 17, LINEA)
    return im


def cinta(k):
    """Avanza hacia arriba; el juego la gira."""
    im = Lienzo(16, 16)
    im.rect(0, 0, 15, 15, (70, 66, 86))
    for y in range(16):
        if (y + k * 1) % 4 == 0: im.rect(2, y, 13, y, (58, 54, 74))
    for x, luz in ((0, ACERO[2]), (15, ACERO[2])):
        im.rect(x, 0, x, 15, luz)
    im.rect(1, 0, 1, 15, LINEA); im.rect(14, 0, 14, 15, LINEA)
    for base in (0, 8):
        for d in range(5):
            for g in range(2):
                y = (base + 3 + d + g - k * 2) % 16
                c = (255, 206, 88) if g == 0 else (214, 138, 48)
                im.dot(7 - d, y, c); im.dot(8 + d, y, c)
    return im


def icono_cinta():
    im = Lienzo(16, 16)
    im.fill(caja(0, 3, 15, 12), LINEA)
    im.rect(1, 4, 14, 4, ACERO[3]); im.rect(1, 11, 14, 11, ACERO[1]); im.rect(1, 5, 14, 10, (70, 66, 86))
    for x0 in (3, 8):
        for d in range(3):
            for g in range(2):
                c = (255, 206, 88) if g == 0 else (214, 138, 48)
                im.dot(x0 + d + g, 5 + d, c); im.dot(x0 + d + g, 10 - d, c)
    for x in (2, 13): im.rect(x - 1, 12, x + 1, 14, LINEA); im.dot(x, 13, ACERO[3])
    return im


FILTRO = [
    "................", ".##############.", ".#lccccccccccd#.", ".##############.", "..#lcccccccd#...", "..##lcccccd##...", "...#lcccccd#....", "....#lcccd#.....",
    ".....#lcd#......", ".....#lcd#......", ".....#lcd#......", ".....#lcd#......", ".....#lcd#......", "......###.......", "................", "................",
]


def marco_filtro():
    """Placa sobre la cinta donde se ve lo que deja pasar."""
    im = Lienzo(16, 16)
    forma = caja(3, 3, 12, 12) - {(3, 3), (12, 3), (3, 12), (12, 12)}
    im.fill(forma, (246, 230, 200)); im.fill(border(forma), COBRE[1])
    for x in range(5, 11): im.dot(x, 4, COBRE[2])
    return im


if __name__ == "__main__":
    hoja = Lienzo(64, 160)
    for fila, dibujo in enumerate((motor, solar, eolico, rueda)):
        for k in range(4): hoja.paste(dibujo(k).crop(0, 0, 16, 32), k * 16, fila * 32)
    hoja.paste(motor(0, False), 0, 128)
    hoja.save(os.path.join(SALIDA, "energia.png"))
    piezas = Lienzo(64, 64)
    piezas.paste(icono_cinta(), 0, 0)
    piezas.stamp(16, 0, FILTRO, {"#": LINEA, "l": COBRE[3], "c": COBRE[2], "d": COBRE[1]})
    piezas.paste(marco_filtro(), 32, 0)
    for k in range(4): piezas.paste(cinta(k), k * 16, 16)
    piezas.save(os.path.join(SALIDA, "piezas.png"))