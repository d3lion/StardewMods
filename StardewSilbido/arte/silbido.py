"""Genera el silbido (assets/silbido.wav). Solo usa Python: no hay que instalar nada."""
import math
import random
import struct
import wave
from pathlib import Path

RITMO = 44100
# Dos notas, «fiu-fiuuu»: inicio, fin y recorrido del tono como (parte de la nota, Hz).
NOTAS = [
    (0.02, 0.24, [(0, 1250), (0.55, 2150), (1, 1900)]),
    (0.32, 0.86, [(0, 1350), (0.30, 2550), (0.60, 2450), (1, 1500)]),
]


def tono(curva, t):
    for (t0, f0), (t1, f1) in zip(curva, curva[1:]):
        if t <= t1:
            k = (t - t0) / (t1 - t0)
            return f0 + (f1 - f0) * (3 - 2 * k) * k * k
    return curva[-1][1]


def main():
    azar = random.Random(7)
    datos = [0.0] * int(RITMO * 0.95)
    for inicio, fin, curva in NOTAS:
        fase = aire = 0.0
        for i in range(int(inicio * RITMO), int(fin * RITMO)):
            t = i / RITMO - inicio
            k = t / (fin - inicio)
            fase += 2 * math.pi * tono(curva, k) * (1 + 0.006 * math.sin(2 * math.pi * 6 * t)) / RITMO
            aire += 0.35 * (azar.uniform(-1, 1) - aire)
            fuerza = min(1, t / 0.025) * min(1, (1 - k) / 0.25)
            datos[i] += fuerza * (math.sin(fase) + 0.10 * math.sin(2 * fase) + 0.10 * aire)
    # Un eco corto, como al aire libre.
    eco = int(0.09 * RITMO)
    for i in range(eco, len(datos)):
        datos[i] += 0.18 * datos[i - eco]
    # Fundido final para que no acabe con un chasquido.
    cola = int(0.03 * RITMO)
    for i in range(cola):
        datos[-1 - i] *= i / cola
    tope = max(map(abs, datos))
    salida = Path(__file__).parent.parent / "assets" / "silbido.wav"
    with wave.open(str(salida), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RITMO)
        f.writeframes(b"".join(struct.pack("<h", int(d / tope * 0.6 * 32767)) for d in datos))


main()
