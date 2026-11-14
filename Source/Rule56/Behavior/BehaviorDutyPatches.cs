using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace CombatAI.Behavior
{
    /// <summary>Preserves individual departure ownership through native lord duty refreshes.</summary>
    [HarmonyPatch]
    internal static class BehaviorDutyPatches
    {
        [ThreadStatic] private static DutyRefresh activeRefresh;

        private sealed class SavedDuty
        {
            internal PawnDuty Duty;
            internal BehaviorState State;
            internal int JobId;
        }

        private sealed class DutyRefresh
        {
            internal Lord Lord;
            internal DutyRefresh Previous;
            internal readonly Dictionary<Pawn, SavedDuty> Pawns = new Dictionary<Pawn, SavedDuty>();
        }

        private static IEnumerable<MethodBase> TargetMethods()
        {
            // The base method is abstract. Patch each native implementation once, including
            // implementations inherited by specialized toils, without touching mod toils.
            foreach (Type type in typeof(LordToil).Assembly.GetTypes())
            {
                if (!typeof(LordToil).IsAssignableFrom(type)) continue;
                MethodInfo method = type.GetMethod(nameof(LordToil.UpdateAllDuties),
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, Type.EmptyTypes, null);
                if (method != null && !method.IsAbstract) yield return method;
            }
            // Steal/kidnap cover also changes individual duties on its periodic tick,
            // bypassing UpdateAllDuties and forcibly ending the current job.
            yield return AccessTools.DeclaredMethod(typeof(LordToil_DoOpportunisticTaskOrCover),
                nameof(LordToil.LordToilTick));
        }

        private static bool OwnsDeparture(Pawn pawn, Lord lord, BehaviorState state)
        {
            return state != null && !state.Completed && pawn.GetLord() == lord &&
                BehaviorAuthority.Eligible(pawn) && pawn.Faction != Faction.OfPlayer &&
                state.FactionId == pawn.Faction.loadID && state.EncounterMap == pawn.Map.uniqueID &&
                BehaviorAuthority.KnownMission(pawn) &&
                (state.Withdrawing || BehaviorAuthority.OwnedCarry(pawn)) &&
                !BehaviorAuthority.Protected(pawn, BehaviorAuthority.OwnedCarry(pawn));
        }

        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(LordToil __instance, out DutyRefresh __state)
        {
            __state = null;
            Lord lord = __instance.lord;
            if (lord == null) return;
            foreach (Pawn pawn in lord.ownedPawns)
            {
                BehaviorState state = BehaviorAuthority.State(pawn);
                if (!OwnsDeparture(pawn, lord, state)) continue;
                if (__state == null) __state = new DutyRefresh { Lord = lord, Previous = activeRefresh };
                __state.Pawns.Add(pawn, new SavedDuty
                {
                    Duty = pawn.mindState.duty,
                    State = state,
                    JobId = pawn.CurJob?.loadID ?? -1
                });
            }
            if (__state != null) activeRefresh = __state;
        }

        [HarmonyFinalizer, HarmonyPriority(Priority.Last)]
        private static void Finalizer(DutyRefresh __state)
        {
            if (__state == null) return;
            try
            {
                // A finalizer also releases the scope if a native refresh or another patch
                // throws. It runs after postfixes, including CAI's assault recruitment patch.
                foreach (KeyValuePair<Pawn, SavedDuty> entry in __state.Pawns)
                {
                    Pawn pawn = entry.Key;
                    SavedDuty saved = entry.Value;
                    if (BehaviorAuthority.State(pawn) == saved.State && OwnsDeparture(pawn, __state.Lord, saved.State))
                        pawn.mindState.duty = saved.Duty;
                }
            }
            finally
            {
                activeRefresh = __state.Previous;
            }
        }

        /// <summary>Prevents duty refreshes from ending an evacuation before its duty is restored.</summary>
        [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.EndCurrentJob))]
        private static class PreserveDepartureJob
        {
            [HarmonyPrefix]
            private static bool Prefix(Pawn ___pawn, JobCondition condition)
            {
                if (condition != JobCondition.InterruptForced) return true;
                for (DutyRefresh refresh = activeRefresh; refresh != null; refresh = refresh.Previous)
                {
                    if (refresh.Pawns.TryGetValue(___pawn, out SavedDuty saved) &&
                        (___pawn.CurJob?.loadID ?? -1) == saved.JobId &&
                        BehaviorAuthority.State(___pawn) == saved.State && OwnsDeparture(___pawn, refresh.Lord, saved.State))
                        return false;
                }
                return true;
            }
        }
    }
}
