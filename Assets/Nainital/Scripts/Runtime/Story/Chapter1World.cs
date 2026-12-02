using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 1's people and places in the town once the prologue is over (Chapter1): Sharma ji at Hotel Jheel Darshan's
    /// door, Bunty at Ghumakkad Rentals (a table, a canopy, his sign, three scooties) from 1.1 on, Babu ji at the ARTO
    /// counter (a desk, the sign, the token machine) from 1.2 on, the examiner at the bus stand while a test is next; the
    /// hotels' signboards. A "!" over whoever has the story's next mission, a "?" over someone with work for him: after 1.1
    /// a tourist waits at the New Bus Station, after 1.2 a customer at the stall (E starts the job; a new one comes a little
    /// after). Signs are solid 3D letters baked in the editor (Editor/Chapter1Signs -> Resources/StoryMeshes/c1_sign_*).
    /// </summary>
    public class Chapter1World : MonoBehaviour
    {
        static Chapter1World inst;
        /// <summary>The token machine's E (Chapter1.Token waits on it).</summary>
        public static Action TokenPressed;

        static readonly BikeRide[] scooties = new BikeRide[3];
        static readonly float[] scootyBackAt = new float[3];
        GameObject sets;
        float next, tourAt = 20f, rentAt = 20f;
        string jobTourist, jobCustomer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst) return;
            var go = new GameObject("Chapter 1 world");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<Chapter1World>();
        }

        public static BikeRide Scooty(int i) => i >= 0 && i < 3 ? scooties[i] : null;
        /// <summary>A customer rode off on scooty i: it comes back a while later.</summary>
        public static void TakeScooty(int i) { if (i < 0 || i > 2) return; scooties[i] = null; scootyBackAt[i] = Time.time + 60f; }
        /// <summary>A job ended: the next one comes a little later.</summary>
        public static void JobDone(bool tourist)
        {
            if (!inst) return;
            if (tourist) { inst.jobTourist = null; inst.tourAt = Time.time + 25f; }
            else { inst.jobCustomer = null; inst.rentAt = Time.time + 25f; }
        }

        static bool Done(string id) => GameState.IsDone(id);
        static bool Next(string id) { var n = StoryMissions.Next; return n != null && n.id == id; }
        /// <summary>Next AND in its hours (MissionHours): only then the person's "!" (owner, 2 Dec 2026: no jobs at midnight).</summary>
        static bool OpenNext(string id) => Next(id) && MissionHours.IsOpen(id);

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            var mm = MissionManager.Instance;
            var p = PlayerController.Instance;
            bool playing = !FrontEnd.Instance || FrontEnd.Instance.Current == FrontEnd.State.Playing;
            if (!mm || !p || !playing || !GameAssets.AtlasMaterial) return;
            if (!Done("s0_2")) { Clear(); return; }
            var act = mm.Active;
            bool free = act == null && !Cutscene.Playing && !StoryDirector.Current;
            string actId = act != null ? act.id : "";
            EnsureSets();

            // Sharma ji: always at his door
            var sh = Ensure("c1_sharma", "sharma", "m_hotel", false, false, Chapter1.SharmaSpot, Chapter1.Hotels[1].outDir);
            sh.Mark(free && (OpenNext("s1_1") || OpenNext("s2_1")) ? "!" : null);   // (2.1: his car, 29 Nov)
            sh.talkPrompt = "Sharma ji se baat karo";
            sh.talk = free && Done("s1_1") ? (Action)(() => sh.Bark("c1_sharma", "again")) : null;

            // Bunty and his stall (from 1.1 on)
            if (Done("s1_1"))
            {
                var b = Ensure("c1_bunty", "bunty", "m_rental", false, false, Chapter1.BuntySpot, Chapter1.StationOut);
                b.Mark(free && OpenNext("s1_2") ? "!" : null);
                b.talkPrompt = "Bunty se baat karo";
                b.talk = free && Done("s1_2") ? (Action)(() => b.Bark("c1_bunty", "again")) : null;
                EnsureScooties(actId);
            }
            // Babu ji at the counter (from 1.2 on)
            if (Done("s1_2"))
            {
                var bb = Ensure("c1_rto", "babu", "m_rto", false, true, Chapter1.BabuSpot, Chapter1.ArtoOut);
                if (actId != "s1_3") { bb.Mark(free && OpenNext("s1_3") ? "!" : null); bb.talk = null; }
            }
            // the examiner while a test is next (a running test places him itself)
            bool testNext = Next("s1_4") || Next("s1_5");
            if (actId != "s1_4" && actId != "s1_5")
            {
                if (testNext && Done("s1_3"))
                {
                    var ex = Ensure("c1_test", "examiner", "m_examiner", false, false, Chapter1.TestStart + new Vector3(-2.5f, 0f, 1.5f), new Vector3(-0.6f, 0f, 0.8f));
                    ex.Mark(free && MissionHours.IsOpen(Next("s1_4") ? "s1_4" : "s1_5") ? "!" : null);
                }
                else StoryNpc.Remove("examiner");
            }

            // the jobs
            if (Done("s1_1")) TouristJob(free, actId);
            if (Done("s1_2")) RentalJob(free, actId);
        }

        StoryNpc Ensure(string file, string id, string look, bool female, bool elder, Vector3 at, Vector3 face)
        {
            var n = StoryNpc.Get(id);
            if (n) return n;
            return Chapter1.Spawn(file, id, look, female, elder, at, face);
        }

        void TouristJob(bool free, string actId)
        {
            if (actId == "j_tourist") return;
            var n = jobTourist != null ? StoryNpc.Get(jobTourist) : null;
            if (!MissionHours.IsOpen("j_tourist"))
            {
                // outside the hours: no tourist waits (one waiting goes - no one gets off a bus at 2 AM)
                if (n) StoryNpc.Remove(jobTourist);
                jobTourist = null;
                return;
            }
            if (!n)
            {
                jobTourist = null;
                if (!free || Time.time < tourAt) return;
                var t = Chapter1.Tourists[UnityEngine.Random.Range(0, Chapter1.Tourists.Length)];
                if (StoryNpc.Get(t.id)) return;
                n = Chapter1.Spawn(t.file, t.id, t.look, t.female, t.elder, Chapter1.BusStop, new Vector3(0.74f, 0f, 0.67f));
                jobTourist = t.id;
            }
            var tt = Array.Find(Chapter1.Tourists, x => x.id == jobTourist);
            n.Mark(free ? "?" : null);
            n.talkPrompt = "Tourist se baat karo";
            n.talk = free && tt != null ? (Action)(() => MissionManager.Instance.Begin(Chapter1.TouristJob(tt))) : null;
        }

        void RentalJob(bool free, string actId)
        {
            if (actId == "j_rental" || actId == "s1_2") return;
            var n = jobCustomer != null ? StoryNpc.Get(jobCustomer) : null;
            if (!MissionHours.IsOpen("j_rental"))
            {
                // the stall is shut: no customer waits
                if (n) StoryNpc.Remove(jobCustomer);
                jobCustomer = null;
                return;
            }
            if (!n)
            {
                jobCustomer = null;
                if (!free || Time.time < rentAt) return;
                var c = Chapter1.Customers[UnityEngine.Random.Range(0, Chapter1.Customers.Length)];
                if (StoryNpc.Get(c.id)) return;
                // about Tallital, not at the stall (owner, 29 Nov 2026): he finds them and walks them over
                Vector3 at = Chapter1.CustomerPlace(c);
                n = Chapter1.Spawn(c.file, c.id, c.look, c.female, c.elder, at, Chapter1.StationFront - at);
                jobCustomer = c.id;
            }
            var cc = Array.Find(Chapter1.Customers, x => x.id == jobCustomer);
            n.Mark(free ? "?" : null);
            n.talkPrompt = "Customer se baat karo";
            n.talk = free && cc != null ? (Action)(() => MissionManager.Instance.Begin(Chapter1.RentalJob(cc))) : null;
        }

        void EnsureScooties(string actId)
        {
            var lib = VehicleLibrary.Instance;
            if (!lib) return;
            string[] models = { "scooty_family", "scooty_neoretro", "scooty_family" };
            for (int i = 0; i < 3; i++)
            {
                if (scooties[i] || Time.time < scootyBackAt[i]) continue;
                var e = lib.Bike(models[i]) ?? lib.PickBike(0.3f);
                if (e == null) continue;
                var go = BikeRide.Create(e, "Story: rental scooty " + i);
                var br = go.GetComponent<BikeRide>();
                br.Place(StoryWalker.Ground(Chapter1.ScootySpot(i) + Vector3.up * 1.5f), Chapter1.StationOut);
                br.Park();
                scooties[i] = br;
            }
        }

        void Clear()
        {
            StoryNpc.RemoveAll(id => id == "sharma" || id == "bunty" || id == "babu" || id == "examiner" || id == jobTourist || id == jobCustomer);
            jobTourist = jobCustomer = null;
            for (int i = 0; i < 3; i++) { if (scooties[i]) Destroy(scooties[i].gameObject); scooties[i] = null; }
            if (sets) Destroy(sets);
            sets = null;
        }

        // ------------------------------------------------------------------ the sets
        void EnsureSets()
        {
            if (sets) return;
            sets = new GameObject("Chapter 1 sets");
            DontDestroyOnLoad(sets);
            var root = sets.transform;
            // the hotels' boards over their doors
            foreach (var h in Chapter1.Hotels)
            {
                // Jheel Darshan: the Upper Mall's shop awnings hid the board at 2.95 m (play test, 29 Nov): above them
                bool jheel = h.id == "jheel";
                Vector3 at = h.front + h.Along * (jheel ? 1.6f : 0f) + h.outDir * (jheel ? 0.35f : 0.07f);
                Sign(root, "c1_sign_" + h.id, Ground(h.front + h.outDir * 0.8f, at) + Vector3.up * (jheel ? 4.05f : 2.95f), h.outDir);
            }
            // Ghumakkad Rentals: a table, a canopy on four poles, the sign on its front
            Vector3 o = Chapter1.StationOut, a = Chapter1.StationAlong;
            Vector3 table = Chapter1.StationFront + o * 1.95f + a * 6.4f;
            Quaternion rot = Quaternion.LookRotation(o);
            Box(root, Ground(table, table), new Vector3(1.7f, 0.82f, 0.62f), rot, Pal.WoodLight, true);
            Vector3 canopy = Chapter1.StationFront + o * 1.6f + a * 6.4f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    Vector3 pole = canopy + a * (1.25f * sx) + o * (0.85f * sz);
                    Box(root, Ground(pole, pole), new Vector3(0.06f, 2.4f, 0.06f), rot, Pal.IronBlack, false);
                }
            float cy = Ground(canopy, canopy).y + 2.4f;
            Box(root, new Vector3(canopy.x, cy, canopy.z), new Vector3(2.8f, 0.08f, 1.95f), rot, Pal.Awning, false);
            Sign(root, "c1_sign_rental", new Vector3(canopy.x, cy + 0.04f, canopy.z) + o * 0.98f, o);
            // the ARTO: a desk, the board on the wall, the token machine
            Vector3 ao = Chapter1.ArtoOut, aa = Chapter1.ArtoAlong;
            Quaternion arot = Quaternion.LookRotation(ao);
            Vector3 desk = Chapter1.ArtoFront + ao * 1.2f;
            Box(root, Ground(desk, desk), new Vector3(1.9f, 0.9f, 0.6f), arot, Pal.WoodDark, true);
            // the board on two poles just behind the desk: on the wall it sank into the restaurant's front boards (29 Nov)
            Vector3 board = Chapter1.ArtoFront + ao * 0.75f;
            foreach (var sx in new[] { -1f, 1f })
            {
                Vector3 pole = board + aa * (1.35f * sx) - ao * 0.05f;
                Box(root, Ground(pole, pole), new Vector3(0.06f, 2.9f, 0.06f), arot, Pal.IronBlack, false);
            }
            Sign(root, "c1_sign_arto", Ground(board, board) + Vector3.up * 2.1f, ao);
            Vector3 tk = Chapter1.TokenSpot;
            var machine = Box(root, Ground(tk, tk), new Vector3(0.4f, 1.15f, 0.32f), arot, Pal.StoneGrey, true);
            Box(machine.transform, machine.transform.position + Vector3.up * 1.15f, new Vector3(0.42f, 0.14f, 0.34f), arot, Pal.TempleRed, false);
            var btn = machine.AddComponent<StoryButton>();
            btn.prompt = "Token lo";
            btn.can = () => TokenPressed != null;
            btn.press = () => TokenPressed?.Invoke();
            btn.radius = 2.2f;
        }

        /// <summary>The ground under `p` (y), with x / z of `xz`.</summary>
        static Vector3 Ground(Vector3 p, Vector3 xz)
        {
            var g = StoryWalker.Ground(p + Vector3.up * 1.5f);
            return new Vector3(xz.x, g.y, xz.z);
        }

        static GameObject Box(Transform parent, Vector3 foot, Vector3 size, Quaternion rot, int pal, bool solid)
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, size.y * 0.5f, 0f), size, Atlas.SolidUV(pal));
            var go = new GameObject("Set piece");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(foot, rot);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("c1 set piece");
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            if (solid) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, size.y * 0.5f, 0f); bc.size = size; }
            return go;
        }

        static void Sign(Transform parent, string mesh, Vector3 bottom, Vector3 face)
        {
            var m = Resources.Load<Mesh>("StoryMeshes/" + mesh);
            if (!m) { Debug.LogWarning("[Nainital] chapter 1: no sign mesh " + mesh + " (call Chapter1Signs.Bake)"); return; }
            face.y = 0f;
            var go = new GameObject(mesh);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(bottom, Quaternion.LookRotation(face.normalized));
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
        }
    }
}
