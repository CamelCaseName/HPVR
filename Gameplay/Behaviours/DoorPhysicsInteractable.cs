using HPVR.UI;
using Il2CppEekCharacterEngine.Interaction;
using MelonLoader;
using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class DoorPhysicsInteractable : MonoBehaviour
    {
        private Interactable? interactable = null;

        private Door? door = null;

        private bool wasInteractedWithThisFrame = false;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable = GetComponent<Interactable>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            door = GetComponent<Door>();
            //if (door != null)
            //{
            //    MelonLogger.Msg("got Door");
            //}
        }

        //-------------------------------------------------
        // Called every Update() while a Hand is hovering over this object
        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 pos, bool posIsValid)
        {
            //this gets called from the laser with the hit position, we only want hand which sends 0
            if (posIsValid || wasInteractedWithThisFrame)
            {
                return;
            }
            //we now get here
            //MelonLogger.Msg("door " + name + " update");
            if (interactable == null || door == null)
            {
                MelonLogger.Msg("interactable/door on " + name + " == null!!");
                enabled = false;
                return;
            }
            //fix double interact on doors and characters??
            if (hand.IsHoveredByHand && SteamVRActions.hpvr_Grab.stateDown)
            {
                wasInteractedWithThisFrame = true;
                MelonLogger.Msg("trying door " + name);
                //if we are hovered, and can open/lock the door
                //if (hand.IsHoveredByHand)
                //{
                MelonLogger.Msg("door hovered");
                if (door.IsOpen)
                {
                    MelonLogger.Msg("close door");
                    door.OnChooseInteraction("Close");
                }
                else if (!door.IsLocked)
                {
                    MelonLogger.Msg("open door");
                    door.OnChooseInteraction("Open");
                }
                else //locked and closed
                {
                    MelonLogger.Msg("sound");
                    door.PlaySound(door.LockedTryToOpenSound);
                }
                //}
            }
        }

        protected virtual void Update()
        {
            if (interactable == null)
            { return; }

            wasInteractedWithThisFrame = false;
        }
    }
}
