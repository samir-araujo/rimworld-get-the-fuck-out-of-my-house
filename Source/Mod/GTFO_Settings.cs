using UnityEngine;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    public class GTFO_Settings : ModSettings
    {
        public bool allowVisitorsEatColonyFood = false;
        public bool allowVisitorsUseColonyBeds = false;

        public bool requireCallAhead = false;
        public float callAheadTimeoutHours = 12f;

        public bool limitMaxVisitors = true;
        public int maxSimultaneousVisitors = 4;

        public bool customStayDuration = true;
        public float minStayHours = 6f;
        public float maxStayHours = 18f;

        public bool requireApprovalToJoin = true;
        public float joinRequestTimeoutHours = 24f;

        public bool enableDebugLogging = false;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref allowVisitorsEatColonyFood, "allowVisitorsEatColonyFood", false);
            Scribe_Values.Look(ref allowVisitorsUseColonyBeds, "allowVisitorsUseColonyBeds", false);
            Scribe_Values.Look(ref requireCallAhead, "requireCallAhead", false);
            Scribe_Values.Look(ref callAheadTimeoutHours, "callAheadTimeoutHours", 12f);
            Scribe_Values.Look(ref limitMaxVisitors, "limitMaxVisitors", true);
            Scribe_Values.Look(ref maxSimultaneousVisitors, "maxSimultaneousVisitors", 4);
            Scribe_Values.Look(ref customStayDuration, "customStayDuration", true);
            Scribe_Values.Look(ref minStayHours, "minStayHours", 6f);
            Scribe_Values.Look(ref maxStayHours, "maxStayHours", 18f);
            Scribe_Values.Look(ref requireApprovalToJoin, "requireApprovalToJoin", true);
            Scribe_Values.Look(ref joinRequestTimeoutHours, "joinRequestTimeoutHours", 24f);
            Scribe_Values.Look(ref enableDebugLogging, "enableDebugLogging", false);
            base.ExposeData();
        }

        public void ResetToDefaults()
        {
            allowVisitorsEatColonyFood = false;
            allowVisitorsUseColonyBeds = false;
            requireCallAhead = false;
            callAheadTimeoutHours = 12f;
            limitMaxVisitors = true;
            maxSimultaneousVisitors = 4;
            customStayDuration = true;
            minStayHours = 6f;
            maxStayHours = 18f;
            requireApprovalToJoin = true;
            joinRequestTimeoutHours = 24f;
            enableDebugLogging = false;
        }

        private Vector2 scrollPosition;
        private float lastViewHeight = 760f;

        public void DoSettingsWindowContents(Rect inRect)
        {
            Rect viewRect = new Rect(0f, 0f, inRect.width - 20f, Mathf.Max(inRect.height, lastViewHeight));
            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            // Colony resources section
            Text.Font = GameFont.Medium;
            listing.Label("GTFO_Settings_SectionResources".Translate());
            Text.Font = GameFont.Small;
            listing.GapLine();

            listing.CheckboxLabeled(
                "GTFO_Settings_AllowColonyFood".Translate(),
                ref allowVisitorsEatColonyFood,
                "GTFO_Settings_AllowColonyFood_Desc".Translate());

            listing.CheckboxLabeled(
                "GTFO_Settings_AllowColonyBeds".Translate(),
                ref allowVisitorsUseColonyBeds,
                "GTFO_Settings_AllowColonyBeds_Desc".Translate());

            listing.Gap(10f);

            // Visit approval & limits section
            Text.Font = GameFont.Medium;
            listing.Label("GTFO_Settings_SectionArrivals".Translate());
            Text.Font = GameFont.Small;
            listing.GapLine();

            listing.CheckboxLabeled(
                "GTFO_Settings_RequireCallAhead".Translate(),
                ref requireCallAhead,
                "GTFO_Settings_RequireCallAhead_Desc".Translate());

            if (requireCallAhead)
            {
                callAheadTimeoutHours = Mathf.Round(listing.SliderLabeled(
                    "GTFO_Settings_CallAheadTimeout".Translate(callAheadTimeoutHours.ToString("0")),
                    callAheadTimeoutHours, 2f, 48f, 0.5f,
                    "GTFO_Settings_CallAheadTimeout_Desc".Translate()));
            }

            listing.CheckboxLabeled(
                "GTFO_Settings_LimitMaxVisitors".Translate(),
                ref limitMaxVisitors,
                "GTFO_Settings_LimitMaxVisitors_Desc".Translate());

            if (limitMaxVisitors)
            {
                maxSimultaneousVisitors = Mathf.RoundToInt(listing.SliderLabeled(
                    "GTFO_Settings_MaxVisitors".Translate(maxSimultaneousVisitors),
                    maxSimultaneousVisitors, 0f, 30f, 0.5f,
                    "GTFO_Settings_MaxVisitors_Desc".Translate()));
            }

            listing.Gap(10f);

            // Stay duration section
            Text.Font = GameFont.Medium;
            listing.Label("GTFO_Settings_SectionStayDuration".Translate());
            Text.Font = GameFont.Small;
            listing.GapLine();

            listing.CheckboxLabeled(
                "GTFO_Settings_CustomStayDuration".Translate(),
                ref customStayDuration,
                "GTFO_Settings_CustomStayDuration_Desc".Translate());

            if (customStayDuration)
            {
                minStayHours = Mathf.Round(listing.SliderLabeled(
                    "GTFO_Settings_MinStayHours".Translate(minStayHours.ToString("0")),
                    minStayHours, 1f, 120f, 0.5f,
                    "GTFO_Settings_MinStayHours_Desc".Translate()));

                if (maxStayHours < minStayHours)
                {
                    maxStayHours = minStayHours;
                }

                maxStayHours = Mathf.Round(listing.SliderLabeled(
                    "GTFO_Settings_MaxStayHours".Translate(maxStayHours.ToString("0")),
                    maxStayHours, 1f, 120f, 0.5f,
                    "GTFO_Settings_MaxStayHours_Desc".Translate()));

                if (minStayHours > maxStayHours)
                {
                    minStayHours = maxStayHours;
                }
            }

            listing.Gap(10f);

            // Joining section
            Text.Font = GameFont.Medium;
            listing.Label("GTFO_Settings_SectionJoining".Translate());
            Text.Font = GameFont.Small;
            listing.GapLine();

            listing.CheckboxLabeled(
                "GTFO_Settings_RequireApprovalToJoin".Translate(),
                ref requireApprovalToJoin,
                "GTFO_Settings_RequireApprovalToJoin_Desc".Translate());

            if (requireApprovalToJoin)
            {
                joinRequestTimeoutHours = Mathf.Round(listing.SliderLabeled(
                    "GTFO_Settings_JoinTimeout".Translate(joinRequestTimeoutHours.ToString("0")),
                    joinRequestTimeoutHours, 4f, 72f, 0.5f,
                    "GTFO_Settings_JoinTimeout_Desc".Translate()));
            }

            listing.Gap(10f);

            // Diagnostics section
            Text.Font = GameFont.Medium;
            listing.Label("GTFO_Settings_SectionDebug".Translate());
            Text.Font = GameFont.Small;
            listing.GapLine();

            listing.CheckboxLabeled(
                "GTFO_Settings_EnableDebugLogging".Translate(),
                ref enableDebugLogging,
                "GTFO_Settings_EnableDebugLogging_Desc".Translate());

            listing.Gap(14f);

            Rect resetRect = listing.GetRect(30f);
            if (Widgets.ButtonText(new Rect(resetRect.x, resetRect.y, 180f, 30f), "GTFO_Settings_ResetDefaults".Translate()))
            {
                ResetToDefaults();
            }

            lastViewHeight = listing.CurHeight + 20f;
            listing.End();
            Widgets.EndScrollView();
        }
    }
}
