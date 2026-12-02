using System.Collections.Generic;

namespace Nainital
{
    /// <summary>
    /// Texts that name a key (a toast, a mission step, a banner) have a phone version that names the on-screen button
    /// instead (owner, 2 Dec 2026: "phone pe kehra ki bike pe bethne ke liye E dabao..pr whan E kaise dbaaye..aise hi
    /// poore game me keys combination check kro"). The HUD swaps the Hinglish key for its phone key before Loc.T, so the
    /// English and Hindi come from the language table (Tools/loc/strings_touch.tsv) like any other text.
    /// A new text that names a key: add its phone version here and to strings_touch.tsv.
    /// </summary>
    public static class TouchWords
    {
        static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            ["WASD se chalao, Shift se sarpat daudao, E se utro"] = "Joystick se chalao, poora dhakelo to sarpat daudo, Utro button se utro",
            ["W/Joystick se chalao, A/D se mudo. Jetty pe E dabake utro."] = "Joystick se chalao aur mudo. Jetty pe Utro button se utro.",
            ["Ye mission sirf raat mein milega. (N dabake raat karo)"] = "Ye mission sirf raat mein milega. (More > Din / Raat se raat karo)",
            ["(E dabao)"] = "(Use button dabao)",
            ["Sawari: E - utro (chalti bus se kooda to chot lagegi)"] = "Sawari: Utro button se utro (chalti bus se kooda to chot lagegi)",
            ["Utarna ho to E - Seva mein Uttarakhand Parivahan Nigam, Nainital"] = "Utarna ho to Utro button - Seva mein Uttarakhand Parivahan Nigam, Nainital",
            ["Bus Sawari: BD Pandey Hospital → Eco Cave Park → Lovers Point → Khurpatal. V: camera, E: utro"] = "Bus Sawari: BD Pandey Hospital → Eco Cave Park → Lovers Point → Khurpatal. Camera button: view, Utro: utro",
            ["Khurpatal aa gaya! E se utro"] = "Khurpatal aa gaya! Utro button se utro",
            ["W/S: race-brake, A/D: steering, Space: handbrake, E: utro"] = "Teer wale button: race-brake aur steering, Handbrake button, Utro: bahar niklo",
            ["W/S: race-brake, A/D: mod, Space: brake, E: utro"] = "Teer wale button: race-brake aur mod, Brake button, Utro: utro",
            ["Gaadi mein aag! Jaldi bahar niklo (E)"] = "Gaadi mein aag! Jaldi bahar niklo (Utro)",
            ["Daudo: Shift dabaake rakho"] = "Daudo: joystick poora aage dhakelo",
            ["Naksha kholo aur band karo: M"] = "Naksha kholo aur band karo: upar map button",
            ["Phone kholo aur band karo: T"] = "Phone kholo aur band karo: upar phone button",
        };

        /// <summary>The phone's version of a Hinglish key while the touch controls are up, else the key itself.</summary>
        public static string For(string key)
        {
            if (string.IsNullOrEmpty(key) || !GameInput.TouchUI) return key;
            return Map.TryGetValue(key, out var t) ? t : key;
        }
    }
}
