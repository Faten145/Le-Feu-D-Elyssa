using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Une partie du contour (0 = continent, 1+ = îles).</summary>
    public sealed class ContourPart
    {
        public int Id;
        public readonly List<Vector2d> LonLat = new List<Vector2d>();
        /// <summary>Coordonnées UTM 32N (mètres), telles que dans le CSV.</summary>
        public readonly List<Vector2d> Utm = new List<Vector2d>();
        /// <summary>Coordonnées normalisées 0..1 (même échelle en x et y, cadre commun à toutes les parties).</summary>
        public Vector2[] Normalized;
        public bool IsSimple;
        public bool IsCounterClockwise;
        public double AreaKm2;
        public double PerimeterKm;
    }

    /// <summary>
    /// Contour de la Tunisie chargé depuis Resources/Data/tunisie_contour.csv.
    /// Aucune coordonnée n'est inventée : tout vient du fichier.
    /// </summary>
    public sealed class ContourData
    {
        public readonly List<ContourPart> Parts = new List<ContourPart>();
        public double MinX, MinY, MaxX, MaxY;   // UTM
        public double Scale;                     // mètres pour 1 unité normalisée
        public bool IsValid;
        public string Summary = "Contour : non chargé";

        public ContourPart Mainland => Parts.Count > 0 ? Parts[0] : null;

        /// <summary>UTM -> normalisé (0..1 sur la plus grande dimension, aspect conservé).</summary>
        public Vector2 Normalize(Vector2d utm)
        {
            if (Scale <= 0.0) return Vector2.zero;
            return new Vector2((float)((utm.x - MinX) / Scale), (float)((utm.y - MinY) / Scale));
        }

        /// <summary>Taille normalisée du cadre (une dimension vaut 1).</summary>
        public Vector2 NormalizedSize => Scale > 0.0
            ? new Vector2((float)((MaxX - MinX) / Scale), (float)((MaxY - MinY) / Scale))
            : Vector2.one;

        /// <summary>
        /// Lon/lat -> UTM par interpolation (pondération inverse à la distance sur
        /// les 3 points du contour les plus proches). Précision de quelques km,
        /// suffisante pour placer les détails de la phase E sans librairie de projection.
        /// </summary>
        public Vector2d LonLatToUtmApprox(double lon, double lat)
        {
            var best = new (double d, Vector2d ll, Vector2d utm)[3];
            for (int k = 0; k < 3; k++) best[k].d = double.MaxValue;
            foreach (ContourPart p in Parts)
            {
                for (int i = 0; i < p.LonLat.Count; i++)
                {
                    double dx = (p.LonLat[i].x - lon) * System.Math.Cos(lat * System.Math.PI / 180.0);
                    double dy = p.LonLat[i].y - lat;
                    double d = dx * dx + dy * dy;
                    for (int k = 0; k < 3; k++)
                    {
                        if (d < best[k].d)
                        {
                            for (int m = 2; m > k; m--) best[m] = best[m - 1];
                            best[k] = (d, p.LonLat[i], p.Utm[i]);
                            break;
                        }
                    }
                }
            }
            // translation locale moyenne (UTM ~ affine à petite échelle)
            const double mPerDegLat = 110940.0;
            double mPerDegLon = 111320.0 * System.Math.Cos(lat * System.Math.PI / 180.0);
            double wx = 0, wy = 0, ws = 0;
            for (int k = 0; k < 3; k++)
            {
                if (best[k].d == double.MaxValue) continue;
                double w = 1.0 / (best[k].d + 1e-9);
                wx += w * (best[k].utm.x + (lon - best[k].ll.x) * mPerDegLon);
                wy += w * (best[k].utm.y + (lat - best[k].ll.y) * mPerDegLat);
                ws += w;
            }
            return ws > 0 ? new Vector2d(wx / ws, wy / ws) : new Vector2d(0, 0);
        }

        public static string BuildSummary(ContourData data)
        {
            var sb = new StringBuilder("Contour : ");
            foreach (ContourPart p in data.Parts)
            {
                sb.Append(p.Id == 0 ? "continent " : $"île {p.Id} ");
                sb.Append(p.Utm.Count.ToString(CultureInfo.InvariantCulture)).Append(" pts");
                sb.Append(p.IsSimple ? " ✓  " : " ✗ (auto-intersection)  ");
            }
            return sb.ToString().TrimEnd();
        }
    }
}
