# A raid you can see coming

**Concept for review** · [Second pass: decision diagrams](Raid-Logic.md) · [Decision log, Q1–Q36](Design-Decisions.md)

The colony is ready. Everyone is in position. **What can the raiders do that makes the player reconsider?**

That's the test for a stronger raid at the same raid points. Surprise should still work sometimes. On other days, the player should have time to watch a plan develop, make a choice and see the raiders respond. A raid that leaves early with a modest prize can tell a better story than one that fights to the last pawn.

## One colony, three possible raids

Imagine a walled colony with an open entrance, a workshop outside and a valuable shipment waiting to be hauled indoors. The player has gathered everyone at the entrance. These are examples of how decisions could play out, not scripted sequences.

**The player stays inside.** A group starts taking the shipment while the rest keep the colony occupied. The player can concede the goods or come outside. Nobody comes. The first group gets enough to justify the trip and heads home. The rest look at what they can still do without the departing group. They might leave too. The workshop can survive simply because this party came for goods.

**The player saves the shipment.** This time the raiders came to cause damage. Moving the goods doesn't solve the problem. A group heads for the workshop while another tries a short way through a wall, even though the entrance is open. The player sends colonists outside. A group that was only trying to draw them out has achieved its purpose; a group committed to destroying the workshop still has a reason to stay. The same player action means different things to different raids.

**The outside is empty.** The raiders have come to press the assault. They can try the wall as an opening choice. It proves too slow, and one member goes down. Another breaks away to help. The remaining group is now too weak for its job, so it rejoins the others. Together they may be strong enough to continue. If they aren't, and there's no smaller win worth taking, they go home. Waiting inside worked this time.

## Who makes which decision?

| Who | Decision | What changes it |
| --- | --- | --- |
| The raid | What would make this trip worthwhile? | RimWorld's mission and permissions, faction, map opportunities and major setbacks. |
| A local group | Which job can we accomplish together? | Progress, the player's response, available help, losses and the condition of its members. |
| A raider | Can I keep doing my part? | Local danger, health, hunger, a fallen companion or a small opportunity nearby. |

There is one plan per raid, without a required commander. Groups form around jobs. A split makes sense when both jobs are worth pursuing and the people left on each can still do useful work. A free group can help, take over, or do something else. Groups merge when a job ends, stalls or becomes too much for those doing it. A lone raider can still act. People who have committed to leaving stay out of the available headcount.

Choose among plausible options with some randomness, then **stick with a choice while it works**. A newly exposed opportunity can justify a decision. A slightly better target every few seconds should not make a group walk back and forth. A failed wall attempt should lead to a different decision, not a sequence of attempts along the entire perimeter. Sustained breaching remains a specialist behavior.

## How the opening feels

- **Immediate edge arrivals:** Start with half gathering for 30–60 in-game minutes, about 21–42 seconds at normal speed. The raid shares one window. If challenged, a group responds early without making every other group rush. The other half start acting immediately.
- **Staged raids:** Use the existing preparation period to organize groups and pursue suitable local opportunities. Preserve a difference between preparing and committing to the main assault. The player can intervene during preparation.
- **Close drops:** Keep the immediate start. An immediate start still allows groups to take different jobs.

RimWorld still chooses the arrival and strategy. A longer opening should give the player a decision. If every raid simply waits out a longer timer and then rushes together, the design has failed.

## What counts as enough?

The raid starts with one of four priorities allowed by its mission. These guide choices rather than locking everyone into the same activity.

| Priority | What the raiders value | When to reconsider |
| --- | --- | --- |
| Plunder | A worthwhile haul relative to the size of the party. | A group has secured enough to take home, or the remaining prize no longer justifies the effort. |
| Destruction | Damage to selected colony assets. | The intended damage is done. A distraction can end when the player responds; deliberate destruction can continue until the chosen building is gone. |
| Assault | Progress against the colony despite distractions. | Progress stalls, a different approach becomes worthwhile, or the remaining force can't sustain the attempt. Finding loot alone doesn't end it. |
| Taking captives | A chance to leave with an eligible captive under the game's existing rules. | The game takes over a valid capture and departure, or the opportunity disappears. The raid can change priorities rather than wait indefinitely. |

**Don't be greedy.** Set a modest idea of success for the party. Count what it actually secured, not what someone spotted or briefly picked up and lost. Once a group has enough, the next valuable stack is not a reason to extend the trip. Other groups reconsider with fewer people. An individual may pocket a small item along the way when theft is allowed, especially with no colonists in sight. Carrying a major haul off the map is a group decision.

**Know when to quit.** Try to eat carried or accessible food locally. A hungry group with no food should shorten its plans, even if a well-supplied group can continue. If regrouping still leaves the raid too weak, a fit party can consider **one** smaller worthwhile goal. No chain of consolation prizes. Serious losses, unmet needs or forced retreat can end the attempt outright.

## What each side knows

Raiders can use the actual base layout, building functions and exact locations of stored valuables when they make a decision. If goods move to a different store, the next decision can use that fact. If a colonist picks them up, the goods don't become a way to track that colonist across the map. Moving people remain a matter of local awareness. Read the game state when needed; avoid running a second simulation of what every raider remembers.

The player reads intent mostly through behavior: a gathering party, a split, somebody taking goods, survivors coming back together. No new raid announcement or explanation panel.

**Presentation proposal for review:** Use the already installed [Interaction Bubbles](https://steamcommunity.com/sharedfiles/filedetails/?id=1516158345) for rare, short calls by visible raiders, such as “That's enough. Let's go.” A call follows an actual decision. It must not expose a hidden speaker. Without the mod, the same raid plays out silently. One detail to review: an unchanged vanilla letter can still say “attacking immediately” during a short gathering window.

## Boundaries

This concept covers ordinary hostile humanlike raids across factions in RimWorld 1.7. It replaces the current random assignments under **Groups**. With Groups off, ordinary game timing and missions apply. Special raids, scripted quests, forced retreats and restrictions on theft or taking captives retain their authority. Existing individual needs and relationships can color what happens; a new personality system is not required.

The concept succeeds if a prepared player sometimes chooses to come out, sometimes willingly gives something up, and sometimes correctly judges that the raiders will run out of options. None of those should be the answer every time.
