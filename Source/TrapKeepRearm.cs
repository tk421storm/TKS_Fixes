using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //vanilla: a trap with auto-rearm on gets a blueprint for a new one when it's destroyed (an IED going off, a spike trap
    //breaking), anywhere on the map. But each newly built trap sets auto-rearm to "is it in the home area", so outside the home area
    //the rebuilt trap has it off again and is never rebuilt a second time.
    //Remembers the cells where an auto-rearm trap left a blueprint (saved with the map), and the trap built there gets auto-rearm
    //on again. Traps that never had auto-rearm on are unchanged.
    public class MapComponent_TrapKeepRearm : MapComponent
    {
        private const int CleanupInterval = 2500;

        //cell -> trap def whose rearm blueprint is waiting there
        private Dictionary<IntVec3, ThingDef> pending = new Dictionary<IntVec3, ThingDef>();

        private List<IntVec3> tmpCells;
        private List<ThingDef> tmpDefs;

        public MapComponent_TrapKeepRearm(Map map) : base(map)
        {
        }

        public static MapComponent_TrapKeepRearm For(Map map)
        {
            return map?.GetComponent<MapComponent_TrapKeepRearm>();
        }

        public void Remember(IntVec3 cell, ThingDef trapDef)
        {
            pending[cell] = trapDef;
        }

        //true (and forgotten) if a rearm blueprint for this trap was waiting on its cell
        public bool TakeRearm(Building_Trap trap)
        {
            if (pending.TryGetValue(trap.Position, out ThingDef def) && def == trap.def)
            {
                pending.Remove(trap.Position);
                return true;
            }
            return false;
        }

        public override void MapComponentTick()
        {
            if (pending.Count == 0 || Find.TickManager.TicksGame % CleanupInterval != 0)
            {
                return;
            }
            //forget cells whose blueprint was cancelled or replaced
            List<IntVec3> stale = null;
            foreach (KeyValuePair<IntVec3, ThingDef> entry in pending)
            {
                if (!TrapRearm.AwaitingBuild(map, entry.Key, entry.Value))
                {
                    (stale ?? (stale = new List<IntVec3>())).Add(entry.Key);
                }
            }
            if (stale != null)
            {
                foreach (IntVec3 cell in stale)
                {
                    pending.Remove(cell);
                }
            }
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref pending, "pendingTrapRearm", LookMode.Value, LookMode.Def, ref tmpCells, ref tmpDefs);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (pending == null)
                {
                    pending = new Dictionary<IntVec3, ThingDef>();
                }
                pending.RemoveAll(entry => entry.Value == null);
            }
        }
    }

    public static class TrapRearm
    {
        public static readonly AccessTools.FieldRef<Building_Trap, bool> autoRearm =
            AccessTools.FieldRefAccess<Building_Trap, bool>("autoRearm");

        //a player blueprint or frame for this trap on the cell
        public static bool AwaitingBuild(Map map, IntVec3 cell, ThingDef trapDef)
        {
            if (!cell.InBounds(map))
            {
                return false;
            }
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if ((t is Blueprint_Build || t is Frame) && t.def.entityDefToBuild == trapDef && t.Faction == Faction.OfPlayer)
                {
                    return true;
                }
            }
            return false;
        }
    }

    //runs after vanilla placed (or didn't place) the rearm blueprint for a destroyed trap
    [HarmonyPatch(typeof(Building_Trap), "CheckAutoRebuild")]
    public static class Patch_TrapRememberRearm
    {
        public static void Postfix(Building_Trap __instance, Map map)
        {
            if (!TksFixesMod.settings.trapKeepRearm || map == null || !TrapRearm.autoRearm(__instance)
                || !TrapRearm.AwaitingBuild(map, __instance.Position, __instance.def))
            {
                return;
            }
            MapComponent_TrapKeepRearm.For(map)?.Remember(__instance.Position, __instance.def);
        }
    }

    //after vanilla set auto-rearm from the home area, turns it back on for a trap rebuilt from a rearm blueprint
    [HarmonyPatch(typeof(Building_Trap), nameof(Building_Trap.SpawnSetup))]
    public static class Patch_TrapRestoreRearm
    {
        public static void Postfix(Building_Trap __instance, Map map, bool respawningAfterLoad)
        {
            if (respawningAfterLoad || __instance.BeingTransportedOnGravship || __instance.Faction != Faction.OfPlayer)
            {
                return;
            }
            MapComponent_TrapKeepRearm comp = MapComponent_TrapKeepRearm.For(map);
            //always take the entry so it doesn't linger; only rearm while the setting is on
            if (comp != null && comp.TakeRearm(__instance) && TksFixesMod.settings.trapKeepRearm)
            {
                TrapRearm.autoRearm(__instance) = true;
            }
        }
    }
}
