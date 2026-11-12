using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //vanilla only offers "rest until healed" on medical beds. offer it on the colonist's own bed too -
    //the rest-until-healed job itself works in any bed, this just adds the order
    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetFloatMenuOptions))]
    public static class Bed_RestUntilHealedInOwnBed
    {
        static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> options, Building_Bed __instance, Pawn myPawn)
        {
            foreach (FloatMenuOption option in options)
                yield return option;
            if (!TksFixesMod.settings.restInOwnBed)
                yield break;
            FloatMenuOption ownBed = OwnBedOption(__instance, myPawn);
            if (ownBed != null)
                yield return ownBed;
        }

        //same checks and job as Building_Bed.GetBedRestFloatMenuOption, with "medical" swapped for "owned by this pawn"
        static FloatMenuOption OwnBedOption(Building_Bed bed, Pawn pawn)
        {
            if (bed.Medical || bed.ForPrisoners || bed.Faction != Faction.OfPlayer)
                return null;
            if (!pawn.RaceProps.Humanlike || pawn.Drafted || !bed.OwnersForReading.Contains(pawn))
                return null;
            if (!HealthAIUtility.ShouldSeekMedicalRest(pawn))
            {
                if (pawn.health.surgeryBills.AnyShouldDoNow && !WorkGiver_PatientGoToBedTreatment.AnyAvailableDoctorFor(pawn))
                    return new FloatMenuOption("UseMedicalBed".Translate() + " (" + "NoDoctor".Translate() + ")", null);
                return new FloatMenuOption("UseMedicalBed".Translate() + " (" + "NotInjured".Translate() + ")", null);
            }
            Action action = delegate
            {
                if (!pawn.CanReserveAndReach(bed, PathEndMode.ClosestTouch, Danger.Deadly, bed.SleepingSlotsCount, -1, null, ignoreOtherReservations: true))
                    return;
                if (pawn.CurJobDef == JobDefOf.LayDown && pawn.CurJob.GetTarget(TargetIndex.A).Thing == bed)
                {
                    pawn.CurJob.restUntilHealed = true;
                }
                else
                {
                    Job job = JobMaker.MakeJob(JobDefOf.LayDown, bed);
                    job.restUntilHealed = true;
                    pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }
                pawn.mindState.ResetLastDisturbanceTick();
            };
            return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("UseMedicalBed".Translate(), action), pawn, bed,
                (bed.AnyUnoccupiedSleepingSlot ? "ReservedBy" : "SomeoneElseSleeping").CapitalizeFirst());
        }
    }
}
