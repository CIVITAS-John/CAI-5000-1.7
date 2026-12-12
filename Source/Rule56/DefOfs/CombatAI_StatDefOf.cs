using RimWorld;
namespace CombatAI
{
    [DefOf]
    public class CombatAI_StatDefOf
    {
        public static StatDef CombatAI_SightRangeOffset;
        public static StatDef CombatAI_NightSightPenaltyReduction;

        static CombatAI_StatDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(CombatAI_StatDefOf));
        }
    }
}
