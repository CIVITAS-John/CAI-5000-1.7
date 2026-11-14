using System;

namespace CombatAI.Behavior
{
    public enum BehaviorIntent { Mission, Recover, Withdraw, Panic, Evacuate }
    [Flags]
    public enum WithdrawalReason { None = 0, Medical = 1, Departure = 2, Morale = 4, Collection = 8, Capacity = 16, Panic = 32, Migration = 64 }
    public enum DecisionKind { Preserve, Continue, Issue, Yield }
    public enum BehaviorAction { None, Hazard, Carry, Exit, Rescue, Recover, Combat, Need, Collect, Mission }

    // Deliberately independent of Verse: the harness runs this exact production selector.
    public readonly struct BehaviorContext
    {
        public readonly int Now, JobId;
        public readonly bool Protected, Player, Hazard, Carrying, Medical, Panic, Departing, Rescue, Contact, Outmatched, Need, Collection, CollectionExpired, Fit;
        public BehaviorContext(int now, int jobId = -1, bool protection = false, bool player = false, bool hazard = false,
            bool carrying = false, bool medical = false, bool panic = false, bool departing = false, bool rescue = false,
            bool contact = false, bool outmatched = false, bool need = false, bool collection = false, bool collectionExpired = false, bool fit = true)
        {
            Now = now; JobId = jobId; Protected = protection; Player = player; Hazard = hazard; Carrying = carrying;
            Medical = medical; Panic = panic; Departing = departing; Rescue = rescue; Contact = contact; Outmatched = outmatched;
            Need = need; Collection = collection; CollectionExpired = collectionExpired; Fit = fit;
        }
    }
    public readonly struct BehaviorDecision
    {
        public readonly DecisionKind Kind;
        public readonly BehaviorAction Action;
        public readonly WithdrawalReason Reasons;
        public readonly int ExpectedJobId, Expires;
        public readonly string Reason;
        public BehaviorDecision(BehaviorContext c, DecisionKind kind, BehaviorAction action, WithdrawalReason reasons, string reason)
        { Kind = kind; Action = action; Reasons = reasons; ExpectedJobId = c.JobId; Expires = c.Now + 15; Reason = reason; }
    }
    public partial class BehaviorState
    {
        public int Version = 1, EncounterMap = -1, EncounterLord = -1, Acquired = -1, FactionId = -1;
        public bool Completed, CollectionActive, Ruin;
        public bool UrgentRequested;
        public int LootSearchCursor, LootSearchCells, LastInvestigation = -1;
        public BehaviorIntent Intent;
        public WithdrawalReason Reasons;
        public int IntentSince, LastEvaluation = -1, LastContact = -10000, CollectionElapsed, CollectionDeadline = -1,
            CollectionBudget = 7500, Explorations, ExplorationLimit = 3, LastOwnedJobId = -1, FailedRoutes, RetryAt,
            RescueRetryAt, LastPickup = -1, ActualLootCount, RecoveryUntil, CalmSince = -1;
        public string LastReason = "mission";
        public bool Withdrawing => Reasons != WithdrawalReason.None;
        public void Commit(WithdrawalReason reasons, int now)
        {
            if (reasons == WithdrawalReason.None) return;
            if (!Withdrawing) IntentSince = now;
            Reasons |= reasons;
            Intent = (Reasons & WithdrawalReason.Panic) != 0 ? BehaviorIntent.Panic : BehaviorIntent.Withdraw;
        }
        public void AdvanceClock(int now, bool contact)
        {
            if (CollectionActive && LastEvaluation >= 0 && !contact && now - LastContact >= 300)
                CollectionElapsed += Math.Max(0, Math.Min(now - LastEvaluation, 120));
            if (contact) { LastContact = now; CalmSince = -1; }
            else if (CalmSince < 0) CalmSince = now;
            LastEvaluation = now;
        }
        public bool TryCompleteRecovery(int now, bool outmatched, bool player = false)
        {
            if (Intent != BehaviorIntent.Recover || Withdrawing || outmatched || now - IntentSince < 180 ||
                CalmSince < 0 || now - CalmSince < 300 || !player && now >= RecoveryUntil) return false;
            Intent = BehaviorIntent.Mission;
            IntentSince = now;
            RecoveryUntil = 0;
            return true;
        }
        public bool CollectionExpired(int now) => CollectionActive && (CollectionElapsed >= CollectionBudget || now >= CollectionDeadline);
        public void FailedRoute(int now) { FailedRoutes++; RetryAt = now + Math.Min(600, 120 * FailedRoutes); }
    }
    public static class BehaviorPolicy
    {
        public static BehaviorDecision Evaluate(BehaviorContext c, BehaviorState s)
        {
            BehaviorDecision Pick(DecisionKind k, BehaviorAction a, WithdrawalReason r, string why) => new BehaviorDecision(c, k, a, r, why);
            if (c.Protected) return Pick(DecisionKind.Preserve, BehaviorAction.None, WithdrawalReason.None, "external authority");
            WithdrawalReason reasons = s.Reasons;
            if (!c.Player)
            {
                if (c.Medical) reasons |= WithdrawalReason.Medical;
                if (c.Panic) reasons |= WithdrawalReason.Panic;
                if (c.Departing) reasons |= WithdrawalReason.Departure;
                if (c.CollectionExpired) reasons |= WithdrawalReason.Collection;
                if (c.Collection && !c.Fit) reasons |= WithdrawalReason.Capacity;
            }
            if (c.Carrying) return Pick(DecisionKind.Continue, BehaviorAction.Carry, reasons, "passenger owned by evacuation driver");
            if (c.Hazard) return Pick(DecisionKind.Issue, BehaviorAction.Hazard, reasons, "observed lethal exposure");
            if (reasons != WithdrawalReason.None)
                return Pick(DecisionKind.Issue, c.Player ? BehaviorAction.Recover : c.Rescue && !c.Panic && c.Fit && (reasons & WithdrawalReason.Panic) == 0 ? BehaviorAction.Rescue : BehaviorAction.Exit, reasons, "committed withdrawal");
            if (c.Player && (c.Medical || c.Panic)) return Pick(DecisionKind.Issue, BehaviorAction.Recover, reasons, "local medical fallback");
            if (c.Rescue && c.Fit) return Pick(DecisionKind.Issue, BehaviorAction.Rescue, reasons, "urgent companion");
            if (s.Intent == BehaviorIntent.Recover)
            {
                if (!c.Player && c.Now >= s.RecoveryUntil) return Pick(DecisionKind.Issue, BehaviorAction.Exit, WithdrawalReason.Morale, "recovery deadline");
                if (c.Now - s.IntentSince < 180 || c.Outmatched || s.CalmSince < 0 || c.Now - s.CalmSince < 300)
                    return Pick(DecisionKind.Issue, BehaviorAction.Recover, reasons, "recovery commitment");
            }
            if (c.Outmatched) return Pick(DecisionKind.Issue, BehaviorAction.Recover, reasons, "unsupported unfavorable exchange");
            if (c.Contact) return Pick(c.Collection ? DecisionKind.Issue : DecisionKind.Yield, BehaviorAction.Combat, reasons, "observed contact");
            if (c.Need) return Pick(DecisionKind.Issue, BehaviorAction.Need, reasons, "safe bounded need");
            if (c.Collection) return Pick(DecisionKind.Issue, BehaviorAction.Collect, reasons, "finite collection");
            return Pick(DecisionKind.Yield, BehaviorAction.Mission, reasons, "native mission");
        }
    }
}
