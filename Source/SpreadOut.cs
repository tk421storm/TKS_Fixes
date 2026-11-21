using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //from SpreadOut. In vanilla, pawns of the same side only block each other when both of their current jobs collide with pawns
    //(attacking, the combat wait, going to the nearest enemy). Raiders on any other job (wandering, walking up to trash a
    //building, travelling with their lord) walk through and stand on each other, then the moment they start a combat job the
    //path follower pops the stacked ones apart onto free cells: packs that "accordion" in and out during a fight.
    //Here, pawns of a faction hostile to the player block each other whatever their jobs, once both are near enemies
    //(anyCloseHostilesRecently, vanilla's own "in combat" check, refreshed every 100 ticks). Before that they still stack.
    //Runs only where vanilla said "not blocked", and applies vanilla's other rules for a blocking pawn.
    [HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.PawnBlockedBy))]
    public static class Patch_SpreadOut
    {
        //vanilla's private PawnsCanShareCellBecauseOfBodySize: a much smaller pawn can share a cell with a bigger one
        private static readonly Func<Pawn, Pawn, bool> canShareCellBecauseOfBodySize =
            AccessTools.MethodDelegate<Func<Pawn, Pawn, bool>>(
                AccessTools.Method(typeof(PawnUtility), "PawnsCanShareCellBecauseOfBodySize"));

        public static void Postfix(Pawn forPawn, Pawn other, bool collideOnlyWithStandingPawns, bool useId, ref bool __result)
        {
            //cheapest checks first: this runs for every pawn in the next cell of every moving pawn, every tick
            if (__result || other == null || other == forPawn || !TksFixesMod.settings.spreadOutInCombat)
            {
                return;
            }

            Faction faction = forPawn.Faction;
            if (faction == null || faction.IsPlayer || other.Faction != faction)
            {
                return;
            }

            //shamblers have their own collision rules in vanilla; ShouldCollideWithPawns covers the other pawn's
            //"near enemies" flag, downed, dead, shut down, psychologically invisible and kinds that never collide
            if (!forPawn.mindState.anyCloseHostilesRecently || forPawn.IsShambler || !PawnUtility.ShouldCollideWithPawns(other))
            {
                return;
            }

            if (!faction.HostileTo(Faction.OfPlayer))
            {
                return;
            }

            //vanilla's rules for a pawn that would block: when two pawns share a cell after stopping, only the one with the higher
            //ID moves off, unless the other is busy
            if (useId && forPawn.thingIDNumber < other.thingIDNumber && !other.stances.FullBodyBusyRecently)
            {
                return;
            }

            if (collideOnlyWithStandingPawns && (other.pather.MovingNow || (other.pather.Moving && other.pather.MovedRecently(60))))
            {
                return;
            }

            if (canShareCellBecauseOfBodySize(other, forPawn))
            {
                return;
            }

            __result = true;
        }
    }
}
