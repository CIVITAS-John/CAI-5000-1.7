using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
namespace CombatAI.Behavior
{
    public static class BehaviorMigration
    {
        private static bool warned, checkpoint;
        public static void CheckOverlappingMods()
        {
            if (warned) return;
            warned = true;
            if (AccessTools.TypeByName("MUR_ESP.Pawn_PostApplyDamage") != null || AccessTools.TypeByName("CM_No_Pawn_Left_Behind.JobGiver_Rescue") != null)
                Log.Warning("[CAI] Old preservation/rescue mods detected. Use the CAI migration checkpoint debug action with their definitions loaded, save, then restart with Enemy Self Preservation and No One Left Behind disabled. The checkpoint is not a supported coexistence mode.");
        }
        public static void ResumeCheckpoint()
        {
            if (!checkpoint)
            {
                var harmony = new Harmony("CAI.behavior.migration.checkpoint");
                MethodInfo esp = AccessTools.Method(AccessTools.TypeByName("MUR_ESP.Pawn_PostApplyDamage"), "Postfix");
                if (esp != null) harmony.Unpatch(AccessTools.Method(typeof(Pawn), "PostApplyDamage"), esp);
                MethodInfo nolb = AccessTools.Method(AccessTools.TypeByName("CM_No_Pawn_Left_Behind.JobGiver_Rescue"), "TryGiveJob");
                if (nolb != null) harmony.Patch(nolb, prefix: new HarmonyMethod(typeof(BehaviorMigration), nameof(SuppressLegacyRescue)));
                checkpoint = true;
            }
        }
        [DebugAction("CAI", "Prepare preservation migration checkpoint", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void PrepareCheckpoint()
        {
            ResumeCheckpoint();
            foreach (Map map in Find.Maps) map.GetComponent<MapComponent_BehaviorCoordinator>().MigrationCheckpoint = true;
            int converted = 0;
            foreach (Map map in Find.Maps)
            foreach (Pawn p in new List<Pawn>(map.mapPawns.AllPawnsSpawned))
            {
                if (!p.Spawned || p.Map != map || !BehaviorAuthority.Eligible(p) || p.Faction == Faction.OfPlayer) continue;
                if (p.CurJobDef?.defName != "SelfPreservation" && p.MentalStateDef != MentalStateDefOf.PanicFlee && !BehaviorAuthority.Departure(p)) continue;
                var comp = p.AI(); if (comp == null) continue;
                BehaviorState s = comp.behavior ??= new BehaviorState { EncounterMap = map.uniqueID, Acquired = Find.TickManager.TicksGame, FactionId = p.Faction.loadID };
                s.Commit(WithdrawalReason.Migration, Find.TickManager.TicksGame);
                if (p.CurJobDef?.defName == "SelfPreservation" && p.carryTracker.CarriedThing == null) p.jobs.EndCurrentJob(JobCondition.InterruptForced);
                converted++;
            }
            Log.Message($"[CAI] Checkpoint prepared: {converted} departure records retained. Save now, restart without ESP/NOLB, then inspect carry and saved withdrawal. No native Kidnap job or mental state was replaced.");
        }
        private static bool SuppressLegacyRescue(ref Job __result) { __result = null; return false; }
    }
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExitMap))]
    internal static class BehaviorEncounterExit
    {
        private static void Prefix(Pawn __instance)
        { BehaviorState s = BehaviorAuthority.State(__instance); if (s != null) s.Completed = true; }
    }
}
