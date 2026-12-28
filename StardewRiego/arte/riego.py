"""Dibuja las tuberías, las gotas y el icono (assets/riego.png, 64 x 32). Uso: python riego.py. Solo necesita Python."""
import struct
import zlib
from pathlib import Path

W, H = 64, 32
px = {}
PAL = {
    "K": (44, 20, 64), "D": (92, 48, 128), "B": (140, 84, 184), "L": (188, 136, 224), "S": (236, 212, 252),
    "n": (24, 72, 152), "a": (64, 152, 232), "c": (176, 232, 255),
}


def pega(x, y, filas):
    for j, fila in enumerate(filas):
        for i, c in enumerate(fila):
            if c != ".": px[x + i, y + j] = PAL[c]


# Tubería a lo largo: borde, brillo y sombra, con una abrazadera cada 16 píxeles.
largo = "KSLBDK"
for i in range(16):
    for j, c in enumerate(largo):
        c = {6: "K", 7: "S" if j == 1 else "L", 8: "K"}.get(i, c) if 0 < j < 5 else c
        px[i, j] = PAL[c]
        px[16 + j, i] = PAL[c]

pega(24, 0, [
    "..KKKKKK..",
    ".KSSLLLBK.",
    "KSLLLLBBDK",
    "KSLKKKKBDK",
    "KLLKSLKBDK",
    "KLLKLDKBDK",
    "KLBKKKKBDK",
    "KBBBBBBDDK",
    ".KDDDDDDK.",
    "..KKKKKK..",
])
# Regadera vista desde abajo, con sus agujeros.
pega(40, 0, [
    "....KKKKKKKK....",
    "..KKSSSLLLLBKK..",
    ".KSSLLLLLLBBBDK.",
    "KSSLLLcLLcLBBDDK",
    "KSLLcLLLLLLcBBDK",
    "KSLLLLLKKLLLLBDK",
    "KLLcLLKSLKLLcBDK",
    "KLLLLLKLDKLLLBDK",
    "KLLLcLLKKLLcBBDK",
    "KLBLLLLLLLLLBDDK",
    "KBBBLLcLLcLBBDDK",
    ".KDBBBBBBBBBDDK.",
    "..KKDDDDDDDDKK..",
    "....KKKKKKKK....",
])
# Icono de la tienda: regadera colgada de su tubería, con agua.
pega(0, 16, [
    "KKKKKKKKKKKKKKKK",
    "KSSSSSLLSSSSSLBK",
    "KBBBBBDDBBBBBDDK",
    "KKKKKKKKKKKKKKKK",
    "......KSBK......",
    "......KLDK......",
    "....KKKLDKKK....",
    "...KSSLLLLBBK...",
    "..KSLLLLLLBBDK..",
    ".KSLLBBBBBBBDDK.",
    ".KKKKKKKKKKKKKK.",
    "..c..c..c..c....",
    "..a..a..a..a..c.",
    ".a..c..a..c...a.",
    ".n..a..n..a..a..",
    "....n.....n..n..",
])
# Gota que cae y dos momentos de la salpicadura.
pega(16, 16, ["", "", "", "", "", "", ".......c", ".......c", ".......a", "......cac", "......caa", "......aan", ".......n"])
pega(32, 16, ["", "", "", "", "", "", "", "", "", "", ".....c..c", "......a.a.c", ".....a.c.a", "......aaa"])
pega(48, 16, ["", "", "", "", "", "", "", "", "", "....c....c", "...........", "...a..c...a", "", "....aa.aa", "......n"])

rows = b"".join(b"\0" + b"".join(bytes((*px[x, y], 255)) if (x, y) in px else b"\0\0\0\0" for x in range(W)) for y in range(H))
chunk = lambda tag, data: struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
out = Path(__file__).resolve().parent.parent / "assets" / "riego.png"
out.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))
