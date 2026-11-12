using System.Collections.Generic;
using HarmonyLib;
using Verse;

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
}
