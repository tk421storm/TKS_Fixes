using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //Vanilla only names a colony animal when it bonds with someone (RelationsUtility.TryDevelopBondRelation), and animals
    //below Intermediate trainability (cats, rabbits...) can never bond, so they stay "Cat 1", "Cat 2" forever. When such an
    //animal nuzzles a colonist, there's a chance the colonist names it, with the same name generator as a bond. Only animals
    //with no name or a numbered one; a name given by hand is never replaced. Intermediate and up keep vanilla's bond naming.
    [HarmonyPatch(typeof(InteractionWorker_Nuzzle), nameof(InteractionWorker_Nuzzle.Interacted))]
    public static class NuzzleNaming
    {
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            TksFixesSettings settings = TksFixesMod.settings;
            if (!settings.nuzzleNaming || initiator == null || recipient == null)
            {
                return;
            }
            Pawn animal = initiator;
            if (!animal.IsAnimal || animal.Faction != Faction.OfPlayer || (animal.Name != null && !animal.Name.Numerical))
            {
                return;
            }
            if (!recipient.IsColonist || !recipient.RaceProps.Humanlike)
            {
                return;
            }
            TrainabilityDef trainability = TrainableUtility.GetTrainability(animal);
            if (trainability != null && trainability.intelligenceOrder >= TrainabilityDefOf.Intermediate.intelligenceOrder)
            {
                return;
            }
            if (!Rand.Chance(settings.nuzzleNamingChance / 100f))
            {
                return;
            }
            string oldName = animal.LabelShort;
            animal.Name = PawnBioAndNameGenerator.GeneratePawnName(animal);
            Messages.Message("TKSFixesNuzzleNamed".Translate(recipient.LabelShort, oldName, animal.Name.ToStringFull,
                recipient.Named("HUMAN"), animal.Named("ANIMAL")), animal, MessageTypeDefOf.PositiveEvent);
        }
    }
}
