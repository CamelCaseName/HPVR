using Il2CppEekCharacterEngine.Interaction;
using MelonLoader;
using UnityEngine;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class DoorPhysicsInteractable : MonoBehaviour
    {
        private Interactable? interactable = null;

        private Door? item = null;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable = GetComponent<Interactable>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            item = GetComponent<Door>();
        }

        //-------------------------------------------------
        // Called every Update() while a Hand is hovering over this object
        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 pos, bool posIsValid)
        {
            //we now get here
            //MelonLogger.Msg("grabbable " + name + " update");
            if (interactable == null)
            {
                MelonLogger.Msg("interactable on " + name + " == null!!");
                enabled = false;
                return;
            }

            GrabTypes startingGrabType = hand.GetGrabStarting();

            if (interactable.attachedToHand == null && startingGrabType != GrabTypes.None)
            {
                //MelonLogger.Msg("checking if allowed to attach");
                //MelonLogger.Msg($"inter: {laserPointingAt?.name} - {name}");
                // only attach if not chosen via the laser, or at a very small distance
                if (hand.IsHoveredByHand && item != null)
                {
                    if (item.IsOpen)
                    {
                        item.OnChooseInteraction("Close");
                    }
                    else
                    {
                        item.OnChooseInteraction("Open");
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
