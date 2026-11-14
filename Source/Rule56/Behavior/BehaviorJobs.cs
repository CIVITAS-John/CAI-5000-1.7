using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
namespace CombatAI.Behavior
{
    [DefOf]
    public static class BehaviorDefOf
    {
        public static JobDef CombatAI_TakeLoot, CombatAI_Explore, CombatAI_EvacuateCompanion, CombatAI_DefendCompanion;
        static BehaviorDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BehaviorDefOf));
    }
    public class JobDriver_BehaviorInventory : JobDriver_TakeInventory
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => !BehaviorScavenging.CanTake(pawn, job.targetA.Thing, false));
            ThingDef def = job.targetA.Thing.def;
            List<Toil> toils = base.MakeNewToils().ToList();
            Toil transfer = toils[toils.Count - 1]; System.Action vanilla = transfer.initAction;
            transfer.initAction = () =>
            {
                if (!BehaviorScavenging.CanTake(pawn, job.targetA.Thing, false)) { EndJobWith(JobCondition.Incompletable); return; }
                job.count = System.Math.Min(job.count, BehaviorScavenging.Count(pawn, job.targetA.Thing));
                if (job.count <= 0) { EndJobWith(JobCondition.Incompletable); return; }
                int before = Count(def); vanilla(); int gained = Count(def) - before;
                BehaviorState state = BehaviorAuthority.State(pawn);
                if (state != null && gained > 0) { state.ActualLootCount += gained; state.LastPickup = Find.TickManager.TicksGame; state.LootSearchCursor = state.LootSearchCells = 0; }
            };
            foreach (Toil toil in toils) yield return toil;
        }
        private int Count(ThingDef def) => pawn.inventory.innerContainer.Where(t => t.def == def).Sum(t => t.stackCount);
    }
    public class JobDriver_BehaviorExplore : JobDriver_Goto
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => BehaviorAuthority.State(pawn)?.Withdrawing != false || !BehaviorSafety.Fit(pawn) || BehaviorSafety.Threat(pawn) != null || BehaviorSafety.PartyContact(pawn));
            foreach (Toil toil in base.MakeNewToils()) yield return toil;
        }
    }
    public class JobDriver_BehaviorMelee : JobDriver_AttackMelee
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => BehaviorAuthority.State(pawn)?.Withdrawing != false || !job.targetA.HasThing || !job.targetA.Thing.Spawned ||
                job.targetA.Thing is Pawn target && (target.Downed || target.IsPsychologicallyInvisible()) ||
                !job.targetA.Cell.InHorDistOf(job.targetB.Cell, 12) || !GenSight.LineOfSight(pawn.Position, job.targetA.Cell, pawn.Map));
            foreach (Toil toil in base.MakeNewToils()) yield return toil;
        }
    }
    public class JobGiver_BehaviorPanicRescue : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!BehaviorAuthority.Eligible(pawn) || pawn.Faction == Faction.OfPlayer || pawn.MentalStateDef != MentalStateDefOf.PanicFlee ||
                BehaviorAuthority.Protected(pawn, true) || !BehaviorSafety.Fit(pawn)) return null;
            BehaviorState s = BehaviorController.Acquire(pawn, true); if (s == null) return null;
            Pawn patient = BehaviorSafety.FindPatient(pawn, s, true);
            if (patient == null) return null;
            Job job = BehaviorController.MakeJob(pawn, BehaviorAction.Rescue, patient);
            if (job != null) s.LastOwnedJobId = job.loadID;
            return job;
        }
    }
    [HarmonyPatch(typeof(Pawn_PathFollower), "MakeBashBlockerJob")]
    internal static class BehaviorCarryBlockerPatch
    {
        private static bool Prefix(Pawn ___pawn)
        {
            if (BehaviorAuthority.OwnedCarry(___pawn) && ___pawn.carryTracker.CarriedThing is Pawn &&
                ___pawn.jobs.curDriver is JobDriver_BehaviorEvacuate driver)
            { driver.ReplanBlockedCarry(); return false; }
            return true;
        }
    }
    public class JobDriver_BehaviorEvacuate : JobDriver
    {
        private Pawn Patient => job.targetA.Thing as Pawn;
        private bool Carrying => pawn.carryTracker.CarriedThing == Patient && Patient != null;
        private int nextRouteCheck, stabilizationRemaining;
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref stabilizationRemaining, "stabilizationRemaining");
        }
        public void ReplanBlockedCarry()
        {
            pawn.pather.StopDead();
            BehaviorState s = BehaviorAuthority.State(pawn);
            if (s == null) return;
            s.Exit = IntVec3.Invalid;
            s.FailedRoute(Find.TickManager.TicksGame);
            s.LastReason = "blocked carrying route";
            nextRouteCheck = Find.TickManager.TicksGame + 30;
        }
        public override void Notify_PatherFailed()
        {
            if (Carrying) ReplanBlockedCarry();
            else base.Notify_PatherFailed();
        }
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (Patient == null) return false;
            var coordinator = pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>();
            if (coordinator.Claim(Patient, pawn) && pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed)) return true;
            coordinator.Release(Patient, pawn);
            BehaviorState s = BehaviorAuthority.State(pawn);
            if (s != null) { s.Patient = null; s.RescueRetryAt = Find.TickManager.TicksGame + 300; }
            return false;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            if (Patient != null && pawn.Map != null) pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().Claim(Patient, pawn);
            AddFinishAction(_ =>
            {
                if (pawn.Map != null) pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().Release(Patient, pawn);
                BehaviorState state = BehaviorAuthority.State(pawn);
                if (state != null) { state.Patient = null; state.RescueRetryAt = Find.TickManager.TicksGame + 300; }
                // Native cleanup handles incapacity or player interruption and places a passenger safely.
            });
            Toil approach = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
            approach.AddPreTickAction(() =>
            {
                if (!pawn.IsHashIntervalTick(30)) return;
                BehaviorState s = BehaviorAuthority.State(pawn);
                bool feasible = s != null && BehaviorSafety.RescuePlan(pawn, s, Patient, out _, out _);
                if (!feasible && !pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred) EndJobWith(JobCondition.Incompletable);
            });
            approach.FailOn(() => !BehaviorSafety.PatientAllowed(pawn, Patient));
            yield return approach;
            Toil stabilize = ToilMaker.MakeToil("CAI immediate patient stabilization");
            stabilize.defaultCompleteMode = ToilCompleteMode.Never;
            stabilize.tickAction = () =>
            {
                BehaviorState s = BehaviorAuthority.State(pawn);
                if (s == null || !BehaviorSafety.PatientAllowed(pawn, Patient) || !pawn.CanReachImmediate(Patient, PathEndMode.ClosestTouch)) { EndJobWith(JobCondition.Incompletable); return; }
                if (stabilizationRemaining == 0)
                {
                    if (!BehaviorSafety.RescuePlan(pawn, s, Patient, out _, out bool needed))
                    {
                        if (!pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred) EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    if (!needed) { ReadyForNextToil(); return; }
                    stabilizationRemaining = BehaviorSafety.TendTicks(pawn);
                }
                if (!BehaviorSafety.CanStabilize(pawn, Patient)) { EndJobWith(JobCondition.Incompletable); return; }
                if (--stabilizationRemaining <= 0)
                {
                    TendUtility.DoTend(pawn, Patient, null);
                    ReadyForNextToil();
                }
            };
            yield return stabilize;
            Toil pickup = ToilMaker.MakeToil("CAI validate evacuation pickup");
            pickup.defaultCompleteMode = ToilCompleteMode.Never;
            pickup.tickAction = () =>
            {
                if (!pawn.IsHashIntervalTick(15)) return;
                BehaviorState s = BehaviorAuthority.State(pawn);
                if (s == null || !pawn.CanReachImmediate(Patient, PathEndMode.ClosestTouch)) { EndJobWith(JobCondition.Incompletable); return; }
                if (!BehaviorSafety.RescuePlan(pawn, s, Patient, out _, out bool stillNeedsTend))
                {
                    if (!pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred) EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (stillNeedsTend || pawn.carryTracker.TryStartCarry(Patient, 1) != 1) { EndJobWith(JobCondition.Incompletable); return; }
                s.Commit(WithdrawalReason.Departure, Find.TickManager.TicksGame); s.Intent = BehaviorIntent.Evacuate;
                ReadyForNextToil();
            };
            yield return pickup;
            Toil carry = ToilMaker.MakeToil("CAI passenger-safe walking evacuation");
            carry.defaultCompleteMode = ToilCompleteMode.Never;
            carry.tickAction = () =>
            {
                BehaviorState s = BehaviorAuthority.State(pawn);
                if (s == null || !Carrying) { EndJobWith(JobCondition.Incompletable); return; }
                if (Patient.Dead || pawn.Faction != Patient.Faction || pawn.Faction == Faction.OfPlayer)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                    EndJobWith(JobCondition.Incompletable); return;
                }
                // A recovered same-faction patient completes extraction in the same container.
                if (pawn.Position.OnEdge(pawn.Map) || pawn.Map.exitMapGrid.IsExitCell(pawn.Position))
                {
                    s.Completed = true;
                    pawn.ExitMap(true, CellRect.WholeMap(pawn.Map).GetClosestEdge(pawn.Position));
                    return;
                }
                int now = Find.TickManager.TicksGame;
                if (now < nextRouteCheck) return;
                nextRouteCheck = now + 30;
                if (BehaviorSafety.HazardAt(pawn, pawn.Position) > .1f && BehaviorSafety.TrySaferCell(pawn, out IntVec3 safer, true))
                { pawn.pather.StartPath(safer, PathEndMode.OnCell); return; }
                if (pawn.pather.Moving && now < s.RetryAt) return;
                if (BehaviorSafety.TryExit(pawn, s, out IntVec3 exit)) pawn.pather.StartPath(exit, PathEndMode.OnCell);
                else
                {
                    if (pawn.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred) return;
                    pawn.pather.StopDead();
                    if (BehaviorSafety.TrySaferCell(pawn, out IntVec3 shelter, false)) pawn.pather.StartPath(shelter, PathEndMode.OnCell);
                }
            };
            yield return carry;
        }
    }
}
