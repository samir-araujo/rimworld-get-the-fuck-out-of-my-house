using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace GetTheFuckOutOfMyHouse
{
    public class MainTabWindow_Visitors : MainTabWindow
    {
        private Vector2 scrollPosition;
        private const float RowHeight = 40f;

        public override Vector2 RequestedTabSize => new Vector2(960f, 520f);

        public override void DoWindowContents(Rect inRect)
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                Widgets.Label(inRect, "GTFO_Tab_NoMap".Translate());
                return;
            }

            VisitorControlMapComponent comp = VisitorUtility.GetMapComp(map);
            GTFO_Settings settings = GTFO_Mod.Settings;
            List<Pawn> visitors = VisitorUtility.GetVisitorsOnMap(map);

            float curY = 0f;

            // Title & quick actions bar
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, curY, 340f, 32f), "GTFO_Tab_Title".Translate());
            Text.Font = GameFont.Small;

            float rightX = inRect.width;

            // Send All Away button
            Rect sendAllRect = new Rect(rightX - 165f, curY, 165f, 30f);
            rightX -= 173f;
            bool hasVisitors = visitors.Count > 0;
            if (!hasVisitors)
            {
                GUI.color = Color.gray;
            }
            else
            {
                GUI.color = new Color(1f, 0.72f, 0.72f);
            }
            if (Widgets.ButtonText(sendAllRect, "GTFO_Tab_SendAllAway".Translate()) && hasVisitors)
            {
                VisitorUtility.SendAllVisitorsAway(map);
            }
            GUI.color = Color.white;

            // Open Mod Settings button
            Rect settingsRect = new Rect(rightX - 135f, curY, 135f, 30f);
            if (Widgets.ButtonText(settingsRect, "GTFO_Tab_ModSettings".Translate()))
            {
                Find.WindowStack.Add(new Dialog_ModSettings(GTFO_Mod.Instance));
            }

            curY += 38f;
            Widgets.DrawLineHorizontal(0f, curY, inRect.width);
            curY += 8f;

            // Zone controls row
            if (comp != null)
            {
                DrawZoneControls(new Rect(0f, curY, inRect.width, 32f), map, comp);
                curY += 38f;
            }

            // Status summary row
            DrawStatusBar(new Rect(0f, curY, inRect.width, 26f), visitors.Count, settings);
            curY += 32f;

            Widgets.DrawLineHorizontal(0f, curY, inRect.width);
            curY += 6f;

            // Table header
            DrawTableHeader(new Rect(0f, curY, inRect.width - 16f, 24f));
            curY += 26f;

            // Visitor rows
            Rect listRect = new Rect(0f, curY, inRect.width, inRect.height - curY);
            if (visitors.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.gray;
                Widgets.Label(listRect, "GTFO_Tab_NoVisitors".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            float viewHeight = visitors.Count * RowHeight;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(listRect.height, viewHeight));

            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            for (int i = 0; i < visitors.Count; i++)
            {
                Rect rowRect = new Rect(0f, i * RowHeight, viewRect.width, RowHeight);
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(rowRect);
                }
                DrawVisitorRow(rowRect, visitors[i]);
            }
            Widgets.EndScrollView();
        }

        private void DrawZoneControls(Rect rect, Map map, VisitorControlMapComponent comp)
        {
            float x = rect.x;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(x, rect.y, 110f, rect.height), "GTFO_Tab_ZoneLabel".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            x += 114f;

            // Zone mode dropdown
            string modeLabel = GetZoneModeLabel(comp.zoneMode);
            if (Widgets.ButtonText(new Rect(x, rect.y, 195f, rect.height), modeLabel))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption(GetZoneModeLabel(VisitorZoneMode.Unrestricted), () => comp.zoneMode = VisitorZoneMode.Unrestricted),
                    new FloatMenuOption(GetZoneModeLabel(VisitorZoneMode.AllowOnlyInZone), () => comp.zoneMode = VisitorZoneMode.AllowOnlyInZone),
                    new FloatMenuOption(GetZoneModeLabel(VisitorZoneMode.BlockZone), () => comp.zoneMode = VisitorZoneMode.BlockZone)
                };
                Find.WindowStack.Add(new FloatMenu(options));
            }
            x += 203f;

            // Area selector dropdown
            string areaLabel = comp.visitorZone != null
                ? comp.visitorZone.Label
                : "GTFO_Tab_SelectArea".Translate().ToString();

            if (Widgets.ButtonText(new Rect(x, rect.y, 195f, rect.height), areaLabel))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption("GTFO_Tab_NoneArea".Translate(), () => comp.visitorZone = null)
                };

                List<Area> allAreas = map.areaManager.AllAreas;
                for (int i = 0; i < allAreas.Count; i++)
                {
                    Area area = allAreas[i];
                    if (area == null || !area.AssignableAsAllowed())
                    {
                        continue;
                    }

                    Area captured = area;
                    options.Add(new FloatMenuOption(captured.Label, () => comp.visitorZone = captured));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }
            x += 203f;

            // Quick create Visitor Area button
            if (Widgets.ButtonText(new Rect(x, rect.y, 185f, rect.height), "GTFO_Tab_CreateVisitorArea".Translate()))
            {
                Area created = comp.CreateDefaultVisitorArea();
                if (created != null)
                {
                    Messages.Message("GTFO_Tab_AreaCreatedMsg".Translate(created.Label), MessageTypeDefOf.NeutralEvent, false);
                }
                else
                {
                    Messages.Message("GTFO_Tab_AreaLimitReached".Translate(), MessageTypeDefOf.RejectInput, false);
                }
            }
        }

        private void DrawStatusBar(Rect rect, int visitorCount, GTFO_Settings settings)
        {
            if (settings == null)
            {
                return;
            }

            string countText = settings.limitMaxVisitors
                ? "GTFO_Tab_CountLimited".Translate(visitorCount, settings.maxSimultaneousVisitors).ToString()
                : "GTFO_Tab_CountUnlimited".Translate(visitorCount).ToString();

            string foodText = settings.allowVisitorsEatColonyFood
                ? "GTFO_Tab_FoodAllowed".Translate().ToString()
                : "GTFO_Tab_FoodBlocked".Translate().ToString();

            string bedText = settings.allowVisitorsUseColonyBeds
                ? "GTFO_Tab_BedsAllowed".Translate().ToString()
                : "GTFO_Tab_BedsBlocked".Translate().ToString();

            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.85f, 0.85f, 0.85f);
            Widgets.Label(rect, $"{countText}   |   {foodText}   |   {bedText}");
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private void DrawTableHeader(Rect rect)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(44f, rect.y, 190f, rect.height), "GTFO_Tab_ColName".Translate());
            Widgets.Label(new Rect(240f, rect.y, 190f, rect.height), "GTFO_Tab_ColFaction".Translate());
            Widgets.Label(new Rect(436f, rect.y, 200f, rect.height), "GTFO_Tab_ColActivity".Translate());
            Widgets.Label(new Rect(642f, rect.y, 100f, rect.height), "GTFO_Tab_ColTimeLeft".Translate());
            Widgets.Label(new Rect(748f, rect.y, 180f, rect.height), "GTFO_Tab_ColActions".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private void DrawVisitorRow(Rect rowRect, Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            // Portrait icon
            Rect iconRect = new Rect(rowRect.x + 4f, rowRect.y + 4f, 32f, 32f);
            Widgets.ThingIcon(iconRect, pawn);

            Text.Anchor = TextAnchor.MiddleLeft;

            // Name (clickable to jump & select)
            Rect nameRect = new Rect(44f, rowRect.y, 190f, rowRect.height);
            if (Widgets.ButtonInvisible(nameRect))
            {
                CameraJumper.TryJumpAndSelect(pawn);
            }
            Widgets.DrawHighlightIfMouseover(nameRect);
            Widgets.Label(nameRect, pawn.LabelCap);

            // Faction
            string factionName = pawn.Faction != null ? pawn.Faction.Name : "GTFO_UnknownFaction".Translate().ToString();
            Widgets.Label(new Rect(240f, rowRect.y, 190f, rowRect.height), factionName);

            // Current activity
            string jobReport = pawn.GetJobReport() ?? "-";
            Widgets.Label(new Rect(436f, rowRect.y, 200f, rowRect.height), jobReport.CapitalizeFirst());

            // Remaining stay time
            int remTicks = VisitorUtility.GetRemainingStayTicks(pawn);
            string timeText = remTicks < 0
                ? "-"
                : remTicks == 0
                    ? "GTFO_Tab_Leaving".Translate().ToString()
                    : remTicks.ToStringTicksToPeriod(allowSeconds: false, shortForm: true);
            Widgets.Label(new Rect(642f, rowRect.y, 100f, rowRect.height), timeText);

            Text.Anchor = TextAnchor.UpperLeft;

            // Send Away (single) button
            Rect sendBtnRect = new Rect(748f, rowRect.y + 5f, 92f, 30f);
            if (Widgets.ButtonText(sendBtnRect, "GTFO_Tab_SendAway".Translate()))
            {
                VisitorUtility.SendVisitorAway(pawn);
            }

            // Send Group button (only if the group has 2+ pawns)
            Lord lord = pawn.GetLord();
            if (lord != null && lord.ownedPawns.Count > 1)
            {
                Rect groupBtnRect = new Rect(846f, rowRect.y + 5f, 88f, 30f);
                if (Widgets.ButtonText(groupBtnRect, "GTFO_Tab_SendGroup".Translate()))
                {
                    VisitorUtility.SendGroupAway(lord);
                }
            }
        }

        private static string GetZoneModeLabel(VisitorZoneMode mode)
        {
            switch (mode)
            {
                case VisitorZoneMode.AllowOnlyInZone:
                    return "GTFO_ZoneMode_AllowOnly".Translate();
                case VisitorZoneMode.BlockZone:
                    return "GTFO_ZoneMode_Block".Translate();
                default:
                    return "GTFO_ZoneMode_Unrestricted".Translate();
            }
        }
    }
}
