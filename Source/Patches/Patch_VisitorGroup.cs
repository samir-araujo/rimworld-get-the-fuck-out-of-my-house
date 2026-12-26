using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(IncidentWorker_VisitorGroup), "TryExecuteWorker")]
    public static class Patch_VisitorGroup_TryExecuteWorker
    {
        public static bool BypassCallAhead;

        private static readonly MethodInfo TryResolveParmsMethod =
            AccessTools.Method(typeof(IncidentWorker_NeutralGroup), "TryResolveParms", new[] { typeof(IncidentParms) });

        public static bool Prefix(IncidentWorker_VisitorGroup __instance, IncidentParms parms, ref bool __result)
        {
            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || !(parms?.target is Map map))
            {
                return true;
            }

            // Enforce max simultaneous visitors cap before anything else
            if (settings.limitMaxVisitors)
            {
                int currentVisitors = VisitorUtility.CountVisitorsOnMap(map);
                if (currentVisitors >= settings.maxSimultaneousVisitors)
                {
                    __result = false;
                    return false;
                }
            }

            // Require call ahead: send an approval ChoiceLetter instead of spawning immediately
            if (settings.requireCallAhead && !BypassCallAhead)
            {
                if (parms.faction == null && TryResolveParmsMethod != null)
                {
                    bool resolved = (bool)TryResolveParmsMethod.Invoke(__instance, new object[] { parms });
                    if (!resolved)
                    {
                        __result = false;
                        return false;
                    }
                }

                if (parms.faction == null)
                {
                    return true;
                }

                ChoiceLetter_VisitRequest letter = (ChoiceLetter_VisitRequest)LetterMaker.MakeLetter(GTFO_DefOf.GTFO_VisitRequest);
                letter.Setup(parms, map);
                int timeoutTicks = Math.Max(2500, (int)(settings.callAheadTimeoutHours * 2500f));
                letter.StartTimeout(timeoutTicks);
                Find.LetterStack.ReceiveLetter(letter);

                __result = true;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_NeutralGroup), "SpawnPawns")]
    public static class Patch_VisitorGroup_SpawnPawns
    {
        public static void Postfix(IncidentWorker_NeutralGroup __instance, IncidentParms parms, List<Pawn> __result)
        {
            if (!(__instance is IncidentWorker_VisitorGroup) || __result == null || __result.Count == 0)
            {
                return;
            }

            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || !settings.limitMaxVisitors || !(parms?.target is Map map))
            {
                return;
            }

            // Note: SpawnPawns spawns pawns on the map, but they do not have LordJob_VisitColony yet,
            // so CountVisitorsOnMap only counts already-present visitors.
            int existingVisitors = VisitorUtility.CountVisitorsOnMap(map);
            int allowedToSpawn = settings.maxSimultaneousVisitors - existingVisitors;
            if (allowedToSpawn < 0)
            {
                allowedToSpawn = 0;
            }

            if (__result.Count > allowedToSpawn)
            {
                for (int i = __result.Count - 1; i >= allowedToSpawn; i--)
                {
                    Pawn excess = __result[i];
                    __result.RemoveAt(i);
                    if (excess != null && !excess.Destroyed)
                    {
                        excess.Destroy(DestroyMode.Vanish);
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_VisitorGroup), "CreateLordJob")]
    public static class Patch_VisitorGroup_CreateLordJob
    {
        public static void Postfix(IncidentParms parms, LordJob_VisitColony __result)
        {
            if (__result != null && parms?.target is Map map)
            {
                VisitorUtility.RelocateChillSpotIfNeeded(__result, map);
            }
        }
    }
}
