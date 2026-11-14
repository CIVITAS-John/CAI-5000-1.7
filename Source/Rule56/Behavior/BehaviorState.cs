using Verse;
using System.Collections.Generic;
namespace CombatAI.Behavior
{
    public partial class BehaviorState : IExposable
    {
        public Pawn Patient;
        public List<int> OwnedQueuedJobs = new List<int>();
        public IntVec3 Exit = IntVec3.Invalid, EngagementAnchor = IntVec3.Invalid, LastKnownContact = IntVec3.Invalid, LootSearchOrigin = IntVec3.Invalid;
        public void ExposeData()
        {
            Scribe_Collections.Look(ref OwnedQueuedJobs, "ownedQueuedJobs", LookMode.Value);
            OwnedQueuedJobs ??= new List<int>();
            Scribe_Values.Look(ref LootSearchCursor, "lootSearchCursor");
            Scribe_Values.Look(ref LootSearchCells, "lootSearchCells");
            Scribe_Values.Look(ref LootSearchOrigin, "lootSearchOrigin", IntVec3.Invalid);
            Scribe_Values.Look(ref LastInvestigation, "lastInvestigation", -1);
            Scribe_Values.Look(ref Version, "version", 1);
            Scribe_Values.Look(ref EncounterMap, "map", -1);
            Scribe_Values.Look(ref EncounterLord, "lord", -1);
            Scribe_Values.Look(ref Acquired, "acquired", -1);
            Scribe_Values.Look(ref FactionId, "faction", -1);
            Scribe_Values.Look(ref Completed, "completed");
            Scribe_Values.Look(ref CollectionActive, "collection");
            Scribe_Values.Look(ref Ruin, "ruin");
            Scribe_Values.Look(ref Intent, "intent");
            Scribe_Values.Look(ref Reasons, "withdrawalReasons");
            Scribe_Values.Look(ref IntentSince, "intentSince");
            Scribe_Values.Look(ref LastEvaluation, "lastEvaluation", -1);
            Scribe_Values.Look(ref LastContact, "lastContact", -10000);
            Scribe_Values.Look(ref CollectionElapsed, "collectionElapsed");
            Scribe_Values.Look(ref CollectionDeadline, "collectionDeadline", -1);
            Scribe_Values.Look(ref CollectionBudget, "collectionBudget", 7500);
            Scribe_Values.Look(ref ExplorationLimit, "explorationLimit", 3);
            Scribe_Values.Look(ref Explorations, "explorations");
            Scribe_Values.Look(ref LastOwnedJobId, "lastOwnedJob", -1);
            Scribe_Values.Look(ref FailedRoutes, "failedRoutes");
            Scribe_Values.Look(ref RetryAt, "retryAt");
            Scribe_Values.Look(ref RescueRetryAt, "rescueRetryAt");
            Scribe_Values.Look(ref LastPickup, "lastPickup", -1);
            Scribe_Values.Look(ref ActualLootCount, "actualLootCount");
            Scribe_Values.Look(ref RecoveryUntil, "recoveryUntil");
            Scribe_Values.Look(ref CalmSince, "calmSince", -1);
            Scribe_Values.Look(ref Exit, "exit", IntVec3.Invalid);
            Scribe_Values.Look(ref EngagementAnchor, "anchor", IntVec3.Invalid);
            Scribe_Values.Look(ref LastKnownContact, "lastKnownContact", IntVec3.Invalid);
            Scribe_References.Look(ref Patient, "patient");
        }
    }
}
