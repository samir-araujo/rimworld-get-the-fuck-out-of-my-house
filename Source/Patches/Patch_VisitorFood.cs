using HarmonyLib;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(FoodUtility), "IsFoodSourceOnMapSociallyProper")]
    public static class Patch_FoodUtility_IsFoodSourceOnMapSociallyProper
    {
        public static void Postfix(Thing t, Pawn getter, Pawn eater, ref bool __result)
        {
            if (!__result)
            {
                return;
            }

            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || settings.allowVisitorsEatColonyFood)
            {
                return;
            }

            if (VisitorUtility.IsManagedVisitor(eater) || VisitorUtility.IsManagedVisitor(getter))
            {
                if (VisitorUtility.IsColonyFood(t))
                {
                    __result = false;
                }
            }
        }
    }

    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.BestFoodSourceOnMap))]
    public static class Patch_FoodUtility_BestFoodSourceOnMap
    {
        public static void Prefix(Pawn getter, Pawn eater, ref bool allowSociallyImproper, ref bool allowDispenserFull, ref bool allowDispenserEmpty)
        {
            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || settings.allowVisitorsEatColonyFood)
            {
                return;
            }

            if (VisitorUtility.IsManagedVisitor(eater) || VisitorUtility.IsManagedVisitor(getter))
            {
                allowSociallyImproper = false;
                allowDispenserFull = false;
                allowDispenserEmpty = false;
            }
        }

        public static void Postfix(Pawn getter, Pawn eater, ref Thing __result)
        {
            if (__result == null)
            {
                return;
            }

            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || settings.allowVisitorsEatColonyFood)
            {
                return;
            }

            if (VisitorUtility.IsManagedVisitor(eater) || VisitorUtility.IsManagedVisitor(getter))
            {
                if (VisitorUtility.IsColonyFood(__result))
                {
                    __result = null;
                }
            }
        }
    }
}
