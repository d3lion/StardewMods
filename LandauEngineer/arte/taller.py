"""Dibuja la fachada y los muebles del taller en assets/. Uso: python taller.py

La hoja del interior son 4 fotogramas, uno debajo de otro. Cada uno tiene dos mitades del tamaño del mapa: arriba el fondo
y abajo lo que tapa al jugador.
Las paredes, el suelo y los muebles corrientes son piezas del propio juego: las coloca mapa.py.
"""
from pathlib import Path
import energia
from lienzo import Lienzo, border, oval, poly, solid

OUT = Path(__file__).parent.parent / "assets"
# De oscuro a claro: contorno, sombra, base, luz y brillo
WOOD = ((74, 24, 36), (138, 58, 40), (188, 92, 46), (222, 130, 60), (250, 180, 98))
TRIM = ((52, 20, 40), (92, 40, 50), (134, 66, 58), (178, 100, 72), (220, 148, 98))
ROOF = ((12, 20, 46), (26, 48, 82), (42, 82, 114), (68, 122, 146), (124, 180, 184))
STONE = ((44, 34, 58), (86, 74, 98), (124, 112, 130), (164, 152, 160), (204, 194, 190))
TEAL = ((8, 30, 48), (18, 70, 84), (30, 110, 114), (62, 156, 144), (140, 212, 180))
METAL = ((32, 28, 52), (72, 72, 104), (114, 120, 150), (164, 174, 194), (226, 234, 240))
PLASTIC = ((40, 30, 48), (110, 92, 100), (166, 146, 138), (212, 196, 172), (246, 236, 212))
CARD = ((86, 44, 36), (160, 100, 60), (208, 150, 90), (236, 186, 122), (254, 220, 164))
ORANGE = ((94, 22, 24), (188, 66, 22), (242, 128, 28), (255, 184, 66), (255, 236, 156))
GREEN = ((12, 46, 36), (24, 96, 44), (52, 148, 48), (118, 200, 62), (196, 236, 110))
CREAM, CREAM_D = (255, 240, 208), (226, 190, 158)
GLASS, GLASS_D, GLASS_L = (120, 184, 226), (76, 132, 190), (206, 240, 250)
LIT, LIT_D, LIT_L = (255, 206, 96), (240, 156, 60), (255, 244, 184)
SCREEN, CYAN, LIME, RED, BLUE = (22, 34, 60), (108, 232, 226), (142, 240, 110), (232, 62, 62), (74, 112, 214)
SNOW, SNOW_D, SNOW_DD = (246, 250, 255), (198, 218, 244), (140, 170, 216)


def noise(x, y, k=0):
    """Azar fijo por casilla: el dibujo sale siempre igual."""
    n = (x * 374761393 + y * 668265263 + k * 69069) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffff) / 65536


def box(im, x, y, w, h, ramp, bevel=True):
    """Pieza con contorno, brillo arriba y a la izquierda y sombra abajo y a la derecha."""
    im.rect(x, y, x + w - 1, y + h - 1, ramp[0]); im.rect(x + 1, y + 1, x + w - 2, y + h - 2, ramp[2])
    if bevel and w > 3 and h > 3:
        im.line(x + w - 2, y + 1, x + w - 2, y + h - 2, ramp[1]); im.line(x + 1, y + h - 2, x + w - 2, y + h - 2, ramp[1])
        im.line(x + 1, y + 1, x + w - 2, y + 1, ramp[3]); im.line(x + 1, y + 1, x + 1, y + h - 3, ramp[3])
        im.dot(x + 1, y + 1, ramp[4])


def planks(im, mask, ramp, y0, step, seed):
    """Tablones horizontales con vetas y juntas al tresbolillo."""
    for x, y in mask:
        r, k = divmod(y - y0, step)
        c = ramp[2]
        if k == 0: c = ramp[3] if noise(x // 3, r, seed) > .18 else ramp[4]
        elif k == step - 1: c = ramp[1]
        elif noise(x // 4, y, seed) > .86: c = ramp[1] if k > 1 else ramp[3]
        if k < step - 1 and (x + int(noise(0, r, seed) * 29)) % 29 == 0: c = ramp[1]
        im.dot(x, y, c)


FONT = {"E": ("####", "#...", "###.", "#...", "#...", "####"), "L": ("#...", "#...", "#...", "#...", "#...", "####"), "C": (".###", "#...", "#...", "#...", "#...", ".###"),
        "T": ("####", ".##.", ".##.", ".##.", ".##.", ".##."), "R": ("###.", "#..#", "#..#", "###.", "#.#.", "#..#"), "O": (".##.", "#..#", "#..#", "#..#", "#..#", ".##.")}


def text(im, x, y, word, color, shadow):
    for ch in word:
        im.stamp(x, y + 1, FONT[ch], {"#": shadow}); im.stamp(x, y, FONT[ch], {"#": color}); x += 5


def tv(im, x, y, w, h, ramp, img=CYAN, k=0):
    box(im, x, y, w, h, ramp)
    im.rect(x + 2, y + 2, x + w - 6, y + h - 4, ramp[0]); im.rect(x + 3, y + 3, x + w - 7, y + h - 5, SCREEN)
    for a in range(x + 3, x + w - 6):      # nieve en la pantalla
        for b in range(y + 3, y + h - 4):
            n = noise(a, b, x + y + k * 50)
            if n > .62: im.dot(a, b, img if n > .84 else METAL[2])
    im.dot(x + w - 4, y + 3, ORANGE[3]); im.dot(x + w - 4, y + 5, ramp[4]); im.line(x + w - 4, y + 7, x + w - 4, y + h - 4, ramp[1])


# --- Fachada: 6 x 7 casillas, con la puerta en la columna 1 y el escaparate en las 3 y 4 ---

def slope(x):
    """Altura del borde superior del tejado en cada columna."""
    return 11 + max(0, 36 - x, x - 59) * 26 / 36


def facade(winter=False, night=False):
    im = Lienzo(96, 112)
    thick = 21
    wall = {(x, y) for x in range(4, 92) for y in range(30, 111) if y > slope(x) + thick - 2}
    planks(im, wall, WOOD, 30, 5, 3)
    for x, y in wall:                       # sombra del alero
        d = y - slope(x) - thick
        if d < 3 or (d < 5 and (x + y) % 2): im.dot(x, y, {WOOD[4]: WOOD[2], WOOD[3]: WOOD[1], WOOD[2]: WOOD[1], WOOD[1]: WOOD[0]}[im.get(x, y)])

    # Zócalo de piedra
    im.rect(4, 101, 91, 111, STONE[0])
    for row, (y, off) in enumerate(((102, 0), (107, 6))):
        x = 5 - off
        while x < 91:
            w = 9 + int(noise(x, row, 5) * 5)
            tone = noise(x, row, 9)
            for a in range(max(5, x), min(91, x + w - 1)):
                for b in range(y, y + 4):
                    c = STONE[3] if b == y or a == x else STONE[1] if b == y + 3 or a == x + w - 2 else STONE[2]
                    if tone > .7 and c == STONE[2]: c = STONE[3]
                    if tone < .25 and c == STONE[2]: c = STONE[1]
                    im.dot(a, b, c)
            x += w
    im.line(4, 100, 91, 100, TRIM[0]); im.line(4, 98, 91, 98, TRIM[4]); im.line(4, 99, 91, 99, TRIM[2])
    for x in (3, 88): box(im, x, 56, 5, 56, TRIM)
    for x in (3, 88):
        for y in (66, 84): im.dot(x + 2, y, TRIM[0]); im.dot(x + 2, y + 1, TRIM[4])

    # Ventana redonda del desván, con un engranaje de adorno
    solid(im, oval(47.5, 44, 8.4, 8.4), TRIM, depth=1)
    glass = oval(47.5, 44, 5.6, 5.6); im.fill(oval(47.5, 44, 6.4, 6.4), TRIM[0])
    im.fill(glass, LIT if night else GLASS); im.fill({(x, y) for x, y in glass if y > 46}, LIT_D if night else GLASS_D)
    im.line(47, 38, 47, 49, TRIM[1]); im.line(48, 38, 48, 49, TRIM[3]); im.line(42, 44, 53, 44, TRIM[1])
    im.line(43, 42, 45, 40, LIT_L if night else GLASS_L); im.line(50, 42, 52, 40, LIT_L if night else GLASS_L); im.dot(44, 42, LIT_L if night else GLASS_L)

    # Puerta con marco y escalón
    box(im, 14, 73, 20, 39, TRIM); im.rect(16, 76, 31, 111, TEAL[0])
    im.rect(17, 77, 30, 109, TEAL[2]); im.line(17, 77, 17, 109, TEAL[3]); im.line(18, 77, 30, 77, TEAL[3]); im.line(30, 78, 30, 109, TEAL[1])
    im.rect(20, 80, 27, 90, TEAL[0]); im.rect(21, 81, 26, 89, LIT if night else GLASS); im.rect(21, 87, 26, 89, LIT_D if night else GLASS_D)
    im.line(21, 85, 25, 81, LIT_L if night else GLASS_L); im.line(22, 86, 26, 82, LIT_L if night else GLASS_L)
    for x in (20, 25): im.rect(x, 94, x + 3, 104, TEAL[1]); im.line(x, 94, x, 104, TEAL[0]); im.line(x + 3, 95, x + 3, 104, TEAL[3])
    im.rect(28, 92, 29, 93, ORANGE[3]); im.dot(28, 92, ORANGE[4]); im.dot(29, 94, TEAL[0])
    im.rect(13, 109, 34, 111, STONE[0]); im.rect(14, 109, 33, 109, STONE[4]); im.rect(14, 110, 33, 110, STONE[2])
    # Herradura de cobre sobre la puerta
    im.stamp(21, 70, ("KKKKKK", "KccccK", "KcKKcK"), {"K": TRIM[0], "c": ORANGE[3]})

    # Farol entre la puerta y el escaparate
    if night:
        for x, y in oval(37, 82, 7, 9):
            c = im.get(x, y)
            if c in WOOD and (x + y) % 2: im.dot(x, y, WOOD[min(4, WOOD.index(c) + 1)])
    im.line(34, 75, 37, 75, METAL[0]); im.dot(36, 76, METAL[0])
    im.stamp(34, 77, (".KKK.", "KmmmK", "KlLlK", "KlLlK", "KlLlK", "KmmmK", ".KKK."), {"K": METAL[0], "m": METAL[2], "l": LIT if night else (214, 178, 128), "L": LIT_L if night else (246, 226, 184)})

    # Escaparate
    box(im, 41, 75, 42, 26, TRIM); im.rect(44, 78, 79, 95, TRIM[0]); im.rect(45, 79, 78, 94, LIT if night else GLASS)
    im.rect(45, 79, 78, 82, LIT_D if night else GLASS_D)
    for x in (48, 50, 70): im.line(x, 90, x + 7, 83, LIT_L if night else GLASS_L)
    im.rect(45, 92, 78, 94, WOOD[1]); im.line(45, 91, 78, 91, WOOD[3])
    im.line(49, 81, 51, 83, METAL[0]); im.line(56, 81, 54, 83, METAL[0]); tv(im, 47, 82, 13, 10, PLASTIC)
    box(im, 62, 84, 5, 8, METAL); im.rect(63, 85, 65, 89, CYAN if night else LIME)
    box(im, 68, 85, 10, 7, ORANGE); im.rect(70, 87, 71, 89, ORANGE[0]); im.rect(74, 87, 76, 88, ORANGE[0]); im.dot(71, 88, ORANGE[4]); im.line(76, 84, 78, 81, METAL[0])
    # Toldo de rayas
    for x in range(41, 86):
        band = (x - 41) // 5 % 2
        for y in range(71, 80 + (0 if (x - 41) % 5 in (0, 4) else 1)):
            ramp = (ORANGE[1], ORANGE[2], ORANGE[3]) if band else (CREAM_D, CREAM, (255, 252, 240))
            im.dot(x, y, ramp[2] if y == 72 else ramp[0] if y > 77 else ramp[1])
    im.line(41, 71, 85, 71, ORANGE[0]); im.line(40, 72, 40, 79, ORANGE[0]); im.line(86, 72, 86, 79, ORANGE[0])
    for x in range(41, 86): im.dot(x, 81 if (x - 41) % 5 not in (0, 4) else 80, ORANGE[0])

    # Rótulo de madera colgado de cadenas
    for x in (47, 76): im.line(x, 54, x, 57, METAL[0]); im.dot(x, 55, METAL[3])
    box(im, 40, 57, 44, 13, TRIM); im.rect(42, 59, 81, 67, TRIM[1])
    text(im, 43, 60, "ELECTRO", (255, 246, 190) if night else ORANGE[3], TRIM[0])
    im.stamp(78, 59, ("..yy", ".yy.", "yyyy", "..y.", ".y..", ".y.."), {"y": CYAN if night else TEAL[4]})

    # Aviso, contador de la luz y su cable
    im.stamp(8, 82, ("kkkkk", "kpppk", "klplk", "kpppk", "kllpk", "kpppk", "kkkkk"), {"k": TRIM[0], "p": CREAM, "l": CREAM_D})
    im.dot(10, 82, RED)
    box(im, 84, 86, 5, 8, METAL); im.dot(86, 88, CYAN); im.dot(86, 89, METAL[0]); im.line(86, 81, 86, 85, METAL[0])

    # Jardinera
    box(im, 43, 98, 38, 7, WOOD); im.line(44, 101, 79, 101, WOOD[1])
    if not winter:
        for x in range(44, 80):
            h = 2 + int(noise(x, 1, 7) * 3)
            for y in range(99 - h, 100): im.dot(x, y, GREEN[1] if y == 99 else GREEN[3] if noise(x, y, 2) > .6 else GREEN[2])
        for i, x in enumerate(range(46, 79, 6)):
            c, l = (((232, 72, 148), (255, 168, 206)), ((255, 196, 52), (255, 240, 150)), ((150, 104, 240), (214, 186, 255)))[i % 3]
            y = 95 + i % 2
            for a, b in ((0, -1), (-1, 0), (1, 0), (0, 1)): im.dot(x + a, y + b, c)
            im.dot(x, y, l)
        for x in (5, 9, 36, 39, 83, 87):
            for a, h, c in ((-1, 1, 1), (0, 3, 2), (1, 2, 3), (2, 4, 2), (3, 1, 3)): im.line(x + a, 111 - h, x + a, 111, GREEN[c])

    # Tejado: dos aguas con tejas de pizarra; la izquierda queda en sombra
    for x in range(96):
        top = slope(x); ridge = 36 <= x <= 59
        for y in range(int(top), int(top + thick) + 1):
            v = y - int(top); row, k = divmod(v - 1, 5)
            tile = (x + row * 4 + 2) // 8
            pal = ROOF if ridge or x > 59 else (ROOF[0], ROOF[0], ROOF[1], ROOF[2], ROOF[3])
            c = pal[2]
            tone = noise(tile, row, 11 if ridge else 13)
            if ridge: c = ROOF[3]
            if tone > .74: c = pal[3] if not ridge else ROOF[4]
            elif tone < .2: c = pal[1] if not ridge else ROOF[2]
            if k == 0: c = pal[3] if not ridge else ROOF[4]
            if k == 4: c = pal[1]
            if k < 4 and (x + row * 4 + 2) % 8 == 0: c = pal[1]
            if v == 0 or v >= thick: c = ROOF[0]
            elif v == thick - 1: c = TRIM[3] if x > 35 else TRIM[2]
            elif v == thick - 2: c = TRIM[1]
            im.dot(x, y, c)
    for x in (35, 60):
        for y in range(12, 31): im.dot(x, y, ROOF[1] if x == 35 else ROOF[4] if y % 5 else ROOF[2])
    for x in (0, 95): im.line(x, int(slope(x)), x, int(slope(x)) + thick, ROOF[0])

    # Placa solar siguiendo la caída del tejado
    for x in range(68, 85):
        for v in range(4, 15):
            y = int(slope(x)) + v
            edge = x in (68, 84) or v in (4, 14)
            c = METAL[0] if edge else METAL[3] if (x - 68) % 4 == 0 or v == 9 else BLUE if (x + v) % 7 == 0 else (38, 54, 128) if v > 9 else (52, 76, 164)
            im.dot(x, y, c)
    # Parabólica
    im.line(15, 18, 15, 31, METAL[0]); im.line(16, 18, 16, 30, METAL[3]); im.line(17, 18, 17, 29, METAL[0])
    dish = {(x + int((17 - y) * .5), y) for x, y in oval(15, 17, 5.6, 7.4)}      # plato inclinado, visto de lado
    im.fill(dish, METAL[2]); im.fill({(x, y) for x, y in dish if (x - 1, y - 2) not in dish or (x - 2, y) not in dish}, METAL[1]); im.fill({(x, y) for x, y in dish if (x + 2, y + 2) not in dish}, METAL[3])
    im.fill(border(dish), METAL[0]); im.fill({(x, y) for x, y in border(dish) if (x + 1, y) not in dish}, METAL[4])
    im.line(15, 17, 21, 11, METAL[0]); im.rect(20, 9, 23, 12, ORANGE[0]); im.rect(21, 10, 22, 11, ORANGE[3])
    # Antena
    im.line(53, 1, 53, 14, METAL[0]); im.line(54, 2, 54, 14, METAL[3])
    for y, w in ((3, 5), (6, 7), (9, 9)):
        im.line(54 - w, y, 54 + w, y, METAL[3]); im.line(54 - w, y + 1, 54 + w, y + 1, METAL[0]); im.dot(54 - w, y, METAL[4])
    im.rect(53, 0, 54, 1, (255, 150, 130) if night else RED)

    if winter:
        for x in range(96):
            deep = 7 + int(3 * noise(x // 5, 0, 21) + 2 * noise(x // 2, 0, 22))
            for v in range(0, deep):
                c = SNOW_DD if v == deep - 1 else SNOW_D if v == deep - 2 or (x < 36 and (x + v) % 2 and v > 2) else SNOW
                if not (68 <= x <= 84 and v > 5): im.dot(x, int(slope(x)) + v, c)
        for x in range(1, 95):
            y = int(slope(x)) + thick
            im.dot(x, y - 2, SNOW); im.dot(x, y - 1, SNOW_D)
            if x % 7 == 3: im.line(x, y, x, y + 1 + x % 3, SNOW_D)
        def drift(x0, x1, y):
            for x in range(x0, x1 + 1):
                h = 2 if x in (x0, x1) else 3 + int(noise(x // 3, y, 4) * 2)
                im.line(x, y - h + 1, x, y, SNOW); im.dot(x, y, SNOW_D)
        drift(40, 83, 58); drift(41, 85, 73); drift(44, 79, 99); drift(34, 38, 77); drift(15, 32, 74)
        im.line(15, 10, 20, 10, SNOW); im.line(16, 9, 20, 9, SNOW)
        for x0, x1 in ((4, 12), (36, 44), (80, 91)): drift(x0, x1, 111)
    return im


# --- Interior ---

W, H = 16, 14      # casillas


def interior(k=0):
    back, front = Lienzo(W * 16, H * 16), Lienzo(W * 16, H * 16)
    d, f = back, front

    # Tabique entre la tienda y la vivienda, con los colores del marco de las casas del juego
    FRAME = ((92, 24, 40), (178, 74, 40), (226, 118, 52), (250, 156, 82), (255, 194, 122))
    d.rect(162, 14, 173, 103, FRAME[0]); d.rect(163, 14, 172, 102, FRAME[2])
    d.rect(164, 14, 165, 102, FRAME[4]); d.rect(166, 14, 167, 102, FRAME[3]); d.line(172, 14, 172, 102, FRAME[1])
    for y in (40, 72): d.line(163, y, 172, y, FRAME[1]); d.line(163, y + 1, 172, y + 1, FRAME[4])
    for y in range(18, 102, 7): d.dot(169 + y % 2, y, FRAME[1])
    d.line(163, 102, 172, 102, FRAME[1])
    # Su frente: el mismo papel y zócalo que las paredes, con un aplique
    d.rect(162, 104, 173, 126, WOOD[0]); d.rect(163, 104, 172, 115, (60, 138, 158)); d.rect(163, 104, 172, 105, (38, 94, 122))
    for x, y in ((164, 108), (171, 110), (165, 114)): d.dot(x, y, (110, 196, 204))
    d.rect(163, 116, 172, 125, WOOD[2]); d.line(163, 116, 172, 116, WOOD[4]); d.line(163, 117, 172, 117, WOOD[1]); d.line(163, 125, 172, 125, WOOD[1])
    for x in (165, 168, 171): d.line(x, 118, x, 124, WOOD[1])
    d.rect(166, 107, 169, 113, METAL[0]); d.rect(167, 108, 168, 112, LIT_L); d.dot(168, 112, LIT)
    for x in range(163, 176): d.dot(x, 127, (92, 44, 36))
    # Pantallas de la pared
    def monitor(x, y, w, h, ramp):
        d.rect(x + 1, y + h, x + w, y + h + 1, (40, 62, 82))
        box(d, x, y, w, h, ramp); d.rect(x + 2, y + 2, x + w - 3, y + h - 3, SCREEN)
        for b in range(y + 3, y + h - 2, 2): d.line(x + 2, b, x + w - 3, b, (30, 46, 76))
    monitor(33, 19, 20, 14, METAL); monitor(55, 17, 13, 10, PLASTIC); monitor(55, 28, 13, 9, METAL); monitor(70, 20, 17, 13, METAL)
    for i, c in enumerate(((240, 236, 226), (246, 214, 70), CYAN, LIME, (222, 98, 210), RED, BLUE, (24, 24, 40))): d.rect(35 + i * 2, 21, 36 + i * 2, 30, c)
    for x in range(57, 66): d.dot(x, 21 + (0, -1, -1, 0, 1, 2, 2, 1)[(x + k * 2) % 8], LIME)
    d.rect(57, 30, 65, 34, (40, 108, 84)); d.rect(58 + k, 31, 60 + k, 33, GREEN[3]); d.dot(64, 32, RED if k % 2 else (120, 40, 52))
    for i, h in enumerate((3, 5, 4, 7, 6)):                                   # la electricidad que se gasta
        h += (0, 1, 0, -1)[(k + i) % 4]; d.rect(73 + i * 2, 30 - h, 73 + i * 2, 30, CYAN if i % 2 else TEAL[3])
    d.path([(43, 34), (43, 40), (62, 40), (62, 38)], METAL[0]); d.path([(78, 34), (78, 42), (62, 42)], METAL[0])
    # Reloj de pared
    d.fill(oval(136, 26, 5.4, 5.4), (40, 62, 82)); solid(d, oval(135.5, 24.5, 5.4, 5.4), WOOD, depth=1, dither=False); d.fill(oval(135.5, 24.5, 3.6, 3.6), CREAM)
    d.line(135, 24, 135, 22, METAL[0]); d.line(135, 24, 137, 25, METAL[0]); d.dot(135, 24, RED)
    d.rect(133, 30, 138, 38, WOOD[0]); d.rect(134, 31, 137, 37, WOOD[1]); pendulo = 134 + (0, 1, 2, 1)[k]; d.line(pendulo + (k > 0), 31, pendulo, 35, METAL[3]); d.rect(pendulo, 35, pendulo + 1, 36, ORANGE[3])
    # Tablero de herramientas
    box(d, 91, 17, 38, 25, WOOD); d.rect(93, 19, 126, 39, CARD[2]); d.line(93, 19, 126, 19, CARD[1])
    for x in range(95, 126, 4):
        for y in range(22, 39, 4): d.dot(x, y, CARD[1])
    d.line(97, 21, 97, 29, METAL[3]); d.line(98, 21, 98, 29, METAL[1]); d.rect(96, 29, 98, 36, RED); d.line(98, 30, 98, 36, (150, 28, 48)); d.dot(96, 30, (255, 150, 130))
    d.line(103, 21, 103, 28, METAL[3]); d.rect(102, 29, 104, 36, ORANGE[2]); d.line(104, 29, 104, 36, ORANGE[1]); d.dot(102, 30, ORANGE[4])
    d.path([(109, 21), (111, 26), (109, 30)], METAL[1]); d.path([(114, 21), (112, 26), (114, 30)], METAL[1]); d.dot(111, 26, METAL[4]); d.dot(112, 26, METAL[0])
    d.path([(109, 30), (108, 37)], BLUE); d.path([(114, 30), (115, 37)], BLUE)
    solid(d, oval(122, 27, 4.4, 4.4), GREEN, depth=1); d.fill(oval(122, 27, 1.6, 1.6), CARD[2]); d.path([(121, 31), (122, 35), (125, 37)], GREEN[2])

    # Banco de trabajo (x 5-9, y 4): tablero claro, cajones y aparatos
    for x in range(88, 161): d.dot(x, 79, (108, 54, 36))
    box(d, 86, 53, 75, 26, WOOD); d.rect(87, 54, 159, 65, WOOD[3]); d.line(87, 54, 159, 54, WOOD[4]); d.line(87, 66, 159, 66, WOOD[0]); d.line(87, 65, 159, 65, WOOD[2])
    for x, y in ((104, 63), (122, 56), (131, 64), (155, 62), (109, 57)): d.line(x, y, x + 4, y, WOOD[2])
    for x in (89, 113, 137):
        box(d, x, 68, 21, 8, WOOD); d.rect(x + 8, 71, x + 12, 72, ORANGE[3]); d.line(x + 8, 73, x + 12, 73, WOOD[0])
    box(d, 90, 43, 19, 17, METAL); d.rect(92, 45, 101, 54, METAL[0]); d.rect(93, 46, 100, 53, (18, 58, 58))
    for x in (95, 98): d.line(x, 46, x, 53, (28, 86, 78))
    d.path([(x, 49 + (0, -2, -3, -1, 1, 3, 2, 0)[(x + k * 2) % 8]) for x in range(93, 101)], LIME)
    for y, c in ((46, ORANGE[3]), (49, RED), (52, CYAN)): d.rect(104, y, 105, y + 1, c); d.dot(105, y + 1, METAL[0])
    d.line(92, 57, 105, 57, METAL[1])
    box(d, 112, 57, 17, 8, GREEN); d.rect(115, 59, 118, 62, METAL[0]); d.dot(115, 59, METAL[2]); d.line(121, 59, 126, 59, ORANGE[3]); d.line(121, 61, 124, 61, ORANGE[3]); d.dot(126, 62, METAL[4])
    d.path([(133, 62), (135, 54), (142, 48)], METAL[0]); d.path([(134, 62), (136, 54), (143, 49)], METAL[3]); d.rect(130, 61, 137, 63, METAL[0]); d.line(131, 61, 136, 61, METAL[3])
    for x, y in poly([(139, 55), (148, 55), (152, 64), (136, 64)]):
        if y < 65: d.dot(x, y, LIT if (x, y) in oval(144, 61, 5, 3.4) else WOOD[4])
    d.stamp(138, 46, ("...KKK...", "..KqyoK..", ".KqyyooK.", ".KyyyooK.", "KqyyyoooK", "KyyyyoooK", "KKKKKKKKK", ".LLLLLLL."), {"K": ORANGE[0], "q": ORANGE[4], "y": ORANGE[3], "o": ORANGE[2], "L": LIT_L})
    for i in range(3): d.dot(150 + (k + i) % 2, 59 - i * 3 - k % 2, (236, 226, 232, 200 - i * 50))      # humo del soldador
    d.line(151, 62, 157, 55, METAL[4]); d.line(150, 63, 152, 61, METAL[0]); d.rect(156, 52, 158, 55, BLUE); d.dot(156, 52, CYAN)

    # Armario de servidores (x 1-2, y 4-5)
    for y in range(52, 95): d.dot(40, y, (92, 44, 36))
    box(d, 18, 45, 22, 50, METAL); d.rect(20, 48, 37, 91, METAL[0])
    for i, y in enumerate(range(49, 88, 7)):
        d.rect(21, y, 36, y + 5, METAL[1]); d.line(21, y, 36, y, METAL[2]); d.line(22, y + 2, 28, y + 2, METAL[0]); d.line(22, y + 4, 28, y + 4, METAL[0])
        d.dot(31, y + 2, (LIME if i % 2 else ORANGE[3]) if noise(i, k, 1) > .4 else METAL[0]); d.dot(33, y + 2, LIME if i != 3 else RED); d.dot(35, y + 2, CYAN if noise(i, k, 2) > .4 else METAL[0]); d.dot(31, y + 4, METAL[0]); d.dot(33, y + 4, METAL[0])
    d.rect(29, 80, 36, 83, CREAM); d.line(30, 81, 35, 81, RED); d.line(30, 82, 33, 82, METAL[1])      # la pegatina
    d.path([(39, 82), (43, 86), (43, 95)], METAL[0])

    # Mostrador (x 2-7, y 7)
    d.rect(32, 112, 127, 127, WOOD[0]); d.rect(33, 112, 126, 126, WOOD[1])
    for x in range(34, 124, 23): box(d, x, 113, 22, 13, WOOD); d.rect(x + 3, 116, x + 18, 122, WOOD[1]); d.line(x + 3, 116, x + 18, 116, WOOD[0]); d.line(x + 3, 123, x + 18, 123, WOOD[3])
    solid(d, oval(80, 119.5, 6.4, 6.4), ORANGE, depth=1, dither=False)        # el rayo de la casa, en cobre
    d.stamp(78, 116, ("..KK", ".KK.", "KKKK", "..KK", ".KK.", ".K.."), {"K": ORANGE[0]})
    f.rect(30, 101, 129, 113, WOOD[0]); f.rect(31, 102, 128, 111, WOOD[3]); f.line(31, 102, 128, 102, WOOD[4]); f.line(31, 111, 128, 111, WOOD[2]); f.line(31, 112, 128, 112, WOOD[1])
    for x, y in ((34, 109), (62, 104), (70, 108), (92, 104), (120, 109), (76, 105)): f.line(x, y, x + 5, y, WOOD[2])
    # Vitrina de móviles
    box(f, 35, 92, 25, 18, WOOD); f.rect(37, 94, 57, 107, WOOD[0]); f.rect(38, 95, 56, 106, GLASS_D); f.rect(38, 104, 56, 106, (150, 34, 58))
    for i, c in enumerate((RED, LIME, (190, 130, 250))):
        x = 40 + i * 6; f.rect(x, 96, x + 3, 103, METAL[0]); f.rect(x + 1, 97, x + 2, 101, c); f.dot(x + 1, 97, SNOW)
    f.line(38, 101, 43, 96, GLASS_L); f.line(52, 105, 56, 101, GLASS_L)
    # Café, timbre y caja registradora
    f.stamp(79, 99, (".KKKKK..", "KwbbbwKK", "KwwwwDwK", "KwwwwDKK", "KwwwwDK.", ".KKKKK.."), {"K": METAL[0], "w": CREAM, "D": CREAM_D, "b": (96, 46, 34)})
    for i in range(3): f.dot(82 + (k + i) % 2, 97 - i * 2 - k % 2, (246, 240, 236, 190 - i * 50))      # vapor del café
    f.stamp(67, 103, ("...K...", "..KyK..", ".KyyoK.", "KyyyooK", "KKKKKKK"), {"K": ORANGE[0], "y": ORANGE[3], "o": ORANGE[2]})
    box(f, 100, 88, 13, 8, METAL); f.rect(102, 90, 110, 93, SCREEN); f.path([(103, 91), (105, 91)], LIME); f.path([(107, 91), (109, 91)], LIME)
    box(f, 97, 95, 21, 14, PLASTIC)
    for y in (97, 100): [f.rect(x, y, x + 1, y + 1, c) for x, c in ((100, SNOW), (103, SNOW), (106, SNOW), (110, ORANGE[2]), (113, RED if y == 97 else LIME))]
    f.line(98, 104, 116, 104, PLASTIC[0]); f.line(105, 106, 109, 106, METAL[0])
    # Desde la fila 7 el mostrador va al fondo: si no, cortaría la cabeza de quien compra.
    low = {p: c for p, c in f.px.items() if p[1] >= 112}
    d.px.update(low); f.px = {p: c for p, c in f.px.items() if p not in low}

    # Torre de televisores (x 1-2, y 8-9)
    tv(d, 17, 142, 23, 18, WOOD, CYAN, k); d.line(23, 121, 27, 127, METAL[0]); d.line(34, 120, 29, 127, METAL[0]); d.dot(23, 120, RED); d.dot(34, 119, RED); tv(d, 18, 127, 20, 16, PLASTIC, LIME, k)
    # Exposición: tarima con los generadores y una cinta en marcha (x 6-8, y 10-11). Lo que sube a la fila 9 tapa al jugador.
    d.rect(96, 160, 143, 191, WOOD[0]); d.rect(97, 161, 142, 184, (72, 104, 124)); d.line(97, 161, 142, 161, (112, 150, 166))
    for x in range(97, 143):                                                  # goma con dibujo de rombos
        for y in range(162, 185):
            if (x + y) % 6 == 0 or (x - y) % 6 == 0: d.dot(x, y, (58, 86, 108))
    d.rect(97, 185, 142, 190, WOOD[2]); d.line(97, 185, 142, 185, WOOD[4]); d.line(97, 190, 142, 190, WOOD[1])
    for x in range(97, 143):                                                  # franja de aviso
        for y in (187, 188): d.dot(x, y, ORANGE[3] if (x + y) // 3 % 2 else METAL[0])
    expo = Lienzo(W * 16, H * 16)
    for i, pieza in enumerate((energia.motor(k), energia.solar(k), energia.eolico(k))): expo.paste(pieza, 96 + i * 16, 142)
    for (x, y), c in expo.px.items(): (f if y < 160 else d).dot(x, y, c)
    d.rect(97, 175, 142, 183, energia.K); d.line(98, 176, 141, 176, energia.TINTA["h"]); d.line(98, 182, 141, 182, energia.TINTA["c"]); d.rect(98, 177, 141, 181, energia.GOMA[1])
    for x in range(98, 142):
        paso = (x - k * 4) % 16
        if paso in (0, 1): d.line(x, 177, x, 181, energia.GOMA[0 if paso == 0 else 2])
        if 5 <= paso < 13:                                                    # cajitas que viajan por la cinta
            for j in range(8): d.dot(x, 173 + j, CARD[0] if paso in (5, 12) or j in (0, 7) else CREAM if paso in (8, 9) and j < 4 else CARD[4] if j == 1 else CARD[3] if j < 3 else CARD[2])
    for x in (97, 137):                                                       # bocas de la cinta
        d.rect(x, 171, x + 5, 184, energia.K); d.rect(x + 1, 172, x + 4, 183, energia.TINTA["n"]); d.line(x + 1, 172, x + 4, 172, energia.TINTA["o"]); d.line(x + 4, 173, x + 4, 183, energia.TINTA["m"])
        d.dot(x + 2, 174, LIME if k % 2 else GREEN[1])
    # Cajas de la mudanza (x 9, y 9-11)
    for x, y, w, h in ((144, 156, 16, 16), (145, 144, 14, 13), (144, 171, 16, 17)):
        box(d, x, y, w, h, CARD); d.rect(x + 1, y + 1, x + w - 2, y + 4, CARD[3]); d.line(x + 1, y + 1, x + w - 2, y + 1, CARD[4]); d.line(x + 1, y + 5, x + w - 2, y + 5, CARD[1])
        d.rect(x + w // 2 - 1, y + 1, x + w // 2 + 1, y + 8, CREAM); d.line(x + w // 2 + 1, y + 1, x + w // 2 + 1, y + 8, CREAM_D)
    d.rect(146, 163, 150, 169, BLUE); d.rect(145, 164, 151, 168, BLUE); d.line(147, 165, 149, 165, SNOW); d.line(144, 169, 152, 163, RED); d.line(144, 170, 152, 164, RED)      # el logotipo tachado
    d.line(148, 182, 152, 182, CARD[0]); d.line(148, 184, 150, 184, CARD[0]); d.path([(156, 146), (157, 145), (158, 145)], METAL[0])

    # Escritorio de la vivienda (x 11-12, y 4), con el ordenador y la acreditación del revés
    for x in range(178, 208): d.dot(x, 79, (108, 54, 36))
    box(d, 176, 53, 32, 26, WOOD); d.rect(177, 54, 206, 63, WOOD[3]); d.line(177, 54, 206, 54, WOOD[4]); d.line(177, 64, 206, 64, WOOD[0])
    for x in (178, 193): box(d, x, 66, 13, 11, WOOD); d.rect(x + 5, 70, x + 7, 71, ORANGE[3])
    box(d, 178, 40, 19, 16, PLASTIC); d.rect(180, 42, 194, 52, PLASTIC[0]); d.rect(181, 43, 193, 51, SCREEN)
    for y, w in ((44, 6), (46, 9), (48, 4)): d.line(182, y, 182 + w, y, LIME)
    if k < 2: d.line(183, 50, 184, 50, LIME); d.dot(193, 54, LIME)
    d.rect(179, 58, 194, 62, PLASTIC[0]); d.rect(180, 58, 193, 60, PLASTIC[3]); [d.dot(x, 59, PLASTIC[1]) for x in range(181, 193, 2)]
    d.rect(199, 57, 204, 62, METAL[0]); d.rect(200, 57, 203, 61, SNOW); d.line(201, 59, 202, 59, SNOW_DD); d.path([(200, 56), (199, 54)], BLUE)
    # La gráfica enmarcada
    box(d, 178, 18, 28, 20, WOOD); d.rect(180, 20, 203, 35, CREAM); d.line(180, 20, 203, 20, CREAM_D); d.line(182, 22, 182, 33, METAL[1]); d.line(182, 33, 201, 33, METAL[1])
    d.path([(184, 23), (188, 25), (191, 24), (195, 29), (200, 32)], RED); d.dot(200, 31, (150, 28, 48))
    d.line(178, 38, 206, 38, (40, 62, 82))

    sheet = Lienzo(back.w, back.h * 2); sheet.paste(back, 0, 0); sheet.paste(front, 0, back.h)
    return sheet


def main():
    for season in ("primavera", "invierno"):
        sheet = Lienzo(192, 112); sheet.paste(facade(season == "invierno"), 0, 0); sheet.paste(facade(season == "invierno", True), 96, 0)
        sheet.save(OUT / f"fachada_{season}.png")
    sheets = [interior(k) for k in range(4)]
    whole = Lienzo(sheets[0].w, sheets[0].h * 4)
    for k, sheet in enumerate(sheets): whole.paste(sheet, 0, k * sheet.h)
    whole.save(OUT / "interior.png")


if __name__ == "__main__":
    main()
