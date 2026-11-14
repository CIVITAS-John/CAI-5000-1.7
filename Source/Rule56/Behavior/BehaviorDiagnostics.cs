#if CAI_1_7
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI;

namespace CombatAI.Behavior
{
    // Observes an initialized game only. These actions do not create state, run planners,
    // change jobs, or turn absence of a rescue fixture into a passing driver test.
    public static class BehaviorDiagnostics
    {
        [DebugAction("CAI behavior", "Inspect selected pawns", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void InspectSelected()
        {
            List<Pawn> selected = Find.Selector.SelectedPawns;
            if (selected.Count == 0) { Log.Message("[CAI behavior] Select a pawn to inspect its current owner and intent."); return; }
            foreach (Pawn pawn in selected) Log.Message(Describe(pawn));
            ReportCounters(Find.CurrentMap);
        }

        [DebugAction("CAI behavior", "Inspect active map behavior", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void InspectActive()
        {
            int count = 0;
            foreach (Pawn pawn in Find.CurrentMap.mapPawns.AllPawnsSpawned)
            {
                if (BehaviorAuthority.State(pawn) == null) continue;
                Log.Message(Describe(pawn)); count++;
            }
            Log.Message($"[CAI behavior] {count} spawned pawns have behavior records.");
            ReportCounters(Find.CurrentMap);
        }

        private static string Describe(Pawn pawn)
        {
            BehaviorState state = BehaviorAuthority.State(pawn);
            Job job = pawn.CurJob;
            string owner = BehaviorAuthority.Protected(pawn) ? "protected/external" :
                BehaviorAuthority.OwnedCarry(pawn) ? "CAI evacuation driver" :
                job != null && job.loadID == state?.LastOwnedJobId ? "CAI" : "native mission";
            var text = new StringBuilder($"[CAI behavior] {pawn.LabelShort} ({pawn.ThingID}): owner={owner}; " +
                $"job={job?.def?.defName ?? "none"}#{job?.loadID ?? -1}; target={job?.targetA.ToString() ?? "none"}; " +
                $"carried={pawn.carryTracker?.CarriedThing?.ThingID ?? "none"}");
            if (state == null) return text.Append("; no encounter record").ToString();
            text.Append($"; intent={state.Intent}; reasons={state.Reasons}; lastDecision={state.LastReason}; " +
                $"encounter={state.EncounterMap}/{state.EncounterLord}/{state.Acquired}; completed={state.Completed}; " +
                $"ownedJob={state.LastOwnedJobId}; patient={state.Patient?.ThingID ?? "none"}; exit={state.Exit}; " +
                $"collection={state.CollectionElapsed}/{state.CollectionBudget}; absoluteDeadline={state.CollectionDeadline}; " +
                $"exploration={state.Explorations}/{state.ExplorationLimit}; failedRoutes={state.FailedRoutes}; retryAt={state.RetryAt}; " +
                $"rescueRetryAt={state.RescueRetryAt}; recoveryDeadline={state.RecoveryUntil}");
            Map map = pawn.Map;
            var coordinator = map?.GetComponent<MapComponent_BehaviorCoordinator>();
            if (state.Patient != null)
            {
                Pawn claimant = null;
                coordinator?.TryGetClaim(state.Patient, out claimant);
                text.Append($"; rescueClaim={claimant?.ThingID ?? "none"}");
            }
            if (map != null)
            {
                foreach (ReservationManager.Reservation reservation in map.reservationManager.ReservationsReadOnly)
                {
                    if (reservation.Claimant != pawn && (state.Patient == null || reservation.Target.Thing != state.Patient)) continue;
                    text.Append($"; reservation[owner={reservation.Claimant?.ThingID ?? "none"}, " +
                        $"job={reservation.Job?.loadID ?? -1}, target={reservation.Target}, count={reservation.StackCount}]");
                }
            }
            return text.ToString();
        }

        [DebugAction("CAI behavior", "Check active map invariants (read only)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void ValidateActive()
        {
            Map map = Find.CurrentMap;
            int records = 0, rescues = 0, carriers = 0, checks = 0, failures = 0;
            var patients = new Dictionary<Pawn, Pawn>();
            var coordinator = map.GetComponent<MapComponent_BehaviorCoordinator>();
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                BehaviorState state = BehaviorAuthority.State(pawn);
                void Check(bool passed, string failure)
                {
                    checks++;
                    if (passed) return;
                    failures++;
                    Log.Error($"[CAI behavior] {pawn.ThingID}: {failure}");
                }
                bool evacuation = BehaviorAuthority.OwnedCarry(pawn);
                if (evacuation) Check(state != null, "evacuation has no encounter record");
                if (state == null) continue;
                records++;
                Check(state.CollectionElapsed >= 0, "negative collection clock");
                Check(!state.CollectionActive || state.CollectionBudget > 0,
                    "active collection has no finite calm allowance");
                Check(!state.CollectionActive || state.CollectionDeadline >= state.Acquired,
                    "collection deadline predates encounter acquisition");
                Check(state.Explorations >= 0 && state.Explorations <= state.ExplorationLimit,
                    "exploration allowance exceeded");
                Check(!state.Withdrawing || state.Intent == BehaviorIntent.Withdraw || state.Intent == BehaviorIntent.Panic ||
                    state.Intent == BehaviorIntent.Evacuate, "withdrawal reasons lost their committed intent");
                bool owned = pawn.CurJob != null && pawn.CurJob.loadID == state.LastOwnedJobId;
                Check(!owned || pawn.Faction != Faction.OfPlayer || !pawn.CurJob.exitMapOnArrival,
                    "player pawn has a CAI map-exit job");
                Check(!state.Withdrawing || pawn.CurJobDef != BehaviorDefOf.CombatAI_TakeLoot && pawn.CurJobDef != BehaviorDefOf.CombatAI_Explore,
                    "committed withdrawal still executing optional collection");
                if (!evacuation) continue;
                rescues++;
                Pawn patient = pawn.CurJob.targetA.Thing as Pawn;
                Check(patient != null, "evacuation has no patient target");
                if (patient == null) continue;
                Check(state.Patient == patient, "saved patient and driver patient differ");
                Check(!patients.TryGetValue(patient, out Pawn other) || other == pawn,
                    "multiple active evacuation drivers target the same patient");
                patients[patient] = pawn;
                Check(coordinator.TryGetClaim(patient, out Pawn claimant) && claimant == pawn,
                    "evacuation has no matching coordinator claim");
                Thing carried = pawn.carryTracker?.CarriedThing;
                if (carried != null)
                {
                    carriers++;
                    Check(carried == patient, "evacuation carries a different thing");
                    Check(!patient.Spawned, "passenger exists both on map and in carrier");
                    Check(state.Withdrawing, "carrier has no departure commitment");
                    Check(pawn.Faction == patient.Faction && pawn.Faction != Faction.OfPlayer,
                        "incompatible faction still carrying an evacuation patient");
                }
                else if (patient.Spawned)
                    Check(map.reservationManager.ReservationsReadOnly.Any(r => r.Claimant == pawn &&
                        r.Target.Thing == patient && r.Job == pawn.CurJob), "approach lacks its native patient reservation");
            }
            Log.Message($"[CAI behavior] Snapshot: records={records}, rescueJobs={rescues}, carriers={carriers}, " +
                $"checks={checks}, failures={failures}. These are read-only observations, not driver, save/load, migration, or performance test results.");
            if (records == 0 || rescues == 0 || carriers == 0)
                Log.Message("[CAI behavior] Incomplete native fixture: initialize an eligible encounter, an approaching rescuer, and a carrier before evaluating those scenarios.");
            ReportCounters(map);
        }

        private static void ReportCounters(Map map)
        {
            var coordinator = map.GetComponent<MapComponent_BehaviorCoordinator>();
            Log.Message($"[CAI behavior] map={map.uniqueID}, tick={Find.TickManager.TicksGame}; " +
                $"decisions={coordinator.Decisions}, pathChecks={coordinator.PathChecks}, candidateChecks={coordinator.CandidateChecks}. " +
                "Counters start when this map component is created and are not saved; compare deltas over equal tick intervals.");
        }
    }
}
#endif
