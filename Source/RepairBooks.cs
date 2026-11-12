using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //the "repair books" bill itself is an XML patch (Patches/MendAndRecycle_RepairBooks.xml), added only when Mend & Recycle is
    //loaded. XML can't read mod settings, so when the setting is off it's taken back off its benches here. This runs before Mend &
    //Recycle's end-of-loading setup, so its "no mending table" option still moves the bill along with its own recipes.
    //Changing the setting needs a restart.
    [StaticConstructorOnStartup]
    public static class RepairBooks
    {
        private static readonly AccessTools.FieldRef<ThingDef, List<RecipeDef>> allRecipesCachedRef =
            AccessTools.FieldRefAccess<ThingDef, List<RecipeDef>>("allRecipesCached");

        static RepairBooks()
        {
            if (TksFixesMod.settings.repairBooks)
            {
                return;
            }

            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("TKS_RepairBooks");
            if (recipe == null)
            {
                return;
            }

            if (recipe.recipeUsers != null)
            {
                foreach (ThingDef bench in recipe.recipeUsers)
                {
                    //rebuilt from recipes and recipeUsers the next time it's asked for
                    allRecipesCachedRef(bench) = null;
                }
                recipe.recipeUsers.Clear();
            }
        }
    }

    //Books in a bookcase aren't spawned; they sit in the bookcase's container. Vanilla's bill search looks inside bookcases, so a
    //repair books bill gets a book from one, but Mend & Recycle's job walks to and picks up its ingredient with the container options
    //off (GotoThing canGotoSpawnedParent, StartCarryThing canTakeFromInventory). The job then fails the moment it heads for the book,
    //the bill hands out the same job again, and the pawn hits "started 10 jobs in one tick".
    //Swaps those two toils for the same ones with the container options on, as vanilla's own bill job uses them.
    [HarmonyPatch]
    public static class Patch_MendTakeFromBookcase
    {
        public static bool Prepare()
        {
            return ModsConfig.IsActive("dd.unofficial.notfood.MendAndRecycle") && TargetMethod() != null;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method("MendAndRecycle.JobDriver_DoBill:MakeNewToils");
        }

        public static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result)
        {
            bool swapGoto = TksFixesMod.settings.repairBooks;
            bool swapCarry = swapGoto;
            foreach (Toil toil in __result)
            {
                if (swapGoto && toil.debugName == "GotoThing")
                {
                    //the first GotoThing is the walk to the ingredient (TargetIndex.B); the later ones go to the bench and storage
                    swapGoto = false;
                    yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch, canGotoSpawnedParent: true);
                }
                else if (swapCarry && toil.debugName == "StartCarryThing")
                {
                    swapCarry = false;
                    yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: false, subtractNumTakenFromJobCount: false,
                        failIfStackCountLessThanJobCount: false, reserve: true, canTakeFromInventory: true);
                }
                else
                {
                    yield return toil;
                }
            }
        }
    }
}
