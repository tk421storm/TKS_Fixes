using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //vanilla: a strip order is a designation on the pawn, and dying despawns the pawn, which deletes it. The corpse that takes its
    //place has no order, and outside the home area it's forbidden as well. A pawn marked for stripping (a downed raider who then
    //bleeds out or is executed) carries the order over to the corpse, and the corpse is left unforbidden so it gets done.
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_StripAfterDeath
    {
        //the map the pawn had a strip order on, or null
        public static void Prefix(Pawn __instance, out Map __state)
        {
            __state = null;
            if (!TksFixesMod.settings.stripAfterDeath || __instance.Dead || !__instance.Spawned)
            {
                return;
            }
            Map map = __instance.Map;
            if (map.designationManager.DesignationOn(__instance, DesignationDefOf.Strip) != null)
            {
                __state = map;
            }
        }

        public static void Postfix(Pawn __instance, Map __state)
        {
            if (__state == null || !__instance.Dead)
            {
                return;
            }
            Corpse corpse = __instance.Corpse;
            if (corpse == null || !corpse.Spawned || corpse.Map != __state)
            {
                return;
            }

            corpse.SetForbidden(false, warnOnFail: false);
            if (StrippableUtility.CanBeStrippedByColony(corpse) && __state.designationManager.DesignationOn(corpse, DesignationDefOf.Strip) == null)
            {
                __state.designationManager.AddDesignation(new Designation(corpse, DesignationDefOf.Strip));
            }
        }
    }
}
