using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using TKS_Fixes;
using Verse;
using Verse.AI;
using Verse.AI.Group;

//from Animals Move On. The map component keeps that mod's namespace and class name so saves made with it keep each
//animal's arrival time; under a new name the save's data would be dropped and every herd would wait out the minimum
//time again
namespace TKS_AnimalsMoveOn
{
    //when each wild animal on this map was first seen here, so long-time residents can be told apart. Tracks even with the
    //setting off, so turning it back on doesn't restart the clock
    public class MapComponent_TimeOnMap : MapComponent
    {
        //checked once an in-game hour; arrival times are accurate to within that
        private const int CheckInterval = 2500;

        //thingIDNumber -> tick first seen on this map
        private Dictionary<int, int> firstSeenTicks = new Dictionary<int, int>();

        public MapComponent_TimeOnMap(Map map) : base(map)
        {
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % CheckInterval != 0)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            HashSet<int> present = new HashSet<int>();
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn pawn = allPawns[i];
                if (pawn.Faction == null && pawn.RaceProps.Animal)
                {
                    present.Add(pawn.thingIDNumber);
                    if (!firstSeenTicks.ContainsKey(pawn.thingIDNumber))
                    {
                        firstSeenTicks[pawn.thingIDNumber] = now;
                    }
                }
            }

            //animals that died, left, or were tamed; one released back to the wild starts over
            List<int> gone = new List<int>();
            foreach (int id in firstSeenTicks.Keys)
            {
                if (!present.Contains(id))
                {
                    gone.Add(id);
                }
            }
            foreach (int id in gone)
            {
                firstSeenTicks.Remove(id);
            }
        }

        //ticks this animal has been on the map; 0 if it arrived since the last check
        public int TicksOnMap(Pawn pawn)
        {
            if (firstSeenTicks.TryGetValue(pawn.thingIDNumber, out int firstSeen))
            {
                return Find.TickManager.TicksGame - firstSeen;
            }
            return 0;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref firstSeenTicks, "firstSeenTicks", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && firstSeenTicks == null)
            {
                firstSeenTicks = new Dictionary<int, int>();
            }
        }
    }
}

namespace TKS_Fixes
{
    public static class MoveOnUtility
    {
        public static int TicksOnMap(Pawn pawn)
        {
            TKS_AnimalsMoveOn.MapComponent_TimeOnMap timeOnMap = pawn.Map.GetComponent<TKS_AnimalsMoveOn.MapComponent_TimeOnMap>();
            return timeOnMap == null ? 0 : timeOnMap.TicksOnMap(pawn);
        }

        public static bool OnMapLongEnough(Pawn pawn)
        {
            return TicksOnMap(pawn) >= TksFixesMod.settings.minYearsOnMap * GenDate.TicksPerYear;
        }

        //a wild animal that can lead or join a herd leaving the map
        public static bool IsFreeWildAnimal(Pawn pawn)
        {
            return pawn.Spawned
                && pawn.Faction == null
                && pawn.RaceProps.Animal
                && !pawn.Downed
                && !pawn.InMentalState
                && pawn.GetLord() == null;
        }

        //every free wild animal of the leader's kind within herdRadius of the leader or of another herd member
        public static List<Pawn> FindHerd(Pawn leader)
        {
            List<Pawn> candidates = new List<Pawn>();
            IReadOnlyList<Pawn> allPawns = leader.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn other = allPawns[i];
                if (other != leader && other.def == leader.def && IsFreeWildAnimal(other))
                {
                    candidates.Add(other);
                }
            }

            List<Pawn> herd = new List<Pawn>();
            if (candidates.Count == 0)
            {
                return herd;
            }

            float radiusSquared = TksFixesMod.settings.herdRadius * TksFixesMod.settings.herdRadius;
            Queue<Pawn> toVisit = new Queue<Pawn>();
            toVisit.Enqueue(leader);
            while (toVisit.Count > 0)
            {
                Pawn current = toVisit.Dequeue();
                for (int i = candidates.Count - 1; i >= 0; i--)
                {
                    if ((candidates[i].Position - current.Position).LengthHorizontalSquared <= radiusSquared)
                    {
                        herd.Add(candidates[i]);
                        toVisit.Enqueue(candidates[i]);
                        candidates.RemoveAt(i);
                    }
                }
            }
            return herd;
        }

        //the reachable map edge closest to the leader (vanilla's fleeing exit finder; animals don't bash doors)
        public static bool TryFindClosestExit(Pawn leader, out IntVec3 exitCell)
        {
            return RCellFinder.TryFindBestExitSpot(leader, out exitCell, TraverseMode.ByPawn, canBash: false);
        }

        //send the leader and its herd off the map near exitCell, the same way vanilla herd migrations leave
        public static void MoveOn(Pawn leader, IntVec3 exitCell)
        {
            List<Pawn> herd = FindHerd(leader);

            //herd members that can't walk to the exit stay behind, rather than sitting in a lord forever
            herd.RemoveAll(member => !member.CanReach(exitCell, PathEndMode.OnCell, Danger.Deadly));

            List<Pawn> group = new List<Pawn>(herd);
            group.Add(leader);
            LordMaker.MakeNewLord(null, new LordJob_ExitMapNear(exitCell, LocomotionUrgency.Walk), leader.Map, group);

            //wake the herd up and get it moving now; the leader's own job is handled by the caller
            foreach (Pawn member in herd)
            {
                member.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }

            if (TksFixesMod.settings.showHerdMessage && herd.Count > 0)
            {
                Messages.Message("TKSFixesHerdMessage".Translate(leader.kindDef.GetLabelPlural()).CapitalizeFirst(), new LookTargets(group), MessageTypeDefOf.NeutralEvent);
            }
        }
    }

    //vanilla wild animals leave on their own (randomly, wrong season, starving, timed out); make the rest of the herd go too
    [HarmonyPatch(typeof(JobGiver_ExitMap), "TryGiveJob")]
    public static class Patch_HerdsMoveOn
    {
        public static void Postfix(JobGiver_ExitMap __instance, Pawn pawn, Job __result)
        {
            //only walking exits: flying animals fly off alone, and dig jobs are a step on the way rather than the exit itself
            if (__result == null || !__result.exitMapOnArrival || !(__instance is JobGiver_ExitMapRandom) || !TksFixesMod.settings.herdsMoveOn)
            {
                return;
            }
            if (!MoveOnUtility.IsFreeWildAnimal(pawn))
            {
                return;
            }
            if (TksFixesMod.settings.onlyWhenEcosystemFull && !pawn.Map.wildAnimalSpawner.AnimalEcosystemFull)
            {
                return;
            }
            //newcomers leave alone, the vanilla way
            if (!MoveOnUtility.OnMapLongEnough(pawn))
            {
                return;
            }
            //head for the closest edge instead of vanilla's random one; keep vanilla's if the search finds nothing reachable
            if (MoveOnUtility.TryFindClosestExit(pawn, out IntVec3 exitCell))
            {
                __result.targetA = exitCell;
            }
            MoveOnUtility.MoveOn(pawn, __result.targetA.Cell);
        }
    }

    //dev mode button on wild animals to send them and their herd off the map now
    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    public static class Patch_HerdsMoveOnGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, Pawn __instance)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                yield return gizmo;
            }

            if (!Prefs.DevMode || !TksFixesMod.settings.herdsMoveOn || !MoveOnUtility.IsFreeWildAnimal(__instance))
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DEV: Move on",
                defaultDesc = "Send this animal and its herd off the map, however long it has been here.\n\nOn this map for "
                    + MoveOnUtility.TicksOnMap(__instance).ToStringTicksToPeriod() + ".",
                action = delegate
                {
                    if (!MoveOnUtility.TryFindClosestExit(__instance, out IntVec3 exitCell))
                    {
                        Messages.Message("No reachable map edge for " + __instance.LabelShort, MessageTypeDefOf.RejectInput, historical: false);
                        return;
                    }
                    MoveOnUtility.MoveOn(__instance, exitCell);
                    __instance.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            };
        }
    }
}
