# 1. Morale and recovery

**Goal:** A raider who sees a companion fall can reconsider staying, even if unharmed. A raider who has reached safety can regain confidence while companions remain in contact. Only sustained local failure causes morale withdrawal.

Start here. [Shared scope and verification](README.md) apply to all four plans.

## Current behavior

- `Source/Rule56/Behavior/BehaviorController.cs:42` combines personal sight and party contact. At line 70, being outmatched requires a current threat and personal damage in the last 180 ticks.
- `Source/Rule56/Behavior/MapComponent_BehaviorCoordinator.cs:33` reuses the first observer’s conclusions for the same faction and 12×12 area. It counts downed allies from a list that `Source/Rule56/Comps/ThingComp_CombatAI.cs:2729` filters on fresh scans.
- `Source/Rule56/Behavior/BehaviorPolicy.cs:55` resets calm on any contact. At line 98 the NPC recovery deadline forces departure. `Source/Rule56/Behavior/BehaviorSafety.cs:74` ranks new recovery cells without comparing them to staying.

The isolated selector experiment started in `Recover` at tick 1000, with contact at entry, a deadline at 1900 and no higher priority actions. The first three cases were never outmatched. These are elapsed ticks from the production policy, not gameplay timings.

| Input after entry | 60-tick checks | 120-tick checks | Desired outcome |
|---|---|---|---|
| Quiet | Mission at 360 | Mission at 480 | Rally and resume duty |
| Party alert only, continuous | Exit at 900 | Exit at 960 | Rally; keep collection paused |
| Party alert only, every 240 ticks | Exit at 900 | Exit at 960 | Rally; keep collection paused |
| Continuous local disadvantage and contact | Exit at 900 | Exit at 960 | Withdraw |

## Approach and steps

Keep the existing recovery intent and irreversible withdrawal flags. Separate what the group knows from what this pawn is experiencing. A single morale meter would obscure the reason for leaving and make safe recovery harder to test.

1. **Split the inputs.** In `BehaviorPolicy.cs` add a value type for `DirectContact`, `PartyAlert`, `UnderPressure` and `Outmatched`. Pass the same sample to the clock and selector. Keep `LastContact` as the general alert clock for collection; reserve `CalmSince` for personal recovery. Add `LosingSince` (default −1) for continuous disadvantage. Keep the previous behavior for pawns outside the shared scope. [Plan 2](02-Perception-and-Search.md) owns the timestamp of a particular sighting.
2. **Count available help.** In `ObserveParty`, cache candidates by area but compute conclusions per observer. Limit shared alerts to nearby, mutually visible participants in the same current lord and faction. Without a lord, use personal evidence. Never relay a relay. Exclude incapacitated, departing and carrying pawns from support. Use the same coarse weights for self, companions and opponents. Keep the existing 24-ally and 64-foe scan bounds. Invalidate personal samples on fresh scans and urgent damage.
3. **Record losses once.** Verify a main-thread downing transition and the timing of the death callback at `Source/Rule56/Patches/Faction_Patch.cs:41` against the installed game. Capture pawn ID, map, cell and tick before removal. At the transition, check only nearby participating observers in a bounded spatial index and confirm personal sight. A later query of the 120-tick casualty index can offer rescue, never prove a witnessed fall. Keep up to eight recent losses per observer. Deduplicate by casualty and episode: death after a downing cannot refresh it; a return to standing allows a new episode. Expire shock after 300 ticks. Never infer death from absence.
4. **Classify pressure.** Start with the existing local strength comparison. A recent personal hit or a witnessed loss creates short pressure. Enter recovery when badly outnumbered after a hit, or when a recent loss leaves visible opposition stronger than available support. Once recovering, continued visible disadvantage can sustain `Outmatched` without requiring another hit. Mere sight, a party alert or the passage of time cannot start a rout. Reset `LosingSince` when the disadvantage ends, evidence is stale or an external owner takes over. A gap in observations cannot count as continuous losses.
5. **Resolve recovery once.** Use one pure `RecoveryOutcome` calculation for the controller and selector. Keep the 180-tick minimum and 300 ticks free of personal pressure. At the first check at or beyond 900 ticks, commit morale exit only if still outmatched for at least 300 continuous ticks. Otherwise end that recovery and hold locally if still under pressure; allow another recovery only on new evidence, not on the same sample. Do not renew the deadline. Higher priority medical, panic, evacuation and ordered departure rules still win.
6. **Separate movement from morale.** Today `BehaviorController.MakeJob` starts recovery at line 171, including fallbacks from lines 104 and 208. For scoped NPCs, enter morale recovery in one controller transition for an accepted policy decision. Extract a tactical move or short wait that never changes intent. Use it for unarmed or out-of-range fallbacks, and use a guard wait for collectors with only an alert or a post-contact delay. Update `BehaviorScavenging.Select` too. Keep collection paused and the absolute deadline running.
7. **Make staying possible.** Compare the current cell, a valid recovery destination and alternatives using the same safety score. Keep the existing choice when scores are close. Preserve immediate escape from hazards. On rally end only the matching owned recovery job, then reevaluate the permitted mission.
8. **Persist and explain.** Save loss records, the recovery job ID, `LosingSince` and the last pressure episode handled with the other fields in `Source/Rule56/Behavior/BehaviorState.cs:10`. Older saves retain existing intent, deadlines and reasons; do not invent evidence for missing fields. Extend `BehaviorDiagnostics.Describe` with direct contact, alert, pressure cause, available support and recovery outcome.

## Verification

Run the [shared commands](README.md#verification-for-each-implementation) and `python3 Scripts/PawnReactionRegression.py`.

- Extend `Scripts/BehaviorRegression/Program.cs:80` with the table above. Update tests that currently treat any contact as failure. Exercise the exact deadline, a late evaluation, renewed pressure, a loss that clears just before expiry and medical withdrawal during recovery.
- In a disposable save, put two groups in one cache area separated by a wall. Reverse evaluation order. Only the witness should react. Reload with a patient still downed; the same loss must not restart the clock. Reveal a casualty who fell out of sight: rescue may proceed without fresh shock.
- Restore support while an opponent remains visible. Verify recovery finishes, movement settles and the pawn resumes a permitted duty. Repeat as a collector: no pickup during the alert, no fresh collection allowance. Check that an unarmed pawn or out-of-range collector cannot restart the same morale episode on the deadline tick.
- Check a sealed exit and a carrier reroute. Neither can accidentally return to assault or drop a patient.

**Risks and open questions:** The first tuning question is how long a loss should matter. Start with the existing calm interval and compare false departures and repeated moves before changing it. Missing observations should never create a loss.

**Out of scope:** Personality tuning, new mental states, faction-wide morale, player withdrawal and replacing native group departure rules.
