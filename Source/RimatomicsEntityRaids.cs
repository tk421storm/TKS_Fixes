using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //Rimatomics (1.6): ATOM threat detection hooks the spawn-center step of the edge/drop arrival modes, which every raid-type incident
    //goes through, including Anomaly's entity attacks (shamblers, gorehulks, devourers, chimeras, swarms). It holds back any hostile
    //one and later fires it as a plain RaidEnemy. A RaidEnemy for the Entities faction has no Combat group to build pawns from, so it
    //throws "has no usable PawnGroupMakers" (again on every retry) and the attack never comes. Rimatomics' 1.7 DLL already checks
    //this; on 1.6, raids whose faction has no Combat group are left alone (they arrive normally, without ATOM's early warning), and
    //such raids already in the queue are dropped.
    //Notes: Mods/Investigations/Rimatomics_EntitiesRaid.md
    public static class RimatomicsEntityRaids
    {
        public static bool CanRaid(Faction faction) =>
            faction?.def?.pawnGroupMakers == null || faction.def.pawnGroupMakers.Any(m => m.kindDef == PawnGroupKindDefOf.Combat);
    }

    [HarmonyPatch]
    public static class Patch_RimatomicsEntityRaids_Queue
    {
        private static MethodBase target;

        public static bool Prepare()
        {
            //only the 1.6 signature; the 1.7 one (with an IncidentDef) does its own check
            target = AccessTools.Method("Rimatomics.RimatomicsResearch:DonkeyRubarb", new[] { typeof(IncidentParms), typeof(bool).MakeByRefType() });
            return target != null;
        }

        public static MethodBase TargetMethod() => target;

        public static bool Prefix(IncidentParms parms)
        {
            return !TksFixesMod.settings.rimatomicsEntityRaids || RimatomicsEntityRaids.CanRaid(parms?.faction);
        }
    }

    [HarmonyPatch]
    public static class Patch_RimatomicsEntityRaids_Drop
    {
        private static MethodBase target;
        private static FieldInfo queueField;

        public static bool Prepare()
        {
            target = AccessTools.Method("Rimatomics.RimatomicsResearch:IncidentQueueTick");
            queueField = AccessTools.Field("Rimatomics.RimatomicsResearch:queuedIncidents");
            return target != null && queueField != null
                && AccessTools.Method("Rimatomics.RimatomicsResearch:DonkeyRubarb", new[] { typeof(IncidentParms), typeof(bool).MakeByRefType() }) != null;
        }

        public static MethodBase TargetMethod() => target;

        public static void Prefix(object __instance)
        {
            if (!TksFixesMod.settings.rimatomicsEntityRaids || Find.TickManager.TicksGame % 250 != 0 || !(queueField.GetValue(__instance) is IList queue))
            {
                return;
            }
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                FiringIncident fi = Traverse.Create(queue[i]).Property("FiringIncident").GetValue<FiringIncident>();
                if (fi?.def == IncidentDefOf.RaidEnemy && fi.parms != null && !RimatomicsEntityRaids.CanRaid(fi.parms.faction))
                {
                    Log.Message($"[tksFixes] Dropped a raid held by Rimatomics threat detection: {fi.parms.faction?.Name} can't send a regular raid.");
                    queue.RemoveAt(i);
                }
            }
        }
    }
}
