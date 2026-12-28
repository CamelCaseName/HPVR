//using Il2Cpp;
//using Il2CppEekCharacterEngine;
//using Il2CppEekCharacterEngine.Components;
//using Il2CppEekCharacterEngine.Events;
//using Il2CppInterop.Runtime.InteropTypes.Arrays;
//using MelonLoader;

//namespace HPVR.Gameplay.Patches
//{
//    [HarmonyLib.HarmonyPatch(typeof(CharacterBase), nameof(CharacterBase.SendEvent), typeof(int), typeof(ComponentTypes), typeof(bool), typeof(Il2CppReferenceArray<Il2CppSystem.Object>))]
//    public static class Patch1
//    {
//        public static void Prefix(CharacterBase __instance, int type, ComponentTypes to, Il2CppReferenceArray<Il2CppSystem.Object> data)
//        {
//            foreach (var obj in data)
//            {
//                MelonLogger.Msg($"{__instance.name} {(CEvents)type}: {to} -> {obj.GetIl2CppType().Name}|{obj.ToString()}");
//            }
//        }

//        //we send the player the attack(60) cevent with an int32 as the data. should be 0x4b
//        //then we invoke the player onplayerattacking delegate
//        //then the player is set to not crouch
//        //and then lastly we should deduct the energy for that hit
//        /*                                          
//*  switch(skillLevel) {
//        case 0:
//        case 1:
//        case 2:
//        case 3:
//          attackCost = 2.0;
//          break;
//        case 4:
//        case 5:
//          attackCost = 3.0;
//          break;
//        case 6:
//        case 7:
//          attackCost = 4.0;
//          break;
//        default:
//          attackCost = 8.0;
//        }
//        (__this->fields)._EnergyPoints_k__BackingField =
//            (__this->fields)._EnergyPoints_k__BackingField -
//            attackCost;*/

//        //we maybe also have to set the player playerattackOnsetcrosshairNPC to the npc we hit.
//    }

//    [HarmonyLib.HarmonyPatch(typeof(CCombat), nameof(CCombat.HandleCEvent), typeof(CEvent))]
//    public static class Patch2
//    {
//        public static void Prefix(CCombat __instance, CEvent e)
//        {
//            MelonLogger.Msg($"{__instance.Character.name} -> {(CEvents)e.Type}|{e.From}|{e.To}| {e.Data.Count} data points:");
//            foreach (var obj in e.Data._data)
//            {
//                MelonLogger.Msg($"    {obj.key.Name} | {obj.value.ToString()}");
//            }
//        }
//    }

//    //[HarmonyLib.HarmonyPatch(typeof(Reactions), nameof(Reactions.Broadcast))]
//    //public static class Patch3
//    //{
//    //    public static void Prefix(ReactionData data)
//    //    {
//    //        //for hpvr we need to do:
//    //        //Reactions.Broadcast(new(type = playergrabsitem/playerreleasesitem, key = itemname, rectee = player, option = 0)
//    //        MelonLogger.Msg($"Reaction broadcast: {data.ReactionType}|{data.Key}|{data.Key2}|{data.Option}|{data.Reactor}|{data.Reactee}");
//    //    }
//    //}

//    //[HarmonyLib.HarmonyPatch(typeof(Reactions), nameof(Reactions.BroadcastToVicinityAndSightCharacters))]
//    //public static class Patch4
//    //{
//    //    public static void Prefix(Character reactee, ReactionData data)
//    //    {
//    //        MelonLogger.Msg($"{reactee?.name} broadcast: {data.ReactionType}|{data.Key}|{data.Key2}|{data.Option}|{data.Reactor}|{data.Reactee}");
//    //    }
//    //}
//}
