using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 7 - A Different Feeling (bible section B; lines: Tools/story/scenes/c7.json):
    ///   7.1 First Sight - Snow View: Jassi, done with love, hires him a friend's binoculars for ten rupees; he turns them
    ///       himself and finds a girl standing by a tree. When he looks up she has gone.
    ///   7.2 Lost in Thought - at home at night: the phone picked up and put down, his parents' photo on the mantel, Uncle on the
    ///       balcony (the house's window panes are opaque, the bible's "window" is the balcony); he looks round and Uncle is gone.
    /// Inside the house every place is worked out from the bed (LandmarkBuilder.House: x along the road, z from the road to the
    /// valley, the bed at 4.2, 7.6), never by a search from above: that finds the roof.
    /// </summary>
    public static class Chapter7
    {
        const string File = "c7";
        static PlayerController P => PlayerController.Instance;
        static readonly Vector3 SnowView = new Vector3(649f, 1075f, 528f), HouseAt = new Vector3(1233f, 830f, -1260f);

        public static void Build(List<Mission> list)
        {
            list.Add(FirstSight());
            list.Add(LostInThought());
            StoryKit.Call("s6_7", File, new[] { "call_7_1" }, "Agla: Snow View - Jassi", "Next: Snow View - Jassi");
            StoryKit.Hours("s7_1", 9f, 17f, "Snow View");
            StoryKit.Host("s7_1", File, "jassi");
            StoryKit.Call("s7_1", File, new[] { "call_7_2" }, "Agla: ghar - raat ko", "Next: home - at night");
            StoryKit.Hours("s7_2", 19f, 2f, "Ghar");
        }

        static Vector3 Dir(Vector3 d) { d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }
        static float Yaw(Vector3 d) => Quaternion.LookRotation(Dir(d)).eulerAngles.y;

        // ================================================================== 7.1 First Sight
        static Vector3 eye, standAt, herAt;
        static GameObject stand;

        /// <summary>The binoculars on Snow View, and where she stands in their view.</summary>
        static void Stage()
        {
            if (stand) return;
            standAt = StoryKit.Spot(SnowView, 6f);
            herAt = Binoculars.SeenSpot(standAt + Vector3.up * 1.5f, Vector3.zero, 46f, 88f);
            eye = Binoculars.Stand(standAt, herAt - standAt);
            stand = StoryKit.Keep(new GameObject("Snow View binoculars"));
            Debug.Log($"[Nainital] chapter 7: binoculars at {standAt:F0}, she stands at {herAt:F0}, {StoryKit.Flat(herAt - standAt):F0} m off");
        }

        static Vector3 Behind => standAt - Dir(herAt - standAt) * 0.65f;

        static StoryNpc Jassi()
        {
            Stage();
            return StoryKit.Person(File, "jassi", StoryKit.Spot(standAt, 2.4f), P ? P.transform.position : SnowView);
        }

        static Mission FirstSight()
        {
            var m = StoryKit.New("s7_1", "First Sight", StoryKit.Spot(SnowView, 3f), "Snow View: Jassi ke dost ki doorbeen", "Uska naam? Pata nahi");
            m.onEnd += ok => Binoculars.Close();
            m.steps.Add(Chapter6.Card("Chapter Seven: A Different Feeling", File, "n7", () => Jassi()));
            m.steps.Add(StoryKit.Talk(File, "Snow View", Jassi, "a1", "a2", "a3", "a4", "a5", "a6", "a7").Check());
            m.steps.Add(StoryKit.Do("Doorbeen se dekho", LookDown, () => Behind).Check());
            return m;
        }

        static IEnumerator LookDown(CoStep st)
        {
            Jassi();
            yield return StoryKit.Press(Behind, "Doorbeen se dekho (das rupaye)", 2.4f);
            GameState.TrySpend(10);
            // three quarters towards him, by her tree
            Vector3 toHim = standAt - herAt;
            StoryKit.Person(File, "shreya", herAt, herAt + Quaternion.Euler(0f, 38f, 0f) * Dir(toHim) * 3f);
            yield return Binoculars.Blink(() =>
            {
                SaveGame.Place(P, StoryKit.Floor(Behind) + Vector3.up * 0.05f, Yaw(herAt - standAt));
                Binoculars.Glass(eye, () => herAt + Vector3.up * 1.2f, 27f, "Doorbeen ghumao");
            });
            yield return Binoculars.Found();
            yield return StoryKit.Chat(File, "v1", "v2", "v3", "v4", "v5");
            yield return Binoculars.Blink(() => { StoryNpc.Remove("shreya"); Binoculars.Close(); });
            yield return StoryKit.Chat(File, "v6", "v7");
        }

        // ================================================================== the house on the Zoo Road
        static HouseBed bed;
        static HouseBed Bed => bed ? bed : bed = Object.FindAnyObjectByType<HouseBed>();

        /// <summary>A point of the house in its own frame: x along the road, y over the floor, z from the road to the valley.</summary>
        static Vector3 At(float x, float y, float z)
        {
            var b = Bed;
            if (!b) return StoryKit.Spot(HouseAt, 6f);
            var t = b.transform;
            return t.position + t.right * (x - 4.2f) + Vector3.up * (y - 0.3f) + t.forward * (z - 7.6f);
        }

        static Vector3 Local(Vector3 w)
        {
            var b = Bed;
            if (!b) return Vector3.zero;
            Vector3 d = w - At(0f, 0f, 0f);
            return new Vector3(Vector3.Dot(d, b.transform.right), d.y, Vector3.Dot(d, b.transform.forward));
        }

        static Vector3 Along => Bed ? Bed.transform.right : Vector3.right;

        /// <summary>Outside his front door, facing it (6.2 ends there).</summary>
        internal static Vector3 HomeFront(out Vector3 face)
        {
            face = Bed ? Bed.transform.forward : Vector3.forward;
            return StoryKit.Floor(At(-3f, 0.2f, -1.1f));
        }

        // ================================================================== 7.2 Lost in Thought
        static GameObject phone;

        static Mission LostInThought()
        {
            var m = StoryKit.New("s7_2", "Lost in Thought", StoryKit.Floor(At(-1.2f, 0.2f, -0.9f)), "Ghar: neend nahi aa rahi", "Uncle phir gayab");
            m.steps.Add(StoryKit.Do("Ghar ke andar jaao", GoIn, () => At(-2.4f, 0f, 1.2f)));
            m.steps.Add(StoryKit.Do("Phone uthao", Phone, () => At(-2.6f, 0f, 4.3f)).Check());
            m.steps.Add(StoryKit.Do("Mummy-Papa ki photo dekho", Photo, () => At(-4.3f, 0f, 3.6f)).Check());
            m.steps.Add(StoryKit.Do("Balcony pe dekho kaun hai", Balcony, () => At(-2.6f, 0f, 9.8f)).Check());
            return m;
        }

        static IEnumerator GoIn(CoStep st)
        {
            while (true)
            {
                Vector3 l = P ? Local(P.transform.position) : Vector3.zero;
                if (P && P.CurrentMode == PlayerController.Mode.Normal && l.x > -5.9f && l.x < 1.5f && l.z > 0.3f && l.z < 8.9f && Mathf.Abs(l.y) < 1.4f) yield break;
                yield return null;
            }
        }

        /// <summary>Picked up, put down, picked up again: there is no one to call.</summary>
        static IEnumerator Phone(CoStep st)
        {
            Vector3 table = At(-2.6f, 0.25f, 4.15f);
            if (!phone) phone = StoryKit.Box(table, new Vector3(0.09f, 0.02f, 0.17f), Along, Pal.IronBlack);
            phone.SetActive(true);
            yield return StoryKit.Press(table, "Phone uthao", 2.7f);
            phone.SetActive(false);
            yield return StoryKit.Say(File, "p1");
            yield return StoryKit.Press(table, "Phone rakho", 2.7f);
            phone.SetActive(true);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) yield return null;
            yield return StoryKit.Press(table, "Phone phir uthao", 2.7f);
            phone.SetActive(false);
            yield return StoryKit.Say(File, "p2");
            if (phone) phone.SetActive(true);
        }

        /// <summary>The photo on the mantel: his face from where it stands; then a voice from the balcony.</summary>
        static IEnumerator Photo(CoStep st)
        {
            yield return StoryKit.Press(At(-4.5f, 0f, 3.6f), "Photo uthao", 1.8f);
            Uncle();
            Vector3 me = StoryKit.Floor(At(-3.85f, 0.2f, 3.6f));
            SaveGame.Place(P, me + Vector3.up * 0.05f, Yaw(-Along));
            yield return null;
            var f = new Chapter6.Film(File, "c7_2_photo").Fade(1f, 0f).Bars(true);
            f.At(At(-4.85f, 1.88f, 3.8f), me + Vector3.up * 1.52f, 46f).Fade(0f, 0.7f).Wait(0.4f).Say("p3").Wait(0.6f).Say("k1").Wait(0.4f);
            yield return f.Play();
        }

        static StoryNpc Uncle() => StoryKit.Person(File, "uncle", At(1.2f, 0f, 10.5f), At(-2f, 0f, 10.5f));

        static GameObject lamp;
        /// <summary>A warm lamp on the balcony: at night the two were black shapes.</summary>
        static void Lamp()
        {
            if (lamp) return;
            lamp = StoryKit.Keep(new GameObject("Balcony lamp"));
            lamp.transform.position = At(-0.4f, 2.25f, 10.4f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.55f); l.range = 7f; l.intensity = 3f; l.shadows = LightShadows.None;
        }

        static IEnumerator Balcony(CoStep st)
        {
            Lamp();
            var u = Uncle();
            while (true)
            {
                if (!u) u = Uncle();
                Vector3 l = P ? Local(P.transform.position) : Vector3.zero;
                if (P && P.CurrentMode == PlayerController.Mode.Normal && l.z > 9.2f && l.z < 11.8f && Mathf.Abs(l.y) < 1.4f) break;
                yield return null;
            }
            Vector3 me = StoryKit.Floor(At(-0.5f, 0.2f, 10.5f));
            SaveGame.Place(P, me + Vector3.up * 0.05f, Yaw(Along));
            u.transform.rotation = Quaternion.LookRotation(-Along);
            yield return null;
            // "look behind you": he does, and turning back there is no one
            yield return new Chapter6.Film(File, "c7_2_uncle").Open("uncle", 1.7f, "Ghar ki balcony").Talk(1.7f, 0f, "k2", "k3", "k4", "k5", "k6")
                .Face("player", -Along).Wait(0.25f).Play(() =>
                {
                    StoryNpc.Remove("uncle");
                    SaveGame.Place(P, me + Vector3.up * 0.05f, Yaw(-Along));
                    if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
                });
            yield return StoryKit.Say(File, "k7");
        }
    }
}
