using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //HaulAIUtility.PawnCanAutomaticallyHaul: for a forbidden thing outside the pawn's allowed area, vanilla writes the job fail
    //reason with p.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap.Label. Hospitality makes InAllowedArea also hold guests
    //to their guest area, so a working guest with no area restriction of its own gets "outside the area" with a null area, and
    //throws (in CookFillHopper and anything else that hauls). For such a pawn and thing this answers "can't haul" first, with the
    //plain "forbidden" reason, as vanilla would have returned false there anyway. Colonists never get here.
    [HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.PawnCanAutomaticallyHaul))]
    public static class Patch_GuestHaulArea
    {
        public static bool Prepare()
        {
            return ModsConfig.IsActive("Orion.Hospitality");
        }

        public static bool Prefix(Pawn p, Thing t, ref bool __result)
        {
            if (!TksFixesMod.settings.guestHaulArea || p == null || t == null || p.Faction == Faction.OfPlayer
                || p.playerSettings?.EffectiveAreaRestrictionInPawnCurrentMap != null || !t.Spawned)
            {
                return true;
            }
            if (t.IsForbidden(p) && !t.Position.InAllowedArea(p))
            {
                JobFailReason.Is("ForbiddenLower".Translate());
                __result = false;
                return false;
            }
            return true;
        }
    }
}
