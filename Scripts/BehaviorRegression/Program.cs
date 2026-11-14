using System;
using CombatAI.Behavior;

// This project links the production selector and state transitions. No Verse substitutes,
// copied selectors, reservations, or job drivers are used to simulate native behavior.
internal static class Program
{
    private static int failures;

    private static int Main()
    {
        Case("external orders beat every autonomous action", () =>
        {
            var state = Withdrawing();
            var decision = BehaviorPolicy.Evaluate(new BehaviorContext(1000, protection: true,
                hazard: true, carrying: true, medical: true, rescue: true, contact: true), state);
            Equal(DecisionKind.Preserve, decision.Kind);
            Equal(WithdrawalReason.Medical, state.Reasons);
        });
        Case("hazards require no enemy contact", () =>
            Action(new BehaviorContext(1000, hazard: true), new BehaviorState(), BehaviorAction.Hazard));
        Case("hazard avoidance retains newly detected withdrawal", () =>
        {
            var decision = Action(new BehaviorContext(1000, hazard: true, medical: true,
                collection: true), new BehaviorState(), BehaviorAction.Hazard);
            Has(decision.Reasons, WithdrawalReason.Medical);
        });
        Case("carrying driver retains passenger ownership through a hazard", () =>
        {
            var decision = Action(new BehaviorContext(1000, hazard: true, carrying: true,
                medical: true, panic: true), new BehaviorState(), BehaviorAction.Carry);
            Equal(DecisionKind.Continue, decision.Kind);
            Has(decision.Reasons, WithdrawalReason.Medical | WithdrawalReason.Panic);
        });
        Case("new contact and loot cannot undo medical withdrawal", () =>
            Action(new BehaviorContext(1000, contact: true, collection: true), Withdrawing(), BehaviorAction.Exit));
        Case("departure precedes urgent needs and loot", () =>
        {
            var decision = Action(new BehaviorContext(1000, departing: true, need: true,
                collection: true), new BehaviorState(), BehaviorAction.Exit);
            Has(decision.Reasons, WithdrawalReason.Departure);
        });
        Case("feasible rescue wins over fighting and loot", () =>
            Action(new BehaviorContext(1000, rescue: true, contact: true, collection: true), new BehaviorState(), BehaviorAction.Rescue));
        Case("fit withdrawing pawn may rescue", () =>
            Action(new BehaviorContext(1000, rescue: true), Withdrawing(), BehaviorAction.Rescue));
        Case("unfit withdrawing pawn cannot take a rescue detour", () =>
            Action(new BehaviorContext(1000, rescue: true, fit: false), Withdrawing(), BehaviorAction.Exit));
        Case("persisted panic disallows rescue after the threat disappears", () =>
        {
            var state = new BehaviorState();
            state.Commit(WithdrawalReason.Panic, 200);
            Action(new BehaviorContext(1000, rescue: true), state, BehaviorAction.Exit);
        });
        Case("player medical fallback never becomes map departure", () =>
        {
            var decision = Action(new BehaviorContext(1000, player: true, medical: true,
                departing: true), new BehaviorState(), BehaviorAction.Recover);
            Equal(WithdrawalReason.None, decision.Reasons);
        });
        Case("player with saved withdrawal stays local", () =>
            Action(new BehaviorContext(1000, player: true, rescue: true), Withdrawing(), BehaviorAction.Recover));
        Case("ordinary combat yields to its native mission", () =>
        {
            var decision = Action(new BehaviorContext(1000, contact: true), new BehaviorState(), BehaviorAction.Combat);
            Equal(DecisionKind.Yield, decision.Kind);
        });
        Case("scavenger contact requires bounded combat instead of native pursuit", () =>
        {
            var decision = Action(new BehaviorContext(1000, contact: true, collection: true), new BehaviorState(), BehaviorAction.Combat);
            Equal(DecisionKind.Issue, decision.Kind);
        });
        Case("safe urgent need precedes collection", () =>
            Action(new BehaviorContext(1000, need: true, collection: true), new BehaviorState(), BehaviorAction.Need));
        Case("collection deadline wins over new loot", () =>
        {
            var decision = Action(new BehaviorContext(1000, collection: true, collectionExpired: true), new BehaviorState(), BehaviorAction.Exit);
            Has(decision.Reasons, WithdrawalReason.Collection);
        });
        Case("recovery holds until commitment and calm both finish", () =>
        {
            var state = new BehaviorState { Intent = BehaviorIntent.Recover, IntentSince = 1000,
                RecoveryUntil = 1900, CalmSince = 800 };
            Action(new BehaviorContext(1100), state, BehaviorAction.Recover);
            state.CalmSince = 1200;
            Action(new BehaviorContext(1400), state, BehaviorAction.Recover);
            Action(new BehaviorContext(1500), state, BehaviorAction.Mission);
        });
        Case("failed recovery commits morale departure", () =>
        {
            var state = new BehaviorState { Intent = BehaviorIntent.Recover, IntentSince = 1000,
                RecoveryUntil = 1900, CalmSince = -1 };
            var decision = Action(new BehaviorContext(1900, contact: true), state, BehaviorAction.Exit);
            Has(decision.Reasons, WithdrawalReason.Morale);
        });
        Case("renewed combat restarts the calm hold without renewing recovery deadline", () =>
        {
            var state = new BehaviorState { Intent = BehaviorIntent.Recover, IntentSince = 1000,
                RecoveryUntil = 1900, CalmSince = 1000, LastEvaluation = 1200 };
            state.AdvanceClock(1250, true);
            Action(new BehaviorContext(1250, contact: true), state, BehaviorAction.Recover);
            state.AdvanceClock(1310, false);
            Action(new BehaviorContext(1500), state, BehaviorAction.Recover);
            Equal(1900, state.RecoveryUntil);
            var decision = Action(new BehaviorContext(1900, outmatched: true), state, BehaviorAction.Exit);
            Has(decision.Reasons, WithdrawalReason.Morale);
        });
        Case("new medical withdrawal overrides an otherwise recovered mission", () =>
        {
            var state = new BehaviorState { Intent = BehaviorIntent.Recover, IntentSince = 1000,
                RecoveryUntil = 1900, CalmSince = 1000 };
            var decision = Action(new BehaviorContext(1500, medical: true, collection: true), state, BehaviorAction.Exit);
            state.Commit(decision.Reasons, 1500);
            Action(new BehaviorContext(1600, collection: true), state, BehaviorAction.Exit);
            True(state.Withdrawing, "medical withdrawal must survive calm conditions");
        });
        Case("player recovery deadline never creates autonomous departure", () =>
        {
            var state = new BehaviorState { Intent = BehaviorIntent.Recover, IntentSince = 1000,
                RecoveryUntil = 1900, CalmSince = -1 };
            var decision = Action(new BehaviorContext(2000, player: true, outmatched: true), state, BehaviorAction.Recover);
            Equal(WithdrawalReason.None, decision.Reasons);
            state.CalmSince = 2100;
            Action(new BehaviorContext(2400, player: true), state, BehaviorAction.Mission);
        });
        Case("recovered collector survives renewed contact after its old recovery deadline", () =>
        {
            var state = RecoveringCollector();
            True(state.TryCompleteRecovery(1500, false), "calm collector must finish recovery");
            Action(new BehaviorContext(1500, collection: true), state, BehaviorAction.Collect);
            state.AdvanceClock(1950, true);
            var decision = Action(new BehaviorContext(1950, contact: true, collection: true), state, BehaviorAction.Combat);
            Equal(WithdrawalReason.None, decision.Reasons);
            Equal(BehaviorIntent.Mission, state.Intent);
            Equal(200, state.CollectionElapsed);
            Equal(15000, state.CollectionDeadline);
        });
        Case("recovered collector can satisfy a need then continue collection", () =>
        {
            var state = RecoveringCollector();
            True(state.TryCompleteRecovery(1500, false), "calm collector must finish recovery");
            Action(new BehaviorContext(1500, need: true, collection: true), state, BehaviorAction.Need);
            var decision = Action(new BehaviorContext(2000, collection: true), state, BehaviorAction.Collect);
            Equal(WithdrawalReason.None, decision.Reasons);
            Equal(BehaviorIntent.Mission, state.Intent);
            Equal(0, state.RecoveryUntil);
        });
        Case("recovery completion retains holds and committed departure", () =>
        {
            var state = RecoveringCollector();
            True(!state.TryCompleteRecovery(1100, false), "minimum recovery hold must remain");
            state.CalmSince = 1400;
            True(!state.TryCompleteRecovery(1500, false), "calm hold must remain");
            state.CalmSince = 1000;
            True(!state.TryCompleteRecovery(1500, true), "outmatched pawn must keep recovering");
            state.CalmSince = -1;
            True(!state.TryCompleteRecovery(1500, false), "unobserved calm must not complete recovery");
            state.CalmSince = 1000;
            True(!state.TryCompleteRecovery(1900, false), "NPC deadline must remain a departure decision");
            state = RecoveringCollector();
            state.Commit(WithdrawalReason.Medical, 1600);
            True(!state.TryCompleteRecovery(1700, false), "committed departure must not complete recovery");
            Has(state.Reasons, WithdrawalReason.Medical);
        });
        Case("player can complete calm local recovery after its old deadline", () =>
        {
            var state = RecoveringCollector();
            state.CollectionActive = false;
            True(state.TryCompleteRecovery(2400, false, player: true), "player recovery must remain local and finite");
            var decision = Action(new BehaviorContext(2400, player: true), state, BehaviorAction.Mission);
            Equal(WithdrawalReason.None, decision.Reasons);
            Equal(BehaviorIntent.Mission, state.Intent);
        });
        Case("withdrawal reasons accumulate without restarting commitment", () =>
        {
            var state = Withdrawing();
            state.Commit(WithdrawalReason.Departure, 1000);
            state.Commit(WithdrawalReason.None, 1100);
            Equal(100, state.IntentSince);
            Has(state.Reasons, WithdrawalReason.Medical | WithdrawalReason.Departure);
            state.Commit(WithdrawalReason.Panic, 1200);
            Equal(BehaviorIntent.Panic, state.Intent);
            Equal(100, state.IntentSince);
        });
        Case("combat pauses calm collection time but cannot renew absolute deadline", () =>
        {
            var state = new BehaviorState { CollectionActive = true, CollectionBudget = 7500,
                CollectionDeadline = 15000, LastEvaluation = 1000, CollectionElapsed = 100 };
            state.AdvanceClock(1060, false);
            Equal(160, state.CollectionElapsed);
            state.AdvanceClock(1120, true);
            state.AdvanceClock(1180, false);
            Equal(160, state.CollectionElapsed);
            state.AdvanceClock(1420, false);
            True(state.CollectionElapsed > 160, "calm time must resume after combat");
            state.AdvanceClock(15000, true);
            True(state.CollectionExpired(15000), "attacks must not renew the absolute allowance");
            Equal(15000, state.CollectionDeadline);
        });
        Case("spent calm allowance expires even before absolute deadline", () =>
        {
            var state = new BehaviorState { CollectionActive = true, CollectionBudget = 600,
                CollectionElapsed = 600, CollectionDeadline = 15000 };
            True(state.CollectionExpired(1000), "spent budget must expire");
        });
        Case("failed routes back off within a finite retry bound", () =>
        {
            var state = Withdrawing();
            int previousDelay = 0;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int now = 1000 + attempt * 1000;
                state.FailedRoute(now);
                int delay = state.RetryAt - now;
                True(delay >= previousDelay && delay > 0 && delay <= 600, "retry must back off with a bounded positive delay");
                previousDelay = delay;
            }
            True(state.Withdrawing, "route failure must not release departure");
        });
        Case("selector does not mutate state and binds decisions to current job", () =>
        {
            var state = new BehaviorState { LastEvaluation = 300, IntentSince = 100, CollectionElapsed = 200 };
            var decision = BehaviorPolicy.Evaluate(new BehaviorContext(1000, jobId: 42, medical: true), state);
            Equal(42, decision.ExpectedJobId);
            True(decision.Expires > 1000 && decision.Expires <= 1060, "decision must expire promptly");
            Equal(WithdrawalReason.None, state.Reasons);
            Equal(300, state.LastEvaluation);
            Equal(100, state.IntentSince);
            Equal(200, state.CollectionElapsed);
        });
        Console.WriteLine($"Production policy cases complete: {failures} failures. Native drivers, saves, reservations, and migration are not exercised.");
        return failures == 0 ? 0 : 1;
    }

    private static BehaviorState Withdrawing()
    {
        var state = new BehaviorState();
        state.Commit(WithdrawalReason.Medical, 100);
        return state;
    }
    private static BehaviorState RecoveringCollector() => new BehaviorState
    {
        Intent = BehaviorIntent.Recover, IntentSince = 1000, RecoveryUntil = 1900, CalmSince = 1000,
        CollectionActive = true, CollectionElapsed = 200, CollectionBudget = 7500, CollectionDeadline = 15000
    };
    private static BehaviorDecision Action(BehaviorContext context, BehaviorState state, BehaviorAction expected)
    {
        var decision = BehaviorPolicy.Evaluate(context, state);
        Equal(expected, decision.Action);
        return decision;
    }
    private static void Has(WithdrawalReason actual, WithdrawalReason expected) =>
        True((actual & expected) == expected, $"Expected {expected} within {actual}");
    private static void Equal<T>(T expected, T actual) =>
        True(object.Equals(expected, actual), $"Expected {expected}; got {actual}");
    private static void True(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    private static void Case(string name, Action test)
    {
        try { test(); Console.WriteLine("PASS " + name); }
        catch (Exception ex) { failures++; Console.Error.WriteLine("FAIL " + name + ": " + ex.Message); }
    }
}
