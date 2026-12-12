# 2. Perception and search

**Goal:** A colonist disappears around a corner. One raider checks the last visible area, another receives a warning, and neither learns which unseen room the colonist entered. With the same observed events, terrain and real hazards, changing only the hidden route must not change CAI’s search destination.

Build on [plan 1](01-Morale-and-Recovery.md). Use the [shared scope and checks](README.md).

## Current behavior

A current threat already requires observation in `Source/Rule56/Behavior/BehaviorSafety.cs:21`. The gaps are in how candidates become knowledge and how other systems consume it.

| Path | Why it matters |
|---|---|
| `Source/Rule56/SightGrid.cs:782` | Matching a sight record can use proximity or predicted position. A candidate is not proof of personal sight. |
| `Source/Rule56/Behavior/BehaviorController.cs:112` | Investigation uses the general contact clock, so a companion’s unrelated fight can renew a stale location. |
| `Source/Rule56/Comps/ThingComp_CombatAI.cs:2194` and `:2239` | Delayed reactions can retain a live attacker, read its later position and forward it to other defenders. |
| `Source/Rule56/Comps/ThingComp_CombatAI.cs:1144` and `Source/Rule56/PawnPathUtility.cs:12` | Movement prediction can read the other pawn’s actual future path. |
| `Source/Rule56/Patches/JobGiver_AIGotoNearestHostile_Patch.cs:30` | A regional signal and reachability can produce a live pawn destination without personal confirmation. Returning true at line 66 also runs the native fallback. |

## Approach and steps

Keep the fast spatial and visibility indexes for finding candidates. Enforce the distinction between **a candidate, a sighting and a report** at the NPC decision boundary. Rewriting the global sight system would also change player vision, shared targeting and other mods.

1. **Define the evidence contract.** Add a main-thread `TryConfirm(observer, candidate)` predicate for current map, spawn, hostility, valid target, invisibility, sight range and line of sight. Reuse `BehaviorSafety.Observed` where supported; `Source/Rule56/SightUtility.cs:48` alone omits line of sight. With unified sight off, use local range and line of sight. On unsupported maps, `Source/Rule56/SightTracker.cs:61` skips updates: leave combat and travel to native behavior and skip CAI search. Missing data grants no exact CAI target.
2. **Separate the clocks.** Store a fixed cell, original sight tick, observation ID and consumed ID in the encounter. Keep the current `LastKnownContact` cell and add a distinct `LastVisualTick`; never infer that tick from `LastContact`. Start a new ID on reacquisition or a change of observed subject. Repeated observations update the cell and sight tick only. A report carries a coarse area, original tick and source group, never a live pawn reference. Limit it to one local hop under plan 1’s rules. Reports and unseen harm can raise an alert, never supply a personal sighting.
3. **Validate scan results before use.** Stamp requests with observer, map, faction and scan generation. Invalidate pending requests and reset scanning on despawn (`ThingComp_CombatAI.cs:619`). Drop stale callbacks before publishing or completing a newer scan. Reconfirm candidates at use. Preserve nearby cues as alerts. In `SightGrid.cs:489` and `:515` separate the player fog filter from NPC sensing without removing lighting checks or changing player fog. Keep worker threads free of new live pawn queries.
4. **Enforce the contract across callers.** Apply confirmation before using a live target in ranged and melee reactions, defender alerts, flanking, delayed waits and queued jobs. Include the native enemy-target fallback at `ThingComp_CombatAI.cs:1744`, incoming target notifications at `:2667`, `Source/Rule56/ThreatUtility.cs:42` and `Source/Rule56/Patches/JobDriver_Wait_Patch.cs:50`. For hostile prediction use the last two visible samples only, otherwise the current observed cell. Do not change the shared path helper for friendly movement. Treat damage from an unseen source as local pressure; do not pass its identity to allies. An unseen targeting notification alone is not a witnessed event.
5. **Close pursuit fallbacks.** In the nearest-hostile patch restrict live targets and the initial flood hint to confirmed observations. Without confirmation, return an observation job or no job from that node; do not rerun an unrestricted lookup. Trace the next native think nodes separately. Mark new CAI pursuit and investigation moves with a dedicated 1.7 JobDef in `1.7/Defs/BehaviorJobs.xml` and a driver in `BehaviorJobs.cs`. Revalidate on start, while pursuing and on load. End only marked pursuit when sight is lost. Old unmarked moves, external jobs and mission waypoints stay under their original owner.
6. **Search once, then resume.** Reuse the existing limits: sight age under 300 ticks, distance at most 20 cells, route at most 30 cells, job at most 180 ticks. Clear a visibly empty remembered cell immediately. Otherwise sample up to four known, mission-legal viewpoints. Check paths within the normal budget using observed danger and actual hazards. Do not use hidden positions or the shared threat veto in `BehaviorSafety.cs:60` to rank or reject these search routes. Preserve emergency escape. Stop on fresh sight, danger, expiry or changed orders; collectors and specialists retain their boundaries.
7. **Consume only accepted work.** Bind the move to the observation ID. In the driver consume that ID on actual start, not when `BehaviorController.Issue` proposes or queues a job. Reject stale or duplicate starts. Mark exhausted only after all candidates definitively fail. Budget deferral leaves the ID available. On completion resume permitted duty.
8. **Save and inspect.** Persist the direct snapshot and consumption state. Old cells without a trustworthy timestamp expire. Discard transient reports and motion history on load. Show source, age, observation ID and reason for ending a search in the pawn inspector. Keep only one current sighting and one report per pawn.

## Verification

Run the [shared commands](README.md#verification-for-each-implementation), plus:

```sh
python3 Scripts/PawnSightRegression.py
python3 Scripts/PawnReactionRegression.py
python3 Scripts/WorkshopSightRegression.py
python3 Scripts/WorkshopTargetingRegression.py
```

- Add production-backed cases for expiry, a report during an old sighting, duplicate reports, rejected and queued jobs, an unmarked external move and a scan completing after despawn and respawn. Check both the exact target and the resulting destination.
- Replay the corner scene with the last sighting occluded, the same visible history and different hidden routes. Repeat during a delayed defender response, a queued job and a reload. No live target or second search appears without new evidence. Repeat with the last cell visibly empty: no pursuit.
- Place A near B, B near C, and C beyond A’s report radius. Only B receives A’s warning. Another lord behind a closed door receives none.
- Check a real mission still progresses with nobody in sight. Repeat with fog disabled, an unsupported map, player Search and Destroy, CE and a faction-shared turret.

**Risks and open questions:** Native jobs and shared danger grids can still affect movement. Trace the source of any paired-run difference. Keep actual hazard checks; a regional danger score must never identify a hidden pawn. Verify which native nodes run before adding any further patch.

**Out of scope:** Replacing fog rendering, global pathfinding, friendly coordination or the game’s shared hit rules. [Plan 4](04-Raid-Objectives-and-Memory.md) handles knowledge of raid objectives.
