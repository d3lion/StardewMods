"""Dibuja el retrato y el muñeco de Elio en assets/. Uso: python personaje.py"""
from pathlib import Path
from lienzo import Lienzo, border, curve, lock, oval, poly, solid

OUT = Path(__file__).parent.parent / "assets"
# De oscuro a claro. Los contornos llevan color, como en el juego: nunca negro puro.
SKIN = ((104, 28, 52), (190, 78, 72), (236, 134, 98), (252, 186, 130), (255, 214, 162))
HAIR = ((36, 12, 34), (66, 28, 50), (100, 46, 56), (144, 74, 60), (194, 118, 76))
GREY = ((38, 12, 32), (92, 72, 100), (150, 138, 160), (206, 200, 212), (244, 240, 244))
COAT = ((8, 26, 46), (18, 62, 82), (26, 100, 112), (52, 146, 142), (124, 204, 176))
LINING = ((8, 26, 46), (96, 54, 46), (152, 92, 60), (204, 142, 84), (238, 190, 122))
SHIRT = ((66, 48, 78), (142, 124, 146), (204, 192, 194), (240, 234, 222), (255, 252, 240))
ORANGE = ((94, 22, 24), (188, 66, 22), (242, 128, 28), (255, 184, 66), (255, 236, 156))
PAD = ((24, 14, 34), (44, 32, 58), (70, 56, 86), (106, 92, 122), (150, 138, 160))
LIP, MOUTH, TEETH = (168, 66, 70), (92, 22, 42), (255, 248, 236)
EYE = {"K": (44, 14, 34), "k": (104, 28, 52), "W": (250, 252, 250), "B": (164, 190, 214), "I": (56, 146, 122), "i": (24, 84, 88), "P": (16, 24, 40), "d": SKIN[2], "D": SKIN[1], "m": SKIN[3], "h": (150, 226, 190)}

# Ojo derecho de la imagen; el otro es su reflejo.
EYES = {
    "neutro":   ("..KKKKK.", ".KkkkkkK", ".dBiPiBK", "..WIPIW.", "...DDDd."),
    "contento": ("........", "..KKKKK.", ".KkdddkK", ".Kd...dK", "...ddd.."),
    "triste":   ("...KKKK.", ".KKkkkkK", ".dBiPiBK", "..WIPhW.", "..dDDDd."),
    "serio":    ("........", ".KKKKKKK", ".dBiPiBK", "..WIPIW.", "...DDDd."),
    "sonrojo":  ("..KKKKK.", ".KdddddK", ".dBiPiBK", "..WIPhW.", "...ddd.."),
    "enfado":   (".KK.....", ".KKKKKKK", "..BiPiBK", "..WIPIW.", "...DDDd."),
}
BROWS = {      # x desde el centro, y
    "neutro": ((4, 23), (8, 22), (12, 23)), "contento": ((4, 21), (8, 19), (12, 21)), "triste": ((4, 20), (8, 22), (12, 24)),
    "serio": ((3, 24), (8, 22), (12, 22)), "sonrojo": ((4, 21), (8, 20), (12, 22)), "enfado": ((3, 25), (8, 22), (12, 20)),
}


def portrait(mood):
    im = Lienzo(64, 64)
    mirror = lambda pts: [(63 - x, y) for x, y in pts]
    # Pelo de la nuca
    im.fill(poly(curve([(18, 14), (31, 8), (46, 14), (47, 30), (43, 36), (21, 36), (17, 30)])), HAIR[0])

    # Chaqueta
    solid(im, poly(curve([(1, 70), (3, 59), (9, 53), (20, 48), (32, 46), (43, 48), (54, 53), (60, 59), (62, 70)])), COAT, depth=3)
    for pts in ([(10, 63), (12, 59), (11, 56)], [(52, 63), (50, 59), (52, 56)]): im.path(pts, COAT[0])
    for pts in ([(6, 58), (9, 56), (14, 53)], [(47, 53), (51, 55), (54, 58)]): im.path(pts, COAT[4])
    for x, y in ((14, 58), (16, 61), (15, 62), (13, 61), (46, 60), (48, 62), (45, 62), (56, 61), (55, 63), (7, 62)): im.dot(x, y, COAT[1])
    # Camiseta
    im.fill(poly([(23, 48), (40, 48), (38, 64), (25, 64)]), SHIRT[3])
    im.fill(poly([(34, 50), (40, 48), (38, 64), (35, 64)]), SHIRT[2])
    for pts in ([(27, 57), (29, 60), (29, 63)], [(35, 55), (34, 59)]): im.path(pts, SHIRT[2])
    im.path([(36, 57), (36, 63)], SHIRT[1])
    # Cuello
    neck = poly([(25, 38), (38, 38), (39, 47), (36, 52), (31, 54), (27, 52), (24, 47)])
    im.fill(neck, SKIN[3])
    im.fill({p for p in neck if p[1] < 45 or p[0] > 35 or (p[1] == 45 and p[0] % 2)}, SKIN[2])
    im.fill({p for p in neck if p[1] < 43 or p[0] > 37}, SKIN[1])
    im.path([(24, 47), (27, 52), (31, 54), (36, 52), (39, 47)], SHIRT[1]); im.path([(24, 48), (27, 53), (31, 55), (36, 53), (39, 48)], SHIRT[4])
    # Solapas con forro de borrego
    for side, pts in enumerate(([(20, 45), (24, 46), (26, 54), (28, 64), (20, 64), (17, 52)], mirror([(20, 45), (24, 46), (26, 54), (28, 64), (20, 64), (17, 52)]))):
        solid(im, poly(pts), LINING, depth=1 + side)
        for x, y in ((21, 53), (23, 57), (21, 60), (24, 61), (22, 63)): im.dot(63 - x if side else x, y, LINING[4 - side])

    # Auriculares al cuello: diadema por detrás, almohadilla y casco
    for side in (0, 1):
        m = (lambda x: 63 - x) if side else (lambda x: x)
        band = curve([(m(23), 40), (m(20), 42), (m(18), 47)], False)
        for x, y in band:
            for k in range(3): im.dot(round(x) + (k if not side else -k), round(y), (PAD[0], PAD[3], PAD[0])[k])
        solid(im, oval(m(22), 51, 3.4, 5.6), PAD, depth=1)
        solid(im, oval(m(18), 51, 4.2, 6.2), ORANGE, depth=2)
        im.fill(border(oval(m(17.5) if not side else 45.5, 51, 2.3, 3.4)), ORANGE[1])
        im.path([(m(16) - side, 46), (m(15) - side, 48)], ORANGE[4])
        im.dot(17 if not side else 46, 51, TEETH)

    # Orejas
    for side in (0, 1):
        m = (lambda x: 63 - x) if side else (lambda x: x)
        ear = {(m(x), y) for x, y in poly(curve([(18, 25), (21, 26), (22, 33), (19, 32), (17, 28)]))}
        im.fill(ear, SKIN[3 - side]); im.fill(border(ear), SKIN[0])
        im.path([(m(19), 28), (m(20), 31)], SKIN[1])
    # Cara
    face = poly(curve([(21, 16), (31, 13), (42, 16), (43, 26), (42, 34), (39, 40), (35, 43.4), (28, 43.4), (24, 40), (21, 34), (20, 26)]))
    im.fill(face, SKIN[3])
    inner = face - border(face)
    def shift(mask, dx, dy): return {(x + dx, y + dy) for x, y in mask}
    im.fill(inner - shift(inner, -4, -1), SKIN[2]); im.fill(inner - shift(inner, -1, -1), SKIN[1])
    im.fill({(x, y) for x, y in inner & poly(curve([(23, 26), (29, 25), (30, 33), (27, 36), (23, 33)]))}, SKIN[4])
    im.fill({(x, y) for x, y in inner & poly(curve([(34, 28), (38, 29), (38, 33), (35, 34)]))}, SKIN[4])
    im.fill({p for p in inner if p[1] < 22}, SKIN[2])           # sombra del flequillo
    # Barba de varios días: tinte plano, un poco más oscuro en la mandíbula
    jaw = {(x, y) for x, y in inner if y > 35 + (1 if 27 < x < 36 else 0) - max(0, (abs(x - 31.5) - 6)) * 1.1 and y > 30}
    tint = {SKIN[4]: (232, 178, 138), SKIN[3]: (220, 160, 122), SKIN[2]: (196, 116, 96), SKIN[1]: (160, 72, 76)}
    for p in jaw: im.dot(*p, tint.get(im.get(*p), im.get(*p)))
    for x, y in ((25, 38), (27, 40), (37, 38), (35, 41), (29, 42), (33, 42), (39, 35), (24, 35), (31, 42)):
        if (x, y) in jaw: im.dot(x, y, (190, 122, 102))
    im.fill(border(face), SKIN[0])
    # Nariz
    im.path([(33, 25), (33, 29), (34, 32)], SKIN[2]); im.path([(33, 26), (33, 28)], SKIN[1])
    im.path([(30, 33), (31, 34), (33, 34), (34, 33)], SKIN[1]); im.dot(32, 34, SKIN[0]); im.path([(31, 29), (31, 32)], SKIN[4]); im.dot(29, 32, SKIN[2])
    # Ojos y cejas
    im.stamp(34, 24, EYES[mood], EYE); im.stamp(22, 24, EYES[mood], EYE, True)
    if mood != "contento":
        for x in (23, 35): im.dot(x + 2, 26, EYE["h"] if mood == "sonrojo" else EYE["i"])
    for s in (-1, 1):
        pts = [(31 + (x if s > 0 else 1 - x), y) for x, y in BROWS[mood]]
        im.path([(x, y + 1) for x, y in pts[:2]], HAIR[1]); im.path(pts, HAIR[0])
    # Boca
    if mood == "neutro": im.path([(28, 38), (34, 38)], LIP); im.dot(35, 37, SKIN[1]); im.path([(30, 40), (33, 40)], (196, 116, 96))
    if mood == "serio": im.path([(28, 38), (35, 38)], LIP); im.dot(27, 39, SKIN[1]); im.path([(30, 40), (33, 40)], (196, 116, 96))
    if mood == "triste": im.path([(27, 39), (29, 38), (34, 38), (36, 39)], LIP); im.path([(30, 40), (33, 40)], (176, 96, 88))
    if mood == "sonrojo": im.path([(27, 37), (29, 38), (33, 38), (36, 36)], LIP); im.path([(30, 40), (33, 40)], (196, 116, 96))
    if mood == "contento":
        im.stamp(26, 36, ("m........m", "mMMMMMMMMm", ".mTTTTTTm.", "..mLLLLm..", "...mmmm..."), {"m": MOUTH, "M": MOUTH, "T": TEETH, "L": (216, 92, 88)})
    if mood == "enfado":
        im.stamp(27, 37, (".mmmmmmm.", "mTTTTTTTm", "mMTTMTTMm", ".mmmmmmm."), {"m": MOUTH, "M": (190, 170, 176), "T": TEETH})
    if mood in ("sonrojo", "contento"):
        c = (244, 112, 98) if mood == "sonrojo" else (246, 148, 108)
        for x0 in (22, 36):
            for i in range(5):
                im.dot(x0 + i, 31, c)
                if i % 2 == 0 or mood == "sonrojo": im.dot(x0 + i, 32, c)
    if mood == "enfado": im.path([(32, 21), (32, 23)], SKIN[1])

    # Pelo: masa oscura y mechones encima, de atrás hacia delante
    im.fill(poly(curve([(17, 26), (15, 17), (19, 9), (28, 4), (38, 4), (46, 9), (49, 17), (47, 27), (44, 22), (42, 18), (31, 16), (22, 18), (20, 23)])), HAIR[0])
    for pts, w in (([(17, 17), (15, 23), (18, 31)], 2.6), ([(46, 16), (49, 23), (45, 31)], 2.6),
                   ([(20, 12), (13, 15), (11, 21)], 3), ([(44, 12), (51, 15), (53, 21)], 3), ([(20, 9), (14, 9), (10, 13)], 2.8), ([(43, 9), (50, 9), (54, 13)], 2.8),
                   ([(28, 8), (22, 4), (16, 5)], 3), ([(37, 8), (43, 3), (49, 4)], 3), ([(32, 8), (31, 3), (27, 0)], 3), ([(34, 7), (37, 2), (42, 1)], 2.6),
                   ([(24, 8), (18, 13), (17, 22)], 3.6), ([(40, 8), (46, 13), (47, 23)], 3.6)):
        lock(im, pts, w, HAIR)
    for pts, w, ramp in (([(27, 7), (20, 13), (22, 23)], 3.8, HAIR), ([(39, 7), (45, 12), (43, 22)], 3.6, HAIR), ([(31, 6), (25, 13), (27, 23)], 3.8, HAIR),
                         ([(35, 5), (40, 10), (41, 21)], 4.2, HAIR), ([(33, 5), (37, 11), (37, 20)], 3.6, HAIR), ([(38, 5), (43, 9), (42, 18)], 2.6, GREY), ([(35, 6), (30, 12), (34, 22)], 4, HAIR)):
        lock(im, pts, w, ramp)
    return im


PAL = {"0": HAIR[0], "h": HAIR[2], "H": HAIR[1], "l": HAIR[3], "y": HAIR[4], "g": GREY[3], "k": SKIN[0], "s": SKIN[3], "S": SKIN[2], "x": SKIN[4], "n": SKIN[1],
       "e": (24, 40, 56), "w": (226, 240, 236), "z": COAT[0], "c": COAT[2], "C": COAT[1], "L": COAT[3], "f": LINING[3], "t": SHIRT[3], "T": SHIRT[2],
       "o": ORANGE[2], "O": ORANGE[1], "q": ORANGE[3], "u": (34, 18, 42), "p": (92, 74, 112), "P": (62, 44, 80), "b": (152, 82, 46), "B": (98, 42, 38)}

HEAD_DOWN = ["......00.0......", "....00hl0h00....", "...0hllhlgl0....", "..0hlyhhhhgh00..", "..0hlhhhhhlhH0..", ".0hhhhlhhhhhHH0.", "..0hhHhhHhhHH0..", "..0HHsHshsHHH0..",
             "..0Hk00ss00kH0..", "..0kswessewSk0..", "...ksssssssSk...", "....kssSSsSk....", ".....kkSSkk....."]
HEAD_UP = ["......00.0......", "....00hl0h00....", "...0hllhhll0....", "..0hlyhhhlhh00..", "..0hlhhlhhhhH0..", ".0hhhhlhhhhhHH0.", "..0hhhlhhhHhH0..", "..0hhhhhhhHhH0..",
           "..0HhHhhHhHHH0..", "..0HHhHhHhHHH0..", "...0HHhHHHHH0...", "....0HHHHHH0....", ".....0kSSk0....."]
HEAD_RIGHT = ["......00.0......", "....00hh0h0.....", "...0hhllhhg00...", "..0hhlyhhhhgh0..", "..0hlhhhhhhhh0..", "..0hhhhhHhhhhH0.", "..0HhhhHhhHhH0..", "..0HHhHHnshHs0..",
              "..0HHHkSss00sk..", "...0HSnSssewsk..", "...0HkSssssssk..", "....0kSssSSSk...", ".....kkSSkkk...."]
BODY_DOWN = ["....zoOnSOoz....", "...zCqottoOCz...", "..zLcCfttfCcCz..", "..zLczfttfzCCz..", "..zczcfttfCzCz..", "..zczcfttfCzCz..", "..zCzcfttfCzCz..", "..kszcfTTfCzSk..",
             "..kSzCfTTfCzSk..", "...kzPPPPPPzk...", "....upppPpPu....", "....uppuupPu....", "....uppuupPu....", "....uppuupPu....", "....kbbkkbBk....", "....kkkk.kkkk..."]
BODY_UP = ["....zoOOOOoz....", "...zCqoooooCz...", "..zLccLcccCcCz..", "..zLzcccccCzCz..", "..zczcccccCzCz..", "..zczcccccCzCz..", "..zCzccccCCzCz..", "..kszcccCCCzSk..",
           "..kSzCCCCCCzSk..", "...kzPPPPPPzk...", "....upppPpPu....", "....uppuupPu....", "....uppuupPu....", "....uppuupPu....", "....kbbkkbBk....", "....kkkk.kkkk..."]
BODY_RIGHT = [".....zOonoz.....", "....zCqoOftz....", "....zcLcCftz....", "....zzccCftz....", "....zLcCzftz....", "....zLcCzftz....", "....zcCCzftz....", "....zkssknTz....",
              "....zCkkCCCz....", ".....zPPPPu.....", ".....uPpppu.....", ".....uPpppu.....", ".....uPpppu.....", ".....uPpppu.....", ".....kBbbbk.....", ".....kkkkkk....."]


def paint(rows):
    im = Lienzo(16, 32)
    for y, row in enumerate(rows):
        assert len(row) == 16, (y, row, len(row))
    im.stamp(0, 32 - len(rows), rows, PAL)
    return im


def frames(head, body, side=False):
    """Quieto, paso izquierdo, quieto y paso derecho, como los personajes del juego."""
    out = [paint(head + body)]
    for step in (0, 1):
        rows = list(body)
        if side:
            rows[10:] = [[".....uPpppu.....", "....uPPpppu.....", "....uPPuppPu....", "...uPPu.uppu....", "...kBBk.kbbbk...", "...kkkk.kkkkk..."],
                         [".....uppPPu.....", "....upppPPu.....", "....uppuPPPu....", "...uppu.uPPu....", "...kbbk.kBBBk...", "...kkkk.kkkkk..."]][step]
            rows[4:9] = [["...zLcCzCftz....", "...zLcCzCftz....", "..kszCzcCftz....", "..kSkzcCCfTz....", "...kzCCCCCCz...."],
                         ["....zcLcCzftz...", "....zcCLcCzk....", "....zcCzCCssk...", "....zcCczzkSk...", "....zCCCCCkk...."]][step]
        else:
            legs = ["....upppPpPu....", "....uppuupPu....", "....uppukbBk....", "....uppukkkk....", "....kbbk........", "....kkkk........"]
            rows[10:] = legs if step == 0 else ["....upppPpPu....", "....uppuupPu....", "....kbbkupPu....", "....kkkkupPu....", "........kbBk....", "........kkkk...."]
            low, high = rows[6], rows[8]
            if step == 0:      # un brazo sube y el otro baja
                rows[6] = "..ks" + low[4:]; rows[7] = "..kS" + rows[7][4:]; rows[8] = "...k" + high[4:]; rows[9] = "....zPPPPPPzSk.."
            else:
                rows[6] = low[:12] + "Sk.."; rows[8] = high[:12] + "k..."; rows[9] = "..kSzPPPPPPz...."
        del rows[3]            # al dar el paso, el cuerpo baja un píxel
        out.append(paint(head + rows))
    return [out[0], out[1], out[0], out[2]]


def main():
    OUT.mkdir(exist_ok=True)
    sheet = Lienzo(128, 192)
    for i, mood in enumerate(("neutro", "contento", "triste", "serio", "sonrojo", "enfado")):
        sheet.paste(portrait(mood), i % 2 * 64, i // 2 * 64)
    sheet.save(OUT / "elio_retrato.png")
    down, right, up = frames(HEAD_DOWN, BODY_DOWN), frames(HEAD_RIGHT, BODY_RIGHT, True), frames(HEAD_UP, BODY_UP)
    left = [f.flip() for f in right]
    sprite = Lienzo(64, 32 * 14)
    for row in range(14):      # las filas extra repiten las básicas: el juego puede pedir fotogramas altos
        for col, frame in enumerate((down, right, up, left)[row % 4]):
            sprite.paste(frame, col * 16, row * 32)
    sprite.save(OUT / "elio.png")


if __name__ == "__main__":
    main()
