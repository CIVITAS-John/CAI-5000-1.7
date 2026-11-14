using System.Collections.Generic;
using RimWorld;
using Verse;
namespace CombatAI.Behavior
{
    public class MapComponent_BehaviorCoordinator : MapComponent
    {
        private readonly List<Pawn> decisionPawns = new List<Pawn>();
        private readonly List<Pawn> stalePawns = new List<Pawn>();
        private readonly Dictionary<Pawn, Pawn> claims = new Dictionary<Pawn, Pawn>();
        private readonly List<Pawn> casualties = new List<Pawn>();
        private readonly Dictionary<(int X, int Z), List<Pawn>> casualtyBuckets = new Dictionary<(int X, int Z), List<Pawn>>();
        private readonly Dictionary<Pawn, (Pawn Patient, int Until)> covers = new Dictionary<Pawn, (Pawn Patient, int Until)>();
        private readonly Dictionary<Pawn, Thing> observedThreats = new Dictionary<Pawn, Thing>();
        private readonly Dictionary<(int Faction, int X, int Z), PartyEvidence> partyEvidence = new Dictionary<(int Faction, int X, int Z), PartyEvidence>();
        private int observationTick = -1, evidenceTick = -1;
        public readonly struct PartyEvidence
        {
            public readonly bool Contact;
            public readonly int Allies, Enemies, Casualties;
            public PartyEvidence(bool contact, int allies, int enemies, int casualties)
            { Contact = contact; Allies = allies; Enemies = enemies; Casualties = casualties; }
        }
        public Thing ObservedThreat(Pawn pawn)
        {
            int tick = Find.TickManager.TicksGame / 15;
            if (observationTick != tick) { observedThreats.Clear(); observationTick = tick; }
            if (!observedThreats.TryGetValue(pawn, out Thing threat)) observedThreats[pawn] = threat = BehaviorSafety.FindObservedThreat(pawn);
            return threat != null && threat.Spawned && threat.Map == map && threat.HostileTo(pawn) &&
                !(threat is Pawn enemy && (enemy.Downed || enemy.Dead || enemy.IsPsychologicallyInvisible())) &&
                BehaviorSafety.Observed(pawn, threat.Position) ? threat : null;
        }
        public PartyEvidence ObserveParty(Pawn pawn)
        {
            int tick = Find.TickManager.TicksGame / 60;
            if (evidenceTick != tick) { partyEvidence.Clear(); evidenceTick = tick; }
            var key = (pawn.Faction?.loadID ?? -1, pawn.Position.x / 12, pawn.Position.z / 12);
            if (partyEvidence.TryGetValue(key, out PartyEvidence evidence)) return evidence;
            bool contact = ObservedThreat(pawn) != null;
            int allies = 1, enemies = 0, fallen = 0, remaining = 24;
            var comp = pawn.AI();
            var friends = comp.data.EnumerateAllies();
            while (remaining-- > 0 && friends.MoveNext())
            {
                if (friends.Current.thing is not Pawn ally || ally == pawn || !ally.Spawned || ally.Faction != pawn.Faction ||
                    !ally.Position.InHorDistOf(pawn.Position, 24)) continue;
                if (ally.Downed) { if (BehaviorSafety.Observed(pawn, ally.Position)) fallen++; continue; }
                allies += ally.equipment?.Primary == null ? 1 : 2;
                contact |= ObservedThreat(ally) != null || Find.TickManager.TicksGame - ally.mindState.lastHarmTick < 180;
            }
            remaining = 64;
            var foes = comp.data.EnumerateEnemies();
            while (remaining-- > 0 && foes.MoveNext())
            {
                var info = foes.Current;
                if ((info.state & AIEnvAgentState.visible) == 0 || info.thing is not Pawn enemy || !enemy.Spawned || enemy.Downed || enemy.Dead ||
                    enemy.IsPsychologicallyInvisible() || !enemy.HostileTo(pawn) || !enemy.Position.InHorDistOf(pawn.Position, 30) || !BehaviorSafety.Observed(pawn, enemy.Position)) continue;
                enemies += enemy.equipment?.Primary == null ? 1 : 2;
            }
            evidence = new PartyEvidence(contact, allies, enemies, fallen);
            partyEvidence[key] = evidence;
            return evidence;
        }
        public void ReleaseRescuer(Pawn rescuer)
        {
            var patients = new List<Pawn>();
            foreach (var claim in claims) if (claim.Value == rescuer) patients.Add(claim.Key);
            foreach (Pawn patient in patients) claims.Remove(patient);
            covers.Remove(rescuer);
        }
        private int casualtyTick = -999;
        private int workTick = -1, pathsThisTick, deferredTick = -1;
        public bool PathDeferred => deferredTick == Find.TickManager.TicksGame;
        public long Decisions, PathChecks, CandidateChecks;
        public bool MigrationCheckpoint;
        public override void ExposeData() { base.ExposeData(); Scribe_Values.Look(ref MigrationCheckpoint, "behaviorMigrationCheckpoint"); }
        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (MigrationCheckpoint) BehaviorMigration.ResumeCheckpoint();
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
                if (BehaviorAuthority.OwnedCarry(p) && p.CurJob.targetA.Pawn is Pawn patient) Claim(patient, p);
        }
        public MapComponent_BehaviorCoordinator(Map map) : base(map) { }
        public bool PathBudget()
        {
            int now = Find.TickManager.TicksGame;
            if (workTick != now) { workTick = now; pathsThisTick = 0; }
            if (pathsThisTick >= 24) { deferredTick = now; return false; }
            pathsThisTick++; PathChecks++; return true;
        }
        public bool TryGetClaim(Pawn patient, out Pawn rescuer) => claims.TryGetValue(patient, out rescuer);
        public bool CanClaim(Pawn patient, Pawn rescuer)
        {
            if (!claims.TryGetValue(patient, out Pawn other) || other == rescuer) return true;
            if (!other.Spawned || other.Dead || other.Downed || other.CurJobDef != BehaviorDefOf.CombatAI_EvacuateCompanion)
            { claims.Remove(patient); return true; }
            return false;
        }
        public bool Claim(Pawn patient, Pawn rescuer)
        {
            if (!CanClaim(patient, rescuer)) return false;
            claims[patient] = rescuer; return true;
        }
        public void Release(Pawn patient, Pawn rescuer)
        { if (patient != null && claims.TryGetValue(patient, out Pawn owner) && owner == rescuer) claims.Remove(patient); }
        public List<Pawn> Casualties()
        {
            int now = Find.TickManager.TicksGame;
            if (now - casualtyTick >= 120)
            {
                casualtyTick = now; casualties.Clear(); casualtyBuckets.Clear();
                foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
                    if (p.Downed && !p.Dead && p.RaceProps.Humanlike)
                    {
                        casualties.Add(p);
                        var key = (p.Position.x / 30, p.Position.z / 30);
                        if (!casualtyBuckets.TryGetValue(key, out var bucket)) casualtyBuckets[key] = bucket = new List<Pawn>();
                        bucket.Add(p);
                    }
            }
            return casualties;
        }
        public IEnumerable<Pawn> NearbyCasualties(Pawn rescuer)
        {
            Casualties(); int remaining = 32;
            int x = rescuer.Position.x / 30, z = rescuer.Position.z / 30;
            for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (casualtyBuckets.TryGetValue((x + dx, z + dz), out var bucket))
                    foreach (Pawn patient in bucket)
                    { if (remaining-- <= 0) yield break; yield return patient; }
        }
        public void AssignCover(Pawn rescuer, Pawn patient)
        {
            var allies = rescuer.AI().data.EnumerateAllies(); int remaining = 16;
            while (remaining-- > 0 && allies.MoveNext())
            {
                if (allies.Current.thing is not Pawn p || p == rescuer || !p.Spawned || p.Faction != rescuer.Faction ||
                    p.Faction == Faction.OfPlayer || !p.Position.InHorDistOf(rescuer.Position, 16) || !BehaviorAuthority.CanTactical(p) || !BehaviorSafety.Fit(p)) continue;
                covers[p] = (patient, Find.TickManager.TicksGame + 300); break;
            }
        }
        public bool Covering(Pawn p) => covers.TryGetValue(p, out var assignment) && Find.TickManager.TicksGame < assignment.Until &&
            assignment.Patient != null && !assignment.Patient.Dead && (assignment.Patient.Spawned || assignment.Patient.ParentHolder is Pawn_CarryTracker);
        public override void MapComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            BehaviorMigration.CheckOverlappingMods();
            if (now % 600 == 0)
            {
                stalePawns.Clear();
                foreach (var assignment in covers)
                    if (now >= assignment.Value.Until || !assignment.Key.Spawned || assignment.Key.Map != map) stalePawns.Add(assignment.Key);
                foreach (Pawn p in stalePawns) covers.Remove(p);
                stalePawns.Clear();
                foreach (var claim in claims)
                    if (!claim.Value.Spawned || claim.Value.Map != map || !BehaviorAuthority.OwnedCarry(claim.Value)) stalePawns.Add(claim.Key);
                foreach (Pawn p in stalePawns) claims.Remove(p);
            }
            // Starting an edge departure can synchronously despawn a pawn.
            decisionPawns.Clear(); decisionPawns.AddRange(map.mapPawns.AllPawnsSpawned);
            foreach (Pawn p in decisionPawns)
            {
                if (!p.Spawned || p.Map != map || p.AI() == null) continue;
                bool damage = BehaviorAuthority.State(p)?.UrgentRequested == true && p.IsHashIntervalTick(15);
                bool ordinary = damage || p.IsHashIntervalTick(Finder.Performance.TpsCriticallyLow ? 120 : 60);
                if (!ordinary && (!p.IsHashIntervalTick(15) || BehaviorAuthority.Protected(p) || BehaviorSafety.HazardAt(p, p.Position) <= .1f)) continue;
                BehaviorController.Reevaluate(p);
            }
        }
    }
}
