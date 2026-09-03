"""Generuje suradnice pobrezi (wwwroot/js/world-coastlines.js) pre loading zemegulu klienta.

Zdroj dat: Natural Earth 110m land (public domain, bez povinnosti uvadzat autora):
https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_110m_land.geojson

Vystup je zoznam uzavretych lomenych ciar v stupnoch [lon, lat]. Zemegulu vykresluje
wwwroot/js/globe.js ortografickou projekciou (skutocna gula, odvratena pologula sa nekresli),
takze data musia byt v zemepisnych suradniciach — nie predpocitane do 2D.

Spracovanie:
  * male ostrovy sa zahadzuju (na ~180 px guli by zanikli a len by nafukovali subor),
  * body sa zjednodusuju Ramer-Douglas-Peucker algoritmom,
  * dlhe useky sa naopak **zahustuju** — na guli sa musia ohybat, inak by sa premietli
    ako rovna tetiva a pobrezie by "presekalo" gulu.

Pouzitie (z korena repozitara):
    curl -sLo land.geojson https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_110m_land.geojson
    python scripts/generate-world-map.py land.geojson
"""
import json
import math
import os
import sys

MIN_AREA_DEG2 = 3.0     # plocha v stupnoch^2 — pod tym je to ostrov, ktory na malej guli zanikne
RDP_EPSILON = 0.4       # tolerancia zjednodusenia v stupnoch
MAX_SEGMENT_DEG = 4.0   # dlhsie useky sa rozdelia, aby sa na guli spravne ohli
OUTPUT = os.path.join("src", "Kyberware.Desktop", "wwwroot", "js", "world-coastlines.js")


def perpendicular_distance(pt, start, end):
    if start == end:
        return math.dist(pt, start)
    x0, y0 = pt
    x1, y1 = start
    x2, y2 = end
    num = abs((y2 - y1) * x0 - (x2 - x1) * y0 + x2 * y1 - y2 * x1)
    den = math.hypot(y2 - y1, x2 - x1)
    return num / den


def rdp(points, epsilon):
    """Ramer-Douglas-Peucker — zjednodusi lomenu ciaru pri zachovani tvaru."""
    if len(points) < 3:
        return points
    dmax, index = 0.0, 0
    for i in range(1, len(points) - 1):
        d = perpendicular_distance(points[i], points[0], points[-1])
        if d > dmax:
            index, dmax = i, d
    if dmax > epsilon:
        return rdp(points[:index + 1], epsilon)[:-1] + rdp(points[index:], epsilon)
    return [points[0], points[-1]]


def densify(points, max_step):
    """Vlozi medzibody do useku dlhsich nez max_step (v stupnoch)."""
    out = []
    for i in range(len(points) - 1):
        x1, y1 = points[i]
        x2, y2 = points[i + 1]
        out.append((x1, y1))
        span = math.hypot(x2 - x1, y2 - y1)
        steps = int(span // max_step)
        for s in range(1, steps + 1):
            t = s / (steps + 1)
            out.append((x1 + (x2 - x1) * t, y1 + (y2 - y1) * t))
    out.append(points[-1])
    return out


def ring_area(ring):
    """Shoelace — orientovana plocha v stupnoch^2."""
    s = 0.0
    for i in range(len(ring) - 1):
        x1, y1 = ring[i]
        x2, y2 = ring[i + 1]
        s += x1 * y2 - x2 * y1
    return abs(s) / 2.0


def main():
    source = sys.argv[1] if len(sys.argv) > 1 else "land.geojson"
    if not os.path.exists(source):
        sys.exit(f"Chyba: nenajdeny vstup '{source}'. Stiahni ho podla navodu v hlavicke skriptu.")

    with open(source, encoding="utf-8") as handle:
        data = json.load(handle)

    shapes = []
    for feature in data["features"]:
        geometry = feature["geometry"]
        polygons = [geometry["coordinates"]] if geometry["type"] == "Polygon" else geometry["coordinates"]
        for polygon in polygons:
            outer = [tuple(point) for point in polygon[0]]  # diery ignorujeme — staci obrys pobrezia
            if ring_area(outer) < MIN_AREA_DEG2:
                continue
            ring = densify(rdp(outer, RDP_EPSILON), MAX_SEGMENT_DEG)
            coords = [[round(lon, 1), round(lat, 1)] for lon, lat in ring]
            deduped = [coords[0]]
            for point in coords[1:]:
                if point != deduped[-1]:
                    deduped.append(point)
            if len(deduped) >= 3:
                shapes.append(deduped)

    payload = json.dumps(shapes, separators=(",", ":"))
    js = (
        "// GENEROVANY SUBOR — needituj rucne.\n"
        "// Zdroj: Natural Earth 110m land (public domain);\n"
        "// regeneracia: python scripts/generate-world-map.py land.geojson\n"
        "// Format: pole uzavretych lomenych ciar, kazdy bod [lon, lat] v stupnoch.\n"
        f"window.kwCoastlines = {payload};\n"
    )

    os.makedirs(os.path.dirname(OUTPUT), exist_ok=True)
    with open(OUTPUT, "w", encoding="utf-8") as handle:
        handle.write(js)

    points = sum(len(shape) for shape in shapes)
    print(f"OK: {len(shapes)} tvarov, {points} bodov, {len(js)} B -> {OUTPUT}")


if __name__ == "__main__":
    main()
