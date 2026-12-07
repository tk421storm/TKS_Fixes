using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TKS_LaunchCrewSkills
{
    //gravship launch window: the crew's best skills, between the quality box and the outcome text. Pilot, copilot and crew all
    //count, and it updates as pawns are moved between roles.
    [HarmonyPatch(typeof(Dialog_BeginLordJob), "DrawQualityDescription")]
    public static class Patch_LaunchDialog
    {
        //the only link to tksFixes; as its own mod this becomes its own setting
        public static bool Enabled => TKS_Fixes.TksFixesMod.settings.launchCrewSkills;

        private const int Columns = 2;

        private static readonly AccessTools.FieldRef<Dialog_BeginRitual, RitualRoleAssignments> assignments =
            AccessTools.FieldRefAccess<Dialog_BeginRitual, RitualRoleAssignments>("assignments");

        public static bool Prepare()
        {
            return ModsConfig.OdysseyActive;
        }

        public static void Prefix(Dialog_BeginLordJob __instance, ref Rect outRectQualityDesc)
        {
            if (!Enabled || !(__instance is Dialog_BeginGravshipLaunch launch))
            {
                return;
            }

            RitualRoleAssignments roles = assignments(launch);
            if (roles == null)
            {
                return;
            }

            float used = CrewSkillsWidget.Draw(outRectQualityDesc, roles.Participants, Columns);
            outRectQualityDesc.yMin += used;
        }
    }
}
