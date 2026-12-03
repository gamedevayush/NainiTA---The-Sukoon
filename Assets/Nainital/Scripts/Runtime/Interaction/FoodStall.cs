using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>Momos / maggi / chai stall: heals the player.</summary>
    public class FoodStall : Interactable
    {
        public string stallName = "Momos Stall";
        public string[] items = { "Garma garam momos", "Maggi", "Adrak wali chai", "Bun makkhan", "Bhutta (corn)" };
        public float heal = 35f;
        float nextUse;

        public int price = 40;

        bool Shut => !TownClock.ShopOpen(transform.position);

        public override string Prompt => Shut ? Loc.F("{0} - band hai", Loc.T(stallName)) : stallName + " se khao (Rs " + price + ")";
        public override void Interact(PlayerController p)
        {
            if (Shut) { GameEvents.ShowToast(TownClock.ShutNote(Loc.T(stallName), transform.position), 3f); return; }
            if (Time.time < nextUse) { GameEvents.ShowToast("Abhi pet bhara hai, thodi der baad aana!", 2f); return; }
            if (!GameState.TrySpend(price)) { GameEvents.ShowToast("Jeb khaali hai! Mission karke paise kamao.", 2.5f); return; }
            nextUse = Time.time + 15f;
            string item = items[Random.Range(0, items.Length)];
            p.Health.Heal(heal);
            PlayerStats.Eat(0.35f, 0f);   // a plate fills about a third of the hunger bar (PlayerStats)
            GameEvents.ShowToast(item + " khaya! +" + heal + " health  (-Rs " + price + ")", 2.5f);
            GameEvents.RaiseAte();
        }
    }
}
