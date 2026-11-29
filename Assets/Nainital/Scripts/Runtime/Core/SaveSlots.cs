using System;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Three save slots, GTA-style (owner, 29 Nov 2026: "jaise GTA me save slots poochta hain..vo rkhna"). The game keeps
    /// one live save as before (SaveGame, GameState, StoryFlags, Inventory, PlayerStats: their own PlayerPrefs keys); a slot
    /// is a copy of those keys under "nt_slot&lt;n&gt;_", with a card to show (place, progress, money, time played, when).
    /// Write copies the live save into a slot, Load copies a slot back and makes every store read it again.
    /// Settings (language, volumes, graphics) are not in a slot.
    /// </summary>
    public static class SaveSlots
    {
        public const int Count = 3;
        static readonly string[] Strings = { "nt_save", "nt_done", "nt_inv", "nt_outfit", "nt_story" };
        static readonly string[] Ints = { "nt_money" };
        static readonly string[] Floats = { "nt_stat_stamina", "nt_stat_muscle", "nt_stat_fat", "nt_stat_drive", "nt_stat_bike", "nt_stat_swim", "nt_stat_hunger" };

        [Serializable]
        public class Card
        {
            public string place, progress;
            public int money, done;
            public long savedAt;
            public float playSeconds;
        }

        static string P(int slot, string key) => $"nt_slot{slot}_{key}";

        public static bool Used(int slot) => PlayerPrefs.HasKey(P(slot, "card"));

        public static Card Info(int slot)
        {
            if (!Used(slot)) return null;
            try { return JsonUtility.FromJson<Card>(PlayerPrefs.GetString(P(slot, "card"), "")); } catch { return null; }
        }

        /// <summary>Saves now (the live save) and copies it into `slot`.</summary>
        public static void Write(int slot)
        {
            SaveGame.Save();
            foreach (var k in Strings) { if (PlayerPrefs.HasKey(k)) PlayerPrefs.SetString(P(slot, k), PlayerPrefs.GetString(k)); else PlayerPrefs.DeleteKey(P(slot, k)); }
            foreach (var k in Ints) { if (PlayerPrefs.HasKey(k)) PlayerPrefs.SetInt(P(slot, k), PlayerPrefs.GetInt(k)); else PlayerPrefs.DeleteKey(P(slot, k)); }
            foreach (var k in Floats) { if (PlayerPrefs.HasKey(k)) PlayerPrefs.SetFloat(P(slot, k), PlayerPrefs.GetFloat(k)); else PlayerPrefs.DeleteKey(P(slot, k)); }
            var d = SaveGame.Read();
            var card = new Card
            {
                place = d.place ?? "",
                progress = Progress(),
                money = GameState.Money,
                done = GameState.DoneCount,
                savedAt = DateTime.Now.Ticks,
                playSeconds = d.playSeconds,
            };
            PlayerPrefs.SetString(P(slot, "card"), JsonUtility.ToJson(card));
            PlayerPrefs.Save();
            Debug.Log($"[Nainital] saved into slot {slot + 1}: {card.place}, {card.progress}");
        }

        /// <summary>Copies `slot` over the live save and makes the stores read it again (then SaveGame.Apply places him).</summary>
        public static bool Load(int slot)
        {
            if (!Used(slot)) return false;
            foreach (var k in Strings) { if (PlayerPrefs.HasKey(P(slot, k))) PlayerPrefs.SetString(k, PlayerPrefs.GetString(P(slot, k))); else PlayerPrefs.DeleteKey(k); }
            foreach (var k in Ints) { if (PlayerPrefs.HasKey(P(slot, k))) PlayerPrefs.SetInt(k, PlayerPrefs.GetInt(P(slot, k))); else PlayerPrefs.DeleteKey(k); }
            foreach (var k in Floats) { if (PlayerPrefs.HasKey(P(slot, k))) PlayerPrefs.SetFloat(k, PlayerPrefs.GetFloat(P(slot, k))); else PlayerPrefs.DeleteKey(k); }
            PlayerPrefs.Save();
            GameState.Reload();
            StoryFlags.Reload();
            Inventory.Reload();
            PlayerStats.Reload();
            Debug.Log($"[Nainital] loaded slot {slot + 1}");
            return true;
        }

        /// <summary>"Chapter 1 - Wheels for Hire": the last story mission done.</summary>
        static string Progress()
        {
            var mm = MissionManager.Instance;
            string last = null;
            if (mm) foreach (var m in mm.missions) if (m.story && GameState.IsDone(m.id)) last = m.title;
            if (last == null) return Loc.L("Shuruaat", "The beginning");
            return Loc.T(last);
        }
    }
}
