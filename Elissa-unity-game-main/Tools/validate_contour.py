"""
Vérification hors-Unity du fichier tunisie_contour.csv (outil de contrôle, NON requis par Unity).
Unity relit et revérifie le CSV lui-même en C# (ContourLoader.cs, Lot 2).

Usage : python -I Tools/validate_contour.py Assets/_Project/Resources/Data/tunisie_contour.csv
"""
import csv
import math
import sys
from collections import defaultdict


def load(path):
    parts = defaultdict(list)
    with open(path, newline="", encoding="utf-8") as f:
        for row in csv.DictReader(f):
            parts[int(row["part_id"])].append(
                (int(row["point_index"]), float(row["lon"]), float(row["lat"]),
                 float(row["x_m"]), float(row["y_m"])))
    for pid in parts:
        parts[pid].sort(key=lambda r: r[0])
    return parts


def signed_area(pts):
    a = 0.0
    for i in range(len(pts)):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % len(pts)]
        a += x1 * y2 - x2 * y1
    return a * 0.5


def seg_intersect(p1, p2, p3, p4):
    def orient(a, b, c):
        v = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        return 0 if abs(v) < 1e-9 else (1 if v > 0 else -1)
    o1, o2 = orient(p1, p2, p3), orient(p1, p2, p4)
    o3, o4 = orient(p3, p4, p1), orient(p3, p4, p2)
    return o1 != o2 and o3 != o4


def self_intersections(pts):
    n = len(pts)
    hits = []
    for i in range(n):
        a1, a2 = pts[i], pts[(i + 1) % n]
        for j in range(i + 1, n):
            if j == i or (j + 1) % n == i or (i + 1) % n == j:
                continue  # segments adjacents
            if seg_intersect(a1, a2, pts[j], pts[(j + 1) % n]):
                hits.append((i, j))
    return hits


def point_in_poly(x, y, pts):
    inside = False
    n = len(pts)
    for i in range(n):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % n]
        if (y1 > y) != (y2 > y):
            xi = x1 + (y - y1) * (x2 - x1) / (y2 - y1)
            if x < xi:
                inside = not inside
    return inside


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Resources/Data/tunisie_contour.csv"
    parts = load(path)
    for pid, rows in sorted(parts.items()):
        idx = [r[0] for r in rows]
        contiguous = idx == list(range(len(idx)))
        xy = [(r[3], r[4]) for r in rows]
        area = signed_area(xy)
        per = sum(math.dist(xy[i], xy[(i + 1) % len(xy)]) for i in range(len(xy)))
        hits = self_intersections(xy)
        print(f"part {pid}: {len(rows)} points | indices contigus={contiguous} | "
              f"aire={abs(area)/1e6:,.0f} km2 | sens={'antihoraire' if area > 0 else 'horaire'} | "
              f"perimetre={per/1000:,.1f} km | auto-intersections={len(hits)} {hits[:5]}")

    # Points d'intérêt (coordonnées de villes réelles, approximatives) pour le Lot 5
    pois = {
        "Carthage (colonnes)": (10.323, 36.853),
        "Beja (ble)": (9.18, 36.73),
        "Ain Draham (chenes-lieges)": (8.69, 36.78),
        "Cap Bon (orangers)": (10.60, 36.65),
        "Sahel (oliviers)": (10.58, 35.73),
        "Sfax (oliviers)": (10.60, 34.80),
        "Kairouan (dome)": (10.10, 35.68),
        "Tozeur (oasis)": (8.13, 33.92),
        "Djerba (ile)": (10.88, 33.80),
        "Douz (dunes)": (9.02, 33.46),
        "Tataouine (ksour)": (10.45, 32.93),
    }
    lonlat = {pid: [(r[1], r[2]) for r in rows] for pid, rows in parts.items()}
    for name, (lon, lat) in pois.items():
        where = [pid for pid, pts in lonlat.items() if point_in_poly(lon, lat, pts)]
        print(f"  {name:30s} -> {'DEDANS part ' + str(where) if where else 'DEHORS !'}")


if __name__ == "__main__":
    main()
