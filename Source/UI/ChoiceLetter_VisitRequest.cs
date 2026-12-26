using System.Collections.Generic;
using RimWorld;
using Verse;

namespace GetTheFuckOutOfMyHouse
{
    public class ChoiceLetter_VisitRequest : ChoiceLetter
    {
        public Map targetMap;
        public Faction faction;
        public float points;
        public IntVec3 spawnCenter = IntVec3.Invalid;

        public override bool CanDismissWithRightClick => false;

        public override bool CanShowInLetterStack
        {
            get
            {
                if (!base.CanShowInLetterStack)
                {
                    return false;
                }

                return targetMap != null && Find.Maps.Contains(targetMap) && faction != null && !faction.HostileTo(Faction.OfPlayer);
            }
        }

        public void Setup(IncidentParms parms, Map map)
        {
            targetMap = map;
            faction = parms.faction;
            points = parms.points;
            spawnCenter = parms.spawnCenter;

            string factionName = faction != null ? faction.Name : "GTFO_UnknownFaction".Translate().ToString();
            Label = "GTFO_VisitRequest_Label".Translate(factionName);
            title = "GTFO_VisitRequest_Title".Translate(factionName);
            Text = "GTFO_VisitRequest_Text".Translate(factionName);
            lookTargets = new LookTargets(map.Center, map);
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                DiaOption accept = new DiaOption("GTFO_VisitRequest_Accept".Translate())
                {
                    action = AcceptVisit,
                    resolveTree = true
                };

                GTFO_Settings settings = GTFO_Mod.Settings;
                if (settings != null && settings.limitMaxVisitors && targetMap != null)
                {
                    int current = VisitorUtility.CountVisitorsOnMap(targetMap);
                    if (current >= settings.maxSimultaneousVisitors)
                    {
                        accept.Disable("GTFO_VisitRequest_MaxReached".Translate(current, settings.maxSimultaneousVisitors));
                    }
                }

                yield return accept;

                DiaOption decline = new DiaOption("GTFO_VisitRequest_Decline".Translate())
                {
                    action = DeclineVisit,
                    resolveTree = true
                };
                yield return decline;

                yield return Option_Postpone;
            }
        }

        private void AcceptVisit()
        {
            Find.LetterStack.RemoveLetter(this);

            if (targetMap == null || !Find.Maps.Contains(targetMap) || faction == null || faction.HostileTo(Faction.OfPlayer))
            {
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, targetMap);
            parms.faction = faction;
            if (points > 0f)
            {
                parms.points = points;
            }
            if (spawnCenter.IsValid)
            {
                parms.spawnCenter = spawnCenter;
            }

            try
            {
                Patch_VisitorGroup_TryExecuteWorker.BypassCallAhead = true;
                IncidentDefOf.VisitorGroup.Worker.TryExecute(parms);
            }
            finally
            {
                Patch_VisitorGroup_TryExecuteWorker.BypassCallAhead = false;
            }
        }

        private void DeclineVisit()
        {
            Find.LetterStack.RemoveLetter(this);
            string factionName = faction != null ? faction.Name : "GTFO_UnknownFaction".Translate().ToString();
            Messages.Message(
                "GTFO_VisitRequest_DeclinedMsg".Translate(factionName),
                MessageTypeDefOf.NeutralEvent,
                false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref targetMap, "targetMap");
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref points, "points", 0f);
            Scribe_Values.Look(ref spawnCenter, "spawnCenter", IntVec3.Invalid);
        }
    }
}
