using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //extracting a skull adds MissingBodyPart to the head, and the apparel tracker then
    //removes anything worn only on the head without dropping it, so it leaves the game.
    //drop that gear on the floor first, the same way stripping the corpse would
    [HarmonyPatch(typeof(JobDriver_ExtractSkull), "MakeNewToils")]
    public static class ExtractSkull_DropHeadgear
    {
        static IEnumerable<Toil> Postfix(IEnumerable<Toil> toils, JobDriver_ExtractSkull __instance)
        {
            //hold each toil back by one, so the drop goes in just before the last (head removal) toil
            Toil pending = null;
            foreach (Toil toil in toils)
            {
                if (pending != null)
                    yield return pending;
                pending = toil;
            }
            if (pending != null)
            {
                yield return Toils_General.Do(() => DropHeadgear(__instance));
                yield return pending;
            }
        }

        static void DropHeadgear(JobDriver_ExtractSkull driver)
        {
            if (!TksFixesMod.settings.dropSkullHeadgear)
                return;
            if (!(driver.job.targetA.Thing is Corpse corpse) || !corpse.Spawned)
                return;
            Pawn dead = corpse.InnerPawn;
            if (dead?.apparel == null)
                return;
            List<BodyPartRecord> notMissing = dead.health.hediffSet.GetNotMissingParts().ToList();
            BodyPartRecord head = notMissing.FirstOrDefault(p => p.def == BodyPartDefOf.Head);
            if (head == null)
                return;

            //the parts left once the head and everything under it is gone - same rule as ApparelUtility.HasPartsToWear
            List<BodyPartRecord> remaining = notMissing.Where(p => !IsUnder(p, head)).ToList();
            foreach (Apparel ap in dead.apparel.WornApparel.ToList())
            {
                bool keepsAPart = ap.def.apparel.bodyPartGroups.Any(g => remaining.Any(p => p.IsInGroup(g)));
                if (!keepsAPart)
                    dead.apparel.TryDrop(ap, out _, corpse.PositionHeld, forbid: false);
            }
        }

        static bool IsUnder(BodyPartRecord part, BodyPartRecord ancestor)
        {
            for (BodyPartRecord p = part; p != null; p = p.parent)
                if (p == ancestor)
                    return true;
            return false;
        }
    }
}
