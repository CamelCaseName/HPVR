using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Events;
using Il2CppEekCharacterEngine.Interaction;
using MelonLoader;
using UnityEngine;
using UnityEngine.UIElements;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    //todo (later) add similar component for butt and chest grabs
    //todo (later) add similar component for clothing items. just use a simplified bounding box or so for the region, then run the respective game clothing event so its all handled right
    [RegisterTypeInIl2Cpp]
    internal class GrabbableInteractable : MonoBehaviour
    {

        private Vector3 speed = Vector3.zero;
        private Vector3 oldPos = Vector3.zero;
        private Vector3 oldRot = Vector3.zero;
        private Vector3 angularSpeed = Vector3.zero;

        private readonly Hand.AttachmentFlags attachmentFlags = Hand.defaultAttachmentFlags & ~Hand.AttachmentFlags.SnapOnAttach & ~Hand.AttachmentFlags.DetachOthers & ~Hand.AttachmentFlags.VelocityMovement;

        private Interactable? interactable = null;

        private InteractiveItem? item = null;
        private Rigidbody? rigidbody = null;
        private bool wasInteractedWithThisFrame = false;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable = this.GetComponent<Interactable>();
            interactable.OnHandHoverBegin += ((_, _, _) =>
            {
                if (item != null)
                {
                    item.gameObject.layer = HPVR.IIHighlighted;
                }
            }
            );
            interactable.OnHandHoverEnd += ((_) =>
            {
                if (item != null)
                {
                    item.gameObject.layer = HPVR.II;
                }
            }
            );
            interactable.HandHoverUpdate += HandHoverUpdate;
            //interactable.OnAttachedToHand += OnAttachedToHand;
            //interactable.OnDetachedFromHand += OnDetachedFromHand;
            interactable.HandAttachedUpdate += HandAttachedUpdate;
            item = this.GetComponent<InteractiveItem>();
            rigidbody = gameObject.GetComponent<Rigidbody>();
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
            if (wasInteractedWithThisFrame || GameManager.Singleton.IsGameOver)
            {
                return;
            }
            wasInteractedWithThisFrame = true;

            GrabTypes startingGrabType = hand.GetGrabStarting();

            if (interactable.attachedToHand == null && startingGrabType != GrabTypes.None)
            {
                //MelonLogger.Msg("checking if allowed to attach");
                //MelonLogger.Msg($"inter: {laserPointingAt?.name} - {name}");
                // only attach if not chosen via the laser, or at a very small distance
                if (hand.IsHoveredByHand)
                {
                    wasInteractedWithThisFrame = true;
                    AttachItemToHand(hand, startingGrabType);
                }
                else
                {
                    //MelonLogger.Msg("no");
                }
            }
            else
            {
                TryEndGrab(hand);
            }
        }

        public void AttachItemToHand(Hand hand, GrabTypes startingGrabType)
        {
            //MelonLogger.Msg("yes");
            // Call this to continue receiving HandHoverUpdate messages,
            // and prevent the hand from hovering over anything else
            hand.HoverLock(interactable);

            // Attach this object to the hand
            hand.AttachObject(gameObject, startingGrabType, attachmentFlags);
            if (item != null)
            {
                item.gameObject.layer = HPVR.II;
            }

            //set item to currently holding
            if (item != null && IKInteraction.Singleton != null)
            {
                //dont work? item name is here, but we dont get a trigger from anyone

                //MelonLogger.Msg("currently holding " + item.DisplayName);
                PlayerCharacter.Player.OnItemGrabbed();
                item.OnPlayerGrabbed();
                //this one actually is taking into inventory took, so it removes all IK
                //IKInteraction.Singleton.OnPlayerTook(item);
                //Reactions.BroadcastToVicinityAndSightCharacters(PlayerCharacter.Player, new()
                //{

                //    ReactionType = Il2CppEekEvents.ReactionTypes.PlayerGrabsItem,
                //    Reactee = PlayerCharacter.Player.Name
                //});
                //ReactionHandler.PerformEventTriggers("Player", PlayerCharacter.Player, Il2CppEekEvents.EventTypes.PlayerGrabsItem, item.name);

                //        //for hpvr we need to do:
                //        //Reactions.Broadcast(new(type = playergrabsitem/playerreleasesitem, key = itemname, rectee = player, option = 0)
                IKInteraction.Singleton._interaction = item.interaction;
                IKInteraction.Singleton._CurrentlyHolding_k__BackingField = item;
                //IKInteraction.Singleton.CurrentlyHolding = item;
                IKInteraction.Singleton._grabbed = false;
                IKInteraction.Singleton.IsGrabbing = true;
                IKInteraction.Singleton._throwTarget = item.gameObject;
                item.isHeldNow = true;
                // reation is broadcast correctly, and characters react. but story does not. 
                Reactions.Broadcast(new() { ReactionType = Il2CppEekEvents.ReactionTypes.PlayerGrabsItem, Key = item.name, Reactee = "Player", Option = 0 });
                //seems we are setting everything correctly, but the game is overwriting the currently holding and stuff.
                if (hand.handType == SteamVRInputSources.LeftHand)
                {
                    item.leftHandAttached = true;
                }
                else
                {
                    item.rightHandAttached = true;
                }
            }
            if (rigidbody != null)
            {
                rigidbody.useGravity = true;
            }
        }

        //-------------------------------------------------
        // Called when this GameObject becomes attached to the hand
        //-------------------------------------------------
        private void OnAttachedToHand(Hand hand)
        {
            MelonLogger.Msg($"Attached {name}: {hand.name}");
        }

        //-------------------------------------------------
        // Called when this GameObject is detached from the hand
        //-------------------------------------------------
        private void OnDetachedFromHand(Hand hand)
        {
            MelonLogger.Msg($"Detached {name}: {hand.name}");
        }

        //-------------------------------------------------
        // Called every Update() while this GameObject is attached to the hand
        //-------------------------------------------------
        private void HandAttachedUpdate(Hand hand)
        {
            speed = gameObject.transform.position - oldPos;
            angularSpeed = gameObject.transform.eulerAngles - oldRot;
            oldPos = gameObject.transform.position;
            oldRot = gameObject.transform.eulerAngles;
            if (item != null)
            {
                IKInteraction.Singleton._interaction = item.interaction;
                IKInteraction.Singleton._CurrentlyHolding_k__BackingField = item;
                //IKInteraction.Singleton.CurrentlyHolding = item;
                IKInteraction.Singleton._grabbed = false;
                IKInteraction.Singleton.IsGrabbing = true;
                IKInteraction.Singleton._throwTarget = item.gameObject;
                item.isHeldNow = true;

                //works
                if (SteamVRActions.hpvr_InteractUI.GetStateDown(hand.handType))
                {
                    //MelonLogger.Msg($"directly taking {name} into inventory");
                    hand.DetachObject(gameObject);
                    hand.HoverUnlock(interactable);
                    item.OnChooseInteraction("Take");
                    if (item != null && IKInteraction.Singleton != null)
                    {
                        IKInteraction.Singleton._CurrentlyHolding_k__BackingField = null!;
                        IKInteraction.Singleton._grabbed = false;
                        IKInteraction.Singleton._throwTarget = null;
                        IKInteraction.Singleton.IsGrabbing = false;
                        IKInteraction.Singleton._interaction = null;
                        item.leftHandAttached = false;
                        item.rightHandAttached = false;
                        item.isHeldNow = false;
                        item.OnPlayerReleased();
                    }
                    return;
                }
            }
            TryEndGrab(hand);
        }

        private void TryEndGrab(Hand hand)
        {
            bool isGrabEnding = hand.IsGrabEnding(gameObject);
            if (isGrabEnding)
            {
                // Detach this object from the hand
                hand.DetachObject(gameObject);

                // Call this to undo HoverLock
                hand.HoverUnlock(interactable);

                //add speed and rotation when letting to to keep physics
                //MelonLogger.Msg($"let go of {gameObject.name} with speed: {speed.x} {speed.y} {speed.z}");
                if (rigidbody != null)
                {
                    try
                    {
                        rigidbody.velocity = speed / Time.deltaTime;
                        rigidbody.angularVelocity = angularSpeed / Time.deltaTime;
                    }
                    catch (Exception e)
                    {
                        MelonLogger.Msg("Exception during item throw " + e);
                    }
                }
                //remove item from currently holding
                if (item != null && IKInteraction.Singleton != null)
                {
                    IKInteraction.Singleton._CurrentlyHolding_k__BackingField = null!;
                    IKInteraction.Singleton._grabbed = false;
                    IKInteraction.Singleton._throwTarget = null;
                    IKInteraction.Singleton.IsGrabbing = false;
                    item.leftHandAttached = false;
                    item.rightHandAttached = false;
                    item.isHeldNow = false;
                    Reactions.Broadcast(new() { ReactionType = Il2CppEekEvents.ReactionTypes.PlayerReleasesItem, Key = item.name, Reactee = "Player", Option = 0 });
                    //todo (later) investigate more 
                    if (rigidbody?.velocity.sqrMagnitude > 0.1f)
                    {
                        item.ThrownWithForce = 200;
                    }
                }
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
