using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    public class Dialog_JoinRequest : Window
    {
        private readonly ChoiceLetter_JoinRequest letter;
        private Vector2 healthScrollPos;

        public override Vector2 InitialSize => new Vector2(960f, 640f);

        public Dialog_JoinRequest(ChoiceLetter_JoinRequest letter)
        {
            this.letter = letter;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Pawn pawn = letter?.candidate;
            if (pawn == null || pawn.Destroyed)
            {
                Close();
                return;
            }

            float curY = 0f;

            // Header
            Text.Font = GameFont.Medium;
            string header = "GTFO_JoinRequest_DialogHeader".Translate(pawn.Name != null ? pawn.Name.ToStringFull : pawn.LabelCap.ToString());
            Widgets.Label(new Rect(0f, curY, inRect.width - 30f, 34f), header);
            curY += 36f;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, curY, inRect.width, 24f), "GTFO_JoinRequest_DialogSubtitle".Translate());
            curY += 28f;

            Widgets.DrawLineHorizontal(0f, curY, inRect.width);
            curY += 8f;

            float footerHeight = 44f;
            float contentHeight = inRect.height - curY - footerHeight;

            // Left panel: native RimWorld Character Card (skills, passions, traits, backstories, incapable work)
            Vector2 cardSize = CharacterCardUtility.PawnCardSize(pawn);
            float leftWidth = Mathf.Min(cardSize.x + 12f, inRect.width * 0.65f);
            Rect cardRect = new Rect(0f, curY, leftWidth, contentHeight);
            CharacterCardUtility.DrawCharacterCard(cardRect, pawn, null, default(Rect), showName: true);

            // Right panel: Health, Hediffs, Relations, and Equipment summary
            float rightX = leftWidth + 14f;
            float rightWidth = inRect.width - rightX;
            Rect rightRect = new Rect(rightX, curY, rightWidth, contentHeight);
            DrawSummaryPanel(rightRect, pawn);

            // Footer buttons
            float buttonY = inRect.height - 36f;
            float buttonWidth = 170f;
            float spacing = 12f;

            Rect acceptRect = new Rect(inRect.width - buttonWidth, buttonY, buttonWidth, 34f);
            Rect declineRect = new Rect(acceptRect.x - spacing - buttonWidth, buttonY, buttonWidth, 34f);
            Rect laterRect = new Rect(0f, buttonY, buttonWidth, 34f);

            if (Widgets.ButtonText(laterRect, "GTFO_JoinRequest_DecideLater".Translate()))
            {
                Close();
            }

            GUI.color = new Color(1f, 0.7f, 0.7f);
            if (Widgets.ButtonText(declineRect, "GTFO_JoinRequest_Decline".Translate()))
            {
                letter.DeclineCandidate();
                Close();
            }

            GUI.color = new Color(0.7f, 1f, 0.7f);
            if (Widgets.ButtonText(acceptRect, "GTFO_JoinRequest_Accept".Translate()))
            {
                letter.AcceptCandidate();
                Close();
            }
            GUI.color = Color.white;
        }

        private void DrawSummaryPanel(Rect rect, Pawn pawn)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            StringBuilder sb = new StringBuilder();

            // Basic info
            sb.AppendLine("GTFO_JoinRequest_SummaryBasics".Translate());
            sb.AppendLine($"  • {"GTFO_JoinRequest_Age".Translate(pawn.ageTracker.AgeBiologicalYears)}");
            sb.AppendLine($"  • {"GTFO_JoinRequest_Gender".Translate(pawn.gender.GetLabel())}");
            if (pawn.genes != null && pawn.genes.Xenotype != null)
            {
                sb.AppendLine($"  • {"GTFO_JoinRequest_Xenotype".Translate(pawn.genes.XenotypeLabelCap)}");
            }
            if (pawn.Ideo != null)
            {
                sb.AppendLine($"  • {"GTFO_JoinRequest_Ideo".Translate(pawn.Ideo.name)}");
            }
            sb.AppendLine();

            // Health & Hediffs
            sb.AppendLine("GTFO_JoinRequest_SummaryHealth".Translate());
            List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
            bool anyVisibleHediff = false;
            if (hediffs != null)
            {
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff h = hediffs[i];
                    if (h == null || !h.Visible)
                    {
                        continue;
                    }

                    anyVisibleHediff = true;
                    string part = h.Part != null ? $" ({h.Part.LabelCap})" : "";
                    sb.AppendLine($"  • {h.LabelCap}{part}");
                }
            }

            if (!anyVisibleHediff)
            {
                sb.AppendLine($"  • {"GTFO_JoinRequest_Healthy".Translate()}");
            }
            sb.AppendLine();

            // Apparel & Equipment
            sb.AppendLine("GTFO_JoinRequest_SummaryGear".Translate());
            bool anyGear = false;
            if (pawn.equipment?.Primary != null)
            {
                anyGear = true;
                sb.AppendLine($"  • {pawn.equipment.Primary.LabelCap}");
            }
            if (pawn.apparel?.WornApparel != null)
            {
                for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
                {
                    anyGear = true;
                    sb.AppendLine($"  • {pawn.apparel.WornApparel[i].LabelCap}");
                }
            }
            if (!anyGear)
            {
                sb.AppendLine($"  • {"GTFO_JoinRequest_None".Translate()}");
            }

            string summaryText = sb.ToString();
            float textHeight = Text.CalcHeight(summaryText, inner.width - 18f);
            Rect viewRect = new Rect(0f, 0f, inner.width - 18f, Mathf.Max(inner.height, textHeight + 8f));

            Widgets.BeginScrollView(inner, ref healthScrollPos, viewRect);
            Widgets.Label(viewRect, summaryText);
            Widgets.EndScrollView();
        }
    }
}
