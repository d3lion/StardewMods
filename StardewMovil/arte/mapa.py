"""Genera assets/taller.tmx con suelo y muebles del juego (townInterior) y el arte propio (interior.png)."""
from pathlib import Path
from PIL import Image

OUT = Path(__file__).parent.parent / "assets"
W, H, OWN = 16, 14, 2177      # OWN: primer índice de interior.png; townInterior empieza en 1
ID = "d3lion.StardewMovil"
art = Image.open(OUT / "interior.png")
empty = lambda col, row: art.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16)).getbbox() is None

back = [[1] * W for _ in range(H)]; build = [[0] * W for _ in range(H)]; build2 = [[0] * W for _ in range(H)]; front = [[0] * W for _ in range(H)]; front2 = [[0] * W for _ in range(H)]
PLANKS = ((575, 574), (607, 606), (639, 638), (607, 606))
for y in range(3, 14):
    for x in range(1, 15):
        if y < 12 or x == 4:
            back[y][x] = PLANKS[y % 4][x % 2] + 1
for y in range(H):
    for x in range(W):
        if not empty(x, y): build[y][x] = OWN + y * W + x
        if not empty(x, y + H): front[y][x] = OWN + (y + H) * W + x
        if y >= 12 and x != 4: build[y][x] = 1

def put(layer, x, y, first, w, h):
    for j in range(h):
        for i in range(w): layer[y + j][x + i] = first + 1 + j * 32 + i

put(back, 3, 9, 1112, 3, 2)          # alfombra de la entrada
put(front2, 1, 10, 331, 1, 1); put(build, 1, 11, 363, 1, 1)      # planta
put(build, 13, 4, 1035, 2, 3)        # cama
put(build, 13, 9, 718, 2, 2)         # sillón

actions = {(x, 7): f"{ID}_Mostrador" for x in range(2, 8)}
actions.update({(1, 4): "Servidores", (1, 5): "Servidores", (2, 5): "Servidores", (1, 9): "Televisores", (2, 9): "Televisores", (1, 8): "Televisores", (2, 8): "Televisores",
                (9, 9): "Cajas", (9, 10): "Cajas", (9, 11): "Cajas", (11, 4): "Ordenador", (12, 4): "Acreditacion", (13, 6): "Cama", (14, 6): "Cama",
                **{(x, 4): "Banco" for x in range(5, 10)}, (11, 3): "Grafica", (12, 3): "Grafica"})
layers = "".join(f'<layer id="{i}" name="{n}" width="{W}" height="{H}"><data encoding="csv">{",".join(str(t) for row in g for t in row)}</data></layer>\n'
                 for i, (n, g) in enumerate((("Back", back), ("Buildings", build), ("Front", front), ("Front2", front2)), 1))
objects = "".join(f'<object id="{i}" name="TileData" x="{x * 16}" y="{y * 16}" width="16" height="16"><properties><property name="Action" value="{a if a.startswith(ID) else f"{ID}_Mirar {a}"}"/></properties></object>\n'
                  for i, ((x, y), a) in enumerate(actions.items(), 1))
(OUT / "taller.tmx").write_text(f'''<?xml version="1.0" encoding="UTF-8"?>
<map version="1.10" orientation="orthogonal" renderorder="right-down" width="{W}" height="{H}" tilewidth="16" tileheight="16" infinite="0" nextlayerid="6" nextobjectid="{len(actions) + 1}">
<properties><property name="Warp" value="4 14 Mountain 43 33"/><property name="Light" value="3 2 4 6 3 4 8 3 4 12 3 4 4 8 4 13 8 4"/><property name="AmbientLight" value="95 95 70"/></properties>
<tileset firstgid="1" name="townInterior" tilewidth="16" tileheight="16" tilecount="2176" columns="32"><image source="townInterior.png" width="512" height="1088"/></tileset>
<tileset firstgid="{OWN}" name="z_electro" tilewidth="16" tileheight="16" tilecount="{W * H * 2}" columns="{W}"><image source="interior.png" width="{W * 16}" height="{H * 32}"/></tileset>
{layers}<objectgroup id="5" name="Buildings">
{objects}</objectgroup>
</map>
''', encoding="utf-8")
