using HPVR.UI;
using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Interaction;
using Il2CppEekEvents.Helper;
using Il2CppEekEvents.Support;
using Il2CppEekUI;
using Il2CppInterop.Runtime.Injection;
using MelonLoader;
using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class PunchableCharacter : MonoBehaviour
    {
        private Interactable? interactable = null;
        private InteractiveItem? interactiveItem = null;
        private NonPlayerCharacter? npc = null;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable =this.GetComponent<Interactable>();
            interactiveItem =this.GetComponent<InteractiveItem>();
            npc =this.GetComponent<NonPlayerCharacter>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            interactable.OnHandHoverBegin += OnHandHoverBegin;
            interactable.OnHandHoverEnd += OnHandHoverEnd;
        }

        //-------------------------------------------------
        // Called when a Hand starts hovering over this object
        //-------------------------------------------------
        private void OnHandHoverBegin(Hand hand, Vector2 pos, bool posIsValid)
        {
            //only go off the collider, so without hit pos
            if (!hand.IsHoveredByHand)
            {
                return;
            }
            if (npc == null)
            {
                return;
            }
            //fist made && combat active
            if (PlayerCharacter.Player.Combat.InCombat && hand.grabGripAction.state && hand.GetTrackedObjectVelocity().sqrMagnitude > 1.5f)
            {
                //fix we arrive here, need to check game log no damage yet
                MelonLogger.Msg("hit " + npc.name + " with the fist");
                //maybe just deduct health here and fuck it
                npc.Combat.CombatActive = true;
                //npc.SetProperty(Il2CppEekEvents.CharacterProperties.InCombat, true);
                //PlayerCharacter.Player.SendEvent((int)CEvents.Attack, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                ////npc.SendEvent((int)CEvents.AttackLanded, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                PlayerCharacter.Player.SetLastHit(npc);
                //npc.Combat._playerAttackOnsetCrossHairNPC = npc;
                npc.SendEvent((int)CEvents.TakeDamage, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);

                PlayerCharacter.OnPlayerAttacking.Invoke();

                //we dont end up calling this bit here???
                MelonLogger.Msg("Player health: " + PlayerCharacter.Player.Combat.Health.Value);
                MelonLogger.Msg(npc.name + " health: " + npc.Combat.Health.Value);
            }
        }

        //-------------------------------------------------
        // Called when a Hand stops hovering over this object
        //-------------------------------------------------
        private void OnHandHoverEnd(Hand hand)
        {
        }

        //-------------------------------------------------
        // Called every Update() while a Hand is hovering over this object
        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 pos, bool posIsValid)
        {

        }
    }
}
