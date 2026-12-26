using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    [HarmonyPatch(typeof(LordJob_VisitColony), MethodType.Constructor, new[] { typeof(Faction), typeof(IntVec3), typeof(int?) })]
    public static class Patch_LordJobVisitColony_Ctor
    {
        public static void Prefix(ref int? durationTicks)
        {
            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || !settings.customStayDuration)
            {
                return;
            }

            int minTicks = Mathf.Max(2500, Mathf.RoundToInt(settings.minStayHours * 2500f));
            int maxTicks = Mathf.Max(minTicks, Mathf.RoundToInt(settings.maxStayHours * 2500f));
            durationTicks = Rand.RangeInclusive(minTicks, maxTicks);
        }
    }
}
