using HPVR.UI;
using Il2Cpp;
using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Interaction;
using Il2CppEekEvents.Helper;
using Il2CppEekEvents.Support;
using Il2CppEekEvents.Values;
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
        bool firstHit = false;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable = this.GetComponent<Interactable>();
            interactiveItem = this.GetComponent<InteractiveItem>();
            npc = this.GetComponent<NonPlayerCharacter>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            interactable.OnHandHoverBegin += OnHandHoverBegin;
            interactable.OnHandHoverEnd += OnHandHoverEnd;
            MelonLogger.Msg("added punchable to " + npc?.name);
        }

        protected virtual void Update()
        {
            if (npc != null)
            {
                if (firstHit && !npc.Combat.CombatActive)
                {
                    //fight ended
                    MelonLogger.Msg(npc.name + " Fight ended");
                    firstHit = false;
                }
            }
        }

        //-------------------------------------------------
        // Called when a Hand starts hovering over this object
        //-------------------------------------------------
        private void OnHandHoverBegin(Hand hand, Vector2 pos, bool posIsValid)
        {
            //MelonLogger.Msg(npc?.name + " hovered " + hand.IsHoveredByHand);
            //only go off the collider, so without hit pos
            if (!hand.IsHoveredByHand)
            {
                return;
            }
            if (npc == null)
            {
                return;
            }
            //fist made && in combat mode
            //MelonLogger.Msg("speed " + hand.GetTrackedObjectVelocity().sqrMagnitude);
            if ((CombatController.Singleton?.IsShowing ?? false) && hand.grabGripAction.state && hand.GetTrackedObjectVelocity().sqrMagnitude > 2f)
            {
                //MelonLogger.Msg("hit " + npc.name + " with the fist");
                if (!firstHit)
                {
                    //starting a fight works now. dont think our hits work
                    //MelonLogger.Msg(npc.name + " Fight started");
                    //only do this setup at the beginning
                    npc.Combat.CombatActive = true;
                    PlayerCharacter.Player.Combat.CombatActive = true;
                    ValueStore.SetProperty("Player", Il2CppEekEvents.InteractiveProperties.HitsGirls, true);
                    ValueStore.SetProperty(npc.name, Il2CppEekEvents.InteractiveProperties.HitsGirls, true);
                    npc.SendEvent((int)CEvents.SetTarget, ComponentTypes.Combat, false, PlayerCharacter.Player.gameObject);
                    firstHit = true;
                }
                //PlayerCharacter.Player.SendEvent((int)CEvents.Attack, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                ////npc.SendEvent((int)CEvents.AttackLanded, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);
                //npc.Combat._playerAttackOnsetCrossHairNPC = npc;
                //npc.SendEvent((int)CEvents.TakeDamage, ComponentTypes.All, false, (Il2CppSystem.Object)(object)Importance.VeryImportant);

                //we send the player the attack(60) cevent with an int32 as the data. should be 0x4b
                //then we invoke the player onplayerattacking delegate
                npc.Combat.Target = PlayerCharacter.Player.gameObject;
                PlayerCharacter.OnPlayerAttacking.Invoke();
                //we maybe also have to set the player playerattackOnsetcrosshairNPC to the npc we hit.
                PlayerCharacter.Player.Combat._playerAttackOnsetCrossHairNPC = npc;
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
                if (PlayerCharacter.Player.EnergyPoints > attackCost)
                {
                    PlayerCharacter.Player.EnergyPoints -= attackCost;
                    PlayerCharacter.Player.SetLastHit(npc);
                    //PlayerCharacter.Player.SendEvent((int)CEvents.Attack, ComponentTypes.All, false, (Il2CppSystem.Object)(object)0x45);
                    //npc.SendEvent((int)CEvents.TakeDamage, ComponentTypes.All, false, (Il2CppSystem.Object)(object)10f); 
                    //maybe just set target and stuff manually? but it would be cooler if we could just run one event ahand have all
                    //PlayerCharacter.Player.SendEvent((int)CEvents.AttackImpact, ComponentTypes.All, false);

                    //we dont end up calling this bit here???
                    npc.Combat.Health.Set(npc.Combat.Health.Value - attackCost * 2);
                    //MelonLogger.Msg("Player health: " + PlayerCharacter.Player.Combat.Health.Value);
                    //MelonLogger.Msg(npc.name + " health: " + npc.Combat.Health.Value);
                }
                else //we cannot attack yet
                {
                    MelonLogger.Msg("no energy");
                }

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
