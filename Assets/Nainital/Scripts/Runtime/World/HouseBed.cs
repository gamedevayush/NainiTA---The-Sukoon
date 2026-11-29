using System.Collections;
using UnityEngine;

namespace Nainital
{
    /// <summary>The bed: the save point. A save icon turns over it (owner, 29 Nov 2026: "andr save ka icon ghoomra hoga...
    /// jaise GTA me save slots poochta hain"); E asks for a slot (SaveSlotsUI), then he sleeps till 07:00, health and the
    /// stamina bar full, and the game is saved into that slot (SaveSlots) with the turning icon in the corner. Backing out
    /// of the slots still lets him sleep, saved as before (the live save only).</summary>
    public class HouseBed : Interactable
    {
        static bool sleeping;
        public override string Prompt => Loc.L("Save karo / so jao", "Save / sleep");
        public override bool CanInteract(PlayerController p) => !sleeping && !HouseUI.IsOpen && !ShopUI.IsOpen && !SaveSlotsUI.IsOpen;   // the almari open: its panel first
        public override void Interact(PlayerController p) { if (!sleeping) StartCoroutine(Sleep(p)); }

        /// <summary>How many times he has slept here this session (story steps watch it).</summary>
        public static int SleepCount;

        Transform icon;
        const float IconY = 1.35f;

        void Start()
        {
            // the turning save icon over the bed: a floppy disk (blue body, silver shutter, white label), softly lit
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.36f, 0.36f, 0.05f), Atlas.SolidUV(Pal.BoatBlue));
            mb.Box(new Vector3(0.03f, 0.11f, 0.028f), new Vector3(0.18f, 0.13f, 0.012f), Atlas.ExtraUV(Px.Chrome));
            mb.Box(new Vector3(0f, -0.06f, 0.028f), new Vector3(0.26f, 0.15f, 0.012f), Atlas.SolidUV(Pal.ShirtWhite));
            mb.Box(new Vector3(0f, -0.06f, -0.028f), new Vector3(0.26f, 0.15f, 0.012f), Atlas.SolidUV(Pal.ShirtWhite));
            var go = new GameObject("Save icon");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("save icon");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GameAssets.AtlasMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lg = new GameObject("Save icon light");
            lg.transform.SetParent(go.transform, false);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.range = 1.6f; l.intensity = 1.2f; l.color = new Color(0.55f, 0.75f, 1f); l.shadows = LightShadows.None;
            icon = go.transform;
        }

        void Update()
        {
            if (!icon) return;
            if (icon.gameObject.activeSelf == sleeping) icon.gameObject.SetActive(!sleeping);
            icon.position = transform.position + Vector3.up * (IconY + Mathf.Sin(Time.time * 2f) * 0.05f);
            icon.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
        }

        IEnumerator Sleep(PlayerController p)
        {
            sleeping = true;
            int slot = -1;
            yield return SaveSlotsUI.Choose(true, k => slot = k);
            GameInput.UiBlocking = true;
            var fade = Fade.Get();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.2f) { fade.color = new Color(0, 0, 0, t); yield return null; }
            fade.color = Color.black;
            var dn = DayNightCycle.Instance;
            if (dn) dn.timeOfDay = 7f;
            if (p && p.Health) p.Health.Revive(1f);
            PlayerStats.UseEnergy(-1f);
            SleepCount++;   // a story step waits for it (StoryMissions 0.2: sleep = save)
            // a moment for that step's mission to pass, so the slot holds it done
            yield return new WaitForSecondsRealtime(0.8f);
            if (slot >= 0) SaveSlots.Write(slot); else SaveGame.Save();
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 1.5f) { fade.color = new Color(0, 0, 0, t); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
            GameInput.UiBlocking = FrontEnd.MenuOpen;
            GameEvents.ShowToast(slot >= 0 ? Loc.L($"Subah ho gayi! Slot {slot + 1} mein save ho gaya", $"Morning! Saved into slot {slot + 1}")
                                           : Loc.L("Subah ho gayi - achhi neend! Game save ho gaya", "Morning - a good sleep! Game saved"), 3.5f);
            if (slot >= 0) StartCoroutine(SaveSlotsUI.Spinner());
            sleeping = false;
        }
    }
}
