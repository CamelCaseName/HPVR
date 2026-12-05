using HarmonyLib;
using HPVR.Gameplay.Behaviours;
using Il2Cpp;
using Il2CppEekUI;
using MelonLoader;
using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.Gameplay.Patches
{
#if !VR_DISABLED
    [HarmonyPatch(typeof(InventoryUI), nameof(InventoryUI.PopulateList))]
#endif
    internal class InventoryUIListPatch
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Called via reflection")]
        private static void Postfix(ref RectTransform container)
        {
            var childs = container.GetComponentsInChildren<RectTransform>();
            foreach (var child in childs)
            {
                //MelonLogger.Msg($"{child.name} + {child.transform.position.x} + {child.transform.position.x}");
                child.transform.localEulerAngles = Vector3.zero;
            }

            //MelonLogger.Msg("ivnentory rect " + container.name);
            //MelonLogger.Msg("ivnentory rect " + container.parent?.name);
            //MelonLogger.Msg("ivnentory rect " + container.parent?.parent?.name);
            //MelonLogger.Msg("ivnentory rect " + container.parent?.parent?.parent?.name);
            //MelonLogger.Msg("ivnentory rect " + container.parent?.parent?.parent?.parent?.name);
            //MelonLogger.Msg("ivnentory rect " + container.parent?.parent?.parent?.parent?.parent?.name);
            if (container.parent?.parent?.parent?.parent?.parent?.name == "InventoryCanvas")
            {
                foreach (var act in container.GetComponentsInChildren<InventoryGamepadAction>())
                {
                    var maybe = act.GetComponent<InventoryInteractable>();
                    if (maybe == null)
                    {
                        act.gameObject.AddComponent<InventoryInteractable>();
                        var ui = act.gameObject.GetComponent<UIElement>();
                        if (ui is not null)
                        {
                            ui.enabled = false;
                        }
                    }
                }
            }
            //set pos here
            var canvas = InventoryUI.Singleton?.Canvas;

            if (canvas is null)
            {
                MelonLogger.Msg("didnt find inventory canvas");
                return;
            }

            Transform camera = SteamVRCamera.instance.transform;
            canvas.transform.position = camera.position + camera.rotation * Vector3.forward * 1.3f;
            canvas.transform.rotation = camera.rotation;
        }
    }
}
