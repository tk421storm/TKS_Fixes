using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //Prisoner Realism rolls riots for every prisoner on its own, and only survival riots (starving, freezing, dying) get a rest
    //afterwards. Pressure reset after a riot builds back within a couple of game hours, so with more than a few miserable prisoners
    //riots, each with a red letter, come one after another, and the riot frequency setting can't space them out (it scales each
    //prisoner's own roll).
    //Adds a map-wide rest: after a riot on a map, the regular riot roll can't start another there for a few days (a setting).
    //Survival riots still go through, as does the dev "Force riot" action. Riot pressure keeps building as usual meanwhile.
    //The rest isn't saved, so it starts over when a game is loaded.
    public static class PrisonRiotCooldown
    {
        private const string RiotUtilityType = "PrisonerRealism.RiotUtility";

        //map uniqueID -> tick of the last riot there
        private static readonly Dictionary<int, int> lastRiotOnMap = new Dictionary<int, int>();
        private static Game game;

        //set while Prisoner Realism's riot roll runs, so only riots from the roll are held back
        [ThreadStatic]
        public static bool inRoll;

        private static Func<Pawn, float> threat;
        private static float severeThreat;
        private static AccessTools.FieldRef<Dictionary<int, int>> lastRiotByPawn;

        public static bool Init()
        {
            if (!ModsConfig.IsActive("Legator.PrisonerRealism"))
            {
                return false;
            }
            if (threat != null)
            {
                return true;
            }
            MethodInfo threatMethod = AccessTools.Method("PrisonerRealism.SurvivalUtility:Threat", new[] { typeof(Pawn) });
            FieldInfo severe = AccessTools.Field("PrisonerRealism.SurvivalUtility:SevereThreat");
            FieldInfo lastRiot = AccessTools.Field(RiotUtilityType + ":lastRiot");
            if (threatMethod == null || severe == null || lastRiot == null || lastRiot.FieldType != typeof(Dictionary<int, int>)
                || RiotRoll() == null || StartRiot() == null)
            {
                Log.Warning("TKS_Fixes: Prisoner Realism's riot code has changed, prison riot cooldown is off");
                return false;
            }
            threat = AccessTools.MethodDelegate<Func<Pawn, float>>(threatMethod);
            severeThreat = (float)severe.GetValue(null);
            lastRiotByPawn = AccessTools.StaticFieldRefAccess<Dictionary<int, int>>(lastRiot);
            return true;
        }

        public static MethodBase RiotRoll()
        {
            return AccessTools.Method("PrisonerRealism.GameComponent_Lockpick:RiotOne", new[] { typeof(Pawn) });
        }

        public static MethodBase StartRiot()
        {
            return AccessTools.Method(RiotUtilityType + ":StartRiot", new[] { typeof(Pawn) });
        }

        private static Dictionary<int, int> LastRiots()
        {
            if (game != Current.Game)
            {
                game = Current.Game;
                lastRiotOnMap.Clear();
            }
            return lastRiotOnMap;
        }

        public static bool Blocked(Pawn pawn)
        {
            if (!inRoll || !TksFixesMod.settings.prisonRiotCooldown || pawn?.Map == null)
            {
                return false;
            }
            if (!LastRiots().TryGetValue(pawn.Map.uniqueID, out int at))
            {
                return false;
            }
            int now = Find.TickManager.TicksGame;
            if (now < at || now - at >= TksFixesMod.settings.prisonRiotCooldownDays * GenDate.TicksPerDay)
            {
                return false;
            }
            //something in the cell is killing them: let that riot through
            return threat(pawn) < severeThreat;
        }

        public static void Record(Pawn pawn)
        {
            //StartRiot stamps the pawn's last riot only when one actually began
            int now = Find.TickManager.TicksGame;
            if (pawn?.Map != null && lastRiotByPawn().TryGetValue(pawn.thingIDNumber, out int at) && at == now)
            {
                LastRiots()[pawn.Map.uniqueID] = now;
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_PrisonRiotRoll
    {
        public static bool Prepare()
        {
            return PrisonRiotCooldown.Init();
        }

        public static MethodBase TargetMethod()
        {
            return PrisonRiotCooldown.RiotRoll();
        }

        public static void Prefix()
        {
            PrisonRiotCooldown.inRoll = true;
        }

        public static void Finalizer()
        {
            PrisonRiotCooldown.inRoll = false;
        }
    }

    [HarmonyPatch]
    public static class Patch_PrisonStartRiot
    {
        public static bool Prepare()
        {
            return PrisonRiotCooldown.Init();
        }

        public static MethodBase TargetMethod()
        {
            return PrisonRiotCooldown.StartRiot();
        }

        public static bool Prefix(Pawn pawn)
        {
            return !PrisonRiotCooldown.Blocked(pawn);
        }

        public static void Postfix(Pawn pawn)
        {
            PrisonRiotCooldown.Record(pawn);
        }
    }
}
