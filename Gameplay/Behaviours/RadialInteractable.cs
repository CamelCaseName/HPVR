using HPVR.UI;
using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Interaction;
using Il2CppEekEvents.Helper;
using Il2CppEekUI;
using Il2CppInterop.Runtime.Injection;
using MelonLoader;
using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class RadialInteractable : MonoBehaviour
    {

        private static Transform? radialCanvas;
        private Interactable? interactable = null;
        private InteractiveItem? interactiveItem = null;
        private bool wasInteractedWithThisFrame;

        //-------------------------------------------------
        protected virtual void Awake()
        {
            interactable = this.GetComponent<Interactable>();
            interactiveItem = this.GetComponent<InteractiveItem>();
            interactable.HandHoverUpdate += HandHoverUpdate;
            interactable.OnHandHoverBegin += OnHandHoverBegin;
            interactable.OnHandHoverEnd += OnHandHoverEnd;
        }

        //-------------------------------------------------
        // Called when a Hand starts hovering over this object
        //-------------------------------------------------
        private void OnHandHoverBegin(Hand hand, Vector2 pos, bool posIsValid)
        {
            if (!RadialMenu.Singleton.IsShowing)
            {
                //MelonLogger.Msg("radial not visible, updating item:");
                InteractionManager.Singleton.CurrentFocusedItem = interactiveItem;
                InteractiveItem.ActiveItem = interactiveItem;
                //RadialMenu.Singleton._lastInteractedItem = interactiveItem;
            }
        }

        //-------------------------------------------------
        // Called when a Hand stops hovering over this object
        //-------------------------------------------------
        private void OnHandHoverEnd(Hand hand)
        {
            if (!RadialMenu.Singleton.IsShowing)
            {
                InteractionManager.Singleton.CurrentFocusedItem = null;
                InteractiveItem.ActiveItem = null;
                RadialMenu.Singleton._lastInteractedItem = null;
            }
        }

        //-------------------------------------------------
        // Called every Update() while a Hand is hovering over this object
        //-------------------------------------------------
        private void HandHoverUpdate(Hand hand, Vector2 pos, bool posIsValid)
        {
            if (interactable == null || interactiveItem == null || hand.uiInteractAction == null)
            {
                MelonLogger.Msg("interactable on " + name + " == null!!");
                enabled = false;
                return;
            }
            //we only want laser interaction 
            if (interactable.WasSetByHand || wasInteractedWithThisFrame)
            {
                return;
            }

            wasInteractedWithThisFrame = true;
            Interactable? lastInteract = null;
            Vector3 point = Vector3.zero;
            if (hand.handType == SteamVRInputSources.LeftHand)
            {
                lastInteract = Laser.LeftLaser.pointingAt;
                point = Laser.LeftLaser.LastHit.point;
            }
            else if (hand.handType == SteamVRInputSources.RightHand)
            {
                lastInteract = Laser.RightLaser.pointingAt;
                point = Laser.RightLaser.LastHit.point;
            }
            //MelonLogger.Msg(name + ": " + hand.name + " hovering over " + gameObject.name + " - " + lastInteract?.name);

            if (lastInteract?.name == name && hand.uiInteractAction.GetStateDown(hand.handType) && !GameManager.Singleton.IsGameOver)
            {
                ToggleRadial(point, interactiveItem);

                //MelonLogger.Msg("toggled radial on");
            }
        }

        public static void ToggleRadial(Vector3 point, InteractiveItem item)
        {
            MelonLogger.Msg("toggling radial on for " + item.name);
            bool alreadyOpen = InteractionManager.Singleton.CurrentFocusedItem == item;
            InteractionManager.Singleton.CurrentFocusedItem = item;
            InteractiveItem.ActiveItem = item;
            RadialMenu.Singleton._lastInteractedItem = item;
            //if its already showing toggle twice to turn off and on again
            //but only do it if it is not our own item
            if (RadialMenu.Singleton.IsShowing && !alreadyOpen)
            {
                RadialMenu.Singleton.Toggle();
            }
            RadialMenu.Singleton.Toggle();
            SetRadialPos(point);
            return;
        }

        internal static void SetRadialPos(Vector3 point)
        {
            //only done once
            radialCanvas ??= GameObject.Find("RadialMenuCanvas").GetComponent<Canvas>()?.transform;

            if (radialCanvas == null)
            {
                radialCanvas = GameObject.Find("RadialMenuCanvas").GetComponent<Canvas>()?.transform;
                MelonLogger.Msg("didnt find radialcanvas");
                return;
            }

            Transform? camera = SteamVRCamera.instance?.transform;
            if (camera is null)
            {
                return;
            }
            if (point != Vector3.zero)
            {
                radialCanvas.position = point + camera.rotation * Vector3.forward * -0.3f;
            }
            else
            {
                radialCanvas.position = camera.position + camera.rotation * Vector3.forward * 1.4f;
            }
            //invert distance else it shows flipped
            radialCanvas.eulerAngles = new(camera.eulerAngles.x, camera.eulerAngles.y, 0);
        }

        protected virtual void Update()
        {
            wasInteractedWithThisFrame = false;
        }
    }
}
