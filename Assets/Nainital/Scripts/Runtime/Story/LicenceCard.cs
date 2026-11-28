using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// A driving licence held up to the screen (Chapter 1.2, Bunty's stall: "pehle DL dekhna! Naam, photo, aur expiry
    /// date"): the state's header, a photo taken of the customer's own face (a one-off render), the name, the number, the
    /// vehicle classes, the valid-till date, and today's date under the card so he can compare. Shown while he decides.
    /// </summary>
    public class LicenceCard : MonoBehaviour
    {
        public struct Data
        {
            public string name, number, classes, validTill, today;
            public GameObject person;
        }

        static LicenceCard inst;
        CanvasGroup group;
        RawImage photo;
        Text nameT, numT, classT, validT, todayT;
        RenderTexture rt;

        static LicenceCard Ensure()
        {
            if (inst) return inst;
            var go = new GameObject("Licence card");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<LicenceCard>();
            return inst;
        }

        void Awake()
        {
            var canvas = UiKit.Canvas("Licence canvas", 855, transform);
            var root = UiKit.Full("Licence", canvas.transform);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false;
            // the card: light, with a teal band like the state's cards
            var card = UiKit.Panel("Card", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(720f, 400f), new Color(0.93f, 0.95f, 0.93f, 0.98f));
            var band = UiKit.Img("Band", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(690f, 64f), new Color(0.07f, 0.42f, 0.45f, 1f), HudStyle.RoundedSmall);
            var head = UiKit.Txt("Head", band.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 60f), 30, TextAnchor.MiddleCenter, Color.white, true, false);
            head.text = Loc.L("DRIVING LICENCE  -  UTTARAKHAND", "DRIVING LICENCE  -  UTTARAKHAND");
            var frame = UiKit.Img("Photo frame", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -96f), new Vector2(196f, 246f), new Color(0.55f, 0.6f, 0.62f, 1f));
            var pgo = new GameObject("Photo", typeof(RectTransform));
            pgo.transform.SetParent(frame.transform, false);
            var prt = (RectTransform)pgo.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(186f, 236f);
            photo = pgo.AddComponent<RawImage>();
            Color ink = new Color(0.08f, 0.1f, 0.12f), dim = new Color(0.32f, 0.36f, 0.4f);
            Text Row(string label, float y, out Text value)
            {
                var l = UiKit.Txt(label, card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250f, y), new Vector2(440f, 26f), 22, TextAnchor.UpperLeft, dim, false, false);
                l.text = Loc.T(label);
                value = UiKit.Txt(label + " value", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250f, y - 26f), new Vector2(450f, 36f), 30, TextAnchor.UpperLeft, ink, true, false);
                return l;
            }
            Row("Naam", -96f, out nameT);
            Row("DL No.", -160f, out numT);
            Row("Gaadi (class)", -224f, out classT);
            Row("Valid till", -288f, out validT);
            todayT = UiKit.Txt("Today", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(720f, 40f), 28, TextAnchor.MiddleCenter, HudStyle.Marigold, true);
        }

        /// <summary>The card of `d` on screen (its photo taken now).</summary>
        public static void Show(Data d)
        {
            var c = Ensure();
            c.nameT.text = d.name; c.numT.text = d.number; c.classT.text = d.classes; c.validT.text = d.validTill;
            c.todayT.text = Loc.L("Aaj ki tareekh: ", "Today's date: ") + d.today;
            c.photo.texture = c.TakePhoto(d.person);
            c.group.alpha = 1f;
        }

        public static void Hide() { if (inst) inst.group.alpha = 0f; }

        /// <summary>The person's face from the front against a plain wall (a passport photo).</summary>
        Texture TakePhoto(GameObject person)
        {
            if (!person) return null;
            if (!rt) rt = new RenderTexture(186, 236, 16, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            Vector3 head = StoryLook.HeadOf(person.transform);
            Vector3 fwd = person.transform.forward; fwd.y = 0f; fwd.Normalize();
            var camGo = new GameObject("Licence photo camera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.78f, 0.84f, 0.9f);
            cam.fieldOfView = 22f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1.6f;   // only the face: nothing of the street behind
            cam.cullingMask = 1 << person.layer;
            cam.transform.position = head + fwd * 0.95f - Vector3.up * 0.04f;
            cam.transform.LookAt(head - Vector3.up * 0.06f);
            cam.targetTexture = rt;
            var lgo = new GameObject("Licence photo light");
            var lt = lgo.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 3f; lt.intensity = 2.2f;
            lgo.transform.position = cam.transform.position + Vector3.up * 0.4f;
            try { cam.Render(); }
            finally { Destroy(camGo); Destroy(lgo); }
            return rt;
        }
    }
}
