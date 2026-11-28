using System;
using UnityEngine;

namespace Nainital
{
    /// <summary>E on a story prop (the ARTO's token machine): a prompt and what it does, while `can` says yes.</summary>
    public class StoryButton : Interactable
    {
        public string prompt = "";
        public Func<bool> can;
        public Action press;
        public override string Prompt => Loc.T(prompt);
        public override bool CanInteract(PlayerController p) => press != null && (can == null || can()) && p && p.CurrentMode == PlayerController.Mode.Normal && !Cutscene.Playing;
        public override void Interact(PlayerController p) => press?.Invoke();
        public override Vector3 Point => transform.position + Vector3.up * 0.9f;
    }
}
