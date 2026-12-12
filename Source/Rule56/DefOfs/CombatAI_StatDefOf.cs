using RimWorld;
namespace CombatAI
{
    [DefOf]
    public class CombatAI_StatDefOf
    {
        public static StatDef CombatAI_SightRangeOffset;

        static CombatAI_StatDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(CombatAI_StatDefOf));
        }
    }
}
