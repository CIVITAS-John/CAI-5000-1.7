# 3. Personality and companions

**Goal:** Two raiders from the same faction can respond differently to the same setback. A close friend may pause to help a rescue, but never at the cost of abandoning a passenger, disobeying a protected duty or blocking everyone else.

Use [plan 1](01-Morale-and-Recovery.md) for recovery and [plan 2](02-Perception-and-Search.md) for local knowledge. Follow the [shared scope](README.md). Implement the rescue lifecycle before adding preferences so each step can be tested independently.

## Current behavior

- `Source/Rule56/PersonalityTacker.cs:13` derives human combat behavior from technology, faction and faction leader. The personality entry at `Source/Rule56/Comps/ThingComp_CombatAI.cs:2771` is diagnostic output, not saved individual behavior.
- `Source/Rule56/Behavior/BehaviorSafety.cs:142` checks rescue feasibility. At line 167 opinion already breaks close ranking ties. Preserve the medical checks and four-candidate path limit.
- `Source/Rule56/Behavior/BehaviorController.cs:177` assigns help while constructing a job, before the reservation at `Source/Rule56/Behavior/BehaviorJobs.cs:104`. The coordinator picks the first eligible ally and checks a timer and patient status (`Source/Rule56/Behavior/MapComponent_BehaviorCoordinator.cs:134`). The helper waits in place even if the rescue no longer needs them.

## Approach and steps

Use one temporary helper per accepted rescue. Keep the existing faction style and give each pawn small, stable preferences for choices that are already safe. A permanent squad hierarchy or broad personality rewrite would affect far more behavior than these scenes require.

1. **Bind help to real work.** Remove the assignment side effect from job construction. After both claim and native reservation succeed, request help once at the first active approach, stabilization or pickup step, including an adjacent pickup. Identify the assignment and its claim by rescuer ID, patient ID and evacuation job ID. Update claim, release, stale cleanup and load reconstruction together so an old job cannot remove a newer claim. A discarded job never enlists help. Preserve out-of-scope behavior; the native panic exception grants no new helper authority.
2. **Choose one available companion.** Inspect at most the existing 16 nearby candidates within 16 cells. Require the same current lord and faction, direct awareness of the rescue, fitness, a useful position and authority for an optional wait. Exclude specialists, other rescuers, protected or committed pawns, collectors, recovering pawns and anyone already helping. Require a safe current cell with sight of the pickup area and the ability to assist from there without moving. Choose by suitability, then relationship, then stable pawn ID. If nobody qualifies, proceed without help. No additional route search is required.
3. **Own the assignment, not the pawn.** In the coordinator store `{rescuer, patient, jobId, helper, until, helperJobId}` with one lookup per helper and per rescue. Make repeated requests idempotent. Cap assistance at 300 ticks from the original start. Issue a short, interruptible wait only when the controller would otherwise yield to ordinary Mission duty, the position is still useful and no protected action would be interrupted. Skip the wait during personal combat. Never interrupt a higher priority action. Do not assign a second helper simply because one leaves.
4. **Release precisely.** On reservation failure, cancellation, changed authority, lost usefulness, pickup area cleared, timeout or driver finish, remove both lookups by matching job ID. Patient recovery before pickup cancels help. After pickup, the passenger driver still owns extraction. End only a matching CAI helper wait; a late finish callback must not cancel a newer job. Recheck the assignment on every use, including when the helper receives damage or leaves the map. Periodic cleanup is a backup. Keep the passenger independent of the helper.
5. **Handle reload.** Persist the original assistance start, helper ID and whether help has ended on the evacuation driver. After pawn references and reservations resolve, rebuild only a still-useful assignment with its remaining time. Never extend it or select a replacement on load. An older active rescue with no such fields continues without mandatory help. An orphaned short wait must expire without suppressing normal duty.
6. **Add individual differences.** Create an encounter profile in the behavior layer: `Caution` and `Companionship`, each clamped to ±20%. Use stable pawn identity for small variation plus existing traits when present. Start with a ±5% deterministic offset and up to ±10% from a matching trait such as nervousness or steadfastness; verify available trait degrees against the installed definitions. Use a local deterministic hash, never the global random stream. No traits is valid. Store the offsets with the encounter. Respect `Personalities_Enabled`: when off, use neutral modifiers without changing existing opinion tie-breaking.
7. **Limit what preferences can change.** In plan 1’s pure recovery calculation use `personalCalmTicks = round(300 × (1 + Caution))` for eligible NPCs, bounded to 240–360 ticks. Keep the 180-tick minimum, absolute deadline, sustained-loss rule, medical thresholds and hazard handling. For optional help, rank equally useful volunteers by `Companionship + clamp(opinion / 100, −1, 1)`. Start by letting scores below −0.5 decline; neutral strangers remain willing. When personalities are off, skip the new volunteer preferences and use stable ID ties. Decide once per rescue. Expose timing, volunteer reason and assignment expiry in diagnostics.

## Verification

Run the [shared commands](README.md#verification-for-each-implementation), `python3 Scripts/PawnReactionRegression.py` and `python3 Scripts/WorkshopSettingsRegression.py`.

| Scene | Required observation |
|---|---|
| Two simultaneous rescues, one useful helper | At most one assignment. Neither rescue waits for a helper. |
| Adjacent pickup, rejected reservation or failed approach | Adjacent pickup checks once. No failed assignment survives. A late release cannot end an unrelated job. |
| Patient recovers, helper is injured, or group departs | Help ends promptly; an existing passenger remains with the evacuation driver. |
| Save during assistance, reload twice | Same helper or none, never additional time. Both lookups, the claim and the native reservation agree while approaching. |
| Two equally suitable companions, one close friend | Relationship can affect the choice. An unsafe friend never wins. |
| Same pawn and inputs across reloads and repeated scans | Same preferences and decision. Disabling personalities restores the neutral timing range. |
| Nearby trader, different lord, specialist or player order | No helper assignment or duty interruption. |

Add selector tests for neutral timing, bounds and irreversible withdrawals. Check assignment ownership with native jobs and reservations using **CAI behavior → Check active map invariants (read only)**; extend the inspector to catch duplicate helpers, stale job IDs and expired assignments.

**Risks and open questions:** Different preferences may look identical at 120-tick planning intervals. Compare actual hold durations before increasing variation. If volunteers frequently stand idle without helping, tighten usefulness checks first.

**Out of scope:** Permanent social records, new character stats, obligatory group waiting, following a carrier across the map or changing who may be rescued.
