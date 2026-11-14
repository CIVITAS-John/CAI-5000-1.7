using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Utility;
using Verse;
using Verse.AI;
using Verse.AI.Group;
namespace CombatAI.Behavior
{
    public static class BehaviorController
    {
        public static BehaviorState Acquire(Pawn p, bool nativePanic = false)
        {
            if (!BehaviorAuthority.Eligible(p) || !BehaviorAuthority.KnownMission(p) && !nativePanic) return BehaviorAuthority.State(p);
            var comp = p.AI(); if (comp == null) return null;
            BehaviorState s = comp.behavior;
            int now = Find.TickManager.TicksGame;
            if (s == null || s.Completed)
                s = comp.behavior = new BehaviorState { Acquired = now, EncounterMap = p.Map.uniqueID,
                    EncounterLord = p.GetLord()?.loadID ?? -1, FactionId = p.Faction.loadID };
            if (!s.CollectionActive && !s.Withdrawing && BehaviorAuthority.CollectionMission(p))
            {
                s.CollectionActive = true; s.Ruin = BehaviorAuthority.RuinMission(p);
                s.CollectionBudget = Math.Max(600, Finder.Settings.BehaviorCollectionBudget);
                s.CollectionDeadline = now + 15000;
                s.ExplorationLimit = Math.Max(0, Math.Min(3, Finder.Settings.BehaviorExploration));
            }
            return s;
        }
        public static bool Reevaluate(Pawn p, bool urgent = false) => Decide(p, urgent, false, out _);
        private static bool Decide(Pawn p, bool urgent, bool think, out Job proposed)
        {
            proposed = null;
            if (p?.AI() == null || !p.Spawned) return false;
            BehaviorAuthority.Reconcile(p);
            BehaviorState s = Acquire(p);
            if (s == null || !BehaviorAuthority.Eligible(p)) return !BehaviorAuthority.CanTactical(p);
            if (!BehaviorAuthority.KnownMission(p) && !s.Withdrawing) return true;
            if (BehaviorAuthority.Protected(p)) return true;
            int now = Find.TickManager.TicksGame;
            if (!urgent && s.LastEvaluation == now) return s.Withdrawing || s.CollectionActive || s.Intent == BehaviorIntent.Recover;
            Thing threat = BehaviorSafety.Threat(p);
            bool contact = threat != null || BehaviorSafety.PartyContact(p);
            bool freshContact = now - s.LastContact > 300;
            s.AdvanceClock(now, contact); s.UrgentRequested = false;
            if (threat != null)
            {
                s.LastKnownContact = threat.Position;
                if (!s.EngagementAnchor.IsValid || freshContact) s.EngagementAnchor = p.Position;
            }
            bool player = p.Faction == Faction.OfPlayer;
            bool medical = BehaviorSafety.Medical(p);
            bool panic = p.health.hediffSet.PainTotal >= .7f;
            bool departing = !player && BehaviorAuthority.Departure(p);
            bool fit = BehaviorSafety.Fit(p) && MassUtility.FreeSpace(p) >= .1f &&
                !(p.needs.food?.CurLevelPercentage < .1f) && !(p.needs.rest?.CurLevelPercentage < .08f);
            // Record nonoptional intent before path work, hazards, or optional rescue searches.
            if (!player)
            {
                if (medical) s.Commit(WithdrawalReason.Medical, now);
                if (panic) s.Commit(WithdrawalReason.Panic, now);
                if (departing) s.Commit(WithdrawalReason.Departure, now);
                if (s.CollectionExpired(now)) s.Commit(WithdrawalReason.Collection, now);
                if (s.CollectionActive && !fit) s.Commit(WithdrawalReason.Capacity, now);
            }
            bool hazard = BehaviorSafety.HazardAt(p, p.Position) > .1f;
            Pawn patient = !player && !panic && fit && !hazard && !BehaviorAuthority.OwnedCarry(p) &&
                (s.Withdrawing || !BehaviorAuthority.Specialist(p)) ? BehaviorSafety.FindPatient(p, s) : null;
            var evidence = p.Map.GetComponent<MapComponent_BehaviorCoordinator>().ObserveParty(p);
            bool outmatched = threat != null && (evidence.Enemies > Math.Max(2, evidence.Allies * 2) ||
                evidence.Casualties > 0 && evidence.Enemies > evidence.Allies) && p.AI().TookDamageRecently(180);
            if (!medical && !panic) s.TryCompleteRecovery(now, outmatched, player);
            var context = new BehaviorContext(now, p.CurJob?.loadID ?? -1, player: player, hazard: hazard,
                carrying: BehaviorAuthority.OwnedCarry(p), medical: medical, panic: panic, departing: departing,
                rescue: patient != null, contact: contact, outmatched: outmatched,
                need: !contact && NeedsAttention(p),
                collection: s.CollectionActive, collectionExpired: s.CollectionExpired(now), fit: fit);
            BehaviorDecision decision = BehaviorPolicy.Evaluate(context, s);
            p.Map.GetComponent<MapComponent_BehaviorCoordinator>().Decisions++;
            return Apply(p, decision, patient, think, out proposed);
        }
        public static bool TryApply(Pawn p, BehaviorDecision d, Pawn patient = null) => Apply(p, d, patient, false, out _);
        private static bool Apply(Pawn p, BehaviorDecision d, Pawn patient, bool think, out Job proposed)
        {
            proposed = null;
            BehaviorState s = BehaviorAuthority.State(p);
            int now = Find.TickManager.TicksGame;
            if (s == null || now > d.Expires || (p.CurJob?.loadID ?? -1) != d.ExpectedJobId || BehaviorAuthority.Protected(p)) return true;
            s.Commit(d.Reasons, now); s.LastReason = d.Reason;
            if (s.Withdrawing && s.OwnedQueuedJobs.Count > 0)
            {
                p.jobs.jobQueue.RemoveAll(p, queued => !queued.playerForced && s.OwnedQueuedJobs.Contains(queued.loadID));
                s.OwnedQueuedJobs.Clear();
            }
            if (d.Kind == DecisionKind.Continue && d.Action == BehaviorAction.Carry) s.Intent = BehaviorIntent.Evacuate;
            if (d.Kind == DecisionKind.Preserve || d.Kind == DecisionKind.Continue) return true;
            if (d.Kind == DecisionKind.Yield)
            {
                if (!s.Withdrawing && !s.CollectionActive && p.Faction != Faction.OfPlayer && !BehaviorAuthority.Specialist(p) &&
                    (d.Action == BehaviorAction.Combat || d.Action == BehaviorAction.Mission) && !BehaviorScavenging.WeaponUsable(p))
                {
                    Job rearm = BehaviorScavenging.Rearm(p);
                    if (rearm != null) return Issue(p, rearm, think, out proposed);
                    if (d.Action == BehaviorAction.Combat) return Apply(p,
                        new BehaviorDecision(new BehaviorContext(now, d.ExpectedJobId), DecisionKind.Issue, BehaviorAction.Recover, WithdrawalReason.None, "unarmed disengagement"), null, think, out proposed);
                }
                if (p.Map.GetComponent<MapComponent_BehaviorCoordinator>().Covering(p))
                {
                    if (p.CurJobDef == JobDefOf.Wait_Combat && p.CurJob.loadID == s.LastOwnedJobId) return true;
                    return Issue(p, JobMaker.MakeJob(JobDefOf.Wait_Combat, 90, true), think, out proposed);
                }
                if (d.Action == BehaviorAction.Mission && !s.CollectionActive && p.Faction != Faction.OfPlayer && !BehaviorAuthority.Specialist(p) &&
                    s.LastKnownContact.IsValid && now - s.LastContact < 300 && s.LastInvestigation != s.LastContact &&
                    s.LastKnownContact.InHorDistOf(p.Position, 20) && BehaviorSafety.MissionCell(p, s.LastKnownContact) &&
                    BehaviorSafety.SafePath(p, p.Position, s.LastKnownContact, 30))
                {
                    s.LastInvestigation = s.LastContact;
                    Job observe = JobMaker.MakeJob(JobDefOf.Goto, s.LastKnownContact); observe.expiryInterval = 180;
                    return Issue(p, observe, think, out proposed);
                }
                if (s.Intent == BehaviorIntent.Recover) s.Intent = BehaviorIntent.Mission;
                return false;
            }
            if (BehaviorAuthority.OwnedCarry(p)) return true;
            Job job = MakeJob(p, d.Action, patient);
            if (p.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred && p.CurJob != null && !think)
            { Discard(p, job); s.UrgentRequested = true; return true; }
            if (job == null)
            {
                if (!s.Withdrawing && !s.CollectionActive && d.Action != BehaviorAction.Recover) return false;
                job = JobMaker.MakeJob(JobDefOf.Wait_Combat, 120, true);
            }
            if ((p.CurJob?.loadID ?? -1) != d.ExpectedJobId || BehaviorAuthority.Protected(p)) { Discard(p, job); return true; }
            if (p.CurJob?.def == job.def && p.CurJob.targetA == job.targetA && p.CurJob.loadID == s.LastOwnedJobId)
            { Discard(p, job); return true; }
            return Issue(p, job, think, out proposed);
        }
        private static bool Issue(Pawn p, Job job, bool think, out Job proposed)
        {
            proposed = null;
            BehaviorState s = BehaviorAuthority.State(p);
            int id = job.loadID;
            s.LastOwnedJobId = id;
            if (think) { proposed = job; return true; }
            p.jobs.StartJob(job, JobCondition.InterruptForced, keepCarryingThingOverride: false, preToilReservationsCanFail: true);
            if (p.CurJob?.loadID != id && !p.jobs.jobQueue.Contains(job))
            {
                if (s.LastOwnedJobId == id) s.LastOwnedJobId = -1;
                return s.Withdrawing || s.CollectionActive || s.Intent == BehaviorIntent.Recover;
            }
            if (p.CurJob?.loadID != id && !s.OwnedQueuedJobs.Contains(id)) s.OwnedQueuedJobs.Add(id);
            return true;
        }
        private static void Discard(Pawn p, Job job)
        {
            if (job == null) return;
            if (job.def == BehaviorDefOf.CombatAI_EvacuateCompanion && (p.CurJobDef != job.def || p.CurJob.targetA != job.targetA))
            {
                p.Map.GetComponent<MapComponent_BehaviorCoordinator>().Release(job.targetA.Pawn, p);
                if (BehaviorAuthority.State(p)?.Patient == job.targetA.Pawn) BehaviorAuthority.State(p).Patient = null;
            }
            JobMaker.ReturnToPool(job);
        }
        private static bool NeedsAttention(Pawn p) => p.needs.food?.CurLevelPercentage < .3f || p.needs.rest?.CurLevelPercentage < .2f ||
            p.health.HasHediffsNeedingTend() || !Mod_CE.active && ReloadableUtility.FindSomeReloadableComponent(p, false) != null;
        public static Job MakeJob(Pawn p, BehaviorAction action, Pawn patient = null)
        {
            BehaviorState s = BehaviorAuthority.State(p); int now = Find.TickManager.TicksGame;
            if (action == BehaviorAction.Hazard || action == BehaviorAction.Recover)
            {
                if (action == BehaviorAction.Recover && s.Intent != BehaviorIntent.Recover && !s.Withdrawing)
                { s.Intent = BehaviorIntent.Recover; s.IntentSince = now; s.RecoveryUntil = now + 900; }
                if (BehaviorSafety.TrySaferCell(p, out IntVec3 cell, action == BehaviorAction.Hazard))
                { Job move = JobMaker.MakeJob(CombatAI_JobDefOf.CombatAI_Goto_Retreat, cell); move.expiryInterval = 180; return move; }
                return JobMaker.MakeJob(JobDefOf.Wait_Combat, 120, true);
            }
            if (action == BehaviorAction.Rescue && patient != null && BehaviorSafety.RescuePlan(p, s, patient, out IntVec3 rescueExit, out _) &&
                p.Map.GetComponent<MapComponent_BehaviorCoordinator>().Claim(patient, p))
            {
                s.Patient = patient;
                p.Map.GetComponent<MapComponent_BehaviorCoordinator>().AssignCover(p, patient);
                Job rescue = JobMaker.MakeJob(BehaviorDefOf.CombatAI_EvacuateCompanion, patient, rescueExit); rescue.count = 1;
                return rescue;
            }
            if (action == BehaviorAction.Rescue) return null;
            if (action == BehaviorAction.Exit || s.Withdrawing)
            {
                if (p.Faction == Faction.OfPlayer) return MakeJob(p, BehaviorAction.Recover);
                if ((s.Reasons & WithdrawalReason.Panic) == 0 && p.health.hediffSet.BleedRateTotal > 0 &&
                    BehaviorSafety.Threat(p) == null && BehaviorSafety.HazardAt(p, p.Position) <= .1f &&
                    HealthUtility.TicksUntilDeathDueToBloodLoss(p) > BehaviorSafety.TendTicks(p) + 180)
                {
                    Job stabilize = new BehaviorSelfTendGiver().Give(p);
                    if (stabilize != null) return stabilize;
                }
                if (BehaviorSafety.TryExit(p, s, out IntVec3 exit))
                {
                    Job go = JobMaker.MakeJob(JobDefOf.Goto, exit); go.exitMapOnArrival = true;
                    go.locomotionUrgency = LocomotionUrgency.Jog; go.expiryInterval = 120; go.checkOverrideOnExpire = true; return go;
                }
                return MakeJob(p, BehaviorAction.Recover);
            }
            if (action == BehaviorAction.Combat)
            {
                Thing t = BehaviorSafety.Threat(p); Verb verb = t == null ? null : p.TryGetAttackVerb(t);
                if (verb?.IsMeleeAttack == true && t.Position.InHorDistOf(s.EngagementAnchor, 12) && BehaviorSafety.SafePath(p, p.Position, t.Position, 20))
                { Job melee = JobMaker.MakeJob(BehaviorDefOf.CombatAI_DefendCompanion, t, s.EngagementAnchor); melee.expiryInterval = 90; melee.maxNumMeleeAttacks = 1; return melee; }
                return verb?.CanHitTarget(t) == true ? JobMaker.MakeJob(JobDefOf.Wait_Combat, 90, true) : MakeJob(p, BehaviorAction.Recover);
            }
            if (action == BehaviorAction.Need)
            {
                Job need = p.health.HasHediffsNeedingTend() && HealthUtility.TicksUntilDeathDueToBloodLoss(p) > BehaviorSafety.TendTicks(p) + 180 ? new BehaviorSelfTendGiver().Give(p) : null;
                if (need != null) return need;
                need = !Mod_CE.active ? new BehaviorReloadGiver().Give(p) : null;
                if (SafeNeed(p, need)) return need;
                Discard(p, need);
                need = p.needs.food?.CurLevelPercentage < .3f ? new BehaviorFoodGiver().Give(p) : null;
                if (SafeNeed(p, need)) return need;
                Discard(p, need);
                if (p.needs.rest?.CurLevelPercentage < .2f)
                {
                    Job rest = new BehaviorRestGiver().Give(p);
                    if (SafeNeed(p, rest)) return rest;
                    Discard(p, rest);
                }
                if (s.CollectionActive) return MakeJob(p, BehaviorAction.Collect);
                return null;
            }
            if (action == BehaviorAction.Collect) return BehaviorScavenging.Select(p, s);
            return null;
        }
        private static bool SafeNeed(Pawn p, Job job)
        {
            if (job == null || job.def == JobDefOf.PredatorHunt) return false;
            bool Safe(LocalTargetInfo target) => !target.IsValid || target.Thing == p ||
                target.Thing?.ParentHolder is Pawn_EquipmentTracker equipment && equipment.pawn == p ||
                target.Thing?.ParentHolder is Pawn_ApparelTracker apparel && apparel.pawn == p || target.Cell.InHorDistOf(p.Position, 12) &&
                BehaviorSafety.Observed(p, target.Cell) && BehaviorSafety.SafePath(p, p.Position, target.Cell, 20);
            if (!Safe(job.targetA) || !Safe(job.targetB)) return false;
            if (job.targetQueueB != null) foreach (LocalTargetInfo target in job.targetQueueB) if (!Safe(target)) return false;
            BehaviorState state = BehaviorAuthority.State(p);
            int allowance = state?.CollectionActive == true ? Math.Min(state.CollectionDeadline - Find.TickManager.TicksGame, state.CollectionBudget - state.CollectionElapsed) : 600;
            if (allowance < 60) return false;
            job.expiryInterval = Math.Min(600, allowance); job.checkOverrideOnExpire = true;
            return true;
        }
        public static Job ThinkJob(Pawn p)
        {
            Decide(p, true, true, out Job job);
            return job;
        }
    }
    internal sealed class BehaviorSelfTendGiver : JobGiver_SelfTend
    {
        internal Job Give(Pawn p)
        {
            if (p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) || p.Faction == Faction.OfPlayer && p.playerSettings?.selfTend != true) return null;
            BehaviorState s = BehaviorAuthority.State(p);
            int ticks = BehaviorSafety.TendTicks(p);
            if (!s.Withdrawing && (ticks > 600 || s.CollectionActive &&
                (Find.TickManager.TicksGame + ticks >= s.CollectionDeadline || s.CollectionElapsed + ticks >= s.CollectionBudget))) return null;
            return TryGiveJob(p);
        }
    }
    internal sealed class BehaviorReloadGiver
    {
        internal Job Give(Pawn p)
        {
            if (!p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return null;
            var reloadable = ReloadableUtility.FindSomeReloadableComponent(p, false);
            if (reloadable == null) return null;
            int minimum = reloadable.MinAmmoNeeded(true), maximum = reloadable.MaxAmmoNeeded(true), found = 0;
            if (p.carryTracker.AvailableStackSpace(reloadable.AmmoDef) < minimum) return null;
            var ammo = new List<Thing>();
            for (int i = 0; i < GenRadial.NumCellsInRadius(12) && found < maximum; i++)
            {
                IntVec3 cell = p.Position + GenRadial.RadialPattern[i];
                if (!cell.InBounds(p.Map) || !BehaviorSafety.Observed(p, cell)) continue;
                var things = p.Map.thingGrid.ThingsListAt(cell);
                for (int j = 0; j < Math.Min(8, things.Count) && found < maximum; j++)
                {
                    Thing t = things[j];
                    if (t.def != reloadable.AmmoDef || t.IsForbidden(p) || !p.CanReserve(t) ||
                        p.Faction != Faction.OfPlayer && !BehaviorScavenging.OwnershipAllows(p, t)) continue;
                    ammo.Add(t); found += t.stackCount;
                }
            }
            return found >= minimum ? JobGiver_Reload.MakeReloadJob(reloadable, ammo) : null;
        }
    }
    internal sealed class BehaviorFoodGiver : JobGiver_GetFood { internal Job Give(Pawn p) => TryGiveJob(p); }
    internal sealed class BehaviorRestGiver : JobGiver_GetRest { internal Job Give(Pawn p) => TryGiveJob(p); }
}
