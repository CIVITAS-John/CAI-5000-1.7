# 4. Raid objectives and encounter memory

**Goal:** An ordinary assault follows its orders without knowing the contents of every room. A scavenger learns which places were already checked. A thief with a worthwhile haul may decide that staying longer is no longer worth the risk.

Requires [morale](01-Morale-and-Recovery.md) and [perception](02-Perception-and-Search.md). The initial behavior must work with personalities disabled. See [shared checks](README.md).

## Current behavior

- With groups enabled and more than ten pawns, `Source/Rule56/Patches/LordToil_AssaultColony_Patch.cs:62` assembles map-wide lists of buildings, pawns and zones. It weights zones by their contents at line 121 and exact targets by value at line 162. The group lists are rebuilt on duty refresh.
- `Source/Rule56/Behavior/BehaviorAuthority.cs:24` recognizes several missions. Only `CollectionMission` at line 44 permits collection. Recognition alone must not grant theft or discretionary movement.
- `Source/Rule56/Behavior/BehaviorScavenging.cs:84` already bounds item searches and requires observation. Its exploration loop at line 116 can revisit known areas. `Source/Rule56/Behavior/BehaviorJobs.cs:28` records actual inventory gains.
- Active and queued duties are saved separately from the encounter in `Source/Rule56/CustomDuties/Pawn_CustomDutyTracker.cs:27`. A suspended duty can return when authority changes. `Source/Rule56/CustomDuties/CustomDutyUtility.cs:22` can return success even when the tracker declined a start.

## Approach

Keep the native group mission as the source of purpose. Replace exact hidden objectives with a stable initial area and limited discoveries. Keep failed attempts local to the pawn that experienced them. A map-wide knowledge database would make unrelated parties learn the same things again.

| Current mission | Permitted behavior | Stop condition |
|---|---|---|
| Ordinary assault | Keep native advance; assign an observed objective to an eligible subgroup | Objective cleared, invalid, timed out or phase changed |
| Defense | Use plan 2’s check inside the assigned radius; no new duty here | Return to post on expiry or clearance |
| Native theft phase or eligible ruin collection | Collect observed items; remember failed or exhausted searches | Existing departure criteria or worthwhile haul plus new pressure |
| Specialist, staging, scripted, native kidnapping or departure | Leave existing ownership in place | No new discretionary objective |

## Steps

1. **Scope the change before collecting candidates.** In the assault patch retain the existing group setting and size gate. For eligible hostile humanlikes in an ordinary assault phase, bypass the map-wide pool entirely, including its random draws. Preserve the existing behavior of unrelated missions. Require the actual current lord, permitted phase and `CanDuty` at assignment. Exclude specialists, protected members, departures and active collection missions individually. Check the current toil and collection permissions even before a pawn has a behavior record. Never interpret a mission destination as a sighting.
2. **Stabilize the group’s purpose.** Keep one record per participating lord and active assault phase in the map coordinator: `{lordId, factionId, phaseId, area, startedAt, expiresAt}`. Derive an area from an explicit authorized mission waypoint, otherwise keep native assault movement until a discovery. Do not infer building positions from wealth, roof or stockpile lists. Keep subgroup membership stable by saved assignment or deterministic pawn identity. Repeated duty refreshes must not shuffle members, replace valid objectives or restart timers.
3. **Discover before choosing.** Per ordinary planning pass, sample at most 16 observed cells within 20 cells of each participating pawn and inspect at most eight things per cell. Rotate the sample. Keep at most four recent discoveries per observer: fixed cell, category and original sight tick. Classify visible objects using existing raid target definitions. Only direct observers can receive exact duties. A local recipient may receive a coarse area under plan 2, never the precise cell or contents. Expire unconfirmed discoveries after 600 ticks, clear visibly empty cells immediately and recheck before interaction. No valid candidate means native mission progress.
4. **Own a single temporary duty.** Mark the new assault duty with an objective ID and absolute expiry in `Source/Rule56/CustomDuties/Pawn_CustomDutyTracker.CustomPawnDuty.cs:27`. Start only if no unrelated custom duty or queue is present. Pass `returnCurDutyToQueue: false` to avoid preserving a stale native phase (`Pawn_CustomDutyTracker.cs:147`). Verify the actual installed duty; do not enqueue a follow-up. Before the early return in `TickRare`, invalidate obsolete marked entries. Only relinquish the active duty if it is still the exact one installed. Resume the current native phase without recursively triggering group recruitment. Never overwrite a newer duty. Preserve `Source/Rule56/Behavior/BehaviorDutyPatches.cs:50` protections. Do not promote old unmarked duties into new knowledge.
5. **Remember failures locally.** Keep at most eight `{cell, purpose, outcome, retryAt}` entries per encounter. Record completed exploration, a conclusively blocked route or a visibly depleted area. Skip those choices for 300 ticks. Only an explicit no-path result or a confirmed route failure qualifies as blocked; a generic false from `SafePath` is insufficient. Prefer an unvisited reachable viewpoint that reveals new space. A newly observed change may invalidate an entry early. Do not treat a deferred path, an interrupted job or another pawn’s reservation as a permanent failure. Preserve exploration limits, collection clocks and exit retries. Never apply optional avoidance to emergency movement.
6. **Let collectors leave satisfied.** At collection entry record free carrying mass. In `JobDriver_BehaviorInventory`, credit only actual inventory gains. Track up to eight item definitions, recording the pre-transfer count and credited quantity. Debit removals as they happen, consuming credited units first; unrelated additions cannot restore credit. Reconcile against inventory on load and before decisions. Ignore uncertain or excess entries. Start with positive retained loot mass of at least half the initial free mass. Record when the threshold is crossed and clear it if the haul shrinks. Only a new personal pressure event after that tick permits early departure. Pass this condition to the selector and commit `WithdrawalReason.Collection` before more optional work. Preserve emergency, passenger and permitted rescue priority. No new collection after commitment.
7. **Save and explain.** Persist group intent, marked duties, retained gains and unexpired local outcomes. Restore only matching map, faction, active lord and phase. A supported reassignment invalidates old group work without refreshing the individual’s collection or withdrawal state. Use the existing exit hook at `Source/Rule56/Behavior/BehaviorMigration.cs:54`; temporary despawn does not end an encounter. Older saves start with no inferred gains or hidden knowledge. Show objective source, age, last failed choice and reason for departure in the inspector.

## Verification

Run the [shared commands](README.md#verification-for-each-implementation) and `python3 Scripts/WorkshopSettingsRegression.py`. Cover the following in production decision tests and disposable saves:

- Swap valuables between two unseen rooms while keeping the same visible scene, mission, participants and random state. Initial CAI group choices must match. Reveal one room; only its observers and authorized local recipients can change plans.
- Refresh duties repeatedly, save with a marked duty active, then change phase to a different ordinary native duty. No duplicates, resumed obsolete objectives, renewed budgets or interrupted departures. Test groups off, groups of ten and eleven, and a lord containing an ineligible pawn.
- Block a ruin exploration route, exhaust the path budget separately, then reveal a changed route. Only the confirmed failure earns a temporary penalty. Loading cannot reset exploration allowances.
- Compare equal inventory weights from starting equipment, a partial pickup, a failed pickup, consumed loot later replaced by unrelated goods and a retained haul. Only actual retained gains can trigger early departure. A nearby alert alone is insufficient. A normal assault never becomes a theft mission.
- Confirm a raid with no discoveries still advances under native orders. Compare time spent idle, repeat destinations and work counters to the baseline.

**Risks and open questions:** Removing perfect knowledge may reduce the variety of early objectives. Measure native progress before widening discovery. The mass threshold can undervalue light, expensive goods; compare light and bulky hauls before adding another tuning rule.

**Out of scope:** New incidents, world-map intelligence, permanent faction memory, new theft permissions or replacement of the native lord graph.
