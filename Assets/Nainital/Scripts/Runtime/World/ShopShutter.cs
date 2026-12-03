using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A rolling steel shutter over the front of a shop or restaurant you walk into (owner, 3 Dec 2026 night: "11 pm se
    /// 11:30 pm tk dukaain bnd sab"). It rolls down at the shop's own minute between 23:00 and 23:30 and up again at its own
    /// minute between 8:30 and 9:30 (TownClock), and it has a collider while it is down. It never comes down on the player:
    /// if he is inside at closing time it waits until he has walked out. MallShops.cs and LandmarkBuilder.Eateries.cs place
    /// it at the bottom middle of the opening, with its forward pointing out to the street. The ribbed panel is made here at
    /// start, in the shop's own grey, blue or green. The facade shops' shutters are drawn by their shaders instead
    /// (AtlasForwardPass.hlsl, ShopGlass.shader).
    /// </summary>
    public class ShopShutter : MonoBehaviour
    {
        public float width = 3f, height = 2.6f;
        /// <summary>How far the room runs in behind the front (the player in there keeps it up).</summary>
        public float depthInside = 6f;
        public Material material;
        /// <summary>Where the shop's hours are read (its room / restaurant: the same as its till and keeper).</summary>
        public Transform hoursFrom;
        Vector3 HoursAt => hoursFrom ? hoursFrom.position : transform.position;

        /// <summary>0 rolled up .. 1 down (for tests: PlayTest.ShutReport).</summary>
        public float Down => down;

        const float Housing = 0.18f;   // the roller's box along the top of the opening
        const float RollSeconds = 3.5f;
        float down;                    // 0 rolled up .. 1 down
        bool want;
        float checkT;
        Transform panel;
        BoxCollider wall;

        void Start()
        {
            Build();
            want = !TownClock.ShopOpen(HoursAt) && !PlayerInside();
            down = want ? 1f : 0f;
            Apply();
        }

        void Update()
        {
            checkT -= Time.deltaTime;
            if (checkT <= 0f)
            {
                checkT = 0.5f;
                want = !TownClock.ShopOpen(HoursAt) && !PlayerInside();
            }
            float target = want ? 1f : 0f;
            if (down == target) return;
            var p = PlayerController.Instance;
            bool near = p && (p.transform.position - transform.position).sqrMagnitude < 70f * 70f;
            down = near ? Mathf.MoveTowards(down, target, Time.deltaTime / RollSeconds) : target;   // seen: it rolls; far off: at once
            Apply();
        }

        bool PlayerInside()
        {
            var p = PlayerController.Instance;
            if (!p) return false;
            Vector3 l = transform.InverseTransformPoint(p.transform.position);
            return Mathf.Abs(l.x) < width * 0.5f + 0.4f && l.z < 0.7f && l.z > -depthInside - 0.5f && l.y > -1.5f && l.y < height + 1.5f;
        }

        void Apply()
        {
            if (!panel) return;
            bool show = down > 0.005f;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            panel.localScale = new Vector3(1f, Mathf.Max(down, 0.005f), 1f);
            if (wall) wall.enabled = down > 0.9f;
        }

        void Build()
        {
            float hw = width * 0.5f, ph = Mathf.Max(0.5f, height - Housing);
            // the shop's own colour: grey, a blue, a green (as the facade shutters, by where it stands)
            float s = TownClock.ShopSeed(transform.position);
            Color col = s < 0.45f ? new Color(0.62f, 0.63f, 0.64f) : s < 0.7f ? new Color(0.34f, 0.48f, 0.64f) : new Color(0.42f, 0.55f, 0.45f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", col);

            // the panel: corrugated slats from the housing down, its pivot at the top so scaling y rolls it up
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)   // a b c d round the face; its normal is cross(b - a, d - a)
            {
                Vector3 nn = Vector3.Cross(b - a, d - a).normalized;
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(nn); n.Add(nn); n.Add(nn); n.Add(nn);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            int slats = Mathf.Max(6, Mathf.RoundToInt(ph / 0.08f));
            float sp = ph / slats;
            for (int k = 0; k < slats; k++)
            {
                float y0 = -k * sp, y1 = y0 - sp * 0.5f, y2 = y0 - sp;
                const float bulge = 0.012f;
                Quad(new Vector3(-hw, y1, bulge), new Vector3(hw, y1, bulge), new Vector3(hw, y0, 0f), new Vector3(-hw, y0, 0f));   // upper half, leaning out
                Quad(new Vector3(-hw, y2, 0f), new Vector3(hw, y2, 0f), new Vector3(hw, y1, bulge), new Vector3(-hw, y1, bulge));   // lower half, leaning back
            }
            Quad(new Vector3(hw, -ph, -0.01f), new Vector3(-hw, -ph, -0.01f), new Vector3(-hw, 0f, -0.01f), new Vector3(hw, 0f, -0.01f));   // the inside face
            // the bottom bar with its handles
            float by = -ph;
            Quad(new Vector3(-hw, by, 0.035f), new Vector3(hw, by, 0.035f), new Vector3(hw, by + 0.06f, 0.035f), new Vector3(-hw, by + 0.06f, 0.035f));
            Quad(new Vector3(-hw, by + 0.06f, 0.035f), new Vector3(hw, by + 0.06f, 0.035f), new Vector3(hw, by + 0.06f, 0f), new Vector3(-hw, by + 0.06f, 0f));
            Quad(new Vector3(-hw, by, 0f), new Vector3(hw, by, 0f), new Vector3(hw, by, 0.035f), new Vector3(-hw, by, 0.035f));   // its underside
            var mesh = new Mesh { name = "Shop shutter" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();

            panel = new GameObject("Shutter panel").transform;
            panel.SetParent(transform, false);
            panel.localPosition = new Vector3(0f, ph, 0f);
            panel.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var pr = panel.gameObject.AddComponent<MeshRenderer>();
            pr.sharedMaterial = material;
            pr.SetPropertyBlock(block);
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // the housing the shutter rolls into, along the top of the opening
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Shutter housing";
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(transform, false);
            box.transform.localPosition = new Vector3(0f, height - Housing * 0.5f, -0.04f);
            box.transform.localScale = new Vector3(width + 0.04f, Housing, 0.16f);
            var hr = box.GetComponent<MeshRenderer>();
            hr.sharedMaterial = material;
            hr.SetPropertyBlock(block);
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            wall = gameObject.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, height * 0.5f, 0f);
            wall.size = new Vector3(width, height, 0.08f);
        }
    }
}
