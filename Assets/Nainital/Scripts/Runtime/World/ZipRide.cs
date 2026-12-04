using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nainital
{
    /// <summary>The Adventure Park's zip line, to ride (owner, 5 Dec 2026): E at the tower's foot, Rs 250: up on the deck, then
    /// down the cable in a harness seat to the lower post. Put on the built "Zip line (Snow View)" when the scene loads
    /// (the same points and sag as LandmarkBuilder.SnowViewPark.cs ZipLine), so it needs no Build World.</summary>
    public class ZipRide : Interactable
    {
        public static ZipRide Riding { get; private set; }
        const int Fee = 250;
        const float Sag = 1.4f, Hang = 1.25f, VMax = 8.5f;
        static readonly Vector2 A = new Vector2(700f, 598f), B = new Vector2(650f, 612f);   // SvZipA, SvZipB

        Vector3 top, low, foot;
        Transform harness, trolley, seat;
        PlayerController rider;
        float s, v, hold, length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded += (a, b) => Attach(); Attach(); }

        static void Attach()
        {
            var go = GameObject.Find("Zip line (Snow View)");
            if (go && !go.GetComponent<ZipRide>()) go.AddComponent<ZipRide>();
        }

        static float Ground(Vector2 p)
        {
            foreach (var t in Terrain.activeTerrains)
            {
                Vector3 o = t.transform.position, sz = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + sz.x && p.y >= o.z && p.y <= o.z + sz.z) return t.SampleHeight(new Vector3(p.x, 0f, p.y)) + o.y;
            }
            return 0f;
        }

        void Start()
        {
            radius = 3.2f;
            foot = new Vector3(A.x, Ground(A), A.y);
            var r = GetComponent<Renderer>();
            top = new Vector3(A.x, r ? r.bounds.max.y - 0.05f : foot.y + 10.6f, A.y);
            low = new Vector3(B.x, Ground(B) + 3.2f, B.y);
            length = Vector3.Distance(top, low);
            TreeRenderer.ClearLine(top, low, 6f);
            Vector2 red = Atlas.SolidUV(Pal.TempleRed), dark = Atlas.SolidUV(Pal.IronBlack), steel = Atlas.SolidUV(Pal.StoneGrey), light = Atlas.SolidUV(Pal.ShirtWhite);
            // a thick bright cable over the built one (2 cm and black: from behind it was lost against the hill and he
            // looked as if he flew on nothing - owner, 5 Dec 2026)
            var cable = new MeshBuilder();
            for (int k = 0; k < 40; k++) cable.Limb(At(k / 40f), At((k + 1) / 40f), 0.032f, 0.032f, 6, light, false);
            Part("Zip cable", null, cable);
            // the trolley: two wheels on top of the cable between side plates, turned with its slope
            var tr = new MeshBuilder();
            foreach (float z in new[] { -0.16f, 0.16f }) tr.Limb(new Vector3(-0.025f, 0.1f, z), new Vector3(0.025f, 0.1f, z), 0.075f, 0.075f, 14, dark, true);
            foreach (float x in new[] { -0.05f, 0.05f }) tr.Box(new Vector3(x, 0.02f, 0f), new Vector3(0.014f, 0.17f, 0.46f), red);
            tr.Limb(new Vector3(-0.06f, -0.08f, 0f), new Vector3(0.06f, -0.08f, 0f), 0.018f, 0.018f, 6, steel, true);
            trolley = Part("Zip trolley", null, tr);
            // what hangs from it, always plumb: the seat on four straps, the handle in front of his face
            var mb = new MeshBuilder();
            foreach (float x in new[] { -0.22f, 0.22f })
                foreach (float z in new[] { -0.17f, 0.17f }) mb.Limb(new Vector3(0f, -0.08f, 0f), new Vector3(x, -Hang, z), 0.014f, 0.014f, 4, dark, false);
            mb.Box(new Vector3(0f, -Hang, 0f), new Vector3(0.48f, 0.05f, 0.38f), red);
            foreach (float x in new[] { -0.24f, 0.24f }) mb.Limb(new Vector3(0f, -0.08f, 0f), new Vector3(x, -0.5f, 0.34f), 0.012f, 0.012f, 4, dark, false);
            mb.Limb(new Vector3(-0.27f, -0.5f, 0.34f), new Vector3(0.27f, -0.5f, 0.34f), 0.02f, 0.02f, 6, steel, true);
            harness = Part("Zip harness", null, mb);
            seat = new GameObject("Seat").transform;
            seat.SetParent(harness, false);
            seat.localPosition = new Vector3(0f, -Hang + 0.03f + RideModel.Root, 0f);
            Place(0.05f);
        }

        static Transform Part(string name, Transform parent, MeshBuilder mb)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            return go.transform;
        }

        Vector3 At(float t) => Vector3.Lerp(top, low, t) + Vector3.down * Sag * 4f * t * (1f - t);

        void Place(float t)
        {
            harness.position = trolley.position = At(t);
            trolley.rotation = Quaternion.LookRotation(At(t + 0.01f) - At(t - 0.01f));
            Vector3 d = low - top; d.y = 0f;
            harness.rotation = Quaternion.LookRotation(d.normalized) * Quaternion.Euler(rider ? Mathf.Sin(Time.time * 2.2f) * 4f : 0f, 0f, rider ? Mathf.Sin(Time.time * 1.7f) * 3f : 0f);
        }

        public override Vector3 Point => foot;
        public override string Prompt => rider ? Loc.L("Zip line pe ho", "On the zip line") : Loc.F("Zip line (Rs {0})", Fee);
        public override bool CanInteract(PlayerController p) => !rider;

        public override void Interact(PlayerController p)
        {
            if (rider) return;
            if (RideModel.Busy) { GameEvents.ShowToast(Loc.L("Pehle mission poora karo", "Finish the mission first"), 2.5f); return; }
            if (!GameState.TrySpend(Fee)) { GameEvents.ShowToast(Loc.F("Zip line ke liye Rs {0} chahiye", Fee), 2.5f); return; }
            rider = p; Riding = this;
            s = length * 0.05f; v = 0f; hold = 2.5f;
            Place(0.05f);
            p.EnterMount(seat, seat);
            RideModel.Hold(p, harness, new Vector3(0.17f, -0.57f, 0.27f), new Vector3(0.11f, -1.5f, 0.6f));
            // from the side and level: the cable over him in view all the way
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SetOverride(seat, 4.6f, 2f, 32f);
            GameEvents.ShowToast(Loc.L("Taiyaar... 3, 2, 1!", "Ready... 3, 2, 1!"), 2.2f);
        }

        void Update()
        {
            if (!rider) return;
            if (rider.CurrentMode != PlayerController.Mode.Mount) { rider = null; Riding = null; Place(0.05f); return; }
            if (hold > 0f) { hold -= Time.deltaTime; Place(s / length); return; }
            float left = length * 0.95f - s;
            v = left < 9f ? Mathf.Max(1.2f, Mathf.Min(v, left)) : Mathf.Min(VMax, v + 3.2f * Time.deltaTime);
            s += v * Time.deltaTime;
            Place(Mathf.Min(s / length, 0.95f));
            if (s < length * 0.95f) return;
            var r = rider;
            Vector3 o = harness.position + Vector3.Cross(Vector3.up, harness.forward) * 0.8f;
            rider = null; Riding = null;
            r.ExitMount(new Vector3(o.x, Ground(new Vector2(o.x, o.z)) + 0.15f, o.z));
            Place(0.05f);
            GameEvents.ShowToast(Loc.L("Zip line poori! Phir se?", "Down! Once more?"), 2.5f);
        }
    }
}
