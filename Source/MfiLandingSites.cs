using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TKS_Fixes
{
    //More Faction Interaction keeps a separate MapComponent_GoodWillTrader on every map, each with its own timer per friendly faction.
    //On a new map every timer starts at 2-8 days, so a few days after a gravship lands they all run out together and the landing site
    //gets a burst of forced events, mostly trade caravans, while the main settlement's staggered timers carry on as before.
    //Skips MFI's tick on gravship landing sites while the player also has a settlement map, so its events only go to the settlement.
    //The landing site's timers are left as they are, so with no settlement map (gravship-only play) MFI works there as usual.
    //Events MFI already queued for the landing site still arrive.
    [HarmonyPatch]
    public static class Patch_MfiLandingSites
    {
        //MFI only acts on ticks divisible by this; the other ticks are left alone so the check is cheap
        private const int MfiTickInterval = 531;

        public static bool Prepare()
        {
            return ModsConfig.IsActive("mlie.morefactioninteraction") && TargetMethod() != null;
        }

        public static MethodBase TargetMethod()
        {
            return AccessTools.Method("MoreFactionInteraction.MapComponent_GoodWillTrader:MapComponentTick");
        }

        public static bool Prefix(MapComponent __instance)
        {
            if (!TksFixesMod.settings.mfiLandingSites || Find.TickManager.TicksGame % MfiTickInterval != 0)
            {
                return true;
            }

            Map map = __instance.map;
            return !map.wasSpawnedViaGravShipLanding || !AnyPlayerSettlementMap(map);
        }

        private static bool AnyPlayerSettlementMap(Map except)
        {
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map != except && !map.wasSpawnedViaGravShipLanding && map.Parent is Settlement settlement
                    && settlement.Faction == Faction.OfPlayer)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
