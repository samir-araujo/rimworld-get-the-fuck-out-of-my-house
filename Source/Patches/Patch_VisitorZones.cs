using HarmonyLib;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(ForbidUtility), nameof(ForbidUtility.InAllowedArea))]
    public static class Patch_ForbidUtility_InAllowedArea
    {
        public static void Postfix(IntVec3 c, Pawn forPawn, ref bool __result)
        {
            if (!__result || forPawn == null || !forPawn.Spawned || forPawn.Map == null)
            {
                return;
            }

            if (!VisitorUtility.IsManagedVisitor(forPawn) || VisitorUtility.IsLeavingMap(forPawn))
            {
                return;
            }

            if (!VisitorUtility.IsCellAllowedForVisitor(c, forPawn.Map))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(RCellFinder), "CanWanderToCell")]
    public static class Patch_RCellFinder_CanWanderToCell
    {
        public static void Postfix(IntVec3 c, Pawn pawn, ref bool __result)
        {
            if (!__result || pawn == null || !pawn.Spawned || pawn.Map == null)
            {
                return;
            }

            if (!VisitorUtility.IsManagedVisitor(pawn) || VisitorUtility.IsLeavingMap(pawn))
            {
                return;
            }

            if (!VisitorUtility.IsCellAllowedForVisitor(c, pawn.Map))
            {
                __result = false;
            }
        }
    }
}
