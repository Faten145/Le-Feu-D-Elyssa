using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lit tunisie_contour.csv (TextAsset) TEL QUEL :
    /// colonnes part_id, point_index, lon, lat, x_m, y_m.
    /// Vérifie : en-tête, indices contigus, polygone simple, sens antihoraire.
    /// Affiche le nombre de points par partie dans la console (et l'overlay debug).
    /// </summary>
    public static class ContourLoader
    {
        public const string DefaultResourcePath = "Data/tunisie_contour";

        private static ContourData cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => cached = null;

        public static ContourData Load(TextAsset csvOverride = null)
        {
            if (csvOverride == null && cached != null) return cached;
            TextAsset csv = csvOverride != null ? csvOverride : Resources.Load<TextAsset>(DefaultResourcePath);
            var data = new ContourData();
            if (csv == null)
            {
                Debug.LogError($"[Intro] CSV du contour introuvable : Resources/{DefaultResourcePath}.csv");
                return data;
            }
            Parse(csv.text, data);
            if (csvOverride == null) cached = data;
            return data;
        }

        public static void Parse(string text, ContourData data)
        {
            if (data == null) return;
            data.Parts.Clear();
            data.IsValid = false;
            if (string.IsNullOrEmpty(text))
            {
                Debug.LogError("[Intro] CSV du contour vide.");
                return;
            }

            string[] lines = text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2)
            {
                Debug.LogError("[Intro] CSV du contour : pas de données.");
                return;
            }

            // en-tête -> index des colonnes (tolère un ordre différent)
            string[] header = lines[0].Trim().TrimStart('﻿').Split(',');
            int cPart = Array.IndexOf(header, "part_id");
            int cIdx = Array.IndexOf(header, "point_index");
            int cLon = Array.IndexOf(header, "lon");
            int cLat = Array.IndexOf(header, "lat");
            int cX = Array.IndexOf(header, "x_m");
            int cY = Array.IndexOf(header, "y_m");
            if (cPart < 0 || cIdx < 0 || cLon < 0 || cLat < 0 || cX < 0 || cY < 0)
            {
                Debug.LogError("[Intro] CSV du contour : en-tête inattendu (attendu : part_id,point_index,lon,lat,x_m,y_m).");
                return;
            }
            int maxCol = Mathf.Max(cPart, cIdx, cLon, cLat, cX, cY);

            var rows = new Dictionary<int, List<(int idx, Vector2d ll, Vector2d utm)>>();
            CultureInfo inv = CultureInfo.InvariantCulture;
            int bad = 0;
            for (int li = 1; li < lines.Length; li++)
            {
                string line = lines[li].Trim();
                if (line.Length == 0) continue;
                string[] f = line.Split(',');
                if (f.Length <= maxCol
                    || !int.TryParse(f[cPart], NumberStyles.Integer, inv, out int part)
                    || !int.TryParse(f[cIdx], NumberStyles.Integer, inv, out int idx)
                    || !double.TryParse(f[cLon], NumberStyles.Float, inv, out double lon)
                    || !double.TryParse(f[cLat], NumberStyles.Float, inv, out double lat)
                    || !double.TryParse(f[cX], NumberStyles.Float, inv, out double x)
                    || !double.TryParse(f[cY], NumberStyles.Float, inv, out double y))
                {
                    bad++;
                    continue;
                }
                if (!rows.TryGetValue(part, out var list)) rows[part] = list = new List<(int, Vector2d, Vector2d)>();
                list.Add((idx, new Vector2d(lon, lat), new Vector2d(x, y)));
            }
            if (bad > 0) Debug.LogWarning($"[Intro] CSV du contour : {bad} ligne(s) illisible(s) ignorée(s).");

            var ids = new List<int>(rows.Keys);
            ids.Sort();
            data.MinX = data.MinY = double.MaxValue;
            data.MaxX = data.MaxY = double.MinValue;
            bool allOk = ids.Count > 0;

            foreach (int id in ids)
            {
                List<(int idx, Vector2d ll, Vector2d utm)> list = rows[id];
                list.Sort((a, b) => a.idx.CompareTo(b.idx));
                var part = new ContourPart { Id = id };
                bool contiguous = true;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].idx != i) contiguous = false;
                    part.LonLat.Add(list[i].ll);
                    part.Utm.Add(list[i].utm);
                    data.MinX = Math.Min(data.MinX, list[i].utm.x);
                    data.MinY = Math.Min(data.MinY, list[i].utm.y);
                    data.MaxX = Math.Max(data.MaxX, list[i].utm.x);
                    data.MaxY = Math.Max(data.MaxY, list[i].utm.y);
                }
                // le CSV ne répète pas le premier point ; on retire un doublon éventuel
                if (part.Utm.Count > 2 && Vector2d.Distance(part.Utm[0], part.Utm[part.Utm.Count - 1]) < 1e-3)
                {
                    part.Utm.RemoveAt(part.Utm.Count - 1);
                    part.LonLat.RemoveAt(part.LonLat.Count - 1);
                }

                double area = PolygonUtil.SignedArea(part.Utm);
                part.IsCounterClockwise = area > 0;
                part.AreaKm2 = Math.Abs(area) / 1e6;
                part.PerimeterKm = PolygonUtil.Perimeter(part.Utm) / 1000.0;
                part.IsSimple = PolygonUtil.IsSimple(part.Utm, out int si, out int sj);

                string msg = $"[Intro] Contour partie {id} ({(id == 0 ? "continent" : "île")}) : {part.Utm.Count} points, " +
                             $"{part.AreaKm2:N0} km², périmètre {part.PerimeterKm:N0} km, " +
                             $"{(part.IsCounterClockwise ? "antihoraire" : "HORAIRE")}, " +
                             $"{(part.IsSimple ? "polygone simple ✓" : $"AUTO-INTERSECTION segments {si} et {sj} ✗")}" +
                             (contiguous ? "" : ", indices NON contigus");
                if (part.IsSimple && contiguous) Debug.Log(msg);
                else Debug.LogError(msg);

                if (!part.IsSimple || part.Utm.Count < 3) allOk = false;
                data.Parts.Add(part);
            }

            data.Scale = Math.Max(data.MaxX - data.MinX, data.MaxY - data.MinY);
            foreach (ContourPart p in data.Parts)
            {
                p.Normalized = new Vector2[p.Utm.Count];
                for (int i = 0; i < p.Utm.Count; i++) p.Normalized[i] = data.Normalize(p.Utm[i]);
            }
            data.IsValid = allOk;
            data.Summary = ContourData.BuildSummary(data);
        }
    }
}
