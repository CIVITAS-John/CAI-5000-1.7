# Unified behavior validation and migration

Implementation follows [AI-Behavior-Design.md](AI-Behavior-Design.md). The user approved implementation on 2026-11-13 and authorized builds on 2026-11-14. Remaining implementation and review use GPT-6.1 Sol. Builds and compiled harness results below cover the current source; native game behavior remains unverified. No game launch or mod activation change was performed.

## Verification record

On 2026-11-14, the production-policy harness built without warnings or errors and passed all 30 cases. The harness links `Source/Rule56/Behavior/BehaviorPolicy.cs` directly and exercises authority, hazard/passenger priority, persistent withdrawal, rescue priority, local player recovery, recovery completion and renewed combat, collection clocks, decision ownership/expiry, and bounded route retries. Output and intermediate files were isolated under `/tmp/cai-behavior-validation`; pre-existing harness `obj` artifacts were preserved.

All six existing compiled regressions passed against the current source: `PawnReaction`, `PawnSight`, `PawnPositionCompat`, `WorkshopTargeting`, `WorkshopSight`, and `WorkshopSettings`. These scripts compile and run isolated harnesses with production methods and lightweight stubs. `PawnPositionCompat` reported five unused/unassigned stub-field warnings; the targeting and settings scripts printed a .NET workload-verification notice but completed successfully. These results do not initialize RimWorld or exercise native reservations, passengers, or save loading.

The CAI 1.7 Debug build passed with the existing unused `Game_Patch.debugWindowShowen` field warning. Its output is `Source/Rule56/bin/Debug`; installed CAI assemblies were not replaced. Lexie's required Debug build passed without warnings or errors and wrote its installed `1.7/Assemblies/LexieChen.dll`, as specified by that repository's build instructions.

An isolated CAI 1.6 compile initially failed because the project expects local `Mods/PREPATCHER/Source/API` files that are absent in this installation. A temporary targets file supplied the existing `1.6/Assemblies/0PrepatcherAPI.dll` as a build-only reference; with that override, the 1.6 build and an isolation-verification rebuild passed with no errors. Warnings were the existing unused field and `NU1900` because NuGet could not write its vulnerability-data cache. No repository build configuration was changed. `OutputPath`, `BaseIntermediateOutputPath`, `MSBuildProjectExtensionsPath`, and `PubliciseOutputPath` all pointed into a fresh temporary directory. Before/after hashes of the shared project `obj`, publicised libraries, and harness `obj` matched during the isolated rebuild. All 60 shipped 1.6 files still match `/tmp/cai-1.6-before.sha256` (the file contains SHA-1 digests despite its name). This establishes compilation of the retained 1.6 branches with the dependency override; it does not port the new 1.7 behavior system to 1.6.

The policy harness and static review cannot establish native reservation behavior, passenger persistence, map departure, migration safety, or performance. The read-only debug actions inspect existing encounters and report missing rescue/carrier fixtures; they do not initialize scenes or exercise native job drivers. No native scene, save/load, compatibility-mod, or performance test has been run for these changes.

The four policy settings use stable save keys independent of the older general settings revision. Missing values receive explicit defaults; numeric values are clamped, with nonfinite sensitivity/risk values replaced by defaults. Existing tactical reaction/retreat flags, difficulty, fog, and player AutoControl preferences remain in place. Old off switches do not disable the unified medical or evacuation policy. Native load/save validation remains required.

Lexie's scavenging source, XML definitions, and dedicated regression harness have been removed. CAI has no Lexie import bridge, import-only saved marker, or runtime handoff. There is no remaining Lexie scavenging harness to run. Unrelated Lexie features remain.

## Remaining acceptance checks

1. Use a disposable save copy to exercise native carry, reservation, inventory, authority, and lord transitions. A passing policy harness does not substitute for these tests.
2. Exercise the ESP/NOLB checkpoint and the subsequent two-mod removal in a disposable save, preserving patient and inventory ownership through reload.
3. Measure the design's 50/150/300-NPC cases with normal and low TPS. Compare planning/path counters, allocation, and reaction latency to a baseline.
4. Produce and validate CAI Release assemblies after the applicable checks pass. Restart the game only with a consistent set of XML and assemblies, then repeat representative combat, rescue, and save/load cases.

## Save migration checkpoint

The checkpoint covers **Enemy Self Preservation** and **No One Left Behind** only. Keep their definitions and assemblies available for the first migration load. Run the CAI preservation migration debug action to suppress new legacy decisions, convert interruptible `SelfPreservation` work, and commit existing preservation/departure state to CAI withdrawal. Native `Kidnap` jobs remain unchanged. Save and reload the checkpoint before disabling either old mod.

Restart with Enemy Self Preservation and No One Left Behind disabled, retaining updated Lexie for its unrelated features. Validate another save/load cycle and representative encounters. Uninstall the two retired mods only after this succeeds. No activation change or migration checkpoint was performed during this work.

**Saves containing removed Lexie scavenging jobs, duties, or map-component records are not supported by this checkpoint.** This revision retains no legacy Lexie job definitions or serialized types and performs no direct conversion or deadline import. Keep the prior version available for an affected save and validate any transition on a disposable copy. A successful source build does not demonstrate that such a save loads safely.

## Native scenarios still required

| Area | Required observation |
|---|---|
| Authority | Current and queued player orders survive pending retreat, mech return, mining interruption, and duty refresh. Quest and specialist pawns keep their permitted mission. |
| Hazards | With no visible enemy and a reaction cooldown active, fire, gas, and incoming blasts trigger a reachable safer route. A carrier keeps its passenger while rerouting. |
| Withdrawal | New enemies and lord updates cannot clear medical, morale, capacity, or deadline departure. Sealed routes result in bounded shelter/retry. |
| Rescue | Competing rescuers claim one patient once. Unsafe top candidates do not block a feasible alternative. Recovery, death, faction change, blocked pickup, and carrier incapacity clean up safely. |
| Departure | Rescuer and same-faction patient reach world-pawn storage without kidnapping, duplication, or loss. Lord notifications describe actual departure. |
| Collection | Partial stacks fit capacity; transfers count actual inventory gains. Attacks, load, policy changes, and failed paths do not restart budgets. Neutrals do not collect player property. |
| Encounters | Temporary despawn and lord changes preserve the current encounter. Capture/recruitment clean up incompatible actions. A later raid starts fresh only after the previous encounter ended. |
| Compatibility | CE reload/hunker, melee animations, player fog-aware pursuit, and mech command bounds retain their protections. |
| ESP/NOLB migration | A save containing ESP work and NOLB native Kidnap loads through checkpoint and subsequent two-mod removal. |
| Removed Lexie state | Prior version remains available for affected saves; any transition is checked on a disposable copy, with no direct conversion promised. |

Use the complete scenario matrix in the design for acceptance. Keep results, save names, and any failures alongside this record when runtime validation becomes possible.
