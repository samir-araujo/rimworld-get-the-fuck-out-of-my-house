using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(IncidentWorker_WandererJoin), "TryExecuteWorker")]
    public static class Patch_WandererJoin_TryExecuteWorker
    {
        public static bool BypassApproval;

        private static readonly MethodInfo CanSpawnJoinerMethod =
            AccessTools.Method(typeof(IncidentWorker_WandererJoin), "CanSpawnJoiner", new[] { typeof(Map) });

        private static readonly MethodInfo GeneratePawnMethod =
            AccessTools.Method(typeof(IncidentWorker_WandererJoin), "GeneratePawn", new[] { typeof(Map) });

        public static bool Prefix(IncidentWorker_WandererJoin __instance, IncidentParms parms, ref bool __result)
        {
            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || !settings.requireApprovalToJoin || BypassApproval)
            {
                return true;
            }

            if (!(parms?.target is Map map))
            {
                return true;
            }

            if (CanSpawnJoinerMethod != null && !(bool)CanSpawnJoinerMethod.Invoke(__instance, new object[] { map }))
            {
                __result = false;
                return false;
            }

            if (GeneratePawnMethod == null)
            {
                return true;
            }

            Pawn candidate = GeneratePawnMethod.Invoke(__instance, new object[] { map }) as Pawn;
            if (candidate == null)
            {
                __result = false;
                return false;
            }

            ChoiceLetter_JoinRequest letter = (ChoiceLetter_JoinRequest)LetterMaker.MakeLetter(GTFO_DefOf.GTFO_JoinRequest);
            letter.Setup(candidate, map);
            int timeoutTicks = Math.Max(2500, (int)(settings.joinRequestTimeoutHours * 2500f));
            letter.StartTimeout(timeoutTicks);
            Find.LetterStack.ReceiveLetter(letter);

            __result = true;
            return false;
        }
    }
}
