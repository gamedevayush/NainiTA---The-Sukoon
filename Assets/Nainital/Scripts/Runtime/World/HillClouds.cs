using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nainital
{
    /// <summary>
    /// Clouds sitting on the hills round the lake (owner, 1 Dec 2026, monsoon photos: a belt of cloud along a hillside at
    /// half its height, mist rising off the town, wisps over the trees - "pahaado pe partial clouds bhi hote hain..apne me
    /// poore pe aata hai"). One mesh of soft puffs (Resources/Shaders/HillCloud.shader), placed once at the start along the
    /// slopes 80-650 m above the lake, in clusters; how many show is the weather's (WeatherSystem.Hill -> _HillClouds): a
    /// few wisps on a clear morning, banks in cloud, most of them in fog and rain. The puffs of a cluster appear together
    /// (their thresholds follow the cluster's noise).
    /// Count by GameSettings.Quality: High 620, Medium 260, Low 110.
    /// </summary>
    public class HillClouds : MonoBehaviour
    {
        public static HillClouds Instance { get; private set; }
        public float lakeLevel = 746.4f;
        public Vector2 centre = new Vector2(374f, -508f);   // the lake's middle (x, z)
        public float radius = 2300f;
        Mesh mesh;
        Material mat;
        int builtFor = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var dn = Object.FindAnyObjectByType<DayNightCycle>();
            if (!dn) return;
            var hc = new GameObject("Hill clouds").AddComponent<HillClouds>();
            if (dn.valleyHeight > 1f) hc.lakeLevel = dn.valleyHeight;
        }

        void Awake() => Instance = this;

        void Update()
        {
            int q = GameSettings.Quality;
            if (q != builtFor) Build(q);
            if (mesh && mat)
                Graphics.RenderMesh(new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = mesh.bounds, layer = 0 },
                    mesh, 0, Matrix4x4.identity);
        }

        static float Ground(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 4000f, z), Vector3.down, out var hit, 6000f, ~((1 << 4) | (1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return float.NaN;
        }

        void Build(int q)
        {
            builtFor = q;
            if (!mat)
            {
                var sh = Resources.Load<Shader>("Shaders/HillCloud");
                if (!sh) { Debug.LogWarning("[Nainital] hill clouds: no shader"); enabled = false; return; }
                mat = new Material(sh) { name = "Hill clouds" };
            }
            int want = q == 2 ? 620 : q == 1 ? 260 : 110;
            var rnd = new System.Random(20261201);
            float R() => (float)rnd.NextDouble();
            var pos = new List<Vector3>(); var corner = new List<Vector2>(); var info = new List<Vector4>(); var idx = new List<int>();
            int placed = 0, tries = 0;
            while (placed < want && tries < want * 40)
            {
                tries++;
                float ang = R() * Mathf.PI * 2f, rr = Mathf.Sqrt(R()) * radius;
                float x = centre.x + Mathf.Cos(ang) * rr, z = centre.y + Mathf.Sin(ang) * rr;
                float g = Ground(x, z);
                if (float.IsNaN(g)) continue;
                float above = g - lakeLevel;
                if (above < 60f || above > 700f) continue;
                // on a slope (a hillside), not a flat top or the valley floor
                float gx = Ground(x + 25f, z), gz = Ground(x, z + 25f);
                if (float.IsNaN(gx) || float.IsNaN(gz)) continue;
                float slope = new Vector2(gx - g, gz - g).magnitude / 25f;
                if (slope < 0.18f) continue;
                // clusters: a band at some height on each hillside (the noise picks where), so a hill is part under cloud
                float cl = Mathf.PerlinNoise(x * 0.0021f + 31.7f, z * 0.0021f + 7.3f);
                float bandH = Mathf.Lerp(120f, 520f, Mathf.PerlinNoise(x * 0.0009f + 3f, z * 0.0009f + 11f));
                float inBand = Mathf.Clamp01(1f - Mathf.Abs(above - bandH) / 160f);
                if (R() > inBand * 0.85f + 0.08f) continue;
                if (cl < 0.33f && R() < 0.8f) continue;
                float w = Mathf.Lerp(70f, 190f, R()) * (q == 0 ? 1.3f : 1f), h = w * Mathf.Lerp(0.32f, 0.55f, R());
                Vector3 c = new Vector3(x, g + h * Mathf.Lerp(0.15f, 0.45f, R()), z);
                float th = Mathf.Clamp01(1f - cl * 1.35f + R() * 0.3f) * 0.92f;   // the cluster's puffs share a threshold
                int b = pos.Count;
                for (int k = 0; k < 4; k++)
                {
                    pos.Add(c);
                    corner.Add(new Vector2(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f));
                    info.Add(new Vector4(w, h, R(), th));
                }
                idx.Add(b); idx.Add(b + 2); idx.Add(b + 1);
                idx.Add(b); idx.Add(b + 3); idx.Add(b + 2);
                placed++;
            }
            if (!mesh) mesh = new Mesh { name = "Hill clouds", indexFormat = IndexFormat.UInt32 };
            mesh.Clear();
            mesh.SetVertices(pos);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, info);
            mesh.SetTriangles(idx, 0);
            var bnd = mesh.bounds; bnd.Expand(500f);
            mesh.bounds = bnd;
            Debug.Log($"[Nainital] hill clouds: {placed} puffs (quality {q}, {tries} tries)");
        }
    }
}
