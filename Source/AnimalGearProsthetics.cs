using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //Animal Gear decides who can wear what in a postfix on HasPartsToWear: gear tagged "Animal" only for animals whose pawn kind is in
    //its tags (or "AnimalALL"), "AnimalCompatible" gear the same for animals, and no other apparel for animals. Prosthetic No Missing
    //Body Parts has its own postfix there that recomputes any "false" from the pawn's prosthetics, without knowing why it was false.
    //It runs after Animal Gear's, so a colonist with a bionic arm (or leg, hand, foot) passes for animal armor that covers the torso,
    //and goes on putting it back on. Runs last and applies Animal Gear's rules again. It only ever turns "can wear" into "can't", so
    //a missing limb replaced by a prosthetic still counts, as Prosthetic No Missing Body Parts intends.
    [HarmonyPatch(typeof(ApparelUtility), nameof(ApparelUtility.HasPartsToWear))]
    public static class Patch_AnimalGearProsthetics
    {
        public static bool Prepare()
        {
            return ModsConfig.IsActive("Dylan.AnimalGear") && ModsConfig.IsActive("mlie.prostheticnomissingbodyparts");
        }

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Pawn p, ThingDef apparel, ref bool __result)
        {
            if (!__result || !TksFixesMod.settings.animalGearProsthetics || p?.RaceProps == null)
            {
                return;
            }

            List<string> tags = apparel?.apparel?.tags;
            bool animal = p.RaceProps.Animal;
            if (tags != null && tags.Contains("Animal"))
            {
                __result = animal && FitsKind(p, tags);
            }
            else if (animal)
            {
                __result = tags != null && tags.Contains("AnimalCompatible") && FitsKind(p, tags);
            }
        }

        private static bool FitsKind(Pawn p, List<string> tags)
        {
            return (p.kindDef != null && tags.Contains(p.kindDef.defName)) || tags.Contains("AnimalALL");
        }
    }
}
