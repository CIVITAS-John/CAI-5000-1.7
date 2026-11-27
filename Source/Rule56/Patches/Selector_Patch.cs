using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
namespace CombatAI.Patches
{
    public static class Selector_Patch
    {
        public static void Patch()
        {
            try
            {
                var harmony = Finder.Harmony;
                var prefix = new HarmonyMethod(typeof(Selector_Patch).GetMethod(nameof(SelectPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                var postfix = new HarmonyMethod(typeof(Selector_Patch).GetMethod(nameof(SelectablesPostfix), BindingFlags.NonPublic | BindingFlags.Static));
                var type = typeof(Selector);
                var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                foreach (var m in methods)
                {
                    if (m.Name == "Select" || m.Name == "SelectInternal")
                    {
                        Log.Message($"ISMA: Patching Selector.{m.Name} - {m}");
                        harmony.Patch(m, prefix: prefix);
                    }
                    else if (m.Name == "SelectableObjectsUnderMouse" || m.Name == "SelectableObjectsAt")
                    {
                        harmony.Patch(m, postfix: postfix);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("ISMA: Selector_Patch.Patch failed: " + e);
            }
        }

        private static bool SelectPrefix(object __0)
        {
            try
            {
                return !Finder.Settings.FogOfWar_Enabled || !IsHiddenByFog(__0);
            }
            catch (Exception e)
            {
                Log.Warning("ISMA: Selector_Patch.SelectPrefix exception: " + e);
            }
            return true;
        }

        private static void SelectablesPostfix(ref IEnumerable<object> __result)
        {
            if (Finder.Settings.FogOfWar_Enabled)
            {
                // Hidden pawns must not take the click when they overlap a visible animal.
                __result = __result.Where(candidate => !IsHiddenByFog(candidate));
            }
        }

        private static bool IsHiddenByFog(object candidate)
        {
            return candidate is Pawn { Spawned: true, Destroyed: false, IsColonyAnimal: false } pawn
                && pawn.Map?.GetComp_Fast<MapComponent_FogGrid>()?.IsFogged(pawn.Position) == true;
        }
    }
}
