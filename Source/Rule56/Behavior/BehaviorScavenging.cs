using System;
using RimWorld;
using RimWorld.Utility;
using Verse;
using Verse.AI;
namespace CombatAI.Behavior
{
    public static class BehaviorScavenging
    {
        public static int Count(Pawn p, Thing thing)
        {
            float mass = thing.GetStatValue(StatDefOf.Mass);
            return Math.Min(thing.stackCount, mass <= 0 ? thing.stackCount : Math.Max(0, (int)Math.Floor(MassUtility.FreeSpace(p) / mass)));
        }
        public static bool OwnershipAllows(Pawn p, Thing thing)
        {
            if (p.Faction == Faction.OfPlayer) return false;
            if (p.HostileTo(Faction.OfPlayer)) return true;
            if (thing.Faction == Faction.OfPlayer || thing is MinifiedThing m && m.InnerThing.Faction == Faction.OfPlayer) return false;
            ISlotGroupParent storage = thing.Position.GetSlotGroup(p.Map)?.parent;
            return storage is not Zone_Stockpile && (storage is not Thing owner || owner.Faction != Faction.OfPlayer);
        }
        private static bool CollectionAllowed(Pawn p, BehaviorState s) => s != null && s.CollectionActive && !s.Withdrawing &&
            !s.CollectionExpired(Find.TickManager.TicksGame) && BehaviorAuthority.CollectionMission(p) && BehaviorSafety.Fit(p) &&
            !p.InMentalState && p.carryTracker.CarriedThing == null && BehaviorSafety.Threat(p) == null &&
            !BehaviorSafety.PartyContact(p) && Find.TickManager.TicksGame - s.LastContact >= 300;
        public static bool CanTake(Pawn p, Thing thing, bool path = true) => CollectionAllowed(p, BehaviorAuthority.State(p)) && CandidateAllowed(p, thing, path);
        private static bool CandidateAllowed(Pawn p, Thing thing, bool path)
        {
            return thing != null && thing.Spawned && thing.Map == p.Map && thing.def.category == ThingCategory.Item && thing.def.stealable &&
                thing is not Corpse && thing.MarketValue > 0 && !thing.IsBurning() && OwnershipAllows(p, thing) &&
                Count(p, thing) > 0 && thing.Position.InHorDistOf(p.Position, 40) && BehaviorSafety.Observed(p, thing.Position) &&
                BehaviorSafety.HazardAt(p, thing.Position) <= .1f && p.CanReserve(thing, 10, Math.Min(Count(p, thing), thing.stackCount)) &&
                (!path || BehaviorSafety.SafePath(p, p.Position, thing.Position, 80));
        }
        public static bool WeaponUsable(Pawn p)
        {
            Thing weapon = p.equipment?.Primary;
            var equipped = p.equipment?.PrimaryEq;
            if (weapon == null || equipped?.PrimaryVerb == null || !EquipmentUtility.CanEquip(weapon, p)) return false;
            // Verb.Available also suppresses a sound ranged weapon during adjacent melee contact.
            // Only persistent equipment restrictions justify replacement or unarmed disengagement.
            if (equipped is ICompWithCharges charges && !charges.CanBeUsed(out _)) return false;
            var owner = weapon.TryGetComp<CompApparelVerbOwner>();
            if (owner != null && !owner.CanBeUsed(out _)) return false;
            float fuelPerShot = equipped.PrimaryVerb.verbProps.consumeFuelPerShot;
            var fuel = p.TryGetComp<CompRefuelable>();
            return fuelPerShot <= 0 || fuel == null || fuel.Fuel >= fuelPerShot;
        }
        public static Job Rearm(Pawn p)
        {
            if (p.equipment == null || WeaponUsable(p) || Mod_CE.active || !BehaviorSafety.Fit(p)) return null;
            Thing best = null; float score = 0;
            int cells = GenRadial.NumCellsInRadius(10);
            for (int i = 0; i < cells; i++)
            {
                IntVec3 cell = p.Position + GenRadial.RadialPattern[i];
                if (!cell.InBounds(p.Map) || !BehaviorSafety.Observed(p, cell) || !BehaviorSafety.MissionCell(p, cell)) continue;
                var things = p.Map.thingGrid.ThingsListAt(cell);
                for (int j = 0; j < Math.Min(8, things.Count); j++)
                {
                    Thing t = things[j];
                    if (!t.def.IsWeapon || !OwnershipAllows(p, t) || !p.HostileTo(Faction.OfPlayer) && t.Faction != p.Faction ||
                        !p.CanReserve(t) || t.IsBurning()) continue;
                    float gain = WeaponImprovement(p, t) / (1 + cell.DistanceTo(p.Position));
                    if (gain > score) { score = gain; best = t; }
                }
            }
            if (best == null || !BehaviorSafety.SafePath(p, p.Position, best.Position, 20)) return null;
            Job job = JobMaker.MakeJob(JobDefOf.Equip, best); job.ignoreForbidden = p.HostileTo(Faction.OfPlayer);
            return job;
        }
        public static Job Select(Pawn p, BehaviorState s)
        {
            int now = Find.TickManager.TicksGame;
            if (!BehaviorAuthority.CollectionMission(p) || s.CollectionExpired(now) || !BehaviorSafety.Fit(p) || MassUtility.FreeSpace(p) < .1f)
            { s.Commit(WithdrawalReason.Collection, now); return BehaviorController.MakeJob(p, BehaviorAction.Exit); }
            if (BehaviorSafety.Threat(p) != null || BehaviorSafety.PartyContact(p) || now - s.LastContact < 300)
                return BehaviorController.MakeJob(p, BehaviorAction.Combat);
            Pawn patient = BehaviorSafety.FindPatient(p, s);
            if (patient != null) return BehaviorController.MakeJob(p, BehaviorAction.Rescue, patient);
            if (!CollectionAllowed(p, s)) return null;
            Thing best = null, upgrade = null; float value = 0, improvement = 0;
            int cells = GenRadial.NumCellsInRadius(40);
            if (!s.LootSearchOrigin.IsValid || !s.LootSearchOrigin.InHorDistOf(p.Position, 6))
            { s.LootSearchOrigin = p.Position; s.LootSearchCursor = s.LootSearchCells = 0; }
            int start = s.LootSearchCursor;
            var coordinator = p.Map.GetComponent<MapComponent_BehaviorCoordinator>();
            // A rotating spatial sample bounds work independently of map size and item count.
            for (int i = 0; i < 256; i++)
            {
                IntVec3 c = s.LootSearchOrigin + GenRadial.RadialPattern[(start + i) % cells];
                if (!c.InBounds(p.Map) || !BehaviorSafety.Observed(p, c)) continue;
                var things = p.Map.thingGrid.ThingsListAt(c);
                for (int j = 0; j < Math.Min(8, things.Count); j++)
                {
                    Thing t = things[j]; coordinator.CandidateChecks++;
                    if (!CandidateAllowed(p, t, false)) continue;
                    float score = t.MarketValue * Count(p, t) / (1 + c.DistanceTo(p.Position) + (s.Exit.IsValid ? c.DistanceTo(s.Exit) * .15f : 0));
                    if (score > value) { value = score; best = t; }
                    float gain = WeaponImprovement(p, t);
                    if (gain > improvement) { improvement = gain; upgrade = t; }
                }
            }
            s.LootSearchCursor = (start + 256) % cells;
            s.LootSearchCells += 256;
            if (upgrade != null && BehaviorSafety.MissionCell(p, upgrade.Position) && BehaviorSafety.SafePath(p, p.Position, upgrade.Position, 24))
                return JobMaker.MakeJob(JobDefOf.Equip, upgrade);
            if (best != null && CanTake(p, best))
            {
                Job take = JobMaker.MakeJob(BehaviorDefOf.CombatAI_TakeLoot, best);
                take.count = Count(p, best); take.checkEncumbrance = true; take.takeInventoryDelay = 0; take.ignoreForbidden = p.HostileTo(Faction.OfPlayer);
                return take;
            }
            if (s.LootSearchCells < cells) return JobMaker.MakeJob(JobDefOf.Wait, 60, true);
            if (s.Ruin && s.Explorations < s.ExplorationLimit)
            {
                for (int i = 80 + p.thingIDNumber % 16; i < GenRadial.NumCellsInRadius(18); i += 61)
                {
                    IntVec3 c = p.Position + GenRadial.RadialPattern[i];
                    if (!c.InBounds(p.Map) || !BehaviorSafety.Observed(p, c) || !BehaviorSafety.SafePath(p, p.Position, c, 20)) continue;
                    s.Explorations++;
                    s.LootSearchOrigin = IntVec3.Invalid;
                    Job explore = JobMaker.MakeJob(BehaviorDefOf.CombatAI_Explore, c); explore.expiryInterval = 300; explore.checkOverrideOnExpire = true; return explore;
                }
            }
            if (coordinator.PathDeferred) return JobMaker.MakeJob(JobDefOf.Wait, 30, true);
            s.Commit(WithdrawalReason.Collection, now);
            return BehaviorController.MakeJob(p, BehaviorAction.Exit);
        }
        private static float WeaponImprovement(Pawn p, Thing t)
        {
            // CE ammo compatibility is not inferred from market value; without an adapter do not swap CE weapons.
            if (p.equipment == null || Mod_CE.active || !t.def.IsWeapon || !EquipmentUtility.CanEquip(t, p) || t.IsForbidden(p) || !t.Position.InHorDistOf(p.Position, 10) || p.WorkTagIsDisabled(WorkTags.Violent)) return 0;
            if (t.def.IsRangedWeapon && p.story?.traits?.HasTrait(TraitDefOf.Brawler) == true) return 0;
            Thing old = p.equipment?.Primary;
            if (old != null && WeaponUsable(p) && old.def.IsRangedWeapon != t.def.IsRangedWeapon) return 0;
            float Score(Thing w)
            {
                if (w == null) return 0;
                if (!w.def.IsRangedWeapon) return w.GetStatValue(StatDefOf.MeleeWeapon_AverageDPS);
                var verbs = w.TryGetComp<CompEquippable>()?.AllVerbs;
                if (verbs == null || verbs.Count == 0) return 0;
                Verb v = verbs[0];
                float damage = v.verbProps.defaultProjectile?.projectile?.GetDamageAmount(w) ?? 0;
                return damage * Math.Max(1, v.verbProps.burstShotCount) * w.GetStatValue(StatDefOf.AccuracyTouch) /
                    Math.Max(.1f, v.verbProps.warmupTime + w.GetStatValue(StatDefOf.RangedWeapon_Cooldown));
            }
            float before = WeaponUsable(p) ? Score(old) : 0, after = Score(t);
            return after > before * 1.25f + 1 ? after - before : 0;
        }
    }
}
