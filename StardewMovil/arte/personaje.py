"""Dibuja el retrato y el muñeco de Elio en assets/. Uso: python personaje.py"""
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).parent.parent / "assets"
LINE = (52, 26, 40)
SKIN, SKIN_D, SKIN_DD, SKIN_L = (226, 160, 116), (196, 122, 90), (158, 88, 74), (246, 192, 146)
HAIR, HAIR_D, HAIR_L, HAIR_LL = (74, 50, 62), (50, 32, 48), (108, 74, 78), (150, 108, 98)
COAT, COAT_D, COAT_L = (52, 92, 104), (36, 62, 80), (84, 134, 138)
SHIRT, SHIRT_D = (222, 208, 184), (180, 156, 146)
ORANGE, ORANGE_D = (236, 134, 48), (178, 84, 42)
WHITE, IRIS, IRIS_D = (250, 244, 232), (84, 146, 122), (38, 74, 78)


def outline(im, color=LINE):
    px = im.load()
    edge = [(x, y) for y in range(im.height) for x in range(im.width) if px[x, y][3] and any(
        0 <= x + a < im.width and 0 <= y + b < im.height and not px[x + a, y + b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for p in edge:
        px[p] = color + (255,)


def portrait(mood):
    im = Image.new("RGBA", (64, 64)); d = ImageDraw.Draw(im)
    P = lambda pts, c: d.polygon(pts, fill=c)
    L = lambda pts, c: d.line(pts, fill=c)
    # Chaqueta, camiseta y cuello
    P([(3, 63), (6, 54), (13, 49), (24, 45), (40, 45), (51, 49), (58, 54), (61, 63)], COAT)
    P([(3, 63), (6, 54), (12, 50), (14, 63)], COAT_D); P([(50, 63), (52, 50), (58, 54), (61, 63)], COAT_D)
    L([(9, 53), (18, 48)], COAT_L); L([(46, 48), (54, 52)], COAT_L); L([(10, 54), (17, 50)], COAT_L)
    P([(24, 45), (40, 45), (37, 63), (27, 63)], SHIRT); P([(24, 45), (40, 45), (34, 54), (30, 54)], SHIRT_D)
    P([(22, 44), (27, 49), (27, 63), (20, 63)], COAT_L); P([(42, 44), (37, 49), (37, 63), (44, 63)], COAT_L)
    L([(27, 49), (27, 63)], LINE); L([(37, 49), (37, 63)], LINE); L([(20, 52), (20, 63)], COAT_D); L([(44, 52), (44, 63)], COAT_D)
    P([(26, 38), (38, 38), (39, 47), (32, 53), (25, 47)], SKIN_D); P([(26, 40), (38, 40), (36, 46), (28, 46)], SKIN_DD)
    # Auriculares al cuello
    for s in (0, 1):
        m = (lambda x: 63 - x) if s else (lambda x: x)
        P([(m(17), 42), (m(22), 42), (m(24), 47), (m(24), 54), (m(19), 55), (m(16), 51)], LINE)
        P([(m(18), 43), (m(21), 43), (m(23), 47), (m(23), 53), (m(19), 54), (m(17), 50)], ORANGE)
        L([(m(18), 45), (m(18), 50)], (250, 176, 88)); L([(m(23), 48), (m(23), 53), (m(20), 54)], ORANGE_D)
    # Orejas y cara
    for x0 in (14, 45):
        d.ellipse((x0, 25, x0 + 4, 33), fill=SKIN_D); d.point((x0 + 2, 29), SKIN_DD)
    P([(17, 16), (46, 16), (47, 27), (46, 34), (42, 40), (36, 45), (27, 45), (21, 40), (17, 34), (16, 27)], SKIN)
    P([(46, 18), (47, 27), (46, 34), (42, 40), (36, 45), (31, 45), (38, 41), (42, 34), (43, 24)], SKIN_D)
    L([(18, 26), (18, 32)], SKIN_L); L([(19, 33), (20, 36)], SKIN_L)
    # Barba de varios días
    for y in range(35, 45):
        for x in range(19, 45):
            if im.getpixel((x, y))[:3] in (SKIN, SKIN_D) and (x + y) % 2 == 0 and (y > 40 or x < 22 + (y - 35) // 2 or x > 41 - (y - 35) // 2 or (y == 36 and 28 < x < 36)):
                d.point((x, y), SKIN_DD if x > 38 else (178, 118, 92))
    # Nariz
    L([(32, 27), (33, 32)], SKIN_D); L([(30, 34), (33, 34)], SKIN_DD); d.point((31, 32), SKIN_L); d.point((31, 31), SKIN_L)
    # Ojos
    down = mood in ("triste",)
    for ex in (21, 35):
        if mood == "contento":
            L([(ex, 28), (ex + 2, 26), (ex + 5, 26), (ex + 7, 28)], LINE); L([(ex + 2, 30), (ex + 5, 30)], SKIN_D)
        else:
            d.rectangle((ex + 1, 26, ex + 6, 30), fill=WHITE)
            ix = ex + 2 + (1 if mood == "serio" else 0); iy = 27 if down else 26
            d.rectangle((ix, iy, ix + 3, 30), fill=IRIS); d.rectangle((ix, iy, ix + 3, iy + 1), fill=IRIS_D)
            d.rectangle((ix + 1, iy + 1, ix + 2, iy + 3), fill=(28, 30, 44)); d.point((ix, iy + 1), WHITE)
            L([(ex, 26), (ex + 1, 25), (ex + 6, 25), (ex + 7, 26)], LINE); L([(ex + 2, 31), (ex + 5, 31)], SKIN_DD)
            if mood in ("neutro", "serio", "triste"):
                L([(ex + 1, 26), (ex + 6, 26)], (112, 62, 62))      # párpado cansado
            L([(ex + 2, 33), (ex + 5, 33)], SKIN_D)
    brow = {"neutro": (22, 22, 22), "contento": (22, 20, 21), "triste": (23, 21, 19), "serio": (21, 22, 24), "sonrojo": (22, 20, 20), "enfado": (20, 22, 24)}[mood]
    for s in (0, 1):
        m = (lambda x: 63 - x) if s else (lambda x: x)
        pts = [(m(20), brow[0]), (m(24), brow[1]), (m(28), brow[2])]
        L(pts, HAIR_D); L([(x, y - 1) for x, y in pts], HAIR)
    # Boca
    {"neutro": lambda: L([(29, 39), (34, 39), (35, 38)], (116, 52, 56)),
     "contento": lambda: (P([(27, 37), (37, 37), (34, 41), (30, 41)], (116, 46, 56)), L([(28, 38), (36, 38)], WHITE)),
     "triste": lambda: L([(28, 40), (30, 39), (34, 39), (36, 40)], (116, 52, 56)),
     "serio": lambda: L([(29, 39), (35, 39)], (116, 52, 56)),
     "sonrojo": lambda: L([(28, 38), (30, 39), (34, 39), (36, 37)], (116, 52, 56)),
     "enfado": lambda: (d.rectangle((28, 38, 36, 40), fill=(116, 46, 56)), L([(29, 39), (35, 39)], WHITE))}[mood]()
    if mood in ("sonrojo", "contento"):
        c = (232, 116, 100) if mood == "sonrojo" else (234, 142, 110)
        for x0 in (19, 38):
            for i in range(6):
                d.line((x0 + i, 34, x0 + i, 32), fill=c if i % 2 == 0 or mood == "contento" else SKIN)
    # Pelo revuelto
    P([(12, 30), (10, 22), (12, 13), (17, 7), (15, 4), (23, 5), (28, 1), (32, 4), (39, 1), (41, 5), (49, 6), (48, 9), (53, 15), (53, 24), (51, 31),
       (48, 27), (47, 20), (44, 23), (42, 16), (38, 21), (35, 15), (30, 22), (27, 17), (22, 23), (20, 18), (17, 24), (15, 30)], HAIR)
    P([(12, 30), (10, 22), (12, 14), (15, 12), (14, 20), (17, 24), (15, 30)], HAIR_D)
    P([(53, 15), (53, 24), (51, 31), (48, 27), (47, 20), (49, 13)], HAIR_D)
    for a, b in (((22, 23), (20, 18)), ((30, 22), (27, 17)), ((38, 21), (35, 15)), ((44, 23), (42, 16))):
        L([a, b], HAIR_D); L([(a[0] + 1, a[1]), (b[0] + 8, b[1] - 2)], HAIR_D)
    for pts in ([(16, 15), (20, 9), (26, 6)], [(17, 17), (21, 12), (27, 9)], [(29, 13), (34, 8), (40, 7)], [(31, 15), (36, 11), (42, 9)], [(44, 13), (47, 12), (50, 16)]):
        L(pts, HAIR_L)
    L([(20, 10), (24, 7)], HAIR_LL); L([(34, 9), (38, 8)], HAIR_LL); L([(18, 15), (20, 13)], HAIR_LL)
    L([(41, 6), (45, 11), (46, 17)], (176, 164, 168)); L([(42, 6), (46, 11)], (136, 122, 132))   # mechón canoso
    outline(im)
    return im


PAL = {"#": LINE, "h": HAIR, "H": HAIR_D, "l": HAIR_L, "s": SKIN, "S": SKIN_D, "e": (30, 36, 50), "w": WHITE, "c": COAT, "C": COAT_D, "L": COAT_L,
       "t": SHIRT, "o": ORANGE, "O": ORANGE_D, "p": (74, 66, 88), "P": (54, 46, 68), "b": (96, 58, 46), "B": (66, 38, 38), "g": (168, 156, 162)}

HEAD_DOWN = [
    ".....##.##......",
    "....#hh#hlg#....",
    "...#hhllhhgh#...",
    "..#hhlhhhhhhH#..",
    "..#hhhhhhhhhH#..",
    "..#hhHhhHhhHH#..",
    "..#hHshHshsHH#..",
    "..#Hs#sss#sSH#..",
    "..#SsesssesS#...",
    "...#ssssssSS#...",
    "....#sSSsS#.....",
    ".....##SS##.....",
    "......#SS#......",
]
HEAD_UP = [
    ".....##.##......",
    "....#hh#hlg#....",
    "...#hhllhhgh#...",
    "..#hhlhhhhhhH#..",
    "..#hlhhhhhhhH#..",
    "..#hhhhhhhhHH#..",
    "..#hhhhhhhhHH#..",
    "..#HhhhhhhhHH#..",
    "..#HhhhhhhHHH#..",
    "...#HhhhHHHH#...",
    "...#HHhHHHHH#...",
    "....##HHHH##....",
    "......#SS#......",
]
HEAD_RIGHT = [
    ".....##.##......",
    "....#hh#hlg#....",
    "...#hhllhhgh#...",
    "..#hhlhhhhhhh#..",
    "..#hlhhhhhhhh#..",
    "..#hhhhhhhhhh#..",
    "..#Hhhhhhhshs#..",
    "..#HhhShhss#s#..",
    "..#HHhSSssses#..",
    "...#HHHSsssss#..",
    "....#HSSssss#...",
    ".....##SSs##....",
    "......#SS#......",
]
BODY_DOWN = ["....#oCttCo#....", "...#LoOttOoC#...", "..#LccOttOccC#..", "..#cccCttCccC#..", "..#c#cCttCc#C#..", "..#c#cCttCc#C#..", "..#c#cCttCc#C#..",
             "..#s#cCttCc#S#..", "...##CCttCC##...", "....#PPPPPP#....", "....#pppPpp#....", "....#pp##pP#....", "....#pp##pP#....", "....#pp##pP#....", "....#bb##bB#....", "....####.###...."]
BODY_UP = ["....#oOOOOo#....", "...#LcooooCC#...", "..#LcccccccCC#..", "..#ccccccccCC#..", "..#c#ccccCC#C#..", "..#c#ccccCC#C#..", "..#c#ccccCC#C#..",
           "..#s#ccccCC#S#..", "...##CCCCCC##...", "....#PPPPPP#....", "....#ppPPpP#....", "....#pp##pP#....", "....#pp##pP#....", "....#pp##pP#....", "....#bb##bB#....", "....####.###...."]
BODY_RIGHT = [".....#OooC#.....", "....#CcOoct#....", "....#CccLct#....", "....#CcLLct#....", "....#CcLcct#....", "....#CcLcct#....", "....#CcLcct#....",
              "....#CCsSct#....", "....#CCCCCC#....", ".....#PPPp#.....", ".....#Pppp#.....", ".....#Pppp#.....", ".....#Pppp#.....", ".....#Pppp#.....", ".....#Bbbb#.....", ".....######....."]


def paint(rows):
    im = Image.new("RGBA", (16, 32))
    for y, row in enumerate(rows):
        assert len(row) == 16, (y, row)
        for x, ch in enumerate(row):
            if ch != ".":
                im.putpixel((x, y + 32 - len(rows)), PAL[ch] + (255,))
    return im


def frames(head, body, side=False):
    stand = paint(head + body)
    out = [stand]
    for step in (0, 1):
        rows = list(body)
        if side:
            rows[11:] = (["....#PP#pp#.....", "...#PPP##pp#....", "...#PP#.#pp#....", "...#BB#.#bbb#...", "...####.#####..."] if step == 0 else
                         [".....#PPpp#.....", ".....#Pppp#.....", "....#PP#pp#.....", "....#BB#bbb#....", "....########...."])
            rows[4:8] = (["....#CLccct#....", "...#CLLccct#....", "...#sLcccct#....", "....##cccct#...."] if step == 0 else
                         ["....#CccLct#....", "....#CccLLc#....", "....#CcccLs#....", "....#CccccS#...."])
        else:
            short = ["....#bb##pP#....", "....####.pP#....", "........#bB#....", "........####...."]
            if step:
                short = ["....#pp##bB#....", "....#pp.####....", "....#bb#........", "....####........"]
            rows[12:] = short
            arm = 3 if step == 0 else 12
            for r in (7,):
                line = list(rows[r]); line[arm if step else 3] = "#" if step else line[3]; rows[r] = "".join(line)
        walk = paint(head + rows)
        bobbed = Image.new("RGBA", (16, 32)); bobbed.paste(walk.crop((0, 1, 16, 18)), (0, 2)); bobbed.paste(walk.crop((0, 19, 16, 32)), (0, 19))
        out.append(bobbed)
    return [out[0], out[1], out[0], out[2]]


def main():
    OUT.mkdir(exist_ok=True)
    sheet = Image.new("RGBA", (128, 192))
    for i, mood in enumerate(("neutro", "contento", "triste", "serio", "sonrojo", "enfado")):
        sheet.paste(portrait(mood), (i % 2 * 64, i // 2 * 64))
    sheet.save(OUT / "elio_retrato.png")
    down, right, up = frames(HEAD_DOWN, BODY_DOWN), frames(HEAD_RIGHT, BODY_RIGHT, True), frames(HEAD_UP, BODY_UP)
    left = [f.transpose(Image.Transpose.FLIP_LEFT_RIGHT) for f in right]
    sprite = Image.new("RGBA", (64, 32 * 14))
    for row in range(14):      # las filas extra repiten las básicas: el juego puede pedir fotogramas altos
        for col, frame in enumerate((down, right, up, left)[row % 4]):
            sprite.paste(frame, (col * 16, row * 32))
    sprite.save(OUT / "elio.png")


main()
