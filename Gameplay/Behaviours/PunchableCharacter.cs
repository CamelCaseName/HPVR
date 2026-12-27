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
            interactable = this.GetComponent<Interactable>();
            interactiveItem = this.GetComponent<InteractiveItem>();
            npc = this.GetComponent<NonPlayerCharacter>();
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
                PlayerCharacter.Player.Combat.CombatActive = true;
                npc.Combat.Target = PlayerCharacter.Player.gameObject;
                //npc.SetProperty(Il2CppEekEvents.CharacterProperties.InCombat, true);
                //PlayerCharacter.Player.SendEvent((int)CEvents.Attack, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                ////npc.SendEvent((int)CEvents.AttackLanded, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                //npc.Combat._playerAttackOnsetCrossHairNPC = npc;
                //npc.SendEvent((int)CEvents.TakeDamage, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);

                //we send the player the attack(60) cevent with an int32 as the data. should be 0x4b
                //then we invoke the player onplayerattacking delegate
                PlayerCharacter.OnPlayerAttacking.Invoke();
                //then the player is set to not crouch
                PlayerCharacter.Player.IsCrouching = false;
                //and then lastly we should deduct the energy for that hit
                var attackCost = PlayerCharacter.Player.Combat.Skill switch
                {
                    0 or 1 or 2 or 3 => 2.0f,
                    4 or 5 => 3.0f,
                    6 or 7 => 4.0f,
                    _ => 8.0f,
                };
                PlayerCharacter.Player.EnergyPoints -= attackCost;

                //we maybe also have to set the player playerattackOnsetcrosshairNPC to the npc we hit.
                PlayerCharacter.Player.Combat._playerAttackOnsetCrossHairNPC = npc;

                PlayerCharacter.Player.SetLastHit(npc);
                PlayerCharacter.Player.SendEvent(new() { Type = (int)CEvents.Attack, From = ComponentTypes.All, To = ComponentTypes.All, Data = new((Il2CppSystem.Object)(object)0x45) });
                //npc.SendEvent((int)CEvents.TakeDamage, ComponentTypes.All, false, (Il2CppSystem.Object)(object)10f); 
                //maybe just set target and stuff manually? but it would be cooler if we could just run one event ahand have all
                PlayerCharacter.Player.SendEvent((int)CEvents.AttackImpact, ComponentTypes.All, false);

                //we dont end up calling this bit here???
                MelonLogger.Msg("Player health: " + PlayerCharacter.Player.Combat.Health.Value);
                MelonLogger.Msg(npc.name + " health: " + npc.Combat.Health.Value);

                //todo use the combat command ot understand the events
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
