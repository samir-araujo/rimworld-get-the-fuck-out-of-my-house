using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [DefOf]
    public static class GTFO_DefOf
    {
        public static LetterDef GTFO_VisitRequest;
        public static LetterDef GTFO_JoinRequest;
        public static MainButtonDef GTFO_Visitors;

        static GTFO_DefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(GTFO_DefOf));
        }
    }
}
