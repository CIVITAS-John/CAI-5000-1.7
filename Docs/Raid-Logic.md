# How a raid changes its mind

**Design pass 2 · proposal for review** · [Encounter concept](Raid-Concept.md) · [Decisions Q1–Q36](Design-Decisions.md)

The raid chooses **what would be enough**. Each group chooses **how to get there**. A pawn can step away without cancelling either choice. The new rule I'd try first: **give a supporting group a reason to stop when the group it supports changes course.**

The diagrams show proposed control flow. The Q numbers refer to agreed constraints. The rules marked **P1–P4** are suggestions for how to meet them.

## 1 · The same opening, three player decisions

The raiders want a shipment. The colony has an open entrance and a workshop outside. Taking the shipment is the main job. Threatening the workshop gives the player a second reason to come out. Both groups can do useful work even if nobody responds.

```mermaid
flowchart TD
    R([Plunder: take a modest haul]) --> A[Group A goes for the shipment]
    R --> B[Group B threatens the workshop]
    A --> H{What happens first?}
    B --> H
    H -->|Player stays inside| S[A secures enough]
    H -->|Player comes out| C[B sees colonists respond]
    H -->|Player moves the goods| M[A loses its target]
    S --> E[A leaves with the haul]
    E --> F[B stops damaging the workshop and leaves]
    C --> G[B stops damaging the workshop and responds locally]
    G --> K[A keeps collecting if it still can]
    M --> L[B drops the distraction]
    L --> J[Rejoin and judge the new route together]
```

**P1 · Link jobs by purpose** (Q13, Q14, Q27, Q30). B's job ends when it draws a response **or** A no longer needs it. If the raid instead came for **destruction**, damaging that same workshop is the main job. A colonist appearing changes the immediate danger, but the workshop still matters. No scripted player choice is needed: the groups react to visible people, changed targets and each other's results.

## 2 · From arrival to the first commitment

```mermaid
flowchart TD
    I([RimWorld sets mission and arrival]) --> G{Eligible under Groups?}
    G -->|No| N([Keep native orders])
    G -->|Yes| P[Choose a permitted priority and define success]
    P --> T{Opening}
    T -->|Staged| S[Use native preparation time]
    T -->|Half of immediate edge raids| W[Gather for 30–60 game minutes]
    T -->|Other half and close drops| X[Commit available groups]
    S --> O[Organize and take local opportunities]
    W --> O
    O -.->|Challenged| C[Only the affected group responds]
    O -->|Preparation ends| X
```

**P2 · Prepare a real job** (Q16, Q21, Q28, Q33). With Groups on, include only ordinary hostile humanlike raids. Roll once per eligible immediate edge raid and share one deadline. During preparation, form groups, pick destinations and move together within the allowed area. Eat or take a permitted small item nearby. Leave the main push, a major haul or a wall attempt for commitment. A local response neither restarts the clock nor delays everyone else. Recheck the chosen targets when commitment opens.

**RimWorld can take control at any point.** Exclude special raids and scripted quests. Check the current mission phase and permissions before assigning or renewing orders. When a native group switches to flight, theft or capture, release just its planner orders and claims. Leave existing rescues, medical withdrawals and committed departures alone. Recount who's available to the remaining groups. Turning Groups off releases the planner entirely.

## 3 · Which jobs earn a group?

```mermaid
flowchart TD
    P([Priority and available raiders]) --> Q{Viable main job?}
    Q -->|No| R([Review the raid in section 4])
    Q -->|Yes| A[Choose a job and its stop condition]
    A --> B{Useful second job without weakening the first too far?}
    B -->|Yes| E[Split and claim distinct targets]
    E -->|Capacity remains| B
    E -->|Fully assigned| F[Each group begins its job]
    B -->|No| F
```

**P3 · Pick the job before the people** (Q17–Q26, Q29–Q31). Choose a permitted priority using faction, map opportunities and some randomness. Discard forbidden, unreachable, already claimed or failed jobs first. Prefer jobs that advance the priority, can finish soon and leave useful work for the rest. Vary the choice among similarly good options. Check actual capability: a lone pawn can pocket a prize, but a group without a free carrier can't promise a haul. Keep working groups intact when assigning newly free people.

| Priority | What to look for | Evidence to keep going | When to stop |
| --- | --- | --- | --- |
| Plunder | Accessible valuables and a way out, if theft is allowed | Closing on the prize or securing goods | Enough in hand to leave, or the prize no longer warrants the trip |
| Destruction | A specific exposed asset | Damage toward the chosen result | The intended disruption or destruction is achieved |
| Assault | A useful approach, including a limited wall attempt even with an open entrance | Advancing toward the colony or opening the chosen route | The approach fails, the force can't continue or native orders change |
| Taking captives | A locally known opportunity allowed by RimWorld | An eligible opportunity remains actionable | Hand capture and exit to RimWorld when it takes over; reconsider if the opportunity disappears |

Read the current layout, building functions and exact stored goods **at decisions**. If a stack is carried away, remove it from consideration; don't follow the carrier by querying the stack. Use local awareness for moving colonists. Seeing a better stack doesn't interrupt working groups. A permitted personal grab along the way is especially attractive with no colonists in sight; it doesn't turn an assault into plunder.

### While the groups are acting

```mermaid
flowchart TD
    G([Group checks its job]) --> Q{What changed?}
    Q -->|Making progress| C[Keep the commitment]
    Q -->|A pawn needs help or food| H[Handle locally and recount available members]
    Q -->|Target lost, stalled or done| T[Report result and release target]
    H --> V{Job still viable?}
    V -->|Yes| C
    V -->|No| T
    C -->|Next event or progress check| G
    T --> S{Can we resolve this locally?}
    S -->|Yes| L[Help, take over or rejoin another group]
    S -->|No| R([Review the raid in section 4])
```

A target can be lost because a linked job ended. Repeated checks without progress count as a stall; one pause to eat or help a companion doesn't. If food is unavailable, rule out long jobs for that group. A failed wall attempt closes that option for this raid, even after a merge. An opening that succeeds gives other groups a new route to consider at their next decision.

## 4 · Who continues after a setback?

Run this review when a result affects the shared goal or a group can't fix a problem locally. Count someone helping a fallen friend as unavailable for new work. Let a group with enough to take home commit to leaving **before** judging the rest.

```mermaid
flowchart TD
    U([Update results and available people]) --> S{Goal met or must stop?}
    S -->|Yes| E([Leave])
    S -->|No| M{Can we still achieve our goal?}
    M -->|Yes| C[Keep working groups and reassign free people]
    M -->|Only together| J[Merge or hand off]
    M -->|No| W{Still strong enough for a full effort?}
    W -->|Yes| A{Viable new purpose?}
    A -->|Yes| P[Change priority and return to section 3]
    A -->|No| X([Leave])
    W -->|No| B{Fit for a smaller job?}
    B -->|Yes| K[Make one last attempt]
    K -->|Done or failed| Y([Leave])
    B -->|No| Y
```

**P4 · Keep two separate counts** (Q20, Q30, Q34, Q35). Track people still available for work separately from the value secured. Set one modest haul target for the original party and divide it among groups actually collecting. A group meeting its share can leave. Splitting again doesn't increase the target. Count goods still held by departing carriers or already taken off the map once; subtract dropped goods. Never recall a departing group or reopen a finished raid to make up a loss.

Keep the current purpose if another approach serves it. Change purpose only after a major setback invalidates the old one. Remember failed jobs across changes. If everyone together is too weak, the **one** smaller job is the last attempt for the whole raid. It never loops back into planning: finish it or abandon it, then leave. Serious losses, unresolved hunger or forced retreat can skip it.

## What must survive a duty refresh or reload?

- **Raid:** one identity per incident, shared priority, success target, opening deadline, secured haul, failed options and whether the last attempt was spent.
- **Group:** members, target, reason for acting, whose job it supports, stop condition, last evidence of progress and any commitment to leave.
- **Pawn:** keep existing local behavior in charge of immediate danger, needs, rescue and withdrawal. Report availability changes to the group. An optional visible call follows a real change; it never drives a decision.

Today the [Groups patch](../Source/Rule56/Patches/LordToil_AssaultColony_Patch.cs) builds temporary assignments during a duty refresh. In this design a refresh restores a still-valid decision. It never rolls a new opening, picks a new purpose or recruits a departing pawn. One incident may have several native groups; they share intent while retaining separate native orders and retreat decisions.
