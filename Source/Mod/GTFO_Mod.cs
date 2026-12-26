using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    public class GTFO_Mod : Mod
    {
        public static GTFO_Mod Instance { get; private set; }
        public static GTFO_Settings Settings { get; private set; }

        public GTFO_Mod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<GTFO_Settings>();
        }

        public override string SettingsCategory()
        {
            return "GTFO_ModName".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoSettingsWindowContents(inRect);
        }

        public static void DebugLog(string message)
        {
            if (Settings != null && Settings.enableDebugLogging)
            {
                Log.Message($"[Get the fuck out of my house] {message}");
            }
        }
    }

    [StaticConstructorOnStartup]
    public static class GTFO_Startup
    {
        static GTFO_Startup()
        {
            Harmony harmony = new Harmony("SamirAraujo.GetTheFuckOutOfMyHouse");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            GTFO_Mod.DebugLog("Harmony patches applied.");
        }
    }
}
