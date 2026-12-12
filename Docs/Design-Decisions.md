# Enemy behavior redesign — decision log

Status: Rounds 1–7 recorded. [Concept](Raid-Concept.md) and [second pass: decision diagrams](Raid-Logic.md) awaiting review. No staged plans approved.

**Priority clarified in round 2:** “raiders have too little tactics and rely on the 'suddenness' to create any interesting gameplay. we should try to make them stronger/bolder BUT not always sudden.” Judge the redesign first by what the opponents do as a group. Personality is secondary.

## Brief

- Start over. The previous four plans do not establish requirements for this design.
- Record decisions as the interview progresses. Keep open questions separate from agreed decisions.
- Confirm the full design together before writing staged plans.

## Design tree

### Round 1 — What should change for the player?

| ID | Decision | Answer |
| --- | --- | --- |
| Q1 | Why restart? | The old plans started with mechanics, proposed behaviors that felt wrong, and were too incremental. Start with whole encounters and allow a larger rethink. |
| Q2 | What should feel real? | Both individuals with distinct needs and limits **and** groups that coordinate and adapt. Neither alone is enough. |
| Q3 | Initial scope | Hostile humanlike raiders across factions. Other opponents can wait. |
| Q4 | Difficulty tradeoff | Prioritize storytelling even if raids become much easier. |

### Round 2 — People acting together

| ID | Depends on | Answer |
| --- | --- | --- |
| Q5 | Q1, Q2, Q4 | Keep the scene where one raider falls and the others respond differently as a useful example. It does not capture the main problem on its own. |
| Q6 | Q2 | Existing RimWorld characteristics are fine as inputs. Individual variation is not the central design problem. |
| Q7 | Q2 | Small groups make local decisions. Propose how they coordinate. |
| Q8 | Q2, Q4 | Personal motives can outweigh the group. Deprioritize work on disobedience. |
| Q9 | Q1, Q3 | Start with RimWorld’s mission and allow the group to revise it. |
| Q10 | Q2, Q4 | Prefer occasional visible dialogue or gestures. |

### Round 3 — Challenge without relying on surprise

| ID | Depends on | Answer |
| --- | --- | --- |
| Q11 | Q5, Q7 | Too many arrivals turn straight into full rushes. Keep surprise possible, but give other raids an active opening before full commitment. |
| Q12 | Q4, Q7 | At the same raid points, judge strength by the decisions forced on a prepared player. Raiders should take initiative, commit, and change plans when stalled. A gamble can fail badly. |
| Q13 | Q7, Q9 | One shared raid plan with local initiative and no required named leader. |
| Q14 | Q5, Q7, Q9 | Against a closed colony, allow taking an exposed prize and leaving, sustained pressure, seeking another way in, or trying to draw the player out. Vary choices with the situation and some randomness. Sustained pressure must make sense given the raiders’ condition, especially hunger. |
| Q15 | Q10 | Telegraph intent through actions and occasional calls. Leave room for uncertainty. |

### Round 4 — How an encounter unfolds

| ID | Depends on | Answer |
| --- | --- | --- |
| Q16 | Q3, Q11 | Keep the game's arrival and strategy selection for ordinary raids. Use staging time actively and let some immediate raids start a little later. Special raids and quest scripts are outside the first scope. |
| Q17 | Q11, Q12 | Even without an outside prize, a split group can try to break through part of the colony wall. Distinguish this from existing breaching. |
| Q18 | Q13, Q14 | Raiders know the base layout on arrival. Their planning need not be limited by fog of war. |
| Q19 | Q14 | Include disruption or damage to exposed colony buildings. |
| Q20 | Q12, Q14 | Stay committed while progressing. Reconsider on evidence, allow failure, and randomize among plausible choices at decision points. |
| Q21 | Q14 | Resolve hunger locally using available food; shorten plans when that fails. Also allow opportunistic taking, especially when no colonists are in sight. |

### Round 5 — Boundaries of the new choices

| ID | Depends on | Answer |
| --- | --- | --- |
| Q22 | Q16 | Pause more often or longer than the initial suggestion of one in three for 15–30 game minutes. Starting values settled in Q28. |
| Q23 | Q17, Q18 | An ordinary raid can choose a limited wall attempt from the start even with an open entrance. Keep sustained breaching distinct. |
| Q24 | Q18 | Know the layout, building uses **and exact locations of valuable goods**. This does not grant map-wide knowledge of moving colonists. |
| Q25 | Q14, Q19, Q21 | Allow small personal grabs during normal tasks when theft is permitted. Leaving with a major haul is a group decision. |
| Q26 | Q13, Q17, Q20 | Groups split **and merge** as the situation changes. |
| Q27 | Q14, Q19 | The raid's purpose determines how far to take disruption or destruction. |

### Round 6 — Purpose, timing and coordination

| ID | Depends on | Answer |
| --- | --- | --- |
| Q28 | Q22 | Start with 50% of eligible immediate edge raids gathering for 30–60 game minutes. One window per raid. Challenged groups respond early. Close drops stay immediate. |
| Q29 | Q9, Q27 | Four priorities within the native mission: plunder, destruction, assault, and taking captives where permitted. Choose with faction, map and variation in mind. Major setbacks may change the priority. |
| Q30 | Q13, Q26 | Split for a real second job; merge or hand off when done, stalled, depleted or too weak. No fixed sizes. Keep lone raiders functional and respect committed exits. |
| Q31 | Q20, Q24 | Read current game data for buildings and valuables when deciding. Avoid a simulated knowledge layer and unnecessary overhead. Moving colonists and their carried items do not become globally known. |
| Q32 | Q10, Q15, Q16 | No custom announcement needed. Use an existing mod mechanism for calls. Check Workshop with GPT-6.2-sol before choosing it. |
| Q33 | Q3, Q16, Q26 | Replace random assignments under Groups. Off means normal game timing and missions. Respect forced retreat, quests and theft restrictions. |

### Round 7 — End conditions and delivery

| ID | Depends on | Answer |
| --- | --- | --- |
| Q34 | Q30 | If the merged force is still too weak, consider one smaller worthwhile goal while fit. Hunger, serious losses or forced retreat can end the attempt immediately. |
| Q35 | Q25, Q29 | “Don't be too greedy.” Scale a modest success threshold to purpose and raid size. Count goods actually secured. Successful groups can leave separately while the rest reassess. A personal grab does not end an assault. |
| Q36 | Q16, Q23, Q28, Q29, Q33 | Review the conceptual design first. Defer staging and implementation. No stage order selected. |

## Diagram review — proposals, not decisions

The [second design pass](Raid-Logic.md) illustrates how Q1–Q36 could work together. Four proposed rules remain open: end support when its purpose expires (P1), limit preparation to organizing and local actions (P2), select jobs before assigning people (P3), and divide a single modest haul target among collecting groups (P4). No new interview answers are implied.

## Lookup for Q32 — findings, not decisions

GPT-6.2-sol checked the local RimWorld 1.7 mod configuration, installed assemblies and Steam Workshop. [Interaction Bubbles](https://steamcommunity.com/sharedfiles/filedetails/?id=1516158345) and [SpeakUp](https://steamcommunity.com/sharedfiles/filedetails/?id=2502518544) are active. The installed Bubbles 4.3 accepts a single speaker via `Bubbles.Core.Bubbler.Add(PlayLogEntry_InteractionSinglePawn)` (the parameter type is `LogEntry`). SpeakUp's conversation hooks concern pairs of pawns. [Callouts (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3552812111) is a separate option, not installed locally.

Recommendation for review: use Interaction Bubbles optionally for visible speakers, with no new messages if absent. CAI fog needs its own visibility check. This was inspected, not playtested.
