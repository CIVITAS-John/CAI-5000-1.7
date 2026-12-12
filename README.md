All credit to Krkr. This is just a shoddy port. 
If need me to delete this due to copyright issues, please let me know anytime.

Continue: https://steamcommunity.com/sharedfiles/filedetails/?id=3673768803

Origin: https://steamcommunity.com/sharedfiles/filedetails/?id=2938891185

---
# CAI-5000 (Combat AI 5000)
Advanced combat AI mod for RimWorld. Includes extremely fast fog of war system.

![Alt text](https://github.com/kbatbouta/CAI-5000/blob/main/About/Preview.png?raw=true?raw=true)

## Gameplay Features
- Tactical pathfinding: Pawns will avoid LOS along the entire path they choose as well as any danger.
- Killbox killer: pawns will avoid killboxes and other funnels. Pawns will dig if they find a path to be too dangerous.
- Light speed reactions: pawns will react to enemies (detect) in less than 0.2 MS.
- Tactical thinking: pawns will retreat, regroup, lure you into simple ambushes and they'll consider their armor and your ability to damage them. They do also consider when selecting an attack target the target's armor and the pawn ability to damage them. Pawns also have a much smarter cover selection system.

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/Yuganxia)
---

## Technical Details And Features
To give a weapon or piece of apparel a unified sight bonus, add this to its `ThingDef`:

```xml
<equippedStatOffsets>
  <CombatAI_SightRangeOffset>6</CombatAI_SightRangeOffset>
</equippedStatOffsets>
```

Bonuses from worn apparel and the primary weapon stack. They add to the pawn's base sight radius before health, rest, and lighting adjust it. For example, +6 raises the default radius from 30 to 36 cells in full light for a healthy, rested pawn. The bonus affects unified sight, enemy scans, and fog reveal without changing the weapon's firing range.

For gear that only helps in low light, use this offset instead:

```xml
<equippedStatOffsets>
  <CombatAI_NightSightPenaltyReduction>0.5</CombatAI_NightSightPenaltyReduction>
</equippedStatOffsets>
```

This removes half the darkness penalty left after other night vision. For a pawn with a 30-cell radius in full light and 15 cells in total darkness, this brings the dark radius to 22.5 cells and leaves the full light radius at 30. Offsets from apparel and the primary weapon add together, up to `1.0`, which removes the remaining darkness penalty entirely.

The [1.7 equipment patch](1.7/Patches/UnifiedSightEquipment.xml) covers the vanilla sniper rifle, Royalty's gunlink and cataphract helmets, correction glasses from Vanilla Apparel Expanded, and siegebreaker helmets from Vanilla Armour Expanded. It also covers selected scoped rifles and low light gear from Ancient Urban Ruins, Vanilla Factions Expanded - Settlers, and Vanilla Weapons Expanded (including Frontier, Laser, and Quickdraw). These mods are optional; the patch skips gear that isn't present.

## Development Quick Start
TODO
