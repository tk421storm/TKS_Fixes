using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //vanilla bug: while a pawn lies in bed, the think tree asks each queued job whether it could start "in bed". For a queued
    //lay down job that asks GetBedSleepingSlotPosFor about the job's bed, which logs "Could not find good sleeping slot position"
    //when that bed is full and the pawn neither owns it nor is in it. Common Sense queues exactly that (clean, then lie down in
    //the medbay bed), and the pawn may be asleep in its own bed by the time it's checked. A pawn with no slot in that bed isn't
    //in it, so answer false without asking; the queued job then runs normally once the pawn is up.
    [HarmonyPatch(typeof(JobInBedUtility), nameof(JobInBedUtility.InBedOrRestSpotNow))]
    public static class Patch_QueuedBedSlot
    {
        public static bool Prefix(Pawn pawn, LocalTargetInfo bedOrRestSpot, ref bool __result)
        {
            if (!TksFixesMod.settings.queuedBedSlot || !(bedOrRestSpot.Thing is Building_Bed bed) || pawn == null
                || bed.AnyUnoccupiedSleepingSlot || bed.IsOwner(pawn))
            {
                return true;
            }

            for (int i = 0; i < bed.SleepingSlotsCount; i++)
            {
                if (bed.GetCurOccupant(i) == pawn)
                {
                    return true;
                }
            }

            __result = false;
            return false;
        }
    }
}
