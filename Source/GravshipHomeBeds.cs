using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TKS_Fixes
{
    //colonists who leave on a gravship remember the bed they had on the map they left, and claim it again when they're next on that map
    //(by gravship or caravan). Use Bedrolls does this for caravans in Pawn.ExitMap, but a gravship launch despawns its crew instead, and
    //its spawn check forgets the bed on landing at any home map, so a crew landing at a new site would lose it before flying back.
    public class GameComponent_GravshipHomeBeds : GameComponent
    {
        private Dictionary<Pawn, Building_Bed> homeBeds = new Dictionary<Pawn, Building_Bed>();

        //scratch lists for saving
        private List<Pawn> tmpPawns;
        private List<Building_Bed> tmpBeds;

        public GameComponent_GravshipHomeBeds(Game game)
        {
        }

        public static GameComponent_GravshipHomeBeds Instance => Current.Game?.GetComponent<GameComponent_GravshipHomeBeds>();

        public bool Any => homeBeds.Count > 0;

        public void Remember(Pawn pawn, Building_Bed bed) => homeBeds[pawn] = bed;

        public bool TryGet(Pawn pawn, out Building_Bed bed) => homeBeds.TryGetValue(pawn, out bed);

        public void Forget(Pawn pawn) => homeBeds.Remove(pawn);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref homeBeds, "homeBeds", LookMode.Reference, LookMode.Reference, ref tmpPawns, ref tmpBeds);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (homeBeds == null)
                {
                    homeBeds = new Dictionary<Pawn, Building_Bed>();
                }
                //pawns gone from the game, or beds destroyed while they were away
                homeBeds.RemoveAll(kv => kv.Key == null || kv.Value == null || kv.Value.Destroyed);
            }
        }
    }

    [HarmonyPatch(typeof(GravshipUtility), nameof(GravshipUtility.GenerateGravship))]
    public static class GravshipHomeBeds_Launch
    {
        //everything aboard has been despawned by now, so a bed that's still spawned is one being left behind
        public static void Postfix(Gravship __result)
        {
            if (!TksFixesMod.settings.gravshipHomeBeds || __result == null)
            {
                return;
            }

            GameComponent_GravshipHomeBeds comp = GameComponent_GravshipHomeBeds.Instance;
            if (comp == null)
            {
                return;
            }

            foreach (Pawn pawn in __result.Pawns)
            {
                Building_Bed bed = pawn.ownership?.OwnedBed;
                if (pawn.IsColonist && bed != null && bed.Spawned && bed.Map.IsPlayerHome)
                {
                    comp.Remember(pawn, bed);
                }
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SpawnSetup))]
    public static class GravshipHomeBeds_Return
    {
        //runs for every pawn spawn, so it returns early unless someone is away from a remembered bed
        public static void Postfix(Pawn __instance, Map map, bool respawningAfterLoad)
        {
            if (respawningAfterLoad || !TksFixesMod.settings.gravshipHomeBeds)
            {
                return;
            }

            GameComponent_GravshipHomeBeds comp = GameComponent_GravshipHomeBeds.Instance;
            Building_Bed bed;
            if (comp == null || !comp.Any || !comp.TryGet(__instance, out bed))
            {
                return;
            }

            if (bed == null || bed.Destroyed)
            {
                comp.Forget(__instance);
                return;
            }

            //somewhere else (a new site, another settlement): keep remembering
            if (bed.Map != map)
            {
                return;
            }

            //back on the home bed's map: claim it if it's still a colonist bed with room, then stop remembering either way, so a later
            //visit never bumps whoever has it now
            comp.Forget(__instance);
            if (__instance.ownership != null && __instance.ownership.OwnedBed != bed && !bed.ForPrisoners && !bed.Medical
                && RestUtility.IsValidBedFor(bed, __instance, __instance, checkSocialProperness: false, allowMedBedEvenIfSetToNoCare: true))
            {
                __instance.ownership.ClaimBedIfNonMedical(bed);
            }
        }
    }
}
