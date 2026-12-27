"""Lienzo de píxeles para los gráficos del mod. Solo usa Python: no hay que instalar nada."""
import math
import struct
import zlib


class Lienzo:
    def __init__(self, w, h):
        self.w, self.h, self.px = w, h, {}

    def dot(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            if c is None: self.px.pop((x, y), None)
            else: self.px[x, y] = c

    def get(self, x, y):
        return self.px.get((x, y))

    def rect(self, x0, y0, x1, y1, c):
        """Rectángulo relleno; las esquinas van incluidas."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): self.dot(x, y, c)

    def line(self, x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1): self.dot(math.floor(x0 + (x1 - x0) * i / n + .5), math.floor(y0 + (y1 - y0) * i / n + .5), c)

    def path(self, pts, c):
        for a, b in zip(pts, pts[1:]): self.line(*a, *b, c)

    def fill(self, mask, c):
        for x, y in mask: self.dot(x, y, c)

    def stamp(self, x, y, rows, pal, flip=False):
        """Pinta un dibujo hecho con letras; el punto es transparente."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(reversed(row) if flip else row):
                if ch != ".": self.dot(x + i, y + j, pal[ch])

    def paste(self, other, x, y):
        for (a, b), c in other.px.items(): self.dot(x + a, y + b, c)

    def crop(self, x, y, w, h):
        out = Lienzo(w, h)
        out.px = {(a - x, b - y): c for (a, b), c in self.px.items() if x <= a < x + w and y <= b < y + h}
        return out

    def flip(self):
        out = Lienzo(self.w, self.h)
        out.px = {(self.w - 1 - a, b): c for (a, b), c in self.px.items()}
        return out

    def save(self, path):
        raw = bytearray()
        for y in range(self.h):
            raw.append(0)
            for x in range(self.w):
                c = self.px.get((x, y), (0, 0, 0, 0))
                raw += bytes(c if len(c) == 4 else (*c, 255))
        chunk = lambda k, d: struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d))
        with open(path, "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))


def poly(pts):
    """Casillas dentro de un polígono."""
    out = set()
    for y in range(math.floor(min(p[1] for p in pts)), math.ceil(max(p[1] for p in pts)) + 1):
        cuts = sorted(a[0] + (y + .01 - a[1]) * (b[0] - a[0]) / (b[1] - a[1]) for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] <= y + .01) != (b[1] <= y + .01))
        for x0, x1 in zip(cuts[::2], cuts[1::2]):
            out.update((x, y) for x in range(math.ceil(x0 - .5), math.floor(x1 + .5) + 1))
    return out


def curve(pts, closed=True, steps=8):
    """Suaviza una lista de puntos (Catmull-Rom)."""
    n = len(pts); out = []
    for i in range(n if closed else n - 1):
        p = [pts[(i + k) % n] if closed else pts[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2)]
        for s in range(steps):
            t = s / steps
            out.append(tuple(.5 * (2 * p[1][a] + (p[2][a] - p[0][a]) * t + (2 * p[0][a] - 5 * p[1][a] + 4 * p[2][a] - p[3][a]) * t * t
                                   + (3 * p[1][a] - p[0][a] - 3 * p[2][a] + p[3][a]) * t ** 3) for a in (0, 1)))
    return out if closed else out + [pts[-1]]


def oval(cx, cy, rx, ry):
    return {(x, y) for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1) for y in range(math.floor(cy - ry), math.ceil(cy + ry) + 1)
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1}


def border(mask):
    """Borde interior de una forma."""
    return {(x, y) for x, y in mask if any((x + a, y + b) not in mask for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))}


def solid(im, mask, ramp, light=(-1, -1), depth=2, dither=True):
    """Forma con volumen. ramp va de oscuro a claro: contorno, sombra, base, luz y, si hay quinto color, brillo."""
    edge = border(mask); inner = mask - edge
    lx, ly = light
    for x, y in inner:
        c = ramp[2]
        lit = next((k for k in range(1, depth + 2) if (x + lx * k, y + ly * k) not in inner), 9)
        dark = next((k for k in range(1, depth + 2) if (x - lx * k, y - ly * k) not in inner), 9)
        mix = dither and (x + y) % 2 == 0
        if dark < lit and (dark <= depth or (dark == depth + 1 and mix)): c = ramp[1]
        elif lit < dark and (lit <= depth - 1 or (lit == depth and mix)): c = ramp[3]
        im.dot(x, y, c)
    im.fill(edge, ramp[0])


def lock(im, pts, width, ramp):
    """Mechón: trazo curvo que nace grueso y acaba en punta, con el brillo en el centro."""
    way = curve(pts, False, 14); n = len(way) - 1
    def trace(r, dx=0, dy=0, a=0., b=1.):
        out = set()
        for i, (x, y) in enumerate(way):
            t = i / n
            if a <= t <= b:
                k = r * (1 - t ** 2.2) if r > 0 else 0
                if k > .15: out |= {(px, py) for px in range(math.floor(x + dx - k), math.ceil(x + dx + k) + 1) for py in range(math.floor(y + dy - k), math.ceil(y + dy + k) + 1)
                                    if (px - x - dx) ** 2 + (py - y - dy) ** 2 <= k * k + .2}
        return out
    body = trace(width)
    im.fill(body | {(math.floor(way[-1][0] + .5), math.floor(way[-1][1] + .5))}, ramp[0])
    im.fill(trace(width - .9), ramp[1])
    im.fill(trace(width - 1.7, -.3, -.4, .05, .92), ramp[2])
    im.fill(trace(max(width - 2.5, .5), -.5, -.8, .2, .75), ramp[3])
    if len(ramp) > 4: im.fill(trace(max(width - 3.2, .4), -.6, -1., .32, .55), ramp[4])
