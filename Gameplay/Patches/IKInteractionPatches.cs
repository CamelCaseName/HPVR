using Il2CppEekCharacterEngine.Interaction;

namespace HPVR.Gameplay.Patches
{
    [HarmonyLib.HarmonyPatch(typeof(IKInteraction), nameof(IKInteraction.FullGrabThrowReset))]
    public static class IKPatch1
    {
        public static bool Prefix()
        {
            return false;
        }
    }
}
