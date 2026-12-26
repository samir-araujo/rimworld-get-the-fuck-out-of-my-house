using System.Collections.Generic;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    public class ChoiceLetter_JoinRequest : ChoiceLetter
    {
        public Pawn candidate;
        public Map targetMap;
        private bool resolved;

        public override bool CanDismissWithRightClick => false;

        public override bool CanShowInLetterStack
        {
            get
            {
                if (!base.CanShowInLetterStack)
                {
                    return false;
                }

                return !resolved && candidate != null && !candidate.Destroyed && targetMap != null && Find.Maps.Contains(targetMap);
            }
        }

        public void Setup(Pawn pawn, Map map)
        {
            candidate = pawn;
            targetMap = map;
            resolved = false;

            string pawnName = pawn.Name != null ? pawn.Name.ToStringFull : pawn.LabelCap.ToString();
            Label = "GTFO_JoinRequest_Label".Translate(pawn.LabelShortCap);
            title = "GTFO_JoinRequest_Title".Translate(pawnName);
            Text = "GTFO_JoinRequest_Text".Translate(pawnName);
            lookTargets = new LookTargets(map.Center, map);
        }

        public override void OpenLetter()
        {
            if (ArchivedOnly || resolved || candidate == null || candidate.Destroyed)
            {
                base.OpenLetter();
                return;
            }

            Find.WindowStack.Add(new Dialog_JoinRequest(this));
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                yield return Option_Close;
            }
        }

        public void AcceptCandidate()
        {
            if (resolved)
            {
                return;
            }

            resolved = true;
            Find.LetterStack.RemoveLetter(this);

            if (candidate == null || candidate.Destroyed || targetMap == null || !Find.Maps.Contains(targetMap))
            {
                return;
            }

            if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entryCell, targetMap, CellFinder.EdgeRoadChance_Neutral))
            {
                entryCell = CellFinder.RandomEdgeCell(targetMap);
            }

            if (candidate.Faction != Faction.OfPlayer)
            {
                candidate.SetFaction(Faction.OfPlayer);
            }

            GenSpawn.Spawn(candidate, entryCell, targetMap);

            Find.LetterStack.ReceiveLetter(
                "GTFO_JoinRequest_AcceptedLetterLabel".Translate(candidate.LabelShortCap),
                "GTFO_JoinRequest_AcceptedLetterText".Translate(candidate.Name.ToStringFull),
                LetterDefOf.PositiveEvent,
                candidate);
        }

        public void DeclineCandidate()
        {
            if (resolved)
            {
                return;
            }

            resolved = true;
            Find.LetterStack.RemoveLetter(this);

            string name = candidate != null ? candidate.LabelShortCap : "";
            CleanupCandidate();

            if (!string.IsNullOrEmpty(name))
            {
                Messages.Message(
                    "GTFO_JoinRequest_DeclinedMsg".Translate(name),
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }

        public override void Removed()
        {
            base.Removed();
            if (!resolved)
            {
                resolved = true;
                CleanupCandidate();
            }
        }

        private void CleanupCandidate()
        {
            if (candidate != null && !candidate.Spawned && !candidate.Destroyed)
            {
                candidate.Destroy(DestroyMode.Vanish);
            }
            candidate = null;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref candidate, "candidate");
            Scribe_References.Look(ref targetMap, "targetMap");
            Scribe_Values.Look(ref resolved, "resolved", false);
        }
    }
}
