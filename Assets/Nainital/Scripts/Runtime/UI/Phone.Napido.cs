using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// The Napido app's pages (owner, 29 Nov 2026, "proper rapido ki tarah"): book (the pick-up is here; the drop from a
    /// list; each vehicle with its seats, price and minutes; UPI now or pay on arrival), the ride (coming / waiting /
    /// on the way, cancel), and the buses (the timetable at the nearest stop, the fare by km; buses are not booked).
    /// </summary>
    public partial class Phone
    {
        int napDrop = -1, napPage, napKind = 1;
        bool napUpi = true;
        List<(string key, string en, Vector3 at)> napPlaces;
        Text napStatus, napEta;
        float napTick;
        static readonly Color NapYellow = new Color(1f, 0.78f, 0.16f), NapInk = new Color(0.07f, 0.09f, 0.13f);

        /// <summary>Tests: the phone open on a page ("napido", "napido_ride", "napido_bus").</summary>
        public void TestOpen(string name) { if (!IsOpen) Toggle(); Show(name); }

        void BuildNapido(RectTransform p)
        {
            TopBar(p, "Napido");
            var pp = PlayerController.Instance ? PlayerController.Instance.transform.position : Vector3.zero;
            napPlaces = Napido.Places(pp);
            if (napDrop >= napPlaces.Count) napDrop = -1;
            NapTabs(p, 0);
            // pick-up
            var pick = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(SW - 40, 64), 24, Color.white);
            pick.raycastTarget = false;
            Label(pick.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(SW - 80, 56), 21, TextAnchor.MiddleLeft, NapInk, true, false).text =
                "<color=#1aa35a>●</color>  " + Loc.L("Pick-up: ", "Pick-up: ") + Loc.T(Place()) + Loc.L(" (aap yahan)", " (you)");
            float y = -256f;
            if (napDrop < 0)
            {
                // the drop: a page of places
                Label(p, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, y - 8), new Vector2(SW - 50, 30), 22, TextAnchor.MiddleLeft, Color.white, true).text = Loc.L("Drop kahan?", "Drop where?");
                y -= 38f;
                const int per = 7;
                int pages = Mathf.Max(1, (napPlaces.Count + per - 1) / per);
                napPage = Mathf.Clamp(napPage, 0, pages - 1);
                for (int i = napPage * per; i < Mathf.Min(napPlaces.Count, (napPage + 1) * per); i++)
                {
                    var pl = napPlaces[i];
                    var row = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(SW - 40, 58), 22, i == 0 && pl.key == "Mission ki jagah" ? NapYellow : Color.white,
                                    i == 0 && pl.key == "Mission ki jagah" ? glassDark : glassLight);
                    float km = Napido.Km(pp, pl.at);
                    Label(row.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(SW - 170, 52), 21, TextAnchor.MiddleLeft, NapInk, true, false).text =
                        "<color=#d23a2a>●</color>  " + Loc.L(pl.key, pl.en);
                    Label(row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(110, 52), 19, TextAnchor.MiddleRight, NapInk, false, false).text = $"{km:F1} km";
                    int k = i;
                    Tap(row, () => { napDrop = k; Show("napido"); });
                    y -= 66f;
                }
                if (pages > 1)
                {
                    var more = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y - 4), new Vector2(SW - 140, 50), 25, NapYellow, glassDark);
                    Label(more.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SW - 160, 46), 20, TextAnchor.MiddleCenter, Color.white, true, false).text =
                        Loc.L($"Aur jagah ({napPage + 1}/{pages})", $"More places ({napPage + 1}/{pages})");
                    Tap(more, () => { napPage = (napPage + 1) % pages; Show("napido"); });
                }
                if (napPlaces.Count == 0)
                    Label(p, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, y - 30), new Vector2(SW - 50, 60), 20, TextAnchor.MiddleCenter, Color.white, true).text =
                        Loc.L("Aas-paas hi sab hai - paidal chalo!", "Everything is close by - walk!");
                return;
            }
            // the drop chosen: the vehicles
            var drop = napPlaces[napDrop];
            float dkm = Napido.Km(pp, drop.at);
            var dr = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(SW - 40, 64), 24, Color.white);
            Label(dr.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(SW - 170, 56), 21, TextAnchor.MiddleLeft, NapInk, true, false).text =
                "<color=#d23a2a>●</color>  " + Loc.L("Drop: ", "Drop: ") + Loc.L(drop.key, drop.en);
            Label(dr.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(120, 56), 18, TextAnchor.MiddleRight, new Color(0.2f, 0.4f, 0.8f), true, false).text = Loc.L("Badlo", "Change");
            Tap(dr, () => { napDrop = -1; Show("napido"); });
            y -= 80f;
            int comp = AutoRide.Companion && AutoRide.Companion.activeInHierarchy ? 1 : 0;
            for (int i = 0; i < Napido.Rates.Length; i++)
            {
                var r = Napido.Rates[i];
                bool fits = r.seats >= 1 + comp, sel = i == napKind;
                var row = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(SW - 40, 74), 24,
                                sel ? NapYellow : Color.white, sel ? glassDark : glassLight);
                var ink = sel ? Color.white : fits ? NapInk : new Color(0.45f, 0.47f, 0.5f);
                Label(row.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 13), new Vector2(SW - 190, 34), 23, TextAnchor.MiddleLeft, ink, true, false).text = Loc.L(r.key, r.en);
                Label(row.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -16), new Vector2(SW - 190, 28), 17, TextAnchor.MiddleLeft, ink, false, false).text =
                    Loc.L($"{r.seats} seat   ·   ~{Napido.Minutes((Napido.Kind)i, dkm)} min", $"{r.seats} seat{(r.seats > 1 ? "s" : "")}   ·   ~{Napido.Minutes((Napido.Kind)i, dkm)} min") +
                    (fits ? "" : Loc.L("   ·   seat kam", "   ·   too few seats"));
                Label(row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(130, 60), 26, TextAnchor.MiddleRight, ink, true, false).text = "₹" + Napido.FareFor((Napido.Kind)i, dkm);
                int k = i;
                if (fits) Tap(row, () => { napKind = k; Show("napido"); });
                y -= 82f;
            }
            // the payment
            float half = (SW - 50) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 0) == napUpi;
                var b = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i == 0 ? -1 : 1) * (half * 0.5f + 3f), y - 2), new Vector2(half, 52), 26,
                              on ? new Color(0.15f, 0.65f, 0.4f) : Color.white, on ? glassDark : glassLight);
                Label(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(half - 10, 48), 19, TextAnchor.MiddleCenter, on ? Color.white : NapInk, true, false).text =
                    i == 0 ? Loc.L("UPI abhi", "UPI now") : Loc.L("Pahunch ke dena", "Pay on arrival");
                bool upi = i == 0;
                Tap(b, () => { napUpi = upi; Show("napido"); });
            }
            y -= 70f;
            var book = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(SW - 40, 64), 32, NapYellow, glassDark);
            int price = Napido.FareFor((Napido.Kind)napKind, dkm);
            Label(book.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SW - 60, 60), 25, TextAnchor.MiddleCenter, Color.white, true, false).text =
                Loc.L($"{Loc.T(Napido.Rates[napKind].key)} book karo  ·  ₹{price}", $"Book {Napido.Rates[napKind].en}  ·  ₹{price}");
            var info = Label(p, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, y - 64), new Vector2(SW - 40, 40), 18, TextAnchor.MiddleCenter, Color.white, true);
            info.text = Loc.L($"Wallet: ₹{GameState.Money}", $"Wallet: ₹{GameState.Money}");
            Tap(book, () =>
            {
                var why = Napido.Ensure().Book((Napido.Kind)napKind, drop.at, Loc.L(drop.key, drop.en), napUpi, comp);
                if (why != null) { info.text = why; return; }
                napDrop = -1;
                Show("napido_ride");
            });
        }

        void NapTabs(RectTransform p, int on)
        {
            float half = (SW - 50) * 0.5f;
            string[] k = { Loc.L("Ride", "Ride"), Loc.L("Bus", "Bus") };
            for (int i = 0; i < 2; i++)
            {
                bool sel = i == on;
                var t = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i == 0 ? -1 : 1) * (half * 0.5f + 3f), -112), new Vector2(half, 46), 23,
                              sel ? NapYellow : Color.white, sel ? glassDark : glassClear);
                Label(t.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(half - 10, 42), 20, TextAnchor.MiddleCenter, sel ? Color.white : NapInk, true, false).text = k[i];
                int to = i;
                if (!sel) Tap(t, () => Show(to == 0 ? "napido" : "napido_bus"));
            }
        }

        // ------------------------------------------------------------------ the ride
        void BuildNapidoRide(RectTransform p)
        {
            TopBar(p, "Napido");
            var n = Napido.Ensure();
            if (n.Current == Napido.State.None) { Show("napido"); return; }
            var card = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(SW - 40, 250), 30, NapYellow, glassDark);
            card.raycastTarget = false;
            Icon(card.transform, "ic_napido_g", new Vector2(0, 1), new Vector2(64, -62), 84, Color.white);
            Label(card.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(120, -26), new Vector2(SW - 170, 34), 25, TextAnchor.MiddleLeft, Color.white, true, false).text = Loc.T(Napido.Rates[(int)n.Booked].key);
            Label(card.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(120, -62), new Vector2(SW - 170, 30), 19, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f), true, false).text =
                $"UK 04 TA {1000 + Mathf.Abs(n.GetInstanceID() % 9000)}";
            napStatus = Label(card.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -126), new Vector2(SW - 90, 40), 23, TextAnchor.MiddleLeft, Color.white, true, false);
            napEta = Label(card.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -168), new Vector2(SW - 90, 34), 19, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f), true, false);
            Label(card.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -210), new Vector2(SW - 90, 30), 19, TextAnchor.MiddleLeft, Color.white, true, false).text =
                Loc.L($"Drop: {n.DestName}   ·   ₹{n.Fare} {(n.Paid ? "(UPI paid)" : "(pahunch ke)")}", $"Drop: {n.DestName}   ·   ₹{n.Fare} {(n.Paid ? "(UPI paid)" : "(on arrival)")}");
            napTick = 0f;
            UpdateNapido();
            if (n.Current != Napido.State.Riding)
            {
                var cancel = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -400), new Vector2(SW - 120, 56), 28, new Color(0.85f, 0.2f, 0.2f), glassDark);
                Label(cancel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SW - 140, 52), 21, TextAnchor.MiddleCenter, Color.white, true, false).text =
                    Loc.L("Ride cancel karo", "Cancel ride");
                Tap(cancel, () => { Napido.Ensure().Cancel(); Show("napido"); });
            }
            var tip = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -480), new Vector2(SW - 40, 110), 26, Color.white);
            tip.raycastTarget = false;
            Label(tip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SW - 80, 100), 18, TextAnchor.MiddleCenter, NapInk, true, false).text =
                (GameInput.TouchUI
                    ? Loc.L("Gaadi sadak pe aake rukegi - uske paas jao, baith jaoge. Raaste mein Radio button: gaane, Utro: beech mein utro.",
                            "It stops at the road - walk up to it and you get in. On the way Radio: next station, Get off: leave the ride.")
                    : Loc.L("Gaadi sadak pe aake rukegi - uske paas jao, baith jaoge. Raaste mein R: radio, J: beech mein utro.",
                            "It stops at the road - walk up to it and you get in. On the way R: radio, J: get off."));
        }

        void UpdateNapido()
        {
            if (page != "napido_ride" || !napStatus) return;
            napTick -= Time.unscaledDeltaTime;
            if (napTick > 0f) return;
            napTick = 0.5f;
            var n = Napido.Ensure();
            switch (n.Current)
            {
                case Napido.State.Coming:
                    napStatus.text = Loc.L("Driver aa raha hai...", "Driver on the way...");
                    napEta.text = Loc.L($"~{Mathf.CeilToInt(n.Eta)} sec mein pahunchega", $"About {Mathf.CeilToInt(n.Eta)} s away");
                    break;
                case Napido.State.Waiting:
                    napStatus.text = Loc.L("Driver pahunch gaya!", "Your driver is here!");
                    napEta.text = Loc.L("Sadak pe gaadi ke paas jao", "Walk up to it on the road");
                    break;
                case Napido.State.Riding:
                    napStatus.text = Loc.L("Sawari chal rahi hai", "On the way");
                    napEta.text = "";
                    break;
                default:
                    napStatus.text = Loc.L("Ride poori hui", "Ride over");
                    napEta.text = "";
                    break;
            }
        }

        // ------------------------------------------------------------------ the buses
        void BuildNapidoBus(RectTransform p)
        {
            TopBar(p, "Napido");
            NapTabs(p, 1);
            var pp = PlayerController.Instance ? PlayerController.Instance.transform.position : Vector3.zero;
            var bs = BusService.Instance;
            var list = bs ? bs.Arrivals(pp, 6) : new List<BusService.Arrival>();   // (a 7th row went under the fare card)
            float y = -180f;
            Label(p, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, y), new Vector2(SW - 50, 30), 22, TextAnchor.MiddleLeft, Color.white, true).text =
                list.Count > 0 ? Loc.L($"Agli bus - {list[0].stop}", $"Next buses - {list[0].stop}") : Loc.L("Agli bus", "Next buses");
            y -= 40f;
            if (list.Count == 0)
                Label(p, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, y - 30), new Vector2(SW - 50, 80), 20, TextAnchor.MiddleCenter, Color.white, true).text =
                    Loc.L("Paas mein koi bus stop nahi - Tallital bus stand ya Mall Road ki taraf jao", "No bus stop near - head for the Tallital bus stand or the Mall Road");
            foreach (var a in list)
            {
                var row = Glass(p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(SW - 40, 72), 22, a.local ? new Color(0.2f, 0.6f, 0.95f) : Color.white, a.local ? glassDark : glassLight);
                row.raycastTarget = false;
                var ink = a.local ? Color.white : NapInk;
                Label(row.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 13), new Vector2(SW - 160, 32), 19, TextAnchor.MiddleLeft, ink, true, false).text = Loc.T(a.title);
                Label(row.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, -15), new Vector2(SW - 160, 28), 16, TextAnchor.MiddleLeft, ink, false, false).text = $"{Loc.T(a.from)} > {Loc.T(a.to)}";
                int m = Mathf.CeilToInt(a.secs / 60f);
                Label(row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(110, 60), 22, TextAnchor.MiddleRight, ink, true, false).text =
                    m <= 0 ? Loc.L("Abhi", "Now") : $"{m} min";
                y -= 80f;
            }
            var fare = Glass(p, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(SW - 40, 120), 26, Color.white);
            fare.raycastTarget = false;
            Label(fare.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SW - 70, 110), 18, TextAnchor.MiddleCenter, NapInk, true, false).text =
                GameInput.TouchUI
                ? Loc.L($"Bus booking nahi hoti - stop pe ruko, bus aaye to Use button se chadho.\nKiraya: ₹{BusPassenger.FareBase} + ₹{BusPassenger.FarePerKm}/km, utarte waqt katega.",
                        $"Buses aren't booked - wait at the stop and get on with Use.\nFare: ₹{BusPassenger.FareBase} + ₹{BusPassenger.FarePerKm}/km, paid as you get off.")
                : Loc.L($"Bus booking nahi hoti - stop pe ruko, bus aaye to chadho (E).\nKiraya: ₹{BusPassenger.FareBase} + ₹{BusPassenger.FarePerKm}/km, utarte waqt katega.",
                      $"Buses aren't booked - wait at the stop and get on (E).\nFare: ₹{BusPassenger.FareBase} + ₹{BusPassenger.FarePerKm}/km, paid as you get off.");
        }
    }
}
