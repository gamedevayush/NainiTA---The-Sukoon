using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// How busy the town is at each hour (user, 2026-11-11):
    ///   00-06  nobody on foot (after midnight everyone walks to the nearest house and goes in); a few cars
    ///   06-08  a few early walkers; a few cars
    ///   08-17  the normal crowd and traffic
    ///   17-22  the evening rush: the Mall full, heavy traffic
    ///   22-24  thinning out
    /// Values are fractions of the most the crowd / traffic managers keep.
    /// </summary>
    public static class TownClock
    {
        public static float Hour => DayNightCycle.Instance ? DayNightCycle.Instance.timeOfDay : 12f;

        /// <summary>The teaser's busy town (TeaserActions.Busy): 0..1 crowd / traffic whatever the hour; below 0 = off.</summary>
        public static float CrowdOverride = -1f, TrafficOverride = -1f;

        public static float Crowd(float h)
        {
            if (CrowdOverride >= 0f) return CrowdOverride;
            if (h < 6f) return 0f;
            if (h < 8f) return Mathf.Lerp(0.05f, 0.2f, (h - 6f) / 2f);
            if (h < 17f) return 0.6f;
            if (h < 22f) return 1f;
            return Mathf.Lerp(0.35f, 0.05f, (h - 22f) / 2f);
        }

        public static float Traffic(float h)
        {
            if (TrafficOverride >= 0f) return TrafficOverride;
            if (h < 8f) return 0.15f;
            if (h < 17f) return 0.6f;
            if (h < 22f) return 1f;
            return 0.35f;
        }

        // Shop hours (owner, 3 Dec 2026 night: "11 pm se 11:30 pm tk dukaain bnd sab"): every shop, stall and restaurant
        // shuts at its own minute between 23:00 and 23:30 and opens again at its own minute between 8:30 and 9:30. The
        // facade shutters (Shaders/AtlasForwardPass.hlsl, ShopGlass.shader) use the same window.
        public const float ShutFrom = 23f, ShutSpread = 0.5f, OpenFrom = 8.5f, OpenSpread = 1f;

        /// <summary>A shop's own 0..1 from where it stands: when in the windows it shuts and opens.</summary>
        public static float ShopSeed(Vector3 p)
        {
            uint h = (uint)Mathf.RoundToInt(p.x * 4f) * 73856093u ^ (uint)Mathf.RoundToInt(p.z * 4f) * 19349663u;
            h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }

        public static float ShutsAt(float seed) => ShutFrom + seed * ShutSpread;
        public static float OpensAt(float seed) => OpenFrom + seed * OpenSpread;

        /// <summary>Is the shop with this seed open at hour h?</summary>
        public static bool ShopOpenAt(float h, float seed) => h >= OpensAt(seed) && h < ShutsAt(seed);

        /// <summary>Is the shop standing at p open now? (Always in the editor, where the clock does not run.)</summary>
        public static bool ShopOpen(Vector3 p) => !DayNightCycle.Instance || ShopOpenAt(Hour, ShopSeed(p));

        /// <summary>"Band hai - subah 9:05 AM khulegi", for a shop at p that is shut now.</summary>
        public static string ShutNote(string name, Vector3 p) =>
            Loc.F("{0} band hai - subah {1} khulegi", name, MissionHours.Clock(OpensAt(ShopSeed(p))));

        /// <summary>Shops and stalls in general (the browsers in front of them): open between the two windows' middles.</summary>
        public static bool ShopsOpen(float h) => h >= OpenFrom + OpenSpread * 0.5f && h < ShutFrom + ShutSpread * 0.5f;

        /// <summary>Locals at their posts (shopkeepers, boatmen, vendors, temple-goers) go home after midnight.</summary>
        public static bool LocalsOut(float h) => h >= 6f;
    }
}
