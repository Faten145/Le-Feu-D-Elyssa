using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Géométrie 2D des polygones (contour de la Tunisie).</summary>
    public static class PolygonUtil
    {
        /// <summary>Aire signée (positive = sens antihoraire, repère x droite / y haut).</summary>
        public static double SignedArea(IReadOnlyList<Vector2d> pts)
        {
            double a = 0.0;
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2d p = pts[i];
                Vector2d q = pts[(i + 1) % n];
                a += p.x * q.y - q.x * p.y;
            }
            return a * 0.5;
        }

        public static double Perimeter(IReadOnlyList<Vector2d> pts)
        {
            double s = 0.0;
            int n = pts.Count;
            for (int i = 0; i < n; i++) s += Vector2d.Distance(pts[i], pts[(i + 1) % n]);
            return s;
        }

        private static int Orient(Vector2d a, Vector2d b, Vector2d c)
        {
            double v = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (System.Math.Abs(v) < 1e-9) return 0;
            return v > 0 ? 1 : -1;
        }

        private static bool OnSegment(Vector2d a, Vector2d b, Vector2d p)
        {
            return System.Math.Min(a.x, b.x) - 1e-9 <= p.x && p.x <= System.Math.Max(a.x, b.x) + 1e-9
                && System.Math.Min(a.y, b.y) - 1e-9 <= p.y && p.y <= System.Math.Max(a.y, b.y) + 1e-9;
        }

        public static bool SegmentsIntersect(Vector2d p1, Vector2d p2, Vector2d p3, Vector2d p4)
        {
            int o1 = Orient(p1, p2, p3), o2 = Orient(p1, p2, p4);
            int o3 = Orient(p3, p4, p1), o4 = Orient(p3, p4, p2);
            if (o1 != o2 && o3 != o4) return true;
            if (o1 == 0 && OnSegment(p1, p2, p3)) return true;
            if (o2 == 0 && OnSegment(p1, p2, p4)) return true;
            if (o3 == 0 && OnSegment(p3, p4, p1)) return true;
            if (o4 == 0 && OnSegment(p3, p4, p2)) return true;
            return false;
        }

        /// <summary>
        /// Polygone simple ? (aucune intersection entre segments non adjacents).
        /// O(n²) : ~50 000 tests pour 324 points, négligeable au chargement.
        /// </summary>
        public static bool IsSimple(IReadOnlyList<Vector2d> pts, out int firstI, out int firstJ)
        {
            firstI = -1;
            firstJ = -1;
            int n = pts.Count;
            if (n < 3) return false;
            for (int i = 0; i < n; i++)
            {
                Vector2d a1 = pts[i], a2 = pts[(i + 1) % n];
                for (int j = i + 1; j < n; j++)
                {
                    if (j == i + 1 || (i == 0 && j == n - 1)) continue; // segments adjacents
                    if (SegmentsIntersect(a1, a2, pts[j], pts[(j + 1) % n]))
                    {
                        firstI = i;
                        firstJ = j;
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Point dans le polygone (règle pair-impair).</summary>
        public static bool Contains(IReadOnlyList<Vector2d> pts, Vector2d p)
        {
            bool inside = false;
            int n = pts.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2d a = pts[i], b = pts[j];
                if ((a.y > p.y) != (b.y > p.y))
                {
                    double x = a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y);
                    if (p.x < x) inside = !inside;
                }
            }
            return inside;
        }

        public static bool Contains(IReadOnlyList<Vector2> pts, Vector2 p)
        {
            bool inside = false;
            int n = pts.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = pts[i], b = pts[j];
                if ((a.y > p.y) != (b.y > p.y))
                {
                    float x = a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y);
                    if (p.x < x) inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>
        /// Triangulation par découpage d'oreilles (Ear Clipping) pour un polygone 2D simple.
        /// Suppose un contour CCW (ou s'adapte automatiquement) et retourne les indices de triangles.
        /// </summary>
        public static int[] Triangulate(IReadOnlyList<Vector2> pts)
        {
            int n = pts != null ? pts.Count : 0;
            if (n < 3) return System.Array.Empty<int>();

            float signedArea = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = pts[i];
                Vector2 q = pts[(i + 1) % n];
                signedArea += p.x * q.y - q.x * p.y;
            }
            bool ccw = signedArea >= 0f;

            var indices = new List<int>(n);
            if (ccw)
            {
                for (int i = 0; i < n; i++) indices.Add(i);
            }
            else
            {
                for (int i = n - 1; i >= 0; i--) indices.Add(i);
            }

            var tris = new List<int>((n - 2) * 3);
            int guard = 0;
            int maxGuard = n * n * 2;
            int idx = 0;

            while (indices.Count > 3 && guard++ < maxGuard)
            {
                int count = indices.Count;
                int iPrev = (idx + count - 1) % count;
                int iCurr = idx % count;
                int iNext = (idx + 1) % count;

                Vector2 a = pts[indices[iPrev]];
                Vector2 b = pts[indices[iCurr]];
                Vector2 c = pts[indices[iNext]];

                if (Cross2D(a, b, c) > 1e-6f && !AnyPointInside(pts, indices, iPrev, iCurr, iNext, a, b, c))
                {
                    tris.Add(indices[iPrev]);
                    tris.Add(indices[iCurr]);
                    tris.Add(indices[iNext]);
                    indices.RemoveAt(iCurr);
                    idx = iCurr % indices.Count;
                }
                else
                {
                    idx = (idx + 1) % count;
                }
            }

            if (indices.Count == 3)
            {
                tris.Add(indices[0]);
                tris.Add(indices[1]);
                tris.Add(indices[2]);
            }

            return tris.ToArray();
        }

        private static float Cross2D(Vector2 a, Vector2 b, Vector2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        private static bool AnyPointInside(IReadOnlyList<Vector2> pts, List<int> indices, int ia, int ib, int ic, Vector2 a, Vector2 b, Vector2 c)
        {
            for (int k = 0; k < indices.Count; k++)
            {
                if (k == ia || k == ib || k == ic) continue;
                Vector2 p = pts[indices[k]];
                if (PointInTriangle(p, a, b, c)) return true;
            }
            return false;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = Cross2D(a, b, p);
            float c2 = Cross2D(b, c, p);
            float c3 = Cross2D(c, a, p);
            return c1 >= -1e-6f && c2 >= -1e-6f && c3 >= -1e-6f;
        }
    }

    /// <summary>Vecteur 2D double précision (coordonnées UTM en mètres).</summary>
    public struct Vector2d
    {
        public double x;
        public double y;

        public Vector2d(double x, double y)
        {
            this.x = x;
            this.y = y;
        }

        public static double Distance(Vector2d a, Vector2d b)
        {
            double dx = a.x - b.x, dy = a.y - b.y;
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        public override string ToString() => $"({x:0.0}, {y:0.0})";
    }
}
