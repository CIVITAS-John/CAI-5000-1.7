# Behavior regression verification

The console harness compiles the actual production `BehaviorPolicy.cs`, including its state transitions. It covers authority, hazard and passenger priority, persistent departure, rescue priority, local player fallback, recovery and return to collection/needs, collection clocks, and bounded route retries. It has no game assembly dependency or copied policy implementation.

On 2026-11-14, after builds were authorized, the harness built without warnings or errors and passed all 30 cases. Build and intermediate output were isolated under `/tmp`; native game behavior was not exercised. For a normal local run from the repository root:

```sh
dotnet run --project Scripts/BehaviorRegression/BehaviorRegression.csproj
```

This harness cannot verify game drivers, reservations, carrying, serialization, the ESP/NOLB checkpoint, or map departure. Those require a separately initialized native game fixture and manual checks. Lexie's scavenging module, definitions, and dedicated harness have been removed; no Lexie import bridge or legacy job definitions remain.

## Native game fixture

Use a disposable save with a loaded map, a recognized ordinary nonplayer mission, two fit same-faction rescuers, an observed downed companion, nearby eligible loose loot, and a reachable walking exit. Include an independently controlled player pawn with a queued command. Enable development mode. Ensure CAI has acquired an encounter before inspecting it; a map without active records or rescues does not exercise these cases.

The **CAI behavior** debug menu has three read-only actions: inspect selected pawns, inspect all active map records, and check active map invariants. They report job ownership, patient and cargo, native reservations and coordinator claims, encounter identity, committed reasons, collection and recovery deadlines, failed-route retries, and map work counters. The invariant check reports missing fixture coverage. It does not move pawns, create test conditions, or certify a scenario merely because no error was logged.

For each manual scenario, record initial pawn/job IDs and quantities, perform the intervention, and compare the resulting IDs, inventories, patient ownership, and intent. Pause at stable decision boundaries for invariant snapshots.

| Scenario | Required observation |
|---|---|
| Let both rescuers see the patient and valuable loot | One rescuer claims the patient; native reservation agrees; no duplicate rescue or loot-first detour |
| Patient recovers or dies during approach | Approach cancels cleanly, releases claim, and delays retry |
| Add danger or block the route after pickup | The same evacuation driver retains the passenger through rerouting; no dropped or duplicated pawn |
| Down the carrier | Native failure handling places the patient safely and releases ownership |
| Save and reload during approach and while carrying | Patient, job, native reservation, claim, intent, and collection allowance remain consistent |
| Complete walking departure | Rescuer and patient enter native world-pawn handling once, with correct factions and inventory |
| Wound a collector, then reveal a new enemy or refresh its lord duty | Withdrawal remains committed; no new loot or resumed assault |
| Issue a direct player order with queued work | The command and queue survive CAI evaluation |
| Repeat attacks during collection, then save and reload | Calm budget pauses only as intended; absolute deadline and exploration allowance never renew |
| Change tuning during withdrawal, carriage, or collection | Existing passenger ownership, withdrawal, and acquired budget remain intact |
| Run an initialized ESP/NOLB migration checkpoint | Existing preservation work converts safely; native Kidnap jobs and patient/inventory survive reload |
| Load a save containing removed Lexie scavenging jobs, duties, or records | Use the prior version and a disposable save copy; the current code has no Lexie compatibility definitions or importer |

For performance checks, record counter deltas over equal tick windows at 50, 150, and 300 active NPCs alongside TPS and response latency. Counters are lifetime observations for the current map component, reset on load, and are not a benchmark by themselves. The approved design in `Docs/AI-Behavior-Design.md` contains the remaining required scenario matrix and mod-retirement sequence.
