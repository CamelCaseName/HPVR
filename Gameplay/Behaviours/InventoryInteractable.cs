using HPVR.UI;
using Il2Cpp;
using Il2CppEekCharacterEngine.Interaction;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class InventoryInteractable : MonoBehaviour
    {

        private Interactable? interactable = null;
        private bool wasInteractedWithThisFrame = false;
        UIElement uIElement = null;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            //we can get the item name from the transform name and get the item object with that
            interactable = this.GetComponent<Interactable>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            interactable.OnHandHoverBegin += OnHandHoverBegin;
            interactable.OnHandHoverEnd += OnHandHoverEnd;
            uIElement = this.GetComponent<UIElement>();
            //uIElement.Awake();
            uIElement.depth = 4;
            uIElement.UpdateSize();
            uIElement.scrollRect = InventoryUI.Singleton._canvas.GetComponentInChildren<ScrollRect>();
            //uIElement.Update();
        }

        //-------------------------------------------------
        // Called when a Hand starts hovering over this object
        //-------------------------------------------------
        private void OnHandHoverBegin(Hand hand, Vector2 pos, bool posIsValid)
        {
            InputModule.Instance.HoverBegin(gameObject, pos, posIsValid);
        }

        //-------------------------------------------------
        // Called when a Hand stops hovering over this object
        //-------------------------------------------------
        private void OnHandHoverEnd(Hand hand)
        {
            InputModule.Instance.HoverEnd(gameObject);
        }

        //-------------------------------------------------
        // Called every Update() while a Hand is hovering over this object
        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 pos, bool posIsValid)
        {
            //update on both, laser or hand
            if (interactable == null)
            {
                MelonLogger.Msg("interactable on " + name + " == null!!");
                enabled = false;
                return;
            }
            if (SteamVRActions.hpvr_Scroll.axis != 0)
            {
                //MelonLogger.Msg($"{name} scroll input");
                if (uIElement.scrollRect == null)
                {
                    uIElement.scrollRect = InventoryUI.Singleton._canvas.GetComponentInChildren<ScrollRect>();
                }
                if (uIElement.scrollRect != null)
                {
                    //MelonLogger.Msg($"{name} scrolling");
                    uIElement.UpdateScroll();
                }
            }

            if (wasInteractedWithThisFrame)
            {
                return;
            }
            wasInteractedWithThisFrame = true;

            //only do radial when signal comes from the laser
            if (!hand.IsHoveredByHand && hand.uiInteractAction != null && hand.uiInteractAction.GetStateDown(hand.handType))
            {
                Vector3 point = Vector3.zero;
                if (hand.handType == SteamVRInputSources.LeftHand)
                {
                    point = Laser.LeftLaser.LastHit.point;
                }
                else if (hand.handType == SteamVRInputSources.RightHand)
                {
                    point = Laser.RightLaser.LastHit.point;
                }
                //MelonLogger.Msg("Next toggling log is from inventoryinteractable");
                RadialInteractable.ToggleRadial(point, ItemManager.GetItemByGameObjectName(gameObject.name));
            }
            if (hand.grabGripAction != null && hand.grabGripAction.stateDown)
            {
                InteractiveItem item = ItemManager.GetItemByGameObjectName(gameObject.name);
                //MelonLogger.Msg("trying to grab " + item.name + " from inventory");
                var grab = item.GetComponent<GrabbableInteractable>();
                if (grab == null)
                {
                    MelonLogger.Msg("not grabbable");
                }
                else
                {
                    //close ivnentory, add item to hand
                    InventoryUI.Singleton.Toggle();
                    //MelonLogger.Msg("discard");
                    item.gameObject.SetActive(true);
                    item.Discard();
                    IKInteraction.IKInteractionClosingInventory.Invoke();
                    //MelonLogger.Msg("set pos");
                    item.transform.position = hand.objectAttachmentPoint.position;

                    //either add to hand or let it fall down if we are no longer holding the grab button
                    if (SteamVRActions.hpvr_Grab.GetState(hand.handType))
                    {
                        grab.AttachItemToHand(hand, GrabTypes.Grip);
                    }
                    else
                    {
                        item.rigidBody.useGravity = true;
                    }
                }
            }
        }

        //reset interaction tracker variable
        protected virtual void Update()
        {
            wasInteractedWithThisFrame = false;
        }
    }
}
