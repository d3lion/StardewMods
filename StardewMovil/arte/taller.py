"""Dibuja la fachada y el interior del taller en assets/. Uso: python taller.py

La hoja del interior tiene dos mitades del mismo tamaño que el mapa: arriba el fondo y abajo lo que tapa al jugador.
"""
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).parent.parent / "assets"
LINE = (58, 30, 42)
WOOD, WOOD_D, WOOD_L = (176, 100, 58), (134, 70, 50), (208, 136, 78)
TEAL, TEAL_D, TEAL_L, TEAL_LL = (58, 108, 118), (40, 76, 94), (86, 146, 148), (128, 188, 178)
STONE, STONE_D, STONE_L = (134, 124, 136), (98, 88, 106), (170, 160, 164)
METAL, METAL_D, METAL_L = (112, 116, 138), (74, 76, 102), (164, 170, 186)
GLASS, GLASS_L, LIT, LIT_L = (98, 160, 190), (164, 212, 222), (250, 204, 104), (255, 238, 178)
ORANGE, ORANGE_L, GREEN, RED = (236, 134, 48), (252, 190, 100), (112, 220, 130), (228, 84, 74)
SCREEN, SCREEN_L = (44, 60, 80), (116, 220, 214)


def box(d, x, y, w, h, fill, light=None, dark=None, line=LINE):
    d.rectangle((x, y, x + w - 1, y + h - 1), fill=fill, outline=line)
    if light: d.line((x + 1, y + 1, x + w - 2, y + 1), fill=light)
    if dark: d.line((x + 1, y + h - 2, x + w - 2, y + h - 2), fill=dark)


FONT = {"E": "111100110100111", "L": "100100100100111", "C": "111100100100111", "T": "111010010010010", "R": "110101110101101", "O": "111101101101111", "I": "111010010010111"}


def text(d, x, y, word, color):
    for ch in word:
        for i, bit in enumerate(FONT[ch]):
            if bit == "1": d.point((x + i % 3, y + i // 3), fill=color)
        x += 4


def facade(winter=False, night=False):
    im = Image.new("RGBA", (96, 112)); d = ImageDraw.Draw(im)
    # Paredes de tablones y zócalo de piedra
    d.rectangle((4, 50, 91, 108), fill=WOOD, outline=LINE)
    for y in range(56, 98, 6):
        d.line((5, y, 90, y), fill=WOOD_D); d.line((5, y + 1, 90, y + 1), fill=WOOD_L if y < 62 else WOOD)
        for x in range((y * 7) % 23 + 5, 90, 23): d.line((x, y - 5, x, y - 1), fill=WOOD_D)
    d.rectangle((5, 50, 90, 55), fill=WOOD_D)
    d.rectangle((4, 98, 91, 110), fill=STONE, outline=LINE)
    for i, x in enumerate(range(5, 90, 11)):
        d.rectangle((x, 99, x + 9, 103), fill=STONE_L if i % 3 else STONE); d.line((x, 104, x + 10, 104), fill=STONE_D)
        d.rectangle((x + 4, 105, min(x + 13, 90), 109), fill=STONE if i % 2 else STONE_L); d.line((x + 10, 99, x + 10, 103), fill=STONE_D); d.line((x + 3, 105, x + 3, 109), fill=STONE_D)
    for x in (4, 87):
        box(d, x, 50, 5, 61, TEAL, TEAL_L); d.line((x + 1, 51, x + 1, 109), fill=TEAL_L)
    # Puerta (columna 1) con tejadillo
    box(d, 17, 76, 14, 35, TEAL_D); d.rectangle((19, 78, 28, 109), fill=TEAL); d.line((19, 78, 19, 109), fill=TEAL_L)
    d.rectangle((21, 81, 26, 90), fill=LIT if night else GLASS, outline=LINE); d.line((22, 83, 24, 81), fill=LIT_L if night else GLASS_L)
    d.rectangle((21, 95, 26, 105), outline=TEAL_D); d.rectangle((27, 94, 27, 95), fill=ORANGE_L)
    d.polygon([(13, 74), (17, 68), (31, 68), (35, 74)], fill=ORANGE, outline=LINE)
    for x in (19, 25, 31): d.line((x, 69, x + (x - 24) // 5, 73), fill=(255, 232, 196))
    # Escaparate con aparatos (columnas 3 y 4)
    box(d, 41, 73, 40, 25, TEAL); d.rectangle((44, 76, 77, 94), fill=LIT if night else GLASS, outline=LINE)
    d.line((47, 84, 53, 78), fill=LIT_L if night else GLASS_L); d.line((48, 86, 56, 78), fill=LIT_L if night else GLASS_L)
    d.line((45, 88, 76, 88), fill=WOOD_D); d.rectangle((45, 89, 76, 93), fill=WOOD_D)
    box(d, 47, 82, 10, 8, METAL); d.rectangle((49, 84, 53, 87), fill=SCREEN_L); d.point((55, 85), fill=RED); d.line((50, 81, 48, 78), fill=LINE); d.line((52, 81, 54, 78), fill=LINE)
    box(d, 60, 83, 5, 7, SCREEN); d.rectangle((61, 84, 63, 87), fill=GREEN)
    box(d, 67, 84, 9, 6, ORANGE); d.rectangle((68, 86, 70, 87), fill=LINE); d.rectangle((73, 86, 74, 87), fill=LINE)
    d.line((61, 76, 61, 82), fill=LINE); d.rectangle((41, 97, 80, 98), fill=TEAL_D)
    # Rótulo
    box(d, 40, 58, 42, 12, (52, 44, 66), METAL_D); text(d, 45, 61, "ELECTRO", ORANGE_L if not night else (255, 244, 180)); d.line((44, 67, 73, 67), fill=SCREEN_L); d.rectangle((75, 61, 77, 66), fill=SCREEN_L); d.rectangle((76, 62, 76, 64), fill=SCREEN)
    # Tejado de chapa
    d.polygon([(0, 53), (9, 20), (86, 20), (95, 53)], fill=TEAL, outline=LINE)
    for i in range(12):
        xt, xb = 10 + i * 7, 2 + i * 8 + i // 3
        d.line((xt, 21, xb, 52), fill=TEAL_D); d.line((xt + 1, 21, xb + 1, 52), fill=TEAL_L)
    d.polygon([(9, 20), (86, 20), (87, 25), (8, 25)], fill=TEAL_L, outline=LINE); d.line((10, 21, 85, 21), fill=TEAL_LL)
    d.rectangle((0, 50, 95, 54), fill=TEAL_D, outline=LINE); d.line((1, 51, 94, 51), fill=TEAL_L)
    # Antena, parabólica y placa solar
    d.line((74, 3, 74, 24), fill=LINE); d.line((75, 4, 75, 24), fill=METAL_L)
    for y, w in ((4, 5), (8, 7), (12, 9)): d.line((75 - w, y, 75 + w, y), fill=METAL_L); d.line((75 - w, y + 1, 75 + w, y + 1), fill=METAL_D)
    d.point((75, 2), fill=RED); d.point((74, 2), fill=RED)
    d.ellipse((12, 9, 27, 24), fill=METAL_L, outline=LINE); d.arc((14, 11, 26, 23), 20, 160, fill=METAL); d.line((19, 16, 25, 10), fill=LINE); d.rectangle((24, 9, 26, 11), fill=ORANGE, outline=LINE); d.line((20, 24, 20, 29), fill=LINE)
    d.polygon([(37, 30), (61, 30), (63, 45), (35, 45)], fill=(46, 62, 110), outline=LINE)
    for x in (43, 49, 55): d.line((x, 31, x + (x - 49) // 6, 44), fill=(120, 150, 196))
    d.line((37, 37, 61, 37), fill=(120, 150, 196)); d.line((39, 32, 41, 32), fill=(180, 204, 230))
    if winter:
        SNOW, SNOW_D = (240, 246, 252), (188, 206, 230)
        d.polygon([(9, 20), (86, 20), (89, 30), (82, 33), (76, 29), (68, 34), (64, 28), (36, 28), (30, 35), (22, 31), (14, 35), (6, 31)], fill=SNOW)
        d.line([(6, 31), (14, 35), (22, 31), (30, 35), (36, 28)], fill=SNOW_D); d.line([(64, 28), (68, 34), (76, 29), (82, 33), (89, 30)], fill=SNOW_D); d.line((9, 20, 86, 20), fill=SNOW_D)
        d.rectangle((1, 49, 94, 51), fill=SNOW)
        for x in range(4, 92, 9): d.line((x, 52, x, 53 + x % 3), fill=SNOW)
        d.rectangle((40, 56, 81, 58), fill=SNOW); d.polygon([(15, 71), (17, 67), (31, 67), (33, 71)], fill=SNOW); d.arc((12, 8, 27, 23), 200, 340, fill=SNOW)
        d.rectangle((41, 71, 80, 73), fill=SNOW); d.line((41, 73, 80, 73), fill=SNOW_D)
    return im


W, H = 16, 14      # casillas del interior


def interior():
    back = Image.new("RGBA", (W * 16, H * 16)); front = Image.new("RGBA", back.size)
    d, f = ImageDraw.Draw(back), ImageDraw.Draw(front)
    FR, FR_L, FR_D = (206, 110, 58), (246, 164, 92), (92, 40, 48)
    # Pared del fondo: azul pizarra con zócalo de madera
    d.rectangle((16, 12, 239, 63), fill=(74, 96, 120))
    for x in range(16, 240, 8): d.line((x, 14, x, 45), fill=(66, 86, 112))
    d.rectangle((16, 44, 239, 63), fill=WOOD_D); d.rectangle((16, 44, 239, 46), fill=WOOD_L); d.line((16, 47, 239, 47), fill=LINE)
    for x in range(20, 240, 8): d.line((x, 48, x, 61), fill=WOOD); d.line((x + 1, 48, x + 1, 61), fill=(110, 56, 46))
    d.line((16, 62, 239, 62), fill=LINE); d.line((16, 63, 239, 63), fill=(110, 56, 46)); d.rectangle((16, 12, 239, 15), fill=(52, 68, 94))
    # Marco de la habitación
    def frame(x0, y0, x1, y1):
        d.rectangle((x0, y0, x1, y1), fill=FR); d.rectangle((x0, y0, x1, y1), outline=FR_D)
        if x1 - x0 > y1 - y0: d.rectangle((x0 + 1, y0 + 2, x1 - 1, y0 + 4), fill=FR_L)
        else: d.rectangle((x0 + 2, y0 + 1, x0 + 4, y1 - 1), fill=FR_L)
    frame(6, 4, 15, 204); frame(240, 4, 249, 204); frame(6, 4, 249, 13)
    for rect in ((6, 192, 63, 203), (80, 192, 249, 203)):
        f.rectangle(rect, fill=FR, outline=FR_D); f.rectangle((rect[0] + 1, 194, rect[2] - 1, 196), fill=FR_L)
    f.rectangle((55, 194, 63, 218), fill=FR, outline=FR_D); f.rectangle((80, 194, 88, 218), fill=FR, outline=FR_D)
    # Tabique entre la tienda y la vivienda
    d.rectangle((164, 12, 171, 63), fill=FR, outline=FR_D); d.rectangle((166, 13, 168, 62), fill=FR_L)
    d.rectangle((164, 63, 171, 127), fill=FR, outline=FR_D); d.rectangle((166, 64, 168, 126), fill=FR_L); d.rectangle((164, 118, 171, 127), fill=WOOD_D, outline=FR_D)

    # --- Muro de pantallas ---
    for x, y, w, h, kind in ((22, 18, 20, 15, "bars"), (44, 16, 14, 11, "wave"), (44, 29, 14, 10, "map"), (60, 18, 20, 15, "joja")):
        box(d, x, y, w, h, METAL_D, METAL); d.rectangle((x + 2, y + 2, x + w - 3, y + h - 3), fill=SCREEN)
        if kind == "bars":
            for i, c in enumerate(((240, 240, 230), (240, 210, 90), SCREEN_L, GREEN, (214, 110, 200), RED, (80, 100, 210))): d.rectangle((x + 3 + i * 2, y + 3, x + 4 + i * 2, y + h - 4), fill=c)
        if kind == "wave": d.line([(x + 3, y + 5), (x + 5, y + 3), (x + 7, y + 7), (x + 9, y + 4), (x + 10, y + 5)], fill=GREEN)
        if kind == "map": d.rectangle((x + 3, y + 3, x + 10, y + 6), fill=(72, 136, 92)); d.point((x + 6, y + 4), fill=RED)
        if kind == "joja": d.ellipse((x + 6, y + 4, x + 13, y + 10), outline=(116, 150, 226)); d.line((x + 4, y + 11, x + 15, y + 3), fill=RED)
    d.line([(32, 33), (32, 40), (52, 40), (52, 39)], fill=LINE); d.line([(70, 33), (70, 41), (90, 41), (90, 46)], fill=LINE)
    # Panel de herramientas
    box(d, 90, 17, 38, 24, (196, 150, 98), (222, 182, 126), WOOD_D)
    for x in range(93, 126, 4):
        for y in range(20, 39, 4): d.point((x, y), fill=(150, 104, 70))
    d.line((95, 21, 95, 33), fill=METAL_L); d.line((94, 21, 94, 25), fill=METAL_D); d.rectangle((94, 30, 96, 35), fill=RED)
    d.line((101, 21, 101, 29), fill=METAL_L); d.rectangle((100, 29, 102, 35), fill=ORANGE)
    d.line([(107, 21), (109, 27), (107, 35)], fill=METAL_D); d.line([(112, 21), (110, 27), (112, 35)], fill=METAL_D); d.point((109, 27), fill=METAL_L); d.line((107, 30, 107, 35), fill=(76, 112, 200)); d.line((112, 30, 112, 35), fill=(76, 112, 200))
    d.arc((115, 21, 125, 31), 0, 360, fill=LINE); d.arc((117, 23, 123, 29), 0, 360, fill=(80, 160, 100)); d.line((119, 32, 124, 36), fill=(80, 160, 100))
    # Ventana y reloj
    box(d, 136, 17, 22, 23, WOOD); d.rectangle((138, 19, 155, 37), fill=GLASS_L); d.rectangle((138, 30, 155, 37), fill=(150, 206, 150)); d.line((146, 19, 146, 37), fill=WOOD_D); d.line((138, 28, 155, 28), fill=WOOD_D); d.line((140, 26, 144, 21), fill=(236, 250, 250))
    # Banco de trabajo (x 6-9, y 4)
    box(d, 88, 54, 72, 24, WOOD, WOOD_L); d.rectangle((89, 55, 158, 64), fill=WOOD_L); d.line((89, 65, 158, 65), fill=LINE)
    for x in (92, 116, 140): box(d, x, 67, 18, 8, WOOD_D, WOOD); d.line((x + 7, 71, x + 10, 71), fill=ORANGE_L)
    box(d, 92, 46, 16, 14, METAL, METAL_L); d.rectangle((94, 48, 102, 54), fill=SCREEN); d.line([(95, 52), (97, 49), (99, 53), (101, 50)], fill=GREEN); d.point((105, 49), fill=ORANGE); d.point((105, 52), fill=RED)
    d.rectangle((113, 57, 128, 62), fill=(46, 124, 84), outline=LINE); d.rectangle((116, 58, 119, 60), fill=SCREEN); d.line((121, 59, 126, 59), fill=ORANGE_L); d.point((122, 61), fill=METAL_L); d.point((125, 61), fill=METAL_L)
    d.line([(133, 62), (137, 54), (143, 50)], fill=METAL_D); d.polygon([(141, 47), (148, 49), (145, 54)], fill=ORANGE, outline=LINE); d.rectangle((131, 61, 136, 62), fill=METAL_D); d.polygon([(142, 55), (147, 55), (149, 61), (138, 61)], fill=(240, 180, 110))
    d.line((151, 60, 156, 54), fill=METAL_L); d.line((151, 61, 153, 58), fill=(76, 112, 200))
    # Armario de servidores (x 1, y 4-5)
    box(d, 17, 50, 22, 44, METAL_D, METAL_L); d.line((18, 51, 18, 92), fill=METAL)
    for i, y in enumerate(range(54, 88, 7)):
        d.rectangle((20, y, 35, y + 4), fill=(50, 46, 66)); d.line((21, y + 2, 28, y + 2), fill=METAL_D)
        d.point((31, y + 2), fill=GREEN if i % 2 else ORANGE); d.point((33, y + 2), fill=GREEN if i != 3 else RED)
    d.line([(38, 80), (44, 86), (44, 100)], fill=LINE)

    # --- Mostrador (x 2-7, y 7) ---
    f.rectangle((32, 104, 127, 116), fill=WOOD_L, outline=LINE); f.line((33, 105, 126, 105), fill=(236, 172, 104)); f.line((33, 115, 126, 115), fill=WOOD)
    d.rectangle((32, 112, 127, 127), fill=TEAL, outline=LINE); d.line((33, 126, 126, 126), fill=TEAL_D)
    for x in range(36, 124, 15): d.rectangle((x, 118, x + 11, 123), fill=TEAL_D); d.line((x, 118, x + 11, 118), fill=LINE); d.line((x, 124, x + 11, 124), fill=TEAL_L)
    # Móviles expuestos, caja y lámpara
    box(f, 38, 98, 20, 13, (150, 198, 208), (226, 246, 246)); f.line((39, 108, 56, 108), fill=METAL)
    for i, c in enumerate(((226, 84, 74), (92, 176, 84), (140, 98, 200))): f.rectangle((41 + i * 5, 101, 44 + i * 5, 107), fill=(48, 38, 62)); f.rectangle((42 + i * 5, 102, 43 + i * 5, 105), fill=c)
    box(f, 100, 95, 18, 15, METAL, METAL_L); f.rectangle((103, 91, 113, 95), fill=SCREEN, outline=LINE); f.line((105, 93, 111, 93), fill=GREEN)
    for y in (100, 103): [f.point((x, y), fill=(236, 232, 220)) for x in range(103, 114, 3)]
    f.line((101, 106, 116, 106), fill=METAL_D); f.line((107, 108, 110, 108), fill=ORANGE_L)
    f.ellipse((84, 106, 91, 109), fill=(140, 76, 60)); f.rectangle((85, 101, 90, 107), fill=(236, 226, 206), outline=LINE); f.point((91, 104), fill=LINE); f.line((86, 102, 89, 102), fill=(92, 52, 46))

    # Torre de televisores (x 1, y 8-9)
    def tv(dr, x, y, w, h, c, img):
        box(dr, x, y, w, h, c, METAL_L if c == METAL else WOOD_L); dr.rectangle((x + 2, y + 2, x + w - 7, y + h - 4), fill=SCREEN, outline=LINE)
        dr.line((x + 4, y + h - 6, x + w - 9, y + 4), fill=img); dr.point((x + w - 4, y + 4), fill=ORANGE); dr.point((x + w - 4, y + 7), fill=METAL_L)
    tv(d, 17, 143, 22, 17, WOOD, SCREEN_L); tv(d, 18, 130, 19, 15, METAL, GREEN); d.line((24, 129, 21, 124), fill=LINE); d.line((29, 129, 32, 124), fill=LINE)
    # Cajas (x 9, y 9-10)
    for x, y, w, h, c in ((144, 156, 16, 18, (200, 146, 88)), (145, 144, 14, 13, (214, 164, 104)), (144, 172, 15, 15, (214, 164, 104))):
        box(d, x, y, w, h, c, (232, 190, 132), (164, 110, 70)); d.line((x + w // 2, y + 1, x + w // 2, y + 5), fill=(236, 220, 180)); d.line((x + 1, y + 5, x + w - 2, y + 5), fill=(170, 116, 74))
    d.line((147, 166, 151, 166), fill=(84, 110, 180)); d.line((147, 168, 150, 168), fill=(84, 110, 180))      # caja con el logotipo de Joja a medio tapar

    # Escritorio de la vivienda (x 11-12, y 4) con la radio y la acreditación vieja
    box(d, 176, 54, 30, 24, WOOD, WOOD_L); d.rectangle((177, 55, 204, 63), fill=WOOD_L); d.line((177, 64, 204, 64), fill=LINE); box(d, 178, 66, 11, 9, WOOD_D); box(d, 192, 66, 11, 9, WOOD_D)
    box(d, 178, 43, 18, 14, METAL, METAL_L); d.rectangle((180, 45, 193, 53), fill=SCREEN); d.line((182, 47, 188, 47), fill=GREEN); d.line((182, 49, 191, 49), fill=GREEN); d.line((182, 51, 185, 51), fill=GREEN); d.rectangle((180, 59, 193, 61), fill=METAL_L)
    d.rectangle((198, 56, 202, 61), fill=(230, 236, 246), outline=LINE); d.line((199, 57, 201, 57), fill=(84, 110, 190))
    box(d, 180, 19, 22, 15, WOOD); d.rectangle((182, 21, 199, 31), fill=(238, 224, 190)); d.line([(184, 29), (188, 24), (191, 27), (197, 23)], fill=RED); d.point((197, 23), fill=LINE)
    box(d, 212, 18, 20, 21, WOOD); d.rectangle((214, 20, 229, 36), fill=GLASS_L); d.rectangle((214, 29, 229, 36), fill=(150, 206, 150)); d.line((221, 20, 221, 36), fill=WOOD_D); d.line((214, 28, 229, 28), fill=WOOD_D)
    # Desde la fila 7 el mostrador va al fondo: si no, cortaría la cabeza de quien compra.
    low = front.crop((32, 112, 128, 128)); back.alpha_composite(low, (32, 112)); front.paste((0, 0, 0, 0), (32, 112, 128, 128))
    sheet = Image.new("RGBA", (back.width, back.height * 2)); sheet.paste(back, (0, 0)); sheet.paste(front, (0, back.height))
    return sheet


def main():
    for season in ("primavera", "invierno"):
        day, night = facade(season == "invierno"), facade(season == "invierno", True)
        sheet = Image.new("RGBA", (192, 112)); sheet.paste(day, (0, 0)); sheet.paste(night, (96, 0)); sheet.save(OUT / f"fachada_{season}.png")
    interior().save(OUT / "interior.png")


main()
