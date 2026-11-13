using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //A siege picks the shells for its mortars with TurretGunUtility.TryFindRandomShellDef, which reads
    //x.projectileWhenLoaded.projectile.damageDef for every def the mortar's shell filter allows. A modded def that the filter allows
    //but that has no loaded projectile (or a projectile without a damage def) throws, LordToil_Siege.Init stops halfway and the siege
    //gets no shells. When the filter has such a def, this runs vanilla's pick with it left out, and names it in the log once.
    //Otherwise vanilla runs as is.
    [HarmonyPatch(typeof(TurretGunUtility), nameof(TurretGunUtility.TryFindRandomShellDef))]
    public static class Patch_SiegeShells
    {
        private static readonly HashSet<ThingDef> reported = new HashSet<ThingDef>();

        public static bool Prefix(ThingDef turret, bool allowEMP, bool allowToxGas, bool mustHarmHealth, TechLevel techLevel,
            bool allowAntigrainWarhead, float maxMarketValue, Faction faction, ref ThingDef __result)
        {
            if (!TksFixesMod.settings.siegeShells || !TurretGunUtility.NeedsShells(turret))
            {
                return true;
            }
            ThingFilter filter = turret.building.turretGunDef.building?.fixedStorageSettings?.filter;
            if (filter == null)
            {
                return true;
            }

            List<ThingDef> shells = new List<ThingDef>();
            bool broken = false;
            foreach (ThingDef def in filter.AllowedThingDefs)
            {
                if (def.projectileWhenLoaded?.projectile?.damageDef == null)
                {
                    broken = true;
                    if (reported.Add(def))
                    {
                        Log.Warning("[tksFixes] " + def.defName + " (" + (def.modContentPack?.Name ?? "unknown mod") + ") is allowed as a shell for "
                            + turret.defName + " but has no projectile with a damage type. Sieges leave it out.");
                    }
                }
                else
                {
                    shells.Add(def);
                }
            }
            if (!broken)
            {
                return true;
            }

            //Vanilla from here, without the broken defs.
            __result = null;
            if (ModsConfig.BiotechActive && faction != null && faction.def == FactionDefOf.PirateWaster && filter.Allows(ThingDefOf.Shell_Toxic) && Rand.Chance(0.5f))
            {
                __result = ThingDefOf.Shell_Toxic;
                return false;
            }
            if (shells.Where(x => (allowEMP || x.projectileWhenLoaded.projectile.damageDef != DamageDefOf.EMP)
                    && (allowToxGas || !ModsConfig.BiotechActive || x.projectileWhenLoaded.projectile.damageDef != DamageDefOf.ToxGas)
                    && (!mustHarmHealth || x.projectileWhenLoaded.projectile.damageDef.harmsHealth)
                    && (techLevel == TechLevel.Undefined || (int)x.techLevel <= (int)techLevel)
                    && (allowAntigrainWarhead || x != ThingDefOf.Shell_AntigrainWarhead)
                    && (maxMarketValue < 0f || x.BaseMarketValue <= maxMarketValue))
                .TryRandomElement(out ThingDef result))
            {
                __result = result;
            }
            return false;
        }
    }
}
