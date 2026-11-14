using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace CombatAI.Behavior
{
    public static class BehaviorAuthority
    {
        public static BehaviorState State(Pawn p) => p?.AI()?.behavior;
        public static bool OwnedCarry(Pawn p) => p?.CurJobDef == BehaviorDefOf.CombatAI_EvacuateCompanion;
        public static bool Eligible(Pawn p) => p != null && p.Spawned && !p.Dead && p.RaceProps.Humanlike &&
            p.Faction != null && !p.IsPrisoner && !p.IsQuestLodger() && !Find.QuestManager.IsReservedByAnyQuest(p) && p.guest?.HostFaction == null;
        public static bool Departure(Pawn p)
        {
            LordToil toil = p.GetLord()?.CurLordToil;
            return toil is LordToil_ExitMap || toil is LordToil_PanicFlee ||
                p.mindState?.duty?.def == DutyDefOf.ExitMapBest || p.mindState?.duty?.def == DutyDefOf.ExitMapRandom || p.mindState?.duty?.def == DutyDefOf.ExitMapNearDutyTarget ||
                p.mindState?.duty?.def == DutyDefOf.ExitMapBestAndDefendSelf ||
                p.CurJob?.exitMapOnArrival == true;
        }
        public static bool KnownMission(Pawn p)
        {
            Type t = p.GetLord()?.LordJob?.GetType();
            if (p.Faction == Faction.OfPlayer) return p.AI()?.IsAIAutoControlled == true;
            return t == typeof(LordJob_AssaultColony) || t == typeof(LordJob_StageThenAttack) || t == typeof(LordJob_Siege) ||
                t == typeof(LordJob_Steal) || t?.Name == "LordJob_AssistColony" || t?.Name == "LordJob_DefendPoint" ||
                t?.Name == "LordJob_TradeWithColony" || t?.Name == "LordJob_VisitColony" || t?.Name == "LordJob_ExitMapBest" || t?.Name == "LordJob_ExitMapNear";
        }
        private static bool AssaultFlag(LordJob job, string field) => AccessTools.Field(typeof(LordJob_AssaultColony), field)?.GetValue(job) is bool value && value;
        public static bool Specialist(Pawn p)
        {
            LordJob job = p.GetLord()?.LordJob;
            return job is LordJob_Siege || job is LordJob_AssaultColony && (AssaultFlag(job, "sappers") || AssaultFlag(job, "breachers"));
        }
        public static bool RuinMission(Pawn p)
        {
            Lord lord = p.GetLord();
            return p.Map?.Parent?.def?.defName == "AbandonedBase" && lord?.LordJob?.GetType() == typeof(LordJob_AssaultColony) &&
                lord.CurLordToil?.GetType() == typeof(LordToil_AssaultColony) && !Specialist(p) && AssaultFlag(lord.LordJob, "canSteal");
        }
        public static bool CollectionMission(Pawn p) => Eligible(p) && p.Faction != Faction.OfPlayer && KnownMission(p) &&
            !Specialist(p) && (p.GetLord()?.CurLordToil is LordToil_StealCover || RuinMission(p));
        public static bool Protected(Pawn p, bool nativePanic = false)
        {
            if (p == null || !p.Spawned || p.Dead || p.Downed || p.jobs == null || p.mindState == null) return true;
            if (p.IsPrisoner || p.IsQuestLodger() || Find.QuestManager.IsReservedByAnyQuest(p) || p.guest?.HostFaction != null) return true;
            if (p.InMentalState && !(nativePanic && p.MentalStateDef == MentalStateDefOf.PanicFlee)) return true;
            if (p.Faction == Faction.OfPlayer && p.AI()?.IsAIAutoControlled != true) return true;
            Job job = p.CurJob;
            BehaviorState state = State(p);
            // A queued order is authoritative even if the current CAI job is still running.
            if (p.jobs.jobQueue.Count > 0)
                for (int i = 0; i < p.jobs.jobQueue.Count; i++)
                    if (p.jobs.jobQueue[i].job.playerForced) return true;
            if (job == null) return false;
            if (job.playerForced || job.playerInterruptedForced) return true;
            if (OwnedCarry(p)) return false;
            if (job.def.forceCompleteBeforeNextJob || !job.def.playerInterruptible || p.jobs.curDriver?.PlayerInterruptable == false) return true;
            if (p.carryTracker?.CarriedThing != null) return true;
            if (job.def == JobDefOf.Kidnap || job.def == JobDefOf.Rescue || job.def == JobDefOf.LayDown && (job.loadID != state?.LastOwnedJobId || job.restUntilHealed || job.forceSleep) ||
                job.def == JobDefOf.TendPatient) return true;
            string name = job.def.driverClass?.FullName ?? "";
            if (name.IndexOf("animation", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("duel", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (job.loadID == state?.LastOwnedJobId || state?.OwnedQueuedJobs.Contains(job.loadID) == true) return false;
            // Vanilla owns ordinary mission jobs. Other controllers must opt into no interruption by default.
            if (job.def.driverClass?.Assembly != typeof(Pawn).Assembly && !job.def.defName.StartsWith("CombatAI_", StringComparison.Ordinal)) return true;
            return false;
        }
        public static bool HasPlayerOrder(Pawn p)
        {
            if (p?.CurJob?.playerForced == true || p?.CurJob?.playerInterruptedForced == true) return true;
            if (p?.jobs == null) return false;
            for (int i = 0; i < p.jobs.jobQueue.Count; i++) if (p.jobs.jobQueue[i].job.playerForced) return true;
            return false;
        }
        public static bool Reconcile(Pawn p)
        {
            BehaviorState s = State(p);
            if (s == null) return false;
            bool incompatible = s.FactionId != p.Faction?.loadID || !Eligible(p) || p.GetLord() != null && !KnownMission(p);
            if (!incompatible) return false;
            s.Completed = true;
            s.CollectionActive = false;
            p.Map?.GetComponent<MapComponent_BehaviorCoordinator>().ReleaseRescuer(p);
            p.jobs?.jobQueue.RemoveAll(p, queued => !queued.playerForced && s.OwnedQueuedJobs.Contains(queued.loadID));
            s.OwnedQueuedJobs.Clear();
            // Only stop our own action; native carrying cleanup places a captured passenger safely.
            if (p.jobs != null && p.CurJob?.loadID == s.LastOwnedJobId && !HasPlayerOrder(p))
                p.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
            p.AI().behavior = null;
            return true;
        }
        public static bool CanTactical(Pawn p)
        {
            if (p == null || Protected(p) || OwnedCarry(p)) return false;
            BehaviorState s = State(p);
            return s == null || !s.Withdrawing && !s.CollectionActive && s.Intent != BehaviorIntent.Recover;
        }
        public static bool CanDuty(Pawn p) => CanTactical(p) && (!Eligible(p) || KnownMission(p)) && !Specialist(p);
    }
}
