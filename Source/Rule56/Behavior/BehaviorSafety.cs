using System;
using System.Collections.Generic;
using CombatAI.Comps;
using RimWorld;
using Verse;
using Verse.AI;
namespace CombatAI.Behavior
{
    public static class BehaviorSafety
    {
        public static bool Fit(Pawn p) => p.health.summaryHealth.SummaryHealthPercent >= .75f &&
            p.health.capacities.GetLevel(PawnCapacityDefOf.Moving) >= .5f &&
            p.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation) >= .5f && p.health.hediffSet.BleedRateTotal < .15f;
        public static bool Medical(Pawn p)
        {
            float sensitivity = Math.Max(.8f, Math.Min(1.2f, Finder.Settings.BehaviorSelfPreservation));
            return p.health.hediffSet.PainTotal >= .35f / sensitivity || p.health.summaryHealth.SummaryHealthPercent <= .6f ||
                p.health.capacities.GetLevel(PawnCapacityDefOf.Moving) < .5f || p.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness) < .5f ||
                HealthUtility.TicksUntilDeathDueToBloodLoss(p) < 3000;
        }
        public static bool Observed(Pawn p, IntVec3 cell) => cell.InBounds(p.Map) &&
            SightUtility.CanSeeCell(p, p.Position, cell) && GenSight.LineOfSight(p.Position, cell, p.Map);
        public static Thing Threat(Pawn p) => p?.Map?.GetComponent<MapComponent_BehaviorCoordinator>().ObservedThreat(p);
        internal static Thing FindObservedThreat(Pawn p)
        {
            var comp = p.AI();
            if (comp == null) return null;
            var enemies = comp.data.EnumerateEnemies();
            Thing best = null; float distance = 56 * 56;
            int budget = 64;
            while (budget-- > 0 && enemies.MoveNext())
            {
                var info = enemies.Current; Thing t = info.thing;
                if ((info.state & AIEnvAgentState.visible) == 0 || t == null || !t.Spawned || t.Map != p.Map || !t.HostileTo(p) ||
                    t is Pawn other && (other.Downed || other.Dead || other.IsPsychologicallyInvisible())) continue;
                float d = t.Position.DistanceToSquared(p.Position);
                if (d < distance && Observed(p, t.Position)) { best = t; distance = d; }
            }
            return best;
        }
        public static bool PartyContact(Pawn p) => p?.AI() != null && p.Map.GetComponent<MapComponent_BehaviorCoordinator>().ObserveParty(p).Contact;
        public static float HazardAt(Pawn p, IntVec3 cell)
        {
            if (!cell.InBounds(p.Map)) return 1000;
            float hazard = cell.GasDensity(p.Map, GasType.ToxGas) > 0 || cell.GasDensity(p.Map, GasType.BlindSmoke) > 0 ? 3 : 0;
            if (AreaThreats.TryFindNearbyFire(p.Map, cell, out IntVec3 fire)) hazard += Math.Max(0, 4 - fire.DistanceTo(cell));
            if (AreaThreats.TryFindIncomingProjectileAt(p, cell, out IntVec3 landing, out float radius)) hazard += Math.Max(0, radius - landing.DistanceTo(cell)) * 4;
            return hazard;
        }
        public static bool SafePath(Pawn p, IntVec3 from, IntVec3 to, int maxCells = 600, bool escaping = false)
            => SafePath(p, from, to, out _, maxCells, escaping);
        public static bool SafePath(Pawn p, IntVec3 from, IntVec3 to, out float travelTicks, int maxCells = 600, bool escaping = false)
        {
            travelTicks = 0;
            if (!to.InBounds(p.Map) || !to.Standable(p.Map) || !p.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathBudget()) return false;
            using PawnPath path = p.Map.pathFinder.FindPathNow(from, to, TraverseParms.For(p, Danger.Some));
            if (!path.Found || path.NodesLeftCount > maxCells) return false;
            float baseline = HazardAt(p, from), previous = baseline;
            var reader = p.AI()?.sightReader;
            float initialThreat = reader?.GetThreat(from) ?? 0;
            float allowedThreat = Math.Max(initialThreat + .25f, Finder.Settings.BehaviorRescueRisk);
            var cells = path.NodesReversed;
            for (int i = cells.Count - 1; i >= 0; i--)
            {
                float h = HazardAt(p, cells[i]);
                if (!escaping && (reader?.GetThreat(cells[i]) ?? 0) > allowedThreat) return false;
                if (escaping ? h > previous + .1f : h > .1f) return false;
                previous = h;
            }
            // Native path costs include terrain, doors, and this pawn's movement speed.
            travelTicks = path.TotalCost;
            return !escaping || HazardAt(p, to) < baseline;
        }
        public static bool TrySaferCell(Pawn p, out IntVec3 cell, bool hazard)
        {
            cell = IntVec3.Invalid;
            var candidates = new List<(IntVec3 Cell, float Score)>(32);
            float current = HazardAt(p, p.Position);
            var reader = p.AI()?.sightReader;
            for (int i = 8 + p.thingIDNumber % 7; i < GenRadial.NumCellsInRadius(10); i += 11)
            {
                IntVec3 c = p.Position + GenRadial.RadialPattern[i];
                if (!c.InBounds(p.Map) || !c.Standable(p.Map)) continue;
                float h = HazardAt(p, c);
                if (hazard && h >= current || !hazard && h > .1f) continue;
                if (!MissionCell(p, c)) continue;
                float score = h * 20 + (reader?.GetThreat(c) ?? 0) * 4 + (reader?.GetVisibilityToEnemies(c) ?? 0) + c.DistanceTo(p.Position) * .1f;
                candidates.Add((c, score));
            }
            candidates.Sort((a, b) => a.Score.CompareTo(b.Score));
            for (int i = 0; i < Math.Min(4, candidates.Count); i++)
                if (SafePath(p, p.Position, candidates[i].Cell, 40, hazard)) { cell = candidates[i].Cell; return true; }
            return false;
        }
        public static bool MissionCell(Pawn p, IntVec3 cell)
        {
            var comp = p.AI();
            if (p.Faction == Faction.OfPlayer && p.RaceProps.IsMechanoid && !MechanitorUtility.InMechanitorCommandRange(p, new LocalTargetInfo(cell))) return false;
            BehaviorState s = BehaviorAuthority.State(p);
            if (s?.Withdrawing == true || BehaviorAuthority.OwnedCarry(p)) return true;
            if (s?.CollectionActive == true && s.EngagementAnchor.IsValid && !cell.InHorDistOf(s.EngagementAnchor, 12)) return false;
            PawnDuty duty = p.mindState?.duty;
            if (duty?.def?.defName.Contains("Defend") == true && duty.focus.IsValid && duty.radius > 0 && !cell.InHorDistOf(duty.focus.Cell, duty.radius)) return false;
            return true;
        }
        public static bool TryExit(Pawn p, BehaviorState s, out IntVec3 exit, IntVec3 from = default)
            => TryExit(p, s, out exit, out _, from);
        public static bool TryExit(Pawn p, BehaviorState s, out IntVec3 exit, out float travelTicks, IntVec3 from = default)
        {
            travelTicks = 0;
            exit = s.Exit;
            if (Find.TickManager.TicksGame < s.RetryAt) return false;
            IntVec3 start = from.IsValid && from != default ? from : p.Position;
            if (exit.IsValid && SafePath(p, start, exit, out travelTicks)) return true;
            if (RCellFinder.TryFindBestExitSpot(p, out exit) && SafePath(p, start, exit, out travelTicks))
            { s.Exit = exit; s.FailedRoutes = 0; return true; }
            // A fixed four-edge fallback prevents repeated exhaustive searches on sealed maps.
            for (int i = 0; i < 4; i++)
            {
                IntVec3 c = i == 0 ? new IntVec3(0, 0, p.Position.z) : i == 1 ? new IntVec3(p.Map.Size.x - 1, 0, p.Position.z) :
                    i == 2 ? new IntVec3(p.Position.x, 0, 0) : new IntVec3(p.Position.x, 0, p.Map.Size.z - 1);
                if (SafePath(p, start, c, out travelTicks)) { exit = s.Exit = c; s.FailedRoutes = 0; return true; }
            }
            if (p.Map.GetComponent<MapComponent_BehaviorCoordinator>().PathDeferred) { exit = IntVec3.Invalid; return false; }
            s.FailedRoute(Find.TickManager.TicksGame); s.LastReason = "blocked departure";
            exit = IntVec3.Invalid; return false;
        }
        public static bool PatientAllowed(Pawn p, Pawn patient) => patient != null && patient != p && patient.Spawned && patient.Map == p.Map &&
            !patient.Dead && patient.Downed && patient.Faction == p.Faction && !patient.IsPrisoner && !patient.IsQuestLodger() && !Find.QuestManager.IsReservedByAnyQuest(patient) && patient.guest?.HostFaction == null;
        public static bool RescueApproach(Pawn p, Pawn patient) => RescueApproach(p, patient, out _);
        public static bool RescueApproach(Pawn p, Pawn patient, out float travelTicks)
        {
            travelTicks = 0;
            return PatientAllowed(p, patient) && Fit(p) && patient.Position.InHorDistOf(p.Position, 30) && Observed(p, patient.Position) &&
                HazardAt(p, patient.Position) < .1f && (p.AI()?.sightReader?.GetThreat(patient.Position) ?? 0) <= Finder.Settings.BehaviorRescueRisk &&
                p.CanReserve(patient) && SafePath(p, p.Position, patient.Position, out travelTicks, 80);
        }
        public static int TendTicks(Pawn p) => Math.Max(60, (int)(600 / Math.Max(.1f, p.GetStatValue(StatDefOf.MedicalTendSpeed))));
        public static bool CanStabilize(Pawn p, Pawn patient) => patient.health.HasHediffsNeedingTend() &&
            !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
            HazardAt(p, patient.Position) < .1f && (p.AI()?.sightReader?.GetThreat(patient.Position) ?? 0) <= .1f;
        public static bool RescuePlan(Pawn p, BehaviorState s, Pawn patient, out IntVec3 exit, out bool stabilize)
        {
            exit = IntVec3.Invalid; stabilize = false;
            if (!RescueApproach(p, patient, out float approach) || !TryExit(p, s, out exit, out float departure, patient.Position)) return false;
            // Pawn.TicksPerMove applies a 0.6 movement multiplier while carrying a pawn.
            if (p.carryTracker.CarriedThing is not Pawn) departure /= .6f;
            float total = approach + departure + 300;
            if (HealthUtility.TicksUntilDeathDueToBloodLoss(p) <= total) return false;
            int survival = HealthUtility.TicksUntilDeathDueToBloodLoss(patient);
            if (survival > total) return true;
            stabilize = CanStabilize(p, patient) && survival > approach + TendTicks(p) + 180 &&
                HealthUtility.TicksUntilDeathDueToBloodLoss(p) > total + TendTicks(p);
            return stabilize;
        }
        public static Pawn FindPatient(Pawn p, BehaviorState s, bool immediate = false)
        {
            if (!Fit(p) || p.Faction == Faction.OfPlayer || Find.TickManager.TicksGame < s.RescueRetryAt) return null;
            var coordinator = p.Map.GetComponent<MapComponent_BehaviorCoordinator>();
            var candidates = new List<(Pawn Pawn, float Score, int Relationship)>(16);
            foreach (Pawn patient in coordinator.NearbyCasualties(p))
            {
                coordinator.CandidateChecks++;
                if (!PatientAllowed(p, patient) || !patient.Position.InHorDistOf(p.Position, immediate ? 4 : 30) || !coordinator.CanClaim(patient, p)) continue;
                if (!immediate && !s.Withdrawing && !BehaviorAuthority.Departure(p) && patient.health.hediffSet.BleedRateTotal <= 0) continue;
                if (!Observed(p, patient.Position)) continue;
                float score = patient.health.hediffSet.BleedRateTotal * 100 - patient.Position.DistanceTo(p.Position);
                candidates.Add((patient, score, p.relations?.OpinionOf(patient) ?? 0));
            }
            candidates.Sort((a, b) => Math.Floor(a.Score) == Math.Floor(b.Score) ? b.Relationship.CompareTo(a.Relationship) : b.Score.CompareTo(a.Score));
            for (int i = 0; i < Math.Min(4, candidates.Count); i++)
            {
                Pawn patient = candidates[i].Pawn;
                if (RescuePlan(p, s, patient, out _, out _)) return patient;
                if (coordinator.PathDeferred) break;
            }
            if (!coordinator.PathDeferred) s.RescueRetryAt = Find.TickManager.TicksGame + 120;
            return null;
        }
    }
}
