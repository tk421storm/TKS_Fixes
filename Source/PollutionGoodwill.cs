using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TKS_Fixes
{
    //In vanilla, every bit of pollution on a tile that isn't a player home (wastepacks dropped by transport pod, wastepacks
    //dissolving on a temporary map, pollution left behind when a temporary map closes) costs goodwill with someone: the
    //closest non-player settlement is found however far away it is, then a settlement within 1.25x that distance is picked at
    //random, closer ones more likely. So dumping in the middle of nowhere still angers a faction on the other side of the world.
    //Here only settlements within the set radius can be blamed, and factions that thrive on pollution (a main xenotype with
    //pollution rush or total environmental toxin resistance, like waster pirates, or insect members) are never blamed. With
    //nobody in range there's no goodwill loss and no retaliation. Among the rest vanilla's pick applies, and the amount of
    //goodwill, the message and retaliation are unchanged. Space layers (Odyssey orbital pollution) are left to vanilla.
    [HarmonyLib.HarmonyPatch(typeof(CompDissolutionEffect_Goodwill), "TryGetAffectedSettlement")]
    public static class Patch_PollutionGoodwill
    {
        //vanilla weights each settlement within 1.25x the closest one's distance by how much closer than that it is
        private const float MaxDistanceFactor = 1.25f;

        //a xenotype is a faction's main one at this share or more of its members
        private const float MainXenotypeChance = 0.5f;

        //per faction def, since this doesn't change during a game
        private static readonly Dictionary<FactionDef, bool> thrivesOnPollution = new Dictionary<FactionDef, bool>();

        private static readonly List<KeyValuePair<Settlement, float>> candidates = new List<KeyValuePair<Settlement, float>>();

        public static bool Prepare()
        {
            return ModsConfig.BiotechActive;
        }

        public static bool Prefix(PlanetTile tile, ref Settlement result, ref int distance, ref bool __result)
        {
            if (!TksFixesMod.settings.pollutionGoodwill || !tile.Valid || (ModsConfig.OdysseyActive && tile.LayerDef.isSpace))
            {
                return true;
            }

            result = null;
            distance = 0;
            int radius = TksFixesMod.settings.pollutionGoodwillRadius;
            WorldGrid grid = Find.WorldGrid;

            candidates.Clear();
            float closest = float.MaxValue;
            foreach (WorldObject worldObject in Find.WorldObjects.AllSettlementsOnLayer(tile.Layer))
            {
                Faction faction = worldObject.Faction;
                if (faction == null || faction == Faction.OfPlayer || faction.Hidden || ThrivesOnPollution(faction))
                {
                    continue;
                }

                float tiles = worldObject.Tile == tile ? 0f : grid.ApproxDistanceInTiles(worldObject.Tile, tile);
                if (tiles > radius)
                {
                    continue;
                }

                //polluting a settlement's own tile always blames that settlement, as in vanilla
                if (tiles == 0f)
                {
                    candidates.Clear();
                    result = (Settlement)worldObject;
                    __result = true;
                    return false;
                }

                candidates.Add(new KeyValuePair<Settlement, float>((Settlement)worldObject, tiles));
                if (tiles < closest)
                {
                    closest = tiles;
                }
            }

            if (candidates.Count > 0)
            {
                float maxDistance = closest * MaxDistanceFactor;
                candidates.RemoveAll(c => c.Value > maxDistance);
                if (candidates.TryRandomElementByWeight(c => maxDistance - c.Value, out KeyValuePair<Settlement, float> picked))
                {
                    result = picked.Key;
                    distance = UnityEngine.Mathf.RoundToInt(picked.Value);
                }
                candidates.Clear();
            }

            __result = result != null;
            return false;
        }

        private static bool ThrivesOnPollution(Faction faction)
        {
            FactionDef def = faction.def;
            if (!thrivesOnPollution.TryGetValue(def, out bool thrives))
            {
                thrives = CheckThrivesOnPollution(def);
                thrivesOnPollution[def] = thrives;
            }
            return thrives;
        }

        private static bool CheckThrivesOnPollution(FactionDef def)
        {
            //insect factions (vanilla's has no settlements, but VFE Insectoids 2 gives it some). Vanilla's has no basicMemberKind,
            //so also go by the pawns it generates: insects if most of their weight is insectoid.
            if (def.basicMemberKind?.race?.race?.FleshType == FleshTypeDefOf.Insectoid || MostlyInsectoid(def))
            {
                return true;
            }

            XenotypeSet xenotypes = def.xenotypeSet;
            if (xenotypes == null)
            {
                return false;
            }

            GeneDef pollutionRush = DefDatabase<GeneDef>.GetNamedSilentFail("PollutionRush");
            GeneDef toxImmune = DefDatabase<GeneDef>.GetNamedSilentFail("ToxicEnvironmentResistance_Total");
            for (int i = 0; i < xenotypes.Count; i++)
            {
                XenotypeChance chance = xenotypes[i];
                if (chance.chance < MainXenotypeChance || chance.xenotype?.genes == null)
                {
                    continue;
                }

                List<GeneDef> genes = chance.xenotype.genes;
                if ((pollutionRush != null && genes.Contains(pollutionRush)) || (toxImmune != null && genes.Contains(toxImmune)))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool MostlyInsectoid(FactionDef def)
        {
            if (def.pawnGroupMakers == null)
            {
                return false;
            }
            float insect = 0f;
            float total = 0f;
            foreach (PawnGroupMaker maker in def.pawnGroupMakers)
            {
                if (maker.options == null)
                {
                    continue;
                }
                foreach (PawnGenOption option in maker.options)
                {
                    total += option.selectionWeight;
                    if (option.kind?.race?.race?.FleshType == FleshTypeDefOf.Insectoid)
                    {
                        insect += option.selectionWeight;
                    }
                }
            }
            return total > 0f && insect >= total * 0.5f;
        }
    }
}
