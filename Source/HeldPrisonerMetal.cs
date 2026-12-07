using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //Alpha Genes + Capture Expansion: Capture Expansion keeps a prisoner held in a restraint chair (or other holding platform) inside
    //the building, off the map, and points every warden work giver at that prisoner. Alpha Genes' "deliver metal" job then checks
    //IsInPrisonCell(prisoner.Position, prisoner.Map) with no map and throws, for every held prisoner, each time a warden looks for
    //work. A prisoner that isn't on the map gets no metal job, which is what Alpha Genes itself decides a few lines later: held
    //prisoners are hand-fed (Capture Expansion makes ShouldBeFed true), and Alpha Genes skips prisoners who should be fed.
    [HarmonyPatch]
    public static class Patch_HeldPrisonerMetal
    {
        private static MethodBase target;

        public static bool Prepare()
        {
            target = AccessTools.Method("AlphaGenes.WorkGiver_Warden_DeliverMetal:JobOnThing");
            return target != null;
        }

        public static MethodBase TargetMethod() => target;

        public static bool Prefix(Thing t, ref Job __result)
        {
            if (!TksFixesMod.settings.heldPrisonerMetal || !(t is Pawn prisoner) || prisoner.Spawned)
            {
                return true;
            }
            __result = null;
            return false;
        }
    }
}
