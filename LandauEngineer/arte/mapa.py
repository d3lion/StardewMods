"""Genera assets/taller.tmx: paredes, suelo y muebles del juego (townInterior) con los aparatos propios encima (interior.png)."""
from pathlib import Path
from taller import interior

OUT = Path(__file__).parent.parent / "assets"
W, H = 16, 14
A, B, OWN = 1, 2177, 3489      # primer índice de townInterior, townInterior_2 e interior.png
ID = "d3lion.StardewMovil"
frames = [interior(k) for k in range(4)]
used = {(x // 16, y // 16) for art in frames for x, y in art.px}
tiles = [{t: {} for t in used} for _ in frames]
for art, cut in zip(frames, tiles):
    for (x, y), c in art.px.items(): cut[x // 16, y // 16][x, y] = c
moving = sorted(((x, y) for x, y in used if any(cut[x, y] != tiles[0][x, y] for cut in tiles)), key=lambda t: (t[1], t[0]))      # piezas con movimiento

names = ("Back", "Back2", "Buildings", "Buildings2", "Front", "Front2")
layers = {n: [[0] * W for _ in range(H)] for n in names}


def put(layer, x, y, first, w=1, h=1, base=A):
    """Coloca un bloque de piezas de una hoja de 32 columnas."""
    for j in range(h):
        for i in range(w): layers[layer][y + j][x + i] = base + first + j * 32 + i


def solid(x, y, tile, base=A):
    """Pieza que bloquea el paso; si ya hay un aparato propio, queda detrás de él."""
    put("Back2" if (x, y) in used else "Buildings", x, y, tile, base=base)


# Suelo y bordes negros
PLANKS = ((575, 574), (607, 606), (639, 638), (607, 606))
for y in range(H):
    for x in range(W):
        layers["Back"][y][x] = A + (PLANKS[y % 4][x % 2] if 1 <= x <= 14 and 4 <= y <= 12 or (x, y) == (4, 13) else 0)
# Pared: papel verde azulado y zócalo de madera
for x in range(1, 15):
    side = 0 if x == 1 else 2 if x == 14 else 1
    put("Back", x, 1, 136 + side, base=B); put("Back", x, 2, 168 + side, base=B); put("Back", x, 3, 168 + side, base=B)
    put("Back2", x, 2, 79 + side)
    if (x, 3) in used: put("Back2", x, 3, 111 + side)
    else: put("Buildings", x, 3, 111 + side)
    if not layers["Buildings"][2][x] and (x, 2) not in used: put("Buildings", x, 2, 79 + side)
solid(1, 4, 143); solid(14, 4, 145)
# Aparatos propios
for y in range(H):
    for x in range(W):
        if (x, y) in used: layers["Buildings"][y][x] = OWN + y * W + x
        if (x, y + H) in used: layers["Front"][y][x] = OWN + (y + H) * W + x
# Marco de la habitación
frame = {(1, 0): 1, (14, 0): 3, (0, 1): 32, (1, 1): 41, (14, 1): 43, (15, 1): 36, (0, 12): 160, (1, 12): 161, (3, 12): 162, (5, 12): 163, (14, 12): 166, (15, 12): 167, (3, 13): 96, (4, 13): 165, (5, 13): 130}
frame.update({(x, 0): 2121 if x % 5 == 0 else 2 for x in range(2, 14)}); frame.update({(x, 12): 165 for x in (2, *range(6, 14))})
frame.update({(0, y): 2152 if y == 7 else 64 for y in range(2, 12)}); frame.update({(15, y): 2153 if y == 9 else 68 for y in range(2, 12)})
for (x, y), tile in frame.items(): put("Front2", x, y, tile)
for y in range(H):      # nadie atraviesa el marco
    for x in range(W):
        if (x in (0, 15) or y == 0 or (y == 13 and x != 4)) and not layers["Buildings"][y][x]: layers["Buildings"][y][x] = A

# Muebles y adornos del juego
put("Front", 9, 1, 256); put("Front", 9, 2, 288); put("Back", 9, 5, 228); put("Back", 9, 6, 260)      # ventana y su luz en el suelo
put("Front", 13, 1, 256); put("Front", 13, 2, 288); put("Back", 13, 4, 228); put("Back", 13, 5, 260)
put("Back2", 3, 10, 24, 3, 2, B)                      # alfombra de la entrada
put("Back2", 11, 9, 125, 3, 3, B)                     # alfombra de la vivienda
put("Front", 13, 9, 718, 2); put("Buildings", 13, 10, 750, 2, 2)      # sillón
put("Front", 1, 10, 331); solid(1, 11, 363)           # planta de la entrada
put("Front", 14, 4, 331); solid(14, 5, 363)           # planta de la vivienda
put("Front", 13, 6, 324, 2); put("Buildings", 13, 7, 356, 2); put("Front", 13, 7, 422, 2); put("Buildings", 13, 8, 454, 2)      # cama

actions = {(x, 7): f"{ID}_Mostrador" for x in range(2, 8)}
actions.update({(1, 4): "Servidores", (1, 5): "Servidores", (2, 5): "Servidores", (1, 9): "Televisores", (2, 9): "Televisores", (1, 8): "Televisores", (2, 8): "Televisores",
                (9, 9): "Cajas", (9, 10): "Cajas", (9, 11): "Cajas", (11, 4): "Ordenador", (12, 4): "Acreditacion", (13, 7): "Cama", (14, 7): "Cama", (13, 8): "Cama", (14, 8): "Cama",
                **{(x, 4): "Banco" for x in range(5, 10)}, (11, 3): "Grafica", (12, 3): "Grafica", **{(x, y): "Exposicion" for x in (6, 7, 8) for y in (10, 11)}})
for x, y in actions: assert layers["Buildings"][y][x], ("sin pieza que tocar", x, y)
for x, y in ((4, 6), (8, 5), (11, 5), (12, 6), (4, 12), (4, 13)): assert not layers["Buildings"][y][x], ("casilla de paso ocupada", x, y)

if __name__ == "__main__":
    day = "Front 9 1 256 Front 9 2 288 Back 9 5 228 Back 9 6 260 Front 13 1 256 Front 13 2 288 Back 13 4 228 Back 13 5 260"
    night = "Front 9 1 1253 Front 9 2 1285 Front 13 1 1253 Front 13 2 1285 " + " ".join(f"Back {x} {y} {PLANKS[y % 4][x % 2]}" for x, y in ((9, 5), (9, 6), (13, 4), (13, 5)))
    csv = "".join(f'<layer id="{i}" name="{n}" width="{W}" height="{H}"><data encoding="csv">{",".join(str(t) for row in g for t in row)}</data></layer>\n' for i, (n, g) in enumerate(layers.items(), 1))
    anim = "".join(f'<tile id="{y * W + x}"><animation>' + "".join(f'<frame tileid="{(y + k * H * 2) * W + x}" duration="160"/>' for k in range(4)) + "</animation></tile>" for x, y in moving)
    objects = "".join(f'<object id="{i}" name="TileData" x="{x * 16}" y="{y * 16}" width="16" height="16"><properties><property name="Action" value="{a if a.startswith(ID) else f"{ID}_Mirar {a}"}"/></properties></object>\n'
                      for i, ((x, y), a) in enumerate(actions.items(), 1))
    (OUT / "taller.tmx").write_text(f'''<?xml version="1.0" encoding="UTF-8"?>
<map version="1.10" orientation="orthogonal" renderorder="right-down" width="{W}" height="{H}" tilewidth="16" tileheight="16" infinite="0" nextlayerid="8" nextobjectid="{len(actions) + 1}">
<properties><property name="Warp" value="4 14 Mountain 43 33"/><property name="Light" value="3 2 4 6 3 4 8 3 4 12 3 4 4 8 4 13 8 4 7 10 4"/><property name="AmbientLight" value="95 95 70"/><property name="DayTiles" value="{day}"/><property name="NightTiles" value="{night}"/></properties>
<tileset firstgid="{A}" name="townInterior" tilewidth="16" tileheight="16" tilecount="2176" columns="32"><image source="townInterior.png" width="512" height="1088"/></tileset>
<tileset firstgid="{B}" name="townInterior_2" tilewidth="16" tileheight="16" tilecount="1312" columns="32"><image source="townInterior_2.png" width="512" height="656"/></tileset>
<tileset firstgid="{OWN}" name="z_electro" tilewidth="16" tileheight="16" tilecount="{W * H * 8}" columns="{W}"><image source="interior.png" width="{W * 16}" height="{H * 128}"/>{anim}</tileset>
{csv}<objectgroup id="7" name="Buildings">
{objects}</objectgroup>
</map>
''', encoding="utf-8")
