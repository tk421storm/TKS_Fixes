using RimWorld;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    //Intimacy - Friends n' Lovers removes vanilla's JobGiver_DoLovin from the think trees, so a couple sharing a bed never has
    //lovin' there: Intimacy's own intimacy jobs are only planned while a pawn is awake and choosing what to do. Patches/
    //Intimacy_InBedLovin.xml puts this back in its old place, under the "chance per hour" lovin' node for pawns lying down, so
    //vanilla's in-bed lovin' (and Psychology's frequency for it) works again. Whether it fills Intimacy's need is up to Intimacy.
    public class JobGiver_DoLovinInBed : JobGiver_DoLovin
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!TksFixesMod.settings.inBedLovin)
            {
                return null;
            }
            return base.TryGiveJob(pawn);
        }
    }
}
