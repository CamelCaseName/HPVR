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
        int i = 0;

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
            //we now get here
            //MelonLogger.Msg("door " + name + " update");
            if (interactable == null || door == null)
            {
                //this hasnt happened yet, thats good :D
                MelonLogger.Msg("interactable/door on " + name + " == null!!");
                enabled = false;
                return;
            }
            if (!hand.IsHoveredByHand)
            {
                return;
            }
            //fix this still runs twice here, as well as the door radial if this is added
            MelonLogger.Msg($"{name} door update {i++}");
            //this gets called from the laser without this value. only hands sets this
            if (wasInteractedWithThisFrame)
            {
                MelonLogger.Msg("ran more than once this frame");
                return;
            }
            wasInteractedWithThisFrame = true;
            MelonLogger.Msg($"{name} first run this frame");
            if (hand.IsHoveredByHand && SteamVRActions.hpvr_Grab.GetStateDown(hand.handType))
            {
                MelonLogger.Msg("trying door " + name);
                //if we are hovered, and can open/lock the door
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

        protected virtual void LateUpdate()
        {
            //MelonLogger.Msg("new frame, set to 0");
            wasInteractedWithThisFrame = false;
            i = 0;
        }
    }
}
