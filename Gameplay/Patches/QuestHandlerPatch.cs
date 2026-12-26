using HarmonyLib;
using Il2CppHouseParty.Interface;
using MelonLoader;
using UnityEngine;

namespace HPVR.Gameplay.Patches
{
    [HarmonyPatch(typeof(QuestHandler._ShowPopup_d__21), nameof(QuestHandler._ShowPopup_d__21.MoveNext))]

    internal class QuestHandlerPatch
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Called via reflection")]
        private static void Postfix(QuestHandler._ShowPopup_d__21 __instance)
        {
            try
            {
                //int i = 0;
                foreach (var quest in __instance.__4__this._displays)
                {
                    //MelonLogger.Msg("fiing quest prefab " + quest.RectTransform.name);
                    //quest.RectTransform.transform.localPosition = new(0, -100 * i, 0);
                    quest.RectTransform.transform.localEulerAngles = Vector3.zero;
                    //quest.RectTransform.pivot = new(1, 1.5 -f);
                    var title = quest.RectTransform.transform.GetChild(0);
                    title.localEulerAngles = new(0, 180, 0);
                    //title.localPosition = new(80, 20, 0);
                    title.localScale = Vector3.one;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(ex);
            }
        }
    }

    //[HarmonyPatch(typeof(QuestHandler), nameof(QuestHandler.ShowPopup))]

    //internal class QuestHandlerPatch2
    //{
    //    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Called via reflection")]
    //    private static void Postfix(QuestHandler __instance)
    //    {
    //        try
    //        {
    //            int i = 0;
    //            foreach (var quest in __instance._displays)
    //            {
    //                //MelonLogger.Msg("fiing quest prefab " + quest.RectTransform.name);
    //                quest.RectTransform.transform.localPosition = new(0, -100 * i, 0);
    //                quest.RectTransform.transform.localEulerAngles = Vector3.zero;
    //                var title = quest.RectTransform.transform.GetChild(0);
    //                title.localEulerAngles = new(0, 180, 0);
    //                title.localPosition = new(80, 20, 0);
    //                title.localScale = Vector3.one;
    //            }
    //        }
    //        catch (Exception ex)
    //        {
    //            MelonLogger.Error(ex);
    //        }
    //    }
    //}
}
