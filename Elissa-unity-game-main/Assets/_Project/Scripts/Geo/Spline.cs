using System.Collections.Generic;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Spline Catmull-Rom centripète (alpha = 0.5) avec paramétrisation par abscisse curviligne.
    /// Évite les boucles et dépassements sur les segments irréguliers du contour tunisien.
    /// </summary>
    public sealed class Spline
    {
        private readonly List<Vector3> samples = new List<Vector3>();
        private readonly List<float> cumDist = new List<float>();

        public float TotalLength { get; private set; }
        public IReadOnlyList<Vector3> Samples => samples;
        public bool IsClosed { get; private set; }

        public Spline(IReadOnlyList<Vector3> controlPoints, bool closed = true, int subdivisionsPerSegment = 4)
        {
            IsClosed = closed;
            int n = controlPoints != null ? controlPoints.Count : 0;
            if (n < 2)
            {
                if (n == 1)
                {
                    samples.Add(controlPoints[0]);
                    cumDist.Add(0f);
                }
                return;
            }

            subdivisionsPerSegment = Mathf.Max(1, subdivisionsPerSegment);
            int segCount = closed ? n : n - 1;

            for (int i = 0; i < segCount; i++)
            {
                Vector3 p0 = GetControl(controlPoints, i - 1, closed);
                Vector3 p1 = GetControl(controlPoints, i, closed);
                Vector3 p2 = GetControl(controlPoints, i + 1, closed);
                Vector3 p3 = GetControl(controlPoints, i + 2, closed);

                for (int s = 0; s < subdivisionsPerSegment; s++)
                {
                    float t = s / (float)subdivisionsPerSegment;
                    AddSample(EvalCatmullCentripetal(p0, p1, p2, p3, t));
                }
            }

            AddSample(closed ? controlPoints[0] : controlPoints[n - 1]);
        }

        private void AddSample(Vector3 p)
        {
            if (samples.Count == 0)
            {
                samples.Add(p);
                cumDist.Add(0f);
                return;
            }
            float d = Vector3.Distance(samples[samples.Count - 1], p);
            TotalLength += d;
            samples.Add(p);
            cumDist.Add(TotalLength);
        }

        private static Vector3 GetControl(IReadOnlyList<Vector3> pts, int idx, bool closed)
        {
            int n = pts.Count;
            if (closed) return pts[((idx % n) + n) % n];
            if (idx < 0) return pts[0] + (pts[0] - pts[1]);
            if (idx >= n) return pts[n - 1] + (pts[n - 1] - pts[n - 2]);
            return pts[idx];
        }

        private static Vector3 EvalCatmullCentripetal(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float t0 = 0f;
            float t1 = t0 + Mathf.Pow(Mathf.Max(Vector3.SqrMagnitude(p1 - p0), 1e-6f), 0.25f);
            float t2 = t1 + Mathf.Pow(Mathf.Max(Vector3.SqrMagnitude(p2 - p1), 1e-6f), 0.25f);
            float t3 = t2 + Mathf.Pow(Mathf.Max(Vector3.SqrMagnitude(p3 - p2), 1e-6f), 0.25f);

            float t = Mathf.Lerp(t1, t2, u);
            Vector3 A1 = LerpSafe(p0, p1, t0, t1, t);
            Vector3 A2 = LerpSafe(p1, p2, t1, t2, t);
            Vector3 A3 = LerpSafe(p2, p3, t2, t3, t);
            Vector3 B1 = LerpSafe(A1, A2, t0, t2, t);
            Vector3 B2 = LerpSafe(A2, A3, t1, t3, t);
            return LerpSafe(B1, B2, t1, t2, t);
        }

        private static Vector3 LerpSafe(Vector3 a, Vector3 b, float ta, float tb, float t)
        {
            float denom = tb - ta;
            if (Mathf.Abs(denom) < 1e-6f) return a;
            return Vector3.LerpUnclamped(a, b, (t - ta) / denom);
        }

        public Vector3 SampleAtNormalized(float t, out Vector3 tangent)
        {
            if (samples.Count == 0)
            {
                tangent = Vector3.forward;
                return Vector3.zero;
            }
            if (samples.Count == 1 || TotalLength <= 1e-5f)
            {
                tangent = Vector3.forward;
                return samples[0];
            }
            return SampleAtDistance(Mathf.Clamp01(t) * TotalLength, out tangent);
        }

        public Vector3 SampleAtDistance(float dist, out Vector3 tangent)
        {
            if (samples.Count < 2)
            {
                tangent = Vector3.forward;
                return samples.Count == 1 ? samples[0] : Vector3.zero;
            }

            dist = Mathf.Clamp(dist, 0f, TotalLength);
            int lo = 0, hi = cumDist.Count - 1;
            while (lo + 1 < hi)
            {
                int mid = (lo + hi) >> 1;
                if (cumDist[mid] <= dist) lo = mid;
                else hi = mid;
            }

            float segLen = Mathf.Max(1e-5f, cumDist[hi] - cumDist[lo]);
            float k = (dist - cumDist[lo]) / segLen;
            Vector3 p = Vector3.Lerp(samples[lo], samples[hi], k);
            Vector3 dir = samples[hi] - samples[lo];
            tangent = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
            return p;
        }
    }
}
