# Enemy behavior plans for RimWorld 1.7

These are proposals for the next iteration. Start with a raider who has reached safety while a companion is still fighting. Can they regain confidence? Can they explain where they last saw a colonist? Would they wait for a friend? What would make them go home?

| Order | Plan | Observable result | Depends on |
|---|---|---|---|
| 1 | [Morale and recovery](01-Morale-and-Recovery.md) | A witness reacts to a loss. A supported pawn can rally during a nearby fight. | Current policy |
| 2 | [Perception and search](02-Perception-and-Search.md) | A hidden change of direction does not give away a colonist’s destination. | 1 for personal observations and party alerts |
| 3 | [Personality and companions](03-Personality-and-Companions.md) | Friends make different choices, and one helper can support a rescue without stalling the group. | 1; reuse 2 for shared observations |
| 4 | [Raid objectives and memory](04-Raid-Objectives-and-Memory.md) | Groups follow a plausible objective, remember failed attempts and recognize when to leave. | 1 and 2; 3 is optional |

Each plan is a separate change. Source references use the repository root at `bef658a`; method names identify the relevant code as lines move. Numbers proposed for tuning are starting values for playtests.

## Shared implementation rules

- Start with hostile humanlike NPCs in recognized missions. Check eligibility, current hostility, duty and job authority at decision **and** application time. Preserve player control, friendly and neutral behavior, scripted work, mental states and specialist duties. Keep the existing emergency and passenger handling ahead of discretionary actions.
- Keep decisions in the current selector and execute through the controller, job drivers and native mission system. Committed withdrawal stays committed. Do not add a second planner or grant new mission permissions.
- Keep 1.7 changes under `Source/Rule56/Behavior/` or guard shared code with `CAI_1_7`. Both projects compile shared sources; the 1.6 project excludes the behavior folder. See `Source/Rule56/CombatAI.RimWorld1_6.csproj:106` and `Source/Rule56/CombatAI.RimWorld1_7.csproj:4`.
- Save decisions and deadlines that must survive reload in `BehaviorState.ExposeData`. Use additive keys and explicit defaults. Rebuild transient caches; never restart an allowance on load. Test an older save, a mid-action reload, capture, departure and a later raid by the same pawn.
- Keep the existing staggered 60/120-tick planning cadence, urgent checks and shared path budget. A deferred path check is not an unsafe route. Debug output should explain the last decision without running the planner.

## Verification for each implementation

From the repository root, run the production selector harness and the 1.7 Debug build, then the additional checks in the plan:

```sh
dotnet run --project Scripts/BehaviorRegression/BehaviorRegression.csproj
dotnet build Source/Rule56/CombatAI.RimWorld1_7.csproj -c Debug
```

The harness links `BehaviorPolicy.cs` directly. If a decision moves into another dependency-free file, link that production file in the harness too. Keep separate tests for how game observations become inputs. Debug output goes to `Source/Rule56/bin/Debug`; confirm the test game actually loads the candidate assembly.

When shared sources change, compile 1.6 separately if its reference assemblies are available. Redirect its output, intermediate files and publicised assemblies to a temporary directory; its default output is the shipped mod folder. Otherwise record that 1.6 compilation is unverified. Check that the shipped 1.6 files are unchanged.

For each scene, compare the same disposable save before and after the change. Record the observed decision, tick, reason and any unexpected job interruption using **CAI behavior → Inspect selected pawns**. At 50, 150 and 300 active NPCs compare equal tick windows at normal and reduced TPS. Record decision, candidate and path counter deltas, latency, allocations and TPS; investigate regressions before expanding scope. Passing selector tests alone does not establish native job, reservation, save or performance behavior.
