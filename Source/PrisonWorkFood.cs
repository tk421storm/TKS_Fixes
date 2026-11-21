using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //Prisoner Realism: a prison work area is usually part of the prison (a commons, from Prisoner Realism or Prison Commons, or a
    //cell), so vanilla treats food lying in it as the prisoners' and colonists won't haul it ("reserved for prisoners"). Crops the
    //prisoners harvest there, from hydroponics or a growing zone, then sit on the floor and rot. Lets colonists haul food out of a work
    //area room. In a room that also holds a prisoner bed (cells with no real doors, e.g. stall doors, share the work area's room),
    //only food on a cell painted as work area, and never a prepared meal, so meals wardens bring the prisoners stay where they are.
    //Vanilla checks social properness with (forPrisoner: false, animalsCare: true) only when hauling (HaulAIUtility and Toils_Haul's
    //pick-up-more), so eating and the rest are unchanged.
    [HarmonyPatch(typeof(SocialProperness), nameof(SocialProperness.IsSociallyProper),
        new[] { typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool) })]
    public static class Patch_PrisonWorkFood
    {
        private static Func<Map, Room, bool> roomIsWork;
        private static Func<Map, IntVec3, bool> isWorkCell;
        private static Func<bool> workEnabled;

        public static bool Prepare()
        {
            if (!ModsConfig.IsActive("Legator.PrisonerRealism"))
            {
                return false;
            }
            var roomIsWorkMethod = AccessTools.Method("PrisonerRealism.WorkAreaUtility:RoomIsWork", new[] { typeof(Map), typeof(Room) });
            var isWorkCellMethod = AccessTools.Method("PrisonerRealism.WorkAreaUtility:IsWorkCell", new[] { typeof(Map), typeof(IntVec3) });
            var enabledGetter = AccessTools.PropertyGetter("PrisonerRealism.WorkAreaUtility:Enabled");
            if (roomIsWorkMethod == null || isWorkCellMethod == null || enabledGetter == null)
            {
                Log.Warning("TKS_Fixes: Prisoner Realism's work areas not found, prison work food fix is off");
                return false;
            }
            roomIsWork = AccessTools.MethodDelegate<Func<Map, Room, bool>>(roomIsWorkMethod);
            isWorkCell = AccessTools.MethodDelegate<Func<Map, IntVec3, bool>>(isWorkCellMethod);
            workEnabled = AccessTools.MethodDelegate<Func<bool>>(enabledGetter);
            return true;
        }

        public static void Postfix(Thing t, bool forPrisoner, bool animalsCare, ref bool __result)
        {
            if (__result || forPrisoner || !animalsCare || !TksFixesMod.settings.prisonWorkFood
                || t == null || !t.Spawned || t.def.category != ThingCategory.Item || !workEnabled())
            {
                return;
            }
            Map map = t.Map;
            Room room = t.Position.GetRoom(map);
            if (room == null || !roomIsWork(map, room))
            {
                return;
            }
            if (HasPrisonerBed(room) && (t.def.ingestible?.IsMeal == true || !isWorkCell(map, t.Position)))
            {
                return;
            }
            __result = true;
        }

        private static bool HasPrisonerBed(Room room)
        {
            foreach (Building_Bed bed in room.ContainedBeds)
            {
                if (bed.ForPrisoners)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
