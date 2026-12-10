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
            //we now get here
            //MelonLogger.Msg("door " + name + " update");
            if (interactable == null || door == null)
            {
                MelonLogger.Msg("interactable/door on " + name + " == null!!");
                enabled = false;
                return;
            }

            if (SteamVRActions.hpvr_Grab.stateDown)
            {
                MelonLogger.Msg("trying door");
                //if we are hovered, and can open/lock the door
                if (hand.IsHoveredByHand)
                {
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
                }
            }
        }

        protected virtual void Update()
        {
            if (interactable == null)
            { return; }
        }
    }
}
