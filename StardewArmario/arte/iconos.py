"""Dibuja los iconos del menú (assets/iconos.png, cuatro de 12 x 12). Uso: python iconos.py. Solo necesita Python."""
import struct
import zlib
from pathlib import Path

PAL = {"K": (76, 32, 28), "B": (172, 86, 32), "L": (244, 176, 88), "W": (255, 244, 220), "P": (144, 140, 152), "S": (220, 220, 220),
       "R": (212, 60, 56), "r": (244, 124, 92), "G": (72, 148, 56), "g": (128, 204, 80), "N": (60, 56, 76)}
# Renombrar (lápiz), actualizar (flecha de guardar), borrar (cubo), herramientas (pico).
ICONOS = [
    ["........KKK.", ".......KRrRK", "......KSRRRK", ".....KLSSRK.", "....KLLBSK..", "...KLLBBK...",
     "..KLLBBK....", ".KWLBBK.....", ".KWWBK......", ".KNWK.......", ".KKK........", "............"],
    [".....KK.....", "....KggK....", "....KggK....", "....KgGK....", ".KKKKgGKKKK.", ".KgggggGGGK.",
     "..KggggGGK..", "...KggGGK...", "K...KgGK...K", "KK...KK...KK", "KLKKKKKKKKBK", ".KKKKKKKKKK."],
    ["....KKKK....", ".KKKSPPKKKK.", "KSSSPPPPPPPK", "KKKKKKKKKKKK", ".KSPSPSPPPK.", ".KSKPKPKPPK.",
     ".KSKPKPKPPK.", ".KSKPKPKPPK.", ".KSKPKPKPPK.", ".KSPPPPPPPK.", "..KKKKKKKK..", "............"],
    ["...KKKKK....", "..KSSSPPKK..", "...KKKKPPPK.", "......KLKPPK", ".....KLBKKPK", "....KLBK.KPK",
     "...KLBK..KPK", "..KLBK...KPK", ".KLBK.....K.", "KLBK........", "KBK.........", ".K.........."],
]
W, H = 12 * len(ICONOS), 12


def trozo(tipo, datos):
    return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos))


filas = b""
for y in range(H):
    fila = "".join(icono[y] for icono in ICONOS)
    assert len(fila) == W, (y, len(fila))
    filas += b"\0" + b"".join(b"\0\0\0\0" if c == "." else bytes((*PAL[c], 255)) for c in fila)
(Path(__file__).parent.parent / "assets" / "iconos.png").write_bytes(
    b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0)) + trozo(b"IDAT", zlib.compress(filas, 9)) + trozo(b"IEND", b""))
