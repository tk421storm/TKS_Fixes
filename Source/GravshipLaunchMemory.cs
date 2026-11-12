using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TKS_Fixes
{
    //remember gravship launch settings: the launch window's checkboxes, pilot, copilot and the pawns taken off the crew are saved per
    //gravship when the launch begins, and filled back in the next time that ship's launch window opens. Ships are told apart by their
    //grav engine's thing ID, which stays the same across launches and renames.
    //Crew is remembered as the pawns left off rather than the pawns aboard, because vanilla puts everyone aboard: a new colonist or
    //animal then joins the crew as usual, and only the pawns the player deliberately left behind stay off.

    public class GravshipLaunchRecord : IExposable
    {
        public bool forceVisitorsToLeave = true;
        public bool boardColonyAnimals = true;
        public bool boardColonyMechs = true;

        //pawn load IDs. null pilot means none was recorded; noCopilot means the player launched with the copilot slot empty
        public string pilot;
        public string copilot;
        public bool noCopilot;
        public List<string> leftOff = new List<string>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref forceVisitorsToLeave, "forceVisitorsToLeave", true);
            Scribe_Values.Look(ref boardColonyAnimals, "boardColonyAnimals", true);
            Scribe_Values.Look(ref boardColonyMechs, "boardColonyMechs", true);
            Scribe_Values.Look(ref pilot, "pilot");
            Scribe_Values.Look(ref copilot, "copilot");
            Scribe_Values.Look(ref noCopilot, "noCopilot", false);
            Scribe_Collections.Look(ref leftOff, "leftOff", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && leftOff == null)
            {
                leftOff = new List<string>();
            }
        }
    }

    public class GameComponent_GravshipLaunchMemory : GameComponent
    {
        //grav engine thingIDNumber -> that ship's last launch settings
        private Dictionary<int, GravshipLaunchRecord> records = new Dictionary<int, GravshipLaunchRecord>();

        public GameComponent_GravshipLaunchMemory(Game game)
        {
        }

        public static GameComponent_GravshipLaunchMemory Instance => Current.Game?.GetComponent<GameComponent_GravshipLaunchMemory>();

        public GravshipLaunchRecord Get(Building_GravEngine engine)
        {
            GravshipLaunchRecord record;
            return records.TryGetValue(engine.thingIDNumber, out record) ? record : null;
        }

        public GravshipLaunchRecord GetOrAdd(Building_GravEngine engine)
        {
            GravshipLaunchRecord record = Get(engine);
            if (record == null)
            {
                record = new GravshipLaunchRecord();
                records[engine.thingIDNumber] = record;
            }
            return record;
        }

        private List<int> tmpKeys;
        private List<GravshipLaunchRecord> tmpValues;

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref records, "gravshipLaunchRecords", LookMode.Value, LookMode.Deep, ref tmpKeys, ref tmpValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && records == null)
            {
                records = new Dictionary<int, GravshipLaunchRecord>();
            }
        }
    }

    public static class GravshipLaunchMemory
    {
        public const string PilotRole = "pilot";
        public const string CopilotRole = "copilot";

        public static readonly AccessTools.FieldRef<Dialog_BeginGravshipLaunch, bool> forceVisitorsToLeave =
            AccessTools.FieldRefAccess<Dialog_BeginGravshipLaunch, bool>("forceVisitorsToLeave");
        public static readonly AccessTools.FieldRef<Dialog_BeginGravshipLaunch, bool> boardColonyAnimals =
            AccessTools.FieldRefAccess<Dialog_BeginGravshipLaunch, bool>("boardColonyAnimals");
        public static readonly AccessTools.FieldRef<Dialog_BeginGravshipLaunch, bool> boardColonyMechs =
            AccessTools.FieldRefAccess<Dialog_BeginGravshipLaunch, bool>("boardColonyMechs");
        public static readonly AccessTools.FieldRef<Dialog_BeginRitual, RitualRoleAssignments> assignments =
            AccessTools.FieldRefAccess<Dialog_BeginRitual, RitualRoleAssignments>("assignments");
        public static readonly AccessTools.FieldRef<Dialog_BeginRitual, TargetInfo> target =
            AccessTools.FieldRefAccess<Dialog_BeginRitual, TargetInfo>("target");
        public static readonly AccessTools.FieldRef<Dialog_BeginLordJob, IPawnRoleSelectionWidget> participantsDrawer =
            AccessTools.FieldRefAccess<Dialog_BeginLordJob, IPawnRoleSelectionWidget>("participantsDrawer");
        public static readonly AccessTools.FieldRef<RitualRoleAssignments, Pawn> selectedPawn =
            AccessTools.FieldRefAccess<RitualRoleAssignments, Pawn>("selectedPawn");

        public static Building_GravEngine EngineFor(Dialog_BeginRitual dialog)
        {
            return target(dialog).Thing?.TryGetComp<CompPilotConsole>()?.engine;
        }

        //only pawns the window offers can be restored, so a pawn who has died, left or is away is simply not found
        public static Pawn FindCandidate(RitualRoleAssignments roles, string id)
        {
            if (id == null)
            {
                return null;
            }
            foreach (Pawn pawn in roles.AllCandidatePawns)
            {
                if (pawn.GetUniqueLoadID() == id)
                {
                    return pawn;
                }
            }
            return null;
        }

        public static void Restore(Dialog_BeginGravshipLaunch dialog, GravshipLaunchRecord record)
        {
            forceVisitorsToLeave(dialog) = record.forceVisitorsToLeave;
            boardColonyAnimals(dialog) = record.boardColonyAnimals;
            boardColonyMechs(dialog) = record.boardColonyMechs;

            RitualRoleAssignments roles = assignments(dialog);
            Pawn selected = selectedPawn(roles);

            RestoreRole(roles, PilotRole, FindCandidate(roles, record.pilot), false, selected);
            RestoreRole(roles, CopilotRole, FindCandidate(roles, record.copilot), record.noCopilot, selected);

            foreach (string id in record.leftOff)
            {
                Pawn pawn = FindCandidate(roles, id);
                //RemoveParticipant moves the pawn to the window's unassigned list, as if the player had taken them off by hand.
                //the colonist the window was opened for, and any pawn vanilla requires, stay as vanilla set them
                if (pawn != null && pawn != selected && !roles.Required(pawn) && !roles.Forced(pawn) && roles.PawnParticipating(pawn))
                {
                    roles.RemoveParticipant(pawn);
                }
            }

            //let the outcome comps (quality factors) see the new assignments, the same as after a change made by hand
            (participantsDrawer(dialog) as PawnRitualRoleSelectionWidget)?.Notify_AssignmentsChanged();
        }

        //puts the remembered pawn in the role, or leaves the role empty if the player launched with it empty. Leaves vanilla's choice
        //when the remembered pawn can't take the role now (downed, a child, can't reach the console...), and never moves the colonist
        //the window was opened for
        private static void RestoreRole(RitualRoleAssignments roles, string roleId, Pawn remembered, bool rememberedEmpty, Pawn selected)
        {
            RitualRole role = roles.GetRole(roleId);
            if (role == null || (remembered == null && !rememberedEmpty))
            {
                return;
            }

            Pawn current = roles.FirstAssignedPawn(role);
            if (current == remembered || current == selected && current != null || remembered == selected && remembered != null)
            {
                return;
            }
            if (remembered != null && (roles.Forced(remembered) || roles.PawnNotAssignableReason(remembered, role) != null))
            {
                return;
            }

            //free the slot first: it holds one pawn, so TryAssign fails while vanilla's pick is in it. the pawn taken out joins the crew
            if (current != null)
            {
                if (roles.Forced(current))
                {
                    return;
                }
                roles.TryUnassignAnyRole(current);
            }

            PsychicRitualRoleDef.Reason reason;
            if (remembered != null && !roles.TryAssign(remembered, role, out reason) && current != null)
            {
                //put vanilla's pick back rather than leave a required role empty
                roles.TryAssign(current, role, out reason);
            }
        }

        public static void Record(Dialog_BeginGravshipLaunch dialog, GravshipLaunchRecord record)
        {
            record.forceVisitorsToLeave = forceVisitorsToLeave(dialog);
            record.boardColonyAnimals = boardColonyAnimals(dialog);
            record.boardColonyMechs = boardColonyMechs(dialog);

            RitualRoleAssignments roles = assignments(dialog);
            record.pilot = roles.FirstAssignedPawn(PilotRole)?.GetUniqueLoadID();
            Pawn copilot = roles.FirstAssignedPawn(CopilotRole);
            record.copilot = copilot?.GetUniqueLoadID();
            record.noCopilot = copilot == null;

            //pawns offered this time are updated; pawns not offered (away, or no longer around) keep what was remembered for them
            foreach (Pawn pawn in roles.AllCandidatePawns)
            {
                string id = pawn.GetUniqueLoadID();
                if (roles.PawnParticipating(pawn))
                {
                    record.leftOff.Remove(id);
                }
                else if (!record.leftOff.Contains(id))
                {
                    record.leftOff.Add(id);
                }
            }
        }
    }

    //fills the window in after vanilla's own auto-fill, which happens in PostOpen. Dialog_BeginGravshipLaunch doesn't override
    //PostOpen, so the patch goes on the base class
    [HarmonyPatch(typeof(Dialog_BeginRitual), nameof(Dialog_BeginRitual.PostOpen))]
    public static class Patch_GravshipLaunchRestore
    {
        public static void Postfix(Dialog_BeginRitual __instance)
        {
            Dialog_BeginGravshipLaunch dialog = __instance as Dialog_BeginGravshipLaunch;
            if (dialog == null || !TksFixesMod.settings.rememberGravshipLaunch)
            {
                return;
            }

            Building_GravEngine engine = GravshipLaunchMemory.EngineFor(dialog);
            GravshipLaunchRecord record = engine == null ? null : GameComponent_GravshipLaunchMemory.Instance?.Get(engine);
            if (record != null)
            {
                GravshipLaunchMemory.Restore(dialog, record);
            }
        }
    }

    //saves the window's settings when the player clicks Begin. Closing the window without launching saves nothing
    [HarmonyPatch(typeof(Dialog_BeginGravshipLaunch), "Start")]
    public static class Patch_GravshipLaunchRecord
    {
        public static void Prefix(Dialog_BeginGravshipLaunch __instance)
        {
            if (!TksFixesMod.settings.rememberGravshipLaunch)
            {
                return;
            }

            Building_GravEngine engine = GravshipLaunchMemory.EngineFor(__instance);
            GameComponent_GravshipLaunchMemory memory = GameComponent_GravshipLaunchMemory.Instance;
            if (engine != null && memory != null)
            {
                GravshipLaunchMemory.Record(__instance, memory.GetOrAdd(engine));
            }
        }
    }
}
