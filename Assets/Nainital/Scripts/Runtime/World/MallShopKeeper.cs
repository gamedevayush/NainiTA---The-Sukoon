using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The person behind a Mall Road shop's counter (MallShops.cs, owner 3 Dec 2026: "jaise interiors bnaaye the ... aise
    /// hi 90% mall road ki dukaano bhi"). Stands on this transform's spot, facing the door, while the player is near; gone
    /// again when the player walks on (the restaurants' diners work the same way: Restaurant.Populate), so a road of a
    /// hundred shops keeps only the few round the player.
    /// </summary>
    public class MallShopKeeper : MonoBehaviour
    {
        public float showRange = 14f;
        /// <summary>Where the shop's hours are read (its room: the same as its till and shutter).</summary>
        public Transform hoursFrom;

        GameObject person;
        float checkT;

        void Update()
        {
            checkT -= Time.deltaTime;
            if (checkT > 0f) return;
            checkT = 0.6f + Random.value * 0.6f;
            var p = PlayerController.Instance;
            if (!p) return;
            float d = (p.transform.position - transform.position).sqrMagnitude;
            bool shut = !TownClock.ShopOpen(hoursFrom ? hoursFrom.position : transform.position);   // the shop is shut for the night (11-11:30 PM): he goes home
            if (!person && d < showRange * showRange && !shut) Show();
            else if (person && (d > (showRange + 12f) * (showRange + 12f) || (shut && d > 36f))) Hide();
        }

        void Show()
        {
            var pm = PoliceManager.Instance;
            if (!pm) return;
            person = pm.MakePerson("Shopkeeper", transform.position + Vector3.up * 0.1f);
            person.transform.SetPositionAndRotation(transform.position, transform.rotation);
            var cc = person.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            var rig = person.GetComponentInChildren<HumanoidRig>(true);
            if (rig) { rig.gameObject.SetActive(true); rig.seated = false; rig.speed = 0f; }
        }

        void Hide()
        {
            if (person) Destroy(person);
            person = null;
        }

        void OnDisable() => Hide();
    }
}
