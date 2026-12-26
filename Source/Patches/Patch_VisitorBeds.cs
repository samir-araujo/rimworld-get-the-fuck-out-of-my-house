using HarmonyLib;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.IsValidBedFor))]
    public static class Patch_RestUtility_IsValidBedFor
    {
        public static void Postfix(Thing bedThing, Pawn sleeper, Pawn traveler, ref bool __result)
        {
            if (!__result || bedThing == null || sleeper == null)
            {
                return;
            }

            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || settings.allowVisitorsUseColonyBeds)
            {
                return;
            }

            if (bedThing.Faction != Faction.OfPlayer)
            {
                return;
            }

            // Allow colonists to rescue downed visitors into medical beds
            if (sleeper.Downed && traveler != null && traveler.Faction == Faction.OfPlayer)
            {
                return;
            }

            if (VisitorUtility.IsManagedVisitor(sleeper))
            {
                __result = false;
            }
        }
    }
}
