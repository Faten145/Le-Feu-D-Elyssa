using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Lot 5 : Fait émerger 11 lieux emblématiques tunisiens (miniatures low-poly
    /// de PropFactory) aux coordonnées géographiques réelles sur la carte.
    /// </summary>
    public sealed class DetailSpawner : MonoBehaviour
    {
        public readonly struct LandmarkDef
        {
            public readonly string Name;
            public readonly double Lon;
            public readonly double Lat;
            public readonly int Kind;

            public LandmarkDef(string name, double lon, double lat, int kind)
            {
                Name = name;
                Lon = lon;
                Lat = lat;
                Kind = kind;
            }
        }

        private static readonly LandmarkDef[] Landmarks =
        {
            new LandmarkDef("Carthage",   10.323, 36.853, 0),
            new LandmarkDef("Béja",        9.182, 36.726, 1),
            new LandmarkDef("Aïn Draham",  8.687, 36.779, 2),
            new LandmarkDef("Cap Bon",    10.850, 36.820, 3),
            new LandmarkDef("Sahel",      10.637, 35.825, 4),
            new LandmarkDef("Sfax",       10.760, 34.740, 5),
            new LandmarkDef("Kairouan",   10.096, 35.678, 6),
            new LandmarkDef("Tozeur",      8.133, 33.920, 7),
            new LandmarkDef("Djerba",     10.857, 33.808, 8),
            new LandmarkDef("Douz",        9.020, 33.466, 9),
            new LandmarkDef("Tataouine",  10.451, 32.930, 10),
        };

        private readonly List<Transform> spawned = new List<Transform>();
        private readonly List<Vector3> targetScales = new List<Vector3>();

        public static DetailSpawner Create(Transform parent, MapBuilder map, MaterialCache mats, System.Func<float, float, float> groundHeight)
        {
            var go = new GameObject("MapDetails");
            go.transform.SetParent(parent, false);
            var spawner = go.AddComponent<DetailSpawner>();
            if (map == null || mats == null) return spawner;

            for (int i = 0; i < Landmarks.Length; i++)
            {
                LandmarkDef def = Landmarks[i];
                Vector3 pos = map.LonLatToWorld(def.Lon, def.Lat, groundHeight, 0.07f);
                GameObject prop = BuildLandmarkProp(go.transform, def, mats, i);
                prop.name = "Lieu_" + def.Name;
                prop.transform.position = pos;
                prop.transform.rotation = Quaternion.Euler(0f, (i * 47) % 360, 0f);
                spawner.targetScales.Add(prop.transform.localScale);
                prop.transform.localScale = Vector3.zero;
                spawner.spawned.Add(prop.transform);
            }

            go.SetActive(false);
            return spawner;
        }

        private static GameObject BuildLandmarkProp(Transform parent, LandmarkDef def, MaterialCache mats, int seed)
        {
            var holder = new GameObject(def.Name);
            holder.transform.SetParent(parent, false);
            float s = 0.24f;
            switch (def.Kind)
            {
                case 0: // Carthage : colonne antique
                    PropFactory.Column(holder.transform, mats, seed, true);
                    s = 0.34f;
                    break;
                case 1: // Béja : figuier de Barbarie + amphore
                    PropFactory.PricklyPear(holder.transform, mats, seed);
                    s = 0.42f;
                    break;
                case 2: // Aïn Draham : bouquet végétal / palme verte
                    PropFactory.Jasmine(holder.transform, mats, seed);
                    s = 0.95f;
                    break;
                case 3: // Cap Bon : maison blanche porte bleue
                    PropFactory.WhiteHouse(holder.transform, mats, 0);
                    s = 0.20f;
                    break;
                case 4: // Sahel : barque côtière
                    PropFactory.SmallBoat(holder.transform, mats);
                    s = 0.22f;
                    break;
                case 5: // Sfax : amphores
                    PropFactory.Amphorae(holder.transform, mats);
                    s = 0.48f;
                    break;
                case 6: // Kairouan : coupole ocre stylisée
                    BuildKairouanMini(holder.transform, mats);
                    s = 0.35f;
                    break;
                case 7: // Tozeur : palmier
                    PropFactory.Palm(holder.transform, mats, 4.5f, new Vector3(0.25f, 0f, 0.1f), seed);
                    s = 0.22f;
                    break;
                case 8: // Djerba : maison blanche à dôme
                    PropFactory.WhiteHouse(holder.transform, mats, 1);
                    s = 0.18f;
                    break;
                case 9: // Douz : palmier du désert
                    PropFactory.Palm(holder.transform, mats, 4.0f, new Vector3(-0.2f, 0f, 0.2f), seed + 5);
                    s = 0.20f;
                    break;
                default: // Tataouine : ksar / greniers ocre
                    BuildKsarMini(holder.transform, mats);
                    s = 0.32f;
                    break;
            }
            holder.transform.localScale = Vector3.one * s;
            return holder;
        }

        private static void BuildKairouanMini(Transform parent, MaterialCache mats)
        {
            Material ochre = mats.Lit(new Color(0.84f, 0.65f, 0.40f), 0.15f);
            Material dome = mats.Lit(new Color(0.92f, 0.85f, 0.72f), 0.25f);
            Shapes.Prim("Cour", parent, PrimitiveType.Cube, ochre, new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(2.2f, 0.8f, 1.8f));
            Shapes.Prim("Minaret", parent, PrimitiveType.Cube, ochre, new Vector3(0f, 1.4f, -0.7f), Vector3.zero, new Vector3(0.65f, 2.0f, 0.65f));
            Shapes.Prim("Coupole", parent, PrimitiveType.Sphere, dome, new Vector3(0.45f, 0.95f, 0.35f), Vector3.zero, new Vector3(0.8f, 0.7f, 0.8f));
        }

        private static void BuildKsarMini(Transform parent, MaterialCache mats)
        {
            Material sand = mats.Lit(new Color(0.78f, 0.58f, 0.36f), 0.1f);
            Shapes.Prim("Ghorfa1", parent, PrimitiveType.Cube, sand, new Vector3(-0.55f, 0.55f, 0f), Vector3.zero, new Vector3(0.8f, 1.1f, 1.6f));
            Shapes.Prim("Ghorfa2", parent, PrimitiveType.Cube, sand, new Vector3(0.55f, 0.45f, 0.2f), Vector3.zero, new Vector3(0.8f, 0.9f, 1.4f));
        }

        public void SetEmergeProgress(float t)
        {
            gameObject.SetActive(true);
            for (int i = 0; i < spawned.Count; i++)
            {
                float delay = i / (float)Mathf.Max(1, spawned.Count) * 0.55f;
                float local = Mathf.Clamp01((t - delay) / 0.45f);
                float ease = local * local * (3f - 2f * local);
                spawned[i].localScale = targetScales[i] * ease;
            }
        }

        public void HideImmediate()
        {
            for (int i = 0; i < spawned.Count; i++)
                if (spawned[i] != null) spawned[i].localScale = Vector3.zero;
            gameObject.SetActive(false);
        }
    }
}
