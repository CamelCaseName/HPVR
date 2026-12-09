using HarmonyLib;
using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Interaction;
using UnityEngine;

namespace HPVR.Gameplay.Patches
{
#if !VR_DISABLED
    [HarmonyPatch(typeof(InteractionManager), nameof(InteractionManager.FixedUpdate))]
#endif
    internal static class Patcher
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Called via reflection")]
        private static bool Prefix()
        {
            if (InteractionManager.Singleton == null
                || InteractionManager.Singleton.Text == null
                || InteractionManager.Singleton.Image == null
                || PlayerCharacter.Player == null
                || Camera.main == null
                || Camera.main.transform == null
                || !HPVR.Enabled)
            {
                return true;
            }

            var interactive = InteractionManager.Singleton._focusedItemInteraction;
            if (interactive == null)
            {
                return false;
            }

            string? text = TranslationManager.TranslateByText(interactive.DisplayName);
            if (text != InteractionManager.Singleton._goalText)
            {
                InteractionManager.Singleton.ResetNameDelay();
                //MelonLogger.Msg("reset name delay");
            }

            InteractionManager.Singleton._goalText = text;
            //MelonLogger.Msg("set text");

            if (text != null
                && text != string.Empty
                && InteractionManager.Singleton._currentCharacter < text.Length)
            {
                InteractionManager.Singleton._currentCharacter++;
                //MelonLogger.Msg("advanced character");
            }

            return false;
        }
    }
}