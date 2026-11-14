# Proposed CAI behavior tree

Status: approved for implementation, 2026-11-13. Initial implementation used Astra; remaining source implementation and review use GPT-6.1 Sol at the user's request. The user subsequently authorized builds. Native scene, carry, save/load, migration, and performance validation remain deferred; mod activation has not been changed. See [the validation record](AI-Behavior-Validation.md) for the baseline results and outstanding checks.

CAI will absorb **Enemy Self Preservation**, **No One Left Behind**, and the scavenging behavior developed in **Lexie Chen**. The first two mods can then be retired; Lexie remains installed for its other features. The diagrams describe proposed behavior, not capabilities already present.

**Design assumption: CAI is enabled and owns the combined behavior system.** Combat, self-preservation, evacuation, and scavenging are branches of one policy. Mission permissions, pawn capabilities, and player authority determine which branch applies. Lexie's scavenging code, definitions, and dedicated regression harness are removed entirely. CAI has no Lexie import bridge or runtime handoff. Saves containing old Lexie scavenging jobs, duties, or map-component records require the prior version or validation on a disposable copy; this revision does not provide a direct conversion.

## 1. Main tree — evaluate from top to bottom

Each diamond is a priority check. Take the first applicable branch, finish one action, then reevaluate. A failed optional action falls through; an owned withdrawal never falls through into assault or scavenging.

```mermaid
flowchart TD
    A["Pawn decision requested"] --> B{"Player order, incapacitated pawn,<br/>external mental state, or protected job?"}
    B -->|Yes| B1["Preserve current owner<br/>Native emergency behavior still applies"]
    B -->|No| D["Refresh observations, mission permissions,<br/>capabilities, and personal condition<br/>Record withdrawal reasons before optional actions"]
    D --> E{"Immediate fire, blast, gas,<br/>or other observed lethal exposure?"}
    E -->|Yes| E1["Escape to a verified safer reachable cell<br/>Keep intent and any carried companion"]
    E -->|No| F{"Already carrying a companion<br/>in a CAI evacuation job?"}
    F -->|Yes| F1["Continue evacuation<br/>Replan within the carrying job"]
    F -->|No| G{"Committed withdrawal or panic?"}
    G -->|Yes| G1["WITHDRAWAL AND RESCUE subtree"]
    G -->|No| H{"Critical personal condition?"}
    H -->|Yes| H1["NPC: commit medical withdrawal<br/>Player AutoControl: fall back locally"]
    H1 --> G1
    H -->|No| I{"Assigned urgent companion evacuation<br/>with a feasible approach and exit?"}
    I -->|Yes| I1["RESCUE subtree<br/>Other available fighters cover departure"]
    I -->|No| J{"Contact or tactical recovery<br/>still requires attention?"}
    J -->|Yes| J1["COMBAT subtree<br/>Attack, defend, regroup, or disengage"]
    J -->|No| K{"Urgent need can be met safely<br/>within mission time budget?"}
    K -->|Yes| K1["Eat, rest briefly, reload, or self-tend<br/>Preserve medical recovery"]
    K -->|No| L{"Current mission"}
    L -->|Assault or defend| L1["Advance within orders or hold assigned area<br/>No target: bounded observation, then mission fallback"]
    L -->|Steal or ruin scavenging| L2["SCAVENGING subtree"]
    L -->|Escort or travel| L3["Keep formation and destination<br/>Rescue companions when departure permits"]
    L -->|Siege, sap, breach, or scripted| L4["Resume original specialist duty<br/>Only permitted local reactions"]
    L -->|Player AutoControl| L5["Honor hold or Search and Destroy mode<br/>No autonomous map exit or theft"]
```

**Authority comes first.** Explicit player commands, downed pawns, fire-flee mental states, quest restrictions, noninterruptible animations, and jobs owned by another system are not overwritten. CAI-owned carrying is handled inside its driver, so an emergency never replaces the job and accidentally drops its passenger. Direct orders remain authoritative even if CAI would choose differently.

## 2. Combat — adapt to the encounter and mission

```mermaid
flowchart TD
    C["COMBAT"] --> W{"Medical withdrawal, group departure,<br/>or sustained morale collapse?"}
    W -->|Yes| WX["Commit withdrawal reason<br/>Use withdrawal subtree"]
    W -->|No| R{"Losing local exchange or exposed<br/>without a useful attack?"}
    R -->|Yes| RR["Fall back to reachable cover or rally point<br/>Hold until recovery criteria or deadline"]
    RR --> RC{"Recovered and mission still allows fighting?"}
    RC -->|Yes| HOLD["Reevaluate combat after minimum commitment"]
    RC -->|No, deadline reached| WX
    R -->|No| T{"Currently perceived valid target?"}
    T -->|No| MEM{"Recent last-known contact<br/>and investigation permitted?"}
    MEM -->|Yes| OBS["Move to one bounded observation position<br/>Expire memory; never track hidden live coordinates"]
    MEM -->|No| RES["Resume mission or hold<br/>Scavengers resume only after calm period"]
    T -->|Yes| ROLE{"Current weapon and role"}
    ROLE -->|Unarmed or unusable weapon| ARM["Safe nearby rearm, else disengage<br/>Fight only to break immediate contact"]
    ROLE -->|Ranged| CLOSE{"Melee enemy closing or inside useful range?"}
    CLOSE -->|Yes| KITE["Short retreat toward support and cover<br/>Avoid backing into hazards or an exit loop"]
    CLOSE -->|No| SHOT{"Useful shot from current position?"}
    SHOT -->|Yes| FIRE["Keep aim and fire<br/>Prefer threats to allies; limit overkill"]
    SHOT -->|No| POS{"Reachable firing position improves<br/>exposure and attack opportunity?"}
    POS -->|Yes| MOVE["Move to scored cover or lateral flank<br/>Respect mission boundary and crossfire"]
    POS -->|No| RR
    ROLE -->|Melee| PEEL{"Nearby ally or rescuer under melee attack?"}
    PEEL -->|Yes| HELP["Intercept attacker if survivable<br/>Keep within support radius"]
    PEEL -->|No| APPROACH{"Supported approach to a useful target?"}
    APPROACH -->|Yes| CHARGE["Advance through safer waypoints<br/>Prefer exposed ranged threats; reserve approach cell"]
    APPROACH -->|No| RR
```

Combat selection uses observed threats, achievable damage, target threat to companions, weapon suitability, exposure, travel time, and nearby support. Hard safety and mission constraints filter candidates before scoring. Keep a valid target and firing position unless the alternative materially improves the result; ordinary movement does not interrupt a nearly completed shot. Immediate lethal hazards can interrupt CAI-owned aim/reload where the relevant job permits it.

Scavengers defend themselves and their companions but do not chase enemies across the map. Defenders keep their assigned radius. Assault troops may flank; sappers and breachers retain their mission's permitted routes. CAI reuses existing cover and threat primitives, but a proposed flank must actually change the approach direction. Local waypoint checks must include the path to the waypoint, not just its destination. This does not assume the current pathfinder already computes a globally optimal tactical path.

## 3. Self-preservation, withdrawal, and companion evacuation

```mermaid
flowchart TD
    W["WITHDRAWAL"] --> P{"Player AutoControl pawn?"}
    NP["Separate native PanicFlee think-tree entry"] --> NQ{"Fit pawn, immediately reachable companion,<br/>and viable departure route?"}
    NQ -->|Yes| RS
    NQ -->|No| NR["Continue native panic behavior"]
    P -->|Yes| PH["Move to local rally or safe cover<br/>Hold and report need for help; never leave map"]
    P -->|No| C{"Carrying a companion?"}
    C -->|Yes| EXIT["Carry to validated departure route<br/>Keep passenger through replans"]
    C -->|No| PANIC{"Panic or critical loss of mobility,<br/>consciousness, or survival time?"}
    PANIC -->|Yes| PX["Fastest viable escape or immediate stabilization<br/>No new rescue detour, loot, or pursuit"]
    PANIC -->|No| R{"Fit rescuer and feasible companion rescue<br/>within remaining evacuation budget?"}
    R -->|Yes| RS["RESCUE subtree"]
    R -->|No| ROUTE{"Usable permitted exit route?"}
    ROUTE -->|Yes| LEAVE["Leave with existing inventory<br/>Fight only to break contact; no new looting"]
    ROUTE -->|No| BLOCK["Try bounded alternate exit or permitted breach<br/>Then defend at the safest available position and retry"]
    BLOCK --> ESC["Never resume loot or assault<br/>Report blocked departure in debug view"]
    RS --> S["Find observed downed same-faction companions<br/>Exclude prisoners, guests, and quest-protected pawns"]
    S --> PICK["Rank urgency, survival feasibility,<br/>relationship, and total evacuation time"]
    PICK --> CHECK{"Rescuer fit, patient reservable,<br/>approach and carrying route acceptable?"}
    CHECK -->|No| SKIP["Release assignment and cooldown this attempt<br/>Return to requesting mission, departure, or native panic owner"]
    CHECK -->|Yes| CLAIM["Reserve one patient for one rescuer<br/>Assign available nearby covering fighter"]
    CLAIM --> APPROACH["Approach; recheck patient and route<br/>Cancel safely before pickup if conditions fail"]
    APPROACH --> OK{"Patient still needs rescue<br/>and pickup remains feasible?"}
    OK -->|No| SKIP
    OK -->|Yes| CARRY["Pick up companion; commit to evacuation<br/>Optional loot can be dropped to improve escape"]
    CARRY --> EXIT
    EXIT --> END["Exit together with valid faction and world-pawn handling"]
```

**Self-preservation becomes an intent, rather than forcing a mental break.** A damage notification requests reevaluation; slow health/need checks catch deterioration without fresh damage. Use pain, bleeding urgency, moving/consciousness, local incoming damage, support, and recent casualties. Health percentage alone is insufficient. Traits and existing CAI personality modify risk tolerance within bounds; they never bypass inability to move or an impossible rescue.

Separate these outcomes:

| Outcome | Trigger | May return to the mission? |
|---|---|---|
| Tactical fallback | Locally exposed, outmatched, or temporarily unsupported | Yes, after improved conditions and a calm hold; bounded recovery time |
| Medical withdrawal | Injury makes continued combat/collection untenable | No during this encounter; may stabilize before leaving |
| Orderly withdrawal | Lord orders departure, morale remains broken, mission complete, inventory full, or collection deadline | No during this encounter |
| Panic escape | Immediate overwhelming threat with no useful supported response | No; escape first, no optional detours |

Withdrawal reasons are saved and accumulate; a new attack cannot clear them. A carrier who becomes injured keeps evacuating if capable. If no exit exists, the pawn shelters, defends locally, and retries with backoff; there is no promise of escape from a genuinely sealed map. Drop cargo only through the carry driver's explicit emergency handling if the carrier becomes incapable or no survivable carrying route remains; never drop a companion merely to shoot or loot.

Companion evacuation is available during an assault as well as departure when an urgent casualty can be extracted. The rescuer and patient leave; other fighters retain their mission. Healthy pawns may cover the extraction for a bounded time, but are never required to wait for every companion. A rescuer's approach is assessed independently of distant fighting: one engaged pawn must not block every feasible rescue.

Default scope is same-faction companions, including nonplayer traders during ordinary departure. Allied colonist treatment remains with vanilla/Allies are Helpful; this proposal does not remove that mod. Native mental-state PanicFlee remains authoritative, with a narrowly inserted CAI rescue opportunity for a fit pawn with an immediately reachable patient and a viable exit. That preserves the useful NOLB panic-rescue case without letting CAI manipulate the mental state. CAI's own critical panic branch skips new rescue attempts.

## 4. Scavenging — survive, help, collect, and leave

```mermaid
flowchart TD
    S["SCAVENGING"] --> STOP{"Withdrawal reason, deadline,<br/>critical need, or insufficient capacity?"}
    STOP -->|Yes| EXIT["Commit departure<br/>Withdrawal and rescue subtree"]
    STOP -->|No| THREAT{"Observed threat or recent local combat?"}
    THREAT -->|Yes| DEF["Bounded defense or covered regroup<br/>No loot while threatened; timeout leads to departure"]
    THREAT -->|No| RESCUE{"Feasible urgent companion evacuation?"}
    RESCUE -->|Yes| R["Rescue before optional collection"]
    RESCUE -->|No| NEED{"Food, rest, reload, or self-tend needed?"}
    NEED -->|Yes| N["Safe bounded need job<br/>No hunting or dangerous food excursion"]
    NEED -->|No| GEAR{"Useful compatible equipment upgrade<br/>with a short safe acquisition?"}
    GEAR -->|Yes| G["Reserve and equip one worthwhile upgrade<br/>Check old gear disposition and avoid swap loops"]
    GEAR -->|No| LOOT{"Known legal loose loot worth its<br/>time, mass, risk, and exit detour?"}
    LOOT -->|Yes| L["Reserve fitting stack quantity<br/>Revalidate at transfer; record actual inventory gain"]
    LOOT -->|No| EXP{"Ruin exploration allowed<br/>and a bounded observation step remains?"}
    EXP -->|Yes| E["Inspect a nearby reachable frontier<br/>Do not select unseen loot; abandon on threat"]
    EXP -->|No| EXIT
```

Carry forward Lexie's finite collection window, partial-stack capacity, real inventory accounting, and observed-party-threat idea. Add explicit rescue priority, bounded exploration, usable equipment upgrades, and withdrawal that cannot be undone by combat. The loot timer pauses during actual combat up to a fixed total encounter allowance; neither pickups nor repeated minor attacks restart it. A party still fighting stops optional collection but does not prevent an already-withdrawing pawn from leaving.

Hostile raiders steal only when their mission permits theft; ordinary assaults do not silently become loot raids. Ruin scavenging begins only for explicitly recognized ordinary steal-capable assaults, preserving Lexie's RealRuins `AbandonedBase` distinction. Neutrals and allies must not take player-owned items, minified contents, or items in player storage. Forbidden flags and home areas are not reliable ownership. Player pawns never use this NPC theft branch.

Default: **no panic looting and no new loot after withdrawal commitment**. This simplifies the progress-gated panic pickup in Lexie's former implementation. Pawns retain what they already collected unless weight threatens evacuation. Equipment choice uses actual usable combat improvement, weapon compatibility, and replacement cost rather than price; unavailable CE ammo or forbidden gear makes an apparent upgrade ineligible.

## 5. Scope and starting tuning

| Pawn or circumstance | CAI behavior |
|---|---|
| Ordinary hostile humanlike raid | Combat, local teamwork, self-preservation, casualty evacuation; theft only in an eligible phase |
| Ruin scavenger | Local defense, needs, evacuation, useful gear, bounded collection/exploration, departure |
| Allied reinforcement | Combat and self-preservation; no player-property collection; evacuates own companions |
| Neutral visitor or trader | Original trade/travel mission; defensive reactions and permitted departure rescue; no autonomous theft |
| Siege, sapper, breacher | Preserve specialist lord and objective; local survival and permitted casualty extraction; no generic ruin collection |
| Scripted quest, guest, prisoner, caravan formation | Original authority; no new discretionary departure or extraction |
| Drafted player AutoControl | Existing opt-in combat, command range, local fallback; no map exit or autonomous looting |
| Player manual control | Observe only; never replace explicit jobs or clear their queue |
| Animals, insects, mechanoids, vehicles | No human pain/morale/loot/rescue policy; retain supported existing tactical behavior and control limits |

The numeric defaults below are **proposed tuning**, not claims about a validated optimum. Expose a few understandable tuning settings (self-preservation sensitivity, rescue risk tolerance, collection budget, exploration allowance); keep internal timing in one policy object. These tune the unified policy rather than select competing behavior controllers.

| Policy | Initial value |
|---|---|
| Human NPC injury withdrawal | Pain ≥35%, or summary health ≤60%, or movement/consciousness below 50%; also withdraw if estimated bleeding survival is shorter than evacuation plus margin |
| Severe panic escalation | Pain ≥70% or critically losing a nearby exchange without reachable support; never use pain alone for races without ordinary pain behavior |
| Optional collection fitness | Health ≥75%, moving/manipulation ≥50%, and no urgent bleeding problem |
| Tactical recovery | At least 180 ticks committed; recover after 300 calm ticks; reassess for withdrawal by 900 ticks |
| Optional collection | 7,500 accumulated calm ticks; 15,000 total ticks from collection entry; saved once, no reset from loot or renewed combat |
| Scavenger local defense | 12-cell melee leash from engagement anchor; no pursuit of hidden or downed enemies |
| Exploration | At most 3 nearby observation moves, each ≤20 path cells, each ≤300 ticks; consumes collection budget |
| Candidate searches | Loot within 40 cells; rescue within 30 cells, then validate full approach and departure; no map-wide fresh search per pawn |
| Ordinary planning | Staggered 60-tick planning, 120 under critical load; urgent damage/hazard evaluation uses existing 10/15-tick reaction cadence |
| Failed plan retry | 120 ticks initially, capped at 600; invalidate early when route or target actually changes |

Morale starts as a transparent local condition, not a new character stat: repeated unfavorable exchanges plus recent nearby incapacitations and missing support request fallback; sustained failure through its deadline requests withdrawal. Count observed combat-capable allies/enemies, with coarse weapon/health weights, and cache the evidence per nearby group. Do not infer the whole enemy army from map lists or require a probabilistic roll every tick. Personality can adjust thresholds by at most 20%; hard medical feasibility overrides personality.

## 6. Goal and observable success criteria

One action authority combines CAI tactics, scavenging, self-preservation, and companion evacuation on RimWorld 1.7. After validation, neither Enemy Self Preservation nor No One Left Behind is needed.

- A pawn outside weapon contact still reacts to nearby observable fire/explosives when CAI controls it.
- A wounded or departing pawn keeps leaving despite new enemies, loose valuables, or lord duty refreshes.
- A feasible urgent companion rescue wins over loot; unsafe rescues do not create repeated suicidal approaches.
- Carried patients and loot survive replanning, saving/loading, and map departure without duplication or silent loss.
- Player orders, quests, specialist duties, and non-CAI jobs retain their authority.
- Two pawns cannot reserve the same patient; repeated replans do not produce aim/retreat/loot oscillation.
- Group perception, candidate selection, and path checks have bounded work under large raids.

## 7. Current state and evidence

Paths are relative to this repository unless marked `Workshop`. The evidence below records the original research; line numbers can change during implementation. Lexie's former scavenging module supplied the starting policy and has since been removed completely.

| Evidence | Implication |
|---|---|
| `Source/Rule56/Comps/ThingComp_CombatAI.cs:799`, especially `:843`, `:876`, `:907`, `:918`, `:923` | Reaction checks currently put no-contact return, cooldown, and aim guards before hazards; player override also occurs after some side effects. Reorder through one arbiter. |
| `Source/Rule56/ThinkNodes/JobGiver_DuckOrRetreat.cs:12`; `1.6/Patches/ThinkTree_Humanlike.xml:4` | A separate think-node path also issues movement. It must consult the same authority and priorities. |
| `Source/Rule56/Comps/ThingComp_CombatAI.cs:313`, `:1728`, `:1952` | Current flank preference is not applied, melee advance uses a midpoint, and current threat is read from visibility in `ShouldMoveTo`. Fix before trusting tactical scores. |
| `Source/Rule56/CoverPositionFinder.cs:55`, `:181`, `:303`; `ThreatUtility.cs:14`; `Comps/AreaThreats.cs:24` | Reuse cover/retreat/duck searches, damage estimates, and cached hazards. |
| `Source/Rule56/Patches/AttackTargetFinder_Patch.cs:1`; `Patches/PathFinder_Patch.cs:17` | Do not assume README target-selection or tactical-pathing claims already provide the proposed behavior. |
| `Source/Rule56/CustomDuties/Pawn_CustomDutyTracker.cs:39`, `:243`; `Patches/LordToil_AssaultColony_Patch.cs:67` | Existing duty queue and recruitment need per-pawn ownership checks, including mixed groups. |
| `Source/Rule56/SightGrid.cs:566`, `:708`; `Comps/ThingComp_CombatAI.cs:2561` | Keep decisions on main thread, use existing scan cadence, preserve saved control flags. |
| `Workshop/3536586707/1.7/Patches/PatchInRescueBehavior.xml:10`, `:45`, `:65` | No One Left Behind adds rescue before steal/kidnap/panic/exit behavior. Its installed assembly uses vanilla `Kidnap` to carry same-faction downed pawns off-map. |
| `Workshop/3547114006/1.7/Assemblies/EnemySelfPreservation.dll`, types `MUR_ESP.Pawn_PostApplyDamage`, `JobDriver_SelfPreservation` | Decompiled installed code: default pain trigger is 25%; it removes the pawn from its lord as incapacitated, starts `SelfPreservation`, then requests `PanicFlee`. Reimplement the intent without that false incapacity event or dependency. |
| `LoadFolders.xml:7`; `Source/Rule56/CombatAI.RimWorld1_7.csproj:3`; `CombatAI.RimWorld1_6.csproj:6` | 1.7 loads shared 1.6 XML but uses .NET 10; 1.6 uses net472. New tree definitions and code must be version-isolated. |

`Workshop` means `../../../../workshop/content/294100`. DLL findings came from local ILSpy inspection of the installed 1.7 assemblies, including vanilla `JobDriver_Kidnap`/`JobDriver_TakeAndExitMap`. NOLB's carry-and-exit path is an ordinary walking route; it does not establish support for carrying through portals or flying exits.

## 8. Approach and implementation contract

Use a small explicit priority selector with persistent intent, implemented through the existing pawn comp, think nodes, and job drivers. Avoid a generic behavior-tree interpreter or a replacement lord graph. Lord objectives remain the source of mission permissions; CAI chooses permissible individual actions and can commit an individual to departure.

Proposed types under `Source/Rule56/Behavior/`:

- `BehaviorState`: saved `Version`, encounter identity/completion flag, `Intent`, withdrawal-reason flags, intent start/commit ticks, collection elapsed/absolute deadline, exploration count, optional parent-lord reference, rescue patient, and last owned job ID. No live path or scan cache is serialized.
- `BehaviorContext`: read-only per-evaluation observations, mission permissions, capabilities, personal condition, known contacts/casualties, and candidate summaries. Captured on the main thread.
- `BehaviorDecision`: `Kind` (`Preserve`, `Continue`, `Issue`, `Yield`), proposed action/target, reason, and expiry. `Yield` is legal only when an authorized native owner can continue; it never means “forget withdrawal.”
- `BehaviorPolicy.Evaluate(BehaviorContext, BehaviorState)`: pure ordered policy; no `StartJob`, reservation, or state acquisition in queries.
- `BehaviorController.TryApply(Pawn, BehaviorDecision)`: main-thread owner check, live target validation, reservation/job creation, and state transition. Recheck `loadID` and player authority immediately before interruption.
- `MapComponent_BehaviorCoordinator`: bounded per-map observation cache and rescue claims, plus a small set of temporary escort/cover assignments. It does not become a second lord manager.
- `BehaviorMigration`: detection and a bounded migration checkpoint for Enemy Self Preservation and No One Left Behind. It preserves native carrying and commits existing preservation/departure state to CAI withdrawal. It has no Lexie dependency or scavenging-state importer.

An encounter begins on explicit acquisition of an eligible mission and ends on actual map departure, capture/recruitment, or cancellation of that mission after safe job cleanup. Its saved identity includes map ID, original lord ID when present, and acquisition tick. Losing or changing lords on the same map does not reset a committed withdrawal or collection allowance. Save/load and temporary despawn do not start new encounters. A world pawn returning for a later raid receives a fresh state only after the previous encounter ended and a new mission is acquired. Faction changes immediately disable incompatible theft/attack decisions; any carried patient is placed or transferred safely before stale ownership is released.

Cache known enemy positions only at observation time and expire them; do not dereference hidden targets for live coordinates. Group sharing is limited to nearby participating companions. Loot candidates must be currently observed or remembered then revalidated, not globally revealed. Hazard checks use CAI's observations and local hazard queries, separate from player fog rendering.

New owned jobs: `CombatAI_TakeLoot`, `CombatAI_Explore`, and `CombatAI_EvacuateCompanion`. Reuse vanilla inventory transfer and carry primitives with explicit guards. The evacuation driver owns approach, pickup, route changes, and exit; preserve its passenger through hazard avoidance. Need jobs use vanilla behavior with tracked ownership and mission/time constraints. Never call a broad `ClearQueuedJobs` to remove jobs belonging to the user or another controller.

Replace overlapping behavior switches with coherent policy tuning and per-kind capability/mission rules. Migrate existing settings explicitly; preserve unrelated settings and player AutoControl preferences. There is no CAI-enabled decision branch, fallback to Lexie's controller, or separate enablement requirement for absorbed behaviors.

Tuning changes apply to future choices without cancelling a carried patient, clearing committed withdrawal, or renewing an existing collection budget. Existing jobs remain subject to the same authority and safety checks. Changing a mission or faction still performs safe cleanup as described above; this is an encounter transition within CAI, not a transfer to a competing controller.

## 9. Implementation sequence after approval

1. **Establish baseline and isolate 1.7.** Record existing failures with current regression scripts and a Debug build. Add a `CAI_1_7` compilation symbol and exclude new behavior files from the 1.6 project; guard both shared entry-point calls and changes inside existing shared tactical methods, retaining the original 1.6 branches. Put new defs/patches under `1.7/`. Redirect the shared duck/retreat hook only in the 1.7 code path.
2. **Add state, authority, and one selector.** Implement the context/decision/state contract. Audit all `StartJob`, `StopAll`, `ClearQueuedJobs`, and duty writers; route `OnScanFinished`, `JobGiver_DuckOrRetreat`, `CompTickRare` forced movement, mech return, mining interruption, aggro duties, sapper/escort starts, custom duty mutation, and assault recruitment through common guards. Keep scans working for pawns whose current action must be preserved. Block recruitment per pawn, not for an entire mixed lord.
3. **Implement native self-preservation.** Add damage-triggered and staggered health reevaluation; save reasoned withdrawal separately from tactical fallback. Protect withdrawn pawns from duty refresh without falsely reporting them incapacitated. Preserve lord membership until actual native loss/exit handling; verify the lord counts/transition consequences explicitly. Add the panic rescue opportunity to the native mental tree only for eligible nonplayer pawns.
4. **Implement companion evacuation.** Add reservation and approach/exit feasibility, urgent casualty prioritization, optional local covering assignment, and a carrying driver that replans internally. Reuse native world-pawn departure semantics; verify faction relations and patient recovery/death mid-job. Walking extraction only unless another departure type has a verified passenger-capable adapter.
5. **Absorb Lexie's scavenging.** Add native mission selection, inventory/need jobs, finite budgets, bounded exploration, and equipment evaluation. Remove Lexie's entire scavenging module, duty/job definitions, diagnostics, and dedicated regression harness; retain its unrelated features. Remove CAI's import bridge and import-only saved marker. Old Lexie jobs and state are not converted by this revision. Use a prior version to handle an affected save and validate any transition on a disposable copy. Do not maintain a standalone scavenging fallback or runtime ownership handshake.
6. **Improve tactical action selection.** Fix current threat sampling, real flank direction, safer melee approach, target stability, focus distribution, and route/cell scoring. Limit small-group coordination to rescue, cover, and existing assault/escort tasks. Preserve CE reload/hunker, melee animations, player fog-aware pursuit, and mech command limits.
7. **Settings and diagnostics.** Update `Settings.cs`, `CombatAIMod.cs`, and language entries for unified policy tuning. Add reason/owner/intent/target/deadline/failed-route debug fields and per-map decision/path-work counters. Migrate superseded behavior settings without resetting unrelated settings or player controls. Add one-time detection of old overlapping mods and clear migration status.
8. **Migrate, validate, then retire the two mods.** Prepare a migration checkpoint while old job definitions are still available: finish or convert `SelfPreservation` jobs and convert existing panic/departure state to persistent CAI withdrawal. Do not redefine their JobDefs while installed. Prevent new legacy decisions during this bounded migration operation; this is not a supported runtime coexistence mode. Restart with Enemy Self Preservation and No One Left Behind disabled, then validate the unified CAI policy and save/load before uninstalling them. Native `Kidnap` jobs may finish unchanged. Lexie remains installed for unrelated features, with no scavenging code or legacy definitions. Produce Release assemblies only after checks pass.

Initial implementation used **Astra**; remaining implementation and review use **GPT-6.1 Sol**, following the user's later instruction. The user's follow-up explicitly requested complete retirement of Lexie's scavenging code, replacing the earlier plan to retain legacy jobs and import records.

## 10. Risks and decisions for this proposal

- **Migration:** removing ESP while a save still contains its custom job can leave unresolved defs. The migration checkpoint must be made with both old assemblies present; a fresh-game test alone is insufficient. Preserve in-progress NOLB rescues. Lexie scavenging definitions and serialized types are removed, so saves containing them are not covered by this checkpoint; retain the prior version and validate on disposable saves.
- **Sibling scope:** remove only Lexie's scavenging module and its dedicated files. Preserve unrelated features and concurrent edits.
- **Lord transitions:** individual departure must not falsely trigger incapacity/death logic or be immediately overwritten. Test losses, kidnapping/stealing transitions, mixed groups, and map exits against current 1.7 code.
- **Patient carriage:** ordinary job interruption may drop the patient. Emergency motion and rerouting belong within the CAI evacuation driver. Portals/flying departures require explicit support, not a generic exit-cell assumption.
- **Balance:** proposed default injury threshold is less hair-trigger than ESP's installed default. Rescue ranks medical urgency and feasibility before relationship; it does not rank a person's market value. Combat personalities still differ.
- **Performance:** cap candidate/path evaluation and stagger scans; static cover-finder buffers remain on the main thread. A planner that exhausts its budget continues a valid job or yields to a safe authorized fallback, without inventing knowledge.
- **Proposed choices to approve:** native ownership of all three behavior areas; no loot once withdrawing; same-faction extraction; no player map departure; bounded ruin exploration and gear upgrades; RimWorld 1.7 scope. No unanswered question blocks review of the tree.

## 11. Verification

The initial design received two independent reviews of behavior and implementation constraints, with their findings incorporated. This revision assumes CAI is always enabled and removes runtime controller handoffs. All four Mermaid diagrams are kept in this Markdown file. No gameplay test result is claimed yet.

During implementation, run the existing baseline and affected regressions:

```sh
dotnet build Source/Rule56/CombatAI.RimWorld1_7.csproj -c Debug
python3 Scripts/PawnReactionRegression.py
python3 Scripts/PawnSightRegression.py
python3 Scripts/PawnPositionCompatRegression.py
python3 Scripts/WorkshopTargetingRegression.py
python3 Scripts/WorkshopSightRegression.py
python3 Scripts/WorkshopSettingsRegression.py
```

Add a production-policy harness for decisions and transitions, plus in-game driver tests; the existing extracted-method harnesses cannot establish reservation/carry/save behavior. Lexie's dedicated scavenging regression harness is removed with the retired module. Build Lexie Debug under its project instructions and check that no scavenging definitions, source references, or CAI import dependency remain.

| Scenario | Required result |
|---|---|
| Fire or projectile with zero visible enemies; ordinary reaction cooldown active | CAI-owned pawn avoids actual hazard; destination and route improve safety |
| Player order while AutoControl or mech return is pending | Explicit order and queue survive unchanged |
| High pain, severe bleed, low mobility, or pain-immune pawn | Correct capability-aware fallback/withdrawal; no health-only assumption |
| Injured departure followed by enemy sighting or lord duty update | Remains withdrawing; self-defense cannot restart collection |
| Healthy rescuer, urgent casualty, valuable loot | Claims casualty; ignores loot; exits with companion |
| Two rescuers, unsafe patient, blocked pickup, recovery/death mid-approach | One claim; no suicide loop; clean release/replanning |
| Carrier crosses blast area; route blocks; carrier is downed | No accidental drop from generic replanning; explicit native-compatible failure handling |
| Distant ally remains in combat | Withdrawing pawn leaves; feasible nearby rescue is independently assessed |
| Full inventory, no loot, critical hunger, exploration exhausted | Finite departure; safe need handling never creates an endless stay |
| Repeated attacks, save/reload, repeated path failures | Budgets and withdrawal persist; retries bounded; no new exploration allowance |
| Same pawn returns in a later raid; capture/recruitment; temporary despawn | New mission gets a fresh encounter only after completion; faction changes cancel incompatible behavior; transient events do not reset budgets |
| Change policy tuning during carry, withdrawal, or collection | CAI retains authority; safe passenger handling, persistent departure, and no refreshed loot budget |
| Allied/neutral visitor near player storage | No theft; original visit mission and quest constraints preserved |
| Siege/breach/quest/caravan and mixed eligible/ineligible lord | Specialist members retain duty; no whole-group suppression |
| Migration with ESP job and NOLB Kidnap already running | Checkpoint reloads after two-mod removal; patient/inventory/faction preserved |
| Save containing removed Lexie scavenging jobs, duties, or map-component records | Prior version retained; any transition checked on a disposable copy; no direct conversion promised |
| CAI alone and CAI plus updated Lexie | All absorbed behaviors work under CAI; Lexie has no scavenging code, definitions, or import bridge |
| 50, 150, and 300 active NPCs, normal and low TPS | Compare decision/path counts, allocation, TPS, and response latency to baseline; no unbounded per-pawn map scan |

Finally build Release, load the resulting assemblies in RimWorld 1.7, and repeat representative combat/rescue/save cases. Verify 1.6's shipped assemblies/tree/assets remain unchanged. If genuine 1.6 reference assemblies are available, compile that project with temporary `OutputPath` and `BaseIntermediateOutputPath` overrides: its default Debug output also writes into shipped `1.6/Assemblies`. Otherwise report 1.6 compilation unverified and inspect the version guards. Do not claim a 1.6 port of the new system.

## 12. Out of scope

New raid incidents, world-map AI, permanent faction diplomacy changes, new combat abilities, redesign of animal/mech AI, medical simulation, execution of downed enemies, global perfect tactical pathfinding, and removing Lexie's unrelated features. Installed mods are retired only after the implemented replacement and migration pass validation.
