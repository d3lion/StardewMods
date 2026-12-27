"""Dibuja la mochila que se ve en el estante de Pierre (assets/mochila.png). Uso: python mochila.py"""
import struct
import zlib
from pathlib import Path

DIBUJO = """
....KKKK....
..KKlhhlKK..
.KlhhllllcK.
.KhllllllcK.
.KllllllcdK.
.KKKKKKKKKK.
KcKyllllyKdK
KcKyccccyKdK
KcKKKKKKKKdK
KdKhlllcdKdK
KdKlyyccdKdK
KKKlcccddKKK
.KKcdddddKK.
..KKKKKKKK..
""".split()
COLORES = {".": (0, 0, 0, 0), "K": (46, 22, 58, 255), "d": (82, 44, 120, 255), "c": (118, 68, 168, 255), "l": (156, 104, 210, 255),
           "h": (208, 168, 244, 255), "y": (255, 206, 88, 255)}


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


filas = b"".join(b"\0" + b"".join(bytes(COLORES[c]) for c in fila) for fila in DIBUJO)
(Path(__file__).parent.parent / "assets" / "mochila.png").write_bytes(
    b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", len(DIBUJO[0]), len(DIBUJO), 8, 6, 0, 0, 0))
    + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
