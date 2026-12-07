using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TKS_Fixes
{
    [StaticConstructorOnStartup]
    public static class InsertHarmony
    {
        static InsertHarmony()
        {
            Harmony harmony = new Harmony("TKS_Fixes");
            harmony.PatchAll();
            Log.Message("TKS_Fixes: Patching finished");
        }
    }

    public class TksFixesMod : Mod
    {
        public static TksFixesSettings settings;

        public TksFixesMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<TksFixesSettings>();
        }

        public override string SettingsCategory()
        {
            return "tksFixes";
        }

        //each fix checks its setting when it runs, so changes apply without a restart
        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.Label("TKSFixesVanillaHeader".Translate());
            Checkbox(list, "TKSFixesCaravanRest", ref settings.caravanRest);
            Checkbox(list, "TKSFixesReleaseDestroyed", ref settings.releaseDestroyedThing);
            Checkbox(list, "TKSFixesSkullHeadgear", ref settings.dropSkullHeadgear);
            Checkbox(list, "TKSFixesSiegeShells", ref settings.siegeShells);
            Checkbox(list, "TKSFixesQueuedBedSlot", ref settings.queuedBedSlot);
            list.GapLine();

            list.Label("TKSFixesModsHeader".Translate());
            Checkbox(list, "TKSFixesGiddyUpFollow", ref settings.giddyUpFollowMaster);
            Checkbox(list, "TKSFixesBridgeWater", ref settings.concreteBridgeWater);
            Checkbox(list, "TKSFixesRemoveBridge", ref settings.removeConcreteBridge);
            Checkbox(list, "TKSFixesMfiLandingSites", ref settings.mfiLandingSites);
            Checkbox(list, "TKSFixesAnimalGearProsthetics", ref settings.animalGearProsthetics);
            Checkbox(list, "TKSFixesGuestHaulArea", ref settings.guestHaulArea);
            Checkbox(list, "TKSFixesPrisonWorkFood", ref settings.prisonWorkFood);
            Checkbox(list, "TKSFixesInBedLovin", ref settings.inBedLovin);
            Checkbox(list, "TKSFixesHeldPrisonerMetal", ref settings.heldPrisonerMetal);
            Checkbox(list, "TKSFixesRimatomicsEntityRaids", ref settings.rimatomicsEntityRaids);
            Checkbox(list, "TKSFixesPrisonRiotCooldown", ref settings.prisonRiotCooldown);
            if (settings.prisonRiotCooldown)
            {
                list.Label("TKSFixesPrisonRiotCooldownDays".Translate(settings.prisonRiotCooldownDays.ToString("0.#")),
                    tooltip: "TKSFixesPrisonRiotCooldownDaysToolTip".Translate());
                //half-day steps
                settings.prisonRiotCooldownDays = Mathf.Round(list.Slider(settings.prisonRiotCooldownDays, 0.5f, 15f) * 2f) / 2f;
            }
            list.GapLine();

            list.Label("TKSFixesGameplayHeader".Translate());
            Checkbox(list, "TKSFixesNoDrunkAnimals", ref settings.noDrunkAnimals);
            Checkbox(list, "TKSFixesRepairBooks", ref settings.repairBooks);
            Checkbox(list, "TKSFixesSpreadOut", ref settings.spreadOutInCombat);
            Checkbox(list, "TKSFixesPollutionGoodwill", ref settings.pollutionGoodwill);
            if (settings.pollutionGoodwill)
            {
                list.Label("TKSFixesPollutionRadius".Translate(settings.pollutionGoodwillRadius), tooltip: "TKSFixesPollutionRadiusToolTip".Translate());
                settings.pollutionGoodwillRadius = (int)list.Slider(settings.pollutionGoodwillRadius, 1f, 20f);
            }
            Checkbox(list, "TKSFixesHerdsMoveOn", ref settings.herdsMoveOn);
            if (settings.herdsMoveOn)
            {
                list.Label("TKSFixesHerdRadius".Translate(settings.herdRadius), tooltip: "TKSFixesHerdRadiusToolTip".Translate());
                settings.herdRadius = (int)list.Slider(settings.herdRadius, 4f, 30f);
                list.Label("TKSFixesHerdMinYears".Translate(settings.minYearsOnMap.ToString("0.##")), tooltip: "TKSFixesHerdMinYearsToolTip".Translate());
                //quarter-year (one quadrum) steps
                settings.minYearsOnMap = Mathf.Round(list.Slider(settings.minYearsOnMap, 0f, 10f) * 4f) / 4f;
                Checkbox(list, "TKSFixesHerdOnlyWhenFull", ref settings.onlyWhenEcosystemFull);
                Checkbox(list, "TKSFixesHerdShowMessage", ref settings.showHerdMessage);
            }
            list.GapLine();

            list.Label("TKSFixesQualityOfLifeHeader".Translate());
            Checkbox(list, "TKSFixesRememberGravshipLaunch", ref settings.rememberGravshipLaunch);
            Checkbox(list, "TKSFixesLaunchCrewSkills", ref settings.launchCrewSkills);
            Checkbox(list, "TKSFixesRestInOwnBed", ref settings.restInOwnBed);
            Checkbox(list, "TKSFixesGravshipHomeBeds", ref settings.gravshipHomeBeds);
            Checkbox(list, "TKSFixesTrapKeepRearm", ref settings.trapKeepRearm);
            Checkbox(list, "TKSFixesStripAfterDeath", ref settings.stripAfterDeath);
            Checkbox(list, "TKSFixesNuzzleNaming", ref settings.nuzzleNaming);
            if (settings.nuzzleNaming)
            {
                list.Label("TKSFixesNuzzleNamingChance".Translate(settings.nuzzleNamingChance.ToString("0")), tooltip: "TKSFixesNuzzleNamingChanceToolTip".Translate());
                settings.nuzzleNamingChance = Mathf.Round(list.Slider(settings.nuzzleNamingChance, 0f, 100f) / 5f) * 5f;
            }

            list.End();
            base.DoSettingsWindowContents(inRect);
        }

        private static void Checkbox(Listing_Standard list, string key, ref bool value)
        {
            list.CheckboxLabeled(key.Translate(), ref value, (key + "ToolTip").Translate());
        }
    }

    public class TksFixesSettings : ModSettings
    {
        public bool caravanRest = true;
        public bool releaseDestroyedThing = true;
        public bool dropSkullHeadgear = true;
        public bool siegeShells = true;

        //no "Could not find good sleeping slot" error for a queued lay down job on a full bed, checked while lying elsewhere
        public bool queuedBedSlot = true;
        public bool giddyUpFollowMaster = true;
        public bool concreteBridgeWater = true;
        public bool removeConcreteBridge = true;
        public bool noDrunkAnimals = true;
        public bool herdsMoveOn = true;

        //More Faction Interaction: no faction events on gravship landing sites while there's a settlement map
        public bool mfiLandingSites = true;

        //Animal Gear + Prosthetic No Missing Body Parts: colonists with prosthetics can't wear animal gear
        public bool animalGearProsthetics = true;

        //Hospitality: guests working outside their guest area no longer throw when hauling
        public bool guestHaulArea = true;

        //Prisoner Realism: colonists haul food out of prison work areas (not from rooms with a prisoner bed)
        public bool prisonWorkFood = true;

        //Intimacy: couples sharing a bed have vanilla's in-bed lovin' again
        public bool inBedLovin = true;

        //Prisoner Realism: after a riot on a map, no regular riot there for this many days (survival riots still happen)
        public bool prisonRiotCooldown = true;
        public float prisonRiotCooldownDays = 3f;

        //Alpha Genes + Capture Expansion: no "deliver metal" errors for prisoners held in a restraint chair
        public bool heldPrisonerMetal = true;

        //Rimatomics (1.6): threat detection doesn't hold back raids whose faction can't send a regular raid (Anomaly entity attacks)
        public bool rimatomicsEntityRaids = true;

        //Mend & Recycle: "repair books" bill on the mending table (needs a restart to change)
        public bool repairBooks = true;

        //hostile pawns of the same faction don't stack on one cell once they're near enemies, whatever their jobs
        public bool spreadOutInCombat = true;

        //pollution only costs goodwill with factions that have a settlement this close (world tiles) and don't thrive on it
        public bool pollutionGoodwill = true;
        public int pollutionGoodwillRadius = 6;

        //herds move on: animals of the same kind within this many cells of each other count as one herd (chained, so a
        //strung-out herd is still found)
        public int herdRadius = 12;

        //herds move on: the leaving animal must have been on the map this long (game years) for its herd to follow
        public float minYearsOnMap = 2f;

        //herds move on: only when the map has as many wild animals as the biome allows; otherwise the leaver goes alone
        public bool onlyWhenEcosystemFull = false;

        //herds move on: show a message when a herd moves on
        public bool showHerdMessage = true;

        //gravship launch window: pre-fill each ship's checkboxes, pilot, copilot and crew from its last launch
        public bool rememberGravshipLaunch = true;

        //gravship launch window: the crew's best skills under the quality box (Source/LaunchCrewSkills, kept separable)
        public bool launchCrewSkills = true;

        //"rest until healed" on the colonist's own bed, not just medical beds
        public bool restInOwnBed = true;

        //colonists who leave on a gravship claim their old bed again when they're back on that map
        public bool gravshipHomeBeds = true;

        //a trap rebuilt from its auto-rearm blueprint keeps auto-rearm, also outside the home area
        public bool trapKeepRearm = true;

        //a pawn with a strip order keeps it when it dies: the order moves to the corpse, which isn't forbidden
        public bool stripAfterDeath = true;

        //an animal that can't bond (below Intermediate trainability) may get named by the colonist it nuzzles, this % of the time
        public bool nuzzleNaming = true;
        public float nuzzleNamingChance = 25f;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref caravanRest, "caravanRest", true);
            Scribe_Values.Look(ref releaseDestroyedThing, "releaseDestroyedThing", true);
            Scribe_Values.Look(ref dropSkullHeadgear, "dropSkullHeadgear", true);
            Scribe_Values.Look(ref siegeShells, "siegeShells", true);
            Scribe_Values.Look(ref queuedBedSlot, "queuedBedSlot", true);
            Scribe_Values.Look(ref giddyUpFollowMaster, "giddyUpFollowMaster", true);
            Scribe_Values.Look(ref concreteBridgeWater, "concreteBridgeWater", true);
            Scribe_Values.Look(ref removeConcreteBridge, "removeConcreteBridge", true);
            Scribe_Values.Look(ref noDrunkAnimals, "noDrunkAnimals", true);
            Scribe_Values.Look(ref herdsMoveOn, "herdsMoveOn", true);
            Scribe_Values.Look(ref herdRadius, "herdRadius", 12);
            Scribe_Values.Look(ref minYearsOnMap, "minYearsOnMap", 2f);
            Scribe_Values.Look(ref onlyWhenEcosystemFull, "onlyWhenEcosystemFull", false);
            Scribe_Values.Look(ref showHerdMessage, "showHerdMessage", true);
            Scribe_Values.Look(ref rememberGravshipLaunch, "rememberGravshipLaunch", true);
            Scribe_Values.Look(ref launchCrewSkills, "launchCrewSkills", true);
            Scribe_Values.Look(ref restInOwnBed, "restInOwnBed", true);
            Scribe_Values.Look(ref gravshipHomeBeds, "gravshipHomeBeds", true);
            Scribe_Values.Look(ref trapKeepRearm, "trapKeepRearm", true);
            Scribe_Values.Look(ref stripAfterDeath, "stripAfterDeath", true);
            Scribe_Values.Look(ref nuzzleNaming, "nuzzleNaming", true);
            Scribe_Values.Look(ref nuzzleNamingChance, "nuzzleNamingChance", 25f);
            Scribe_Values.Look(ref repairBooks, "repairBooks", true);
            Scribe_Values.Look(ref mfiLandingSites, "mfiLandingSites", true);
            Scribe_Values.Look(ref animalGearProsthetics, "animalGearProsthetics", true);
            Scribe_Values.Look(ref guestHaulArea, "guestHaulArea", true);
            Scribe_Values.Look(ref prisonWorkFood, "prisonWorkFood", true);
            Scribe_Values.Look(ref inBedLovin, "inBedLovin", true);
            Scribe_Values.Look(ref prisonRiotCooldown, "prisonRiotCooldown", true);
            Scribe_Values.Look(ref prisonRiotCooldownDays, "prisonRiotCooldownDays", 3f);
            Scribe_Values.Look(ref heldPrisonerMetal, "heldPrisonerMetal", true);
            Scribe_Values.Look(ref rimatomicsEntityRaids, "rimatomicsEntityRaids", true);
            Scribe_Values.Look(ref spreadOutInCombat, "spreadOutInCombat", true);
            Scribe_Values.Look(ref pollutionGoodwill, "pollutionGoodwill", true);
            Scribe_Values.Look(ref pollutionGoodwillRadius, "pollutionGoodwillRadius", 6);
            base.ExposeData();
        }
    }

    //vanilla bug: with the world map closed a caravan sets lastRestTick every 15 ticks, and Need_Rest.Resting needs it to be
    //under 15 ticks old. World pawns tick before world objects, so a pawn on the caravan's tick phase always sees it exactly 15
    //ticks old and never rests. Stamping it one tick ahead fixes that phase and changes nothing for the others.
    //Patched here rather than on Resting because that getter is small enough for the runtime to inline.
    [HarmonyPatch(typeof(Caravan_NeedsTracker), "TrySatisfyRestNeed")]
    public static class Patch_CaravanRest
    {
        private static readonly AccessTools.FieldRef<Need_Rest, int> lastRestTick =
            AccessTools.FieldRefAccess<Need_Rest, int>("lastRestTick");

        public static void Postfix(Need_Rest rest)
        {
            //equal only if TickResting ran just now; it doesn't when the caravan is moving
            if (TksFixesMod.settings.caravanRest && lastRestTick(rest) == Find.TickManager.TicksGame)
            {
                lastRestTick(rest)++;
            }
        }
    }

    //Giddy-Up's Patch_TradeCaravanAI skips this job giver for any animal with a rider reservation, whether or not it is being
    //ridden. The reservation outlasts a dismount, so a player's mount falls through to wandering instead of following its
    //drafted master. Runs the vanilla job giver for those animals, unless Giddy-Up is using them.
    [HarmonyPatch(typeof(JobGiver_AIFollowPawn), "TryGiveJob")]
    public static class Patch_GiddyUpFollowMaster
    {
        public static bool Prepare()
        {
            return ModsConfig.IsActive("memegoddess.giddyup");
        }

        [HarmonyReversePatch]
        public static Job VanillaTryGiveJob(JobGiver_AIFollowPawn instance, Pawn pawn)
        {
            throw new System.NotImplementedException("reverse patch stub");
        }

        public static void Postfix(JobGiver_AIFollowPawn __instance, Pawn pawn, ref Job __result)
        {
            if (!TksFixesMod.settings.giddyUpFollowMaster || __result != null || !(__instance is JobGiver_AIFollowMaster)
                || pawn.Faction == null || !pawn.Faction.IsPlayer)
            {
                return;
            }

            string curJob = pawn.CurJobDef?.defName;
            if (curJob == "Mounted" || curJob == "WaitForRider")
            {
                return;
            }

            __result = VanillaTryGiveJob(__instance, pawn);
        }
    }

    //Roads of the Rim's concrete bridge isn't a foundation, so it sits in the top terrain layer with the water in the under layer.
    //GetWaterBodyType only looks under foundations, so each bridged tile leaves its water body: the body's max fish population
    //drops, and bridging all the way across cuts it in two. Counts the water under any such bridge, the same as under a vanilla one.
    //Patched here rather than flagging the def isFoundation because the mod's map gen relies on the under layer.
    //Water bodies are cached, so toggling this applies when the map's water bodies are next rebuilt (on load at the latest).
    [HarmonyPatch(typeof(GridsUtility), nameof(GridsUtility.GetWaterBodyType))]
    public static class Patch_ConcreteBridgeWater
    {
        public static bool Prepare()
        {
            return ModsConfig.OdysseyActive && ModsConfig.IsActive("mlie.roadsoftherim");
        }

        public static void Postfix(IntVec3 c, Map map, ref WaterBodyType __result)
        {
            if (__result != WaterBodyType.None || !TksFixesMod.settings.concreteBridgeWater)
            {
                return;
            }

            TerrainGrid grid = map.terrainGrid;
            int index = map.cellIndices.CellToIndex(c);
            TerrainDef under = grid.UnderTerrainAt(index);
            if (under != null && grid.TopTerrainAt(index).bridge)
            {
                __result = under.waterBodyType;
            }
        }
    }

    //vanilla bug: destroying a thing drops its reservations, but Release only skips a missing reservation if the thing still exists.
    //For a destroyed one it passes a null reservation to the map event, and the pathfinder's listener throws. Mend and Recycle hits
    //this when a pawn's product merges into a stack, because the job then releases the thing that was merged away.
    [HarmonyPatch(typeof(ReservationManager), nameof(ReservationManager.Release))]
    public static class Patch_ReleaseDestroyedThing
    {
        public static bool Prefix(ReservationManager __instance, LocalTargetInfo target, Pawn claimant, Job job)
        {
            if (!target.ThingDestroyed || !TksFixesMod.settings.releaseDestroyedThing)
            {
                return true;
            }

            foreach (ReservationManager.Reservation reservation in __instance.ReservationsReadOnly)
            {
                if (reservation.Target == target && reservation.Claimant == claimant && reservation.Job == job)
                {
                    return true;
                }
            }
            return false;
        }
    }

    //Roads of the Rim lets the remove foundation designator accept its concrete bridge, but that isn't a foundation, so the work
    //giver never offers a job and the designation sits there forever. It's a top layer, so gives it the remove floor order instead.
    //Also clears a RemoveFoundation designation left by the bug, so dragging over stuck tiles fixes them.
    [HarmonyPatch(typeof(Designator_RemoveFoundation), nameof(Designator_RemoveFoundation.DesignateSingleCell))]
    public static class Patch_RemoveConcreteBridge
    {
        public static bool Prepare()
        {
            return ModsConfig.IsActive("mlie.roadsoftherim");
        }

        public static bool Prefix(Designator_RemoveFoundation __instance, IntVec3 c)
        {
            if (!TksFixesMod.settings.removeConcreteBridge)
            {
                return true;
            }

            Map map = __instance.Map;
            TerrainGrid grid = map.terrainGrid;
            int index = map.cellIndices.CellToIndex(c);
            if (grid.FoundationAt(index) != null || grid.UnderTerrainAt(index) == null || !grid.TopTerrainAt(index).bridge)
            {
                return true;
            }

            DesignationManager designations = map.designationManager;
            designations.DesignationAt(c, DesignationDefOf.RemoveFoundation)?.Delete();

            if (WorkGiver_ConstructRemoveFloor.AnyBuildingBlockingFloorRemoval(c, map))
            {
                return false;
            }

            if (DebugSettings.godMode)
            {
                grid.RemoveTopLayer(c, doLeavings: false);
            }
            else if (designations.DesignationAt(c, DesignationDefOf.RemoveFloor) == null)
            {
                designations.AddDesignation(new Designation(c, DesignationDefOf.RemoveFloor));
            }
            return false;
        }
    }

    //from No More Drunk Animals. In vanilla, animals are never teetotalers, so drugs are allowed in their food search. Their first
    //pass skips anything NeverForNutrition (beer), but when nothing else is in range the fallback pass accepts it. Turning off
    //allowDrug for colony animals removes drugs from both passes, whether the animal looks for food itself or a handler fetches it
    //(the check is on the eater, not the getter).
    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.BestFoodSourceOnMap))]
    public static class Patch_NoDrunkAnimals
    {
        public static void Prefix(Pawn eater, ref bool allowDrug)
        {
            if (allowDrug && TksFixesMod.settings.noDrunkAnimals && eater != null && eater.IsAnimal && eater.Faction == Faction.OfPlayer)
            {
                allowDrug = false;
            }
        }
    }
}
