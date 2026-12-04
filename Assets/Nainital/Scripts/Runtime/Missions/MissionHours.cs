using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// When each mission can be begun (owner, 2 Dec 2026: "missions ko time bound kro..aadhi raat me bhi mission allow
    /// hore hain"). A mission not listed is always open (the prologue's run of scenes). Only BEGINNING is bound: one
    /// already running, and the retry after a fail, carry on past closing time. Outside its hours the giver's marker and
    /// its radar M turn grey, the person's "!" goes, the repeat jobs' people go home, and near the marker a toast says
    /// when it opens (at night: sleep in the house's bed, which wakes him at 7:00 - HouseBed).
    /// Hours are game hours (DayNightCycle.timeOfDay; a day is 24 real minutes).
    /// </summary>
    public static class MissionHours
    {
        struct Window { public float from, to; public string who; }

        static readonly Dictionary<string, Window> Table = new Dictionary<string, Window>
        {
            ["s1_1"] = new Window { from = 8f, to = 20f, who = "Sharma ji ka kaam" },
            ["j_tourist"] = new Window { from = 7f, to = 21f, who = "Bus stand pe tourist" },
            ["s1_2"] = new Window { from = 9f, to = 19f, who = "Bunty ki dukaan" },
            ["j_rental"] = new Window { from = 9f, to = 19f, who = "Bunty ki dukaan" },
            ["s1_3"] = new Window { from = 10f, to = 17f, who = "ARTO daftar" },
            ["s1_4"] = new Window { from = 10f, to = 16f, who = "Driving test" },
            ["s1_5"] = new Window { from = 10f, to = 16f, who = "Driving test" },
            ["s2_1"] = new Window { from = 7f, to = 16f, who = "Sharma ji ki tour" },
            ["s2_2"] = new Window { from = 10f, to = 19f, who = "Adventure Park" },
        };

        static readonly HashSet<string> waitable = new HashSet<string>();

        /// <summary>A later chapter's hours (StoryKit.Hours): E at its closed marker passes the time till it opens (4 Dec 2026:
        /// a night mission would cost up to twelve real minutes of waiting).</summary>
        public static void Add(string id, float from, float to, string who)
        {
            Table[id] = new Window { from = from, to = to, who = who };
            waitable.Add(id);
        }

        public static bool CanWait(string id) => !string.IsNullOrEmpty(id) && waitable.Contains(id);

        static float Now =>DayNightCycle.Instance ? DayNightCycle.Instance.timeOfDay : 12f;

        public static bool IsOpen(string id)
        {
            if (string.IsNullOrEmpty(id) || !Table.TryGetValue(id, out var w)) return true;
            float h = Now;
            return w.from <= w.to ? h >= w.from && h < w.to : h >= w.from || h < w.to;
        }

        /// <summary>The mission's window (StoryJump: a start inside its hours); false if it has none.</summary>
        public static bool TryWindow(string id, out float from, out float to)
        {
            from = to = 0f;
            if (string.IsNullOrEmpty(id) || !Table.TryGetValue(id, out var w)) return false;
            from = w.from; to = w.to; return true;
        }

        public static bool IsOpen(Mission m) => m == null || IsOpen(m.id);

        /// <summary>"8 AM", "12:40 AM" (digits read the same in every language).</summary>
        public static string Clock(float h)
        {
            h = Mathf.Repeat(h, 24f);
            int hh = Mathf.FloorToInt(h), mm = Mathf.FloorToInt((h - hh) * 60f);
            int h12 = hh % 12 == 0 ? 12 : hh % 12;
            return (mm == 0 ? h12.ToString() : $"{h12}:{mm:00}") + (hh < 12 ? " AM" : " PM");
        }

        /// <summary>The hours as a short text ("8 AM - 8 PM"), or "" for a mission that is always open.</summary>
        public static string Hours(Mission m) => m != null && Table.TryGetValue(m.id, out var w) ? Clock(w.from) + " - " + Clock(w.to) : "";

        /// <summary>Why it cannot begin now (null: open).</summary>
        public static string ClosedNote(Mission m)
        {
            if (m == null || !Table.TryGetValue(m.id, out var w) || IsOpen(m.id)) return null;
            float h = Now;
            float wait = Mathf.Repeat(w.from - h, 24f);
            string who = Loc.T(w.who);
            // early morning, opening soon: wait a little; else (evening, night) the bed takes him to 7:00
            if (wait <= 3f) return Loc.F("{0} {1} baje khulega - abhi {2} hai. Thoda ruko.", who, Clock(w.from), Clock(h));
            return Loc.F("{0}: {1} se {2} tak. Abhi {3} hai - ghar jaake so jao (subah 7 baje uthoge).", who, Clock(w.from), Clock(w.to), Clock(h));
        }
    }
}
