using UnityEngine;

namespace Nainital
{
    /// <summary>A chair at a restaurant table: E to sit and order (Restaurant, ShopUI).</summary>
    public class RestaurantSeat : Interactable
    {
        public Restaurant restaurant;
        public Transform table;
        public int index;
        [System.NonSerialized] public GameObject diner;
        [System.NonSerialized] public bool taken;

        public override string Prompt => restaurant && restaurant.IsShut ? Loc.F("{0} - band hai", Loc.T(restaurant.title)) : "Baitho aur order karo";
        public override bool CanInteract(PlayerController p) => !diner && !ShopUI.IsOpen;

        public override void Interact(PlayerController p)
        {
            if (!restaurant) return;
            if (restaurant.IsShut) { GameEvents.ShowToast(TownClock.ShutNote(Loc.T(restaurant.title), restaurant.transform.position), 3f); return; }
            taken = true;
            p.SitOn(transform);
            ShopUI.OpenMenu(restaurant, this);
        }

        void Update()
        {
            if (!taken) return;
            var p = PlayerController.Instance;
            if (!p || p.CurrentMode != PlayerController.Mode.Seated) taken = false;   // got up
        }
    }
}
