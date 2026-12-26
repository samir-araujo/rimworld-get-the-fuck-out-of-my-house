using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace GetTheFuckOutOfMyHouse
{
    public class VisitorControlMapComponent : MapComponent
    {
        public Area visitorZone;
        public VisitorZoneMode zoneMode = VisitorZoneMode.Unrestricted;

        private const int EnforcementIntervalTicks = 120;

        public VisitorControlMapComponent(Map map) : base(map)
        {
        }

        public bool HasActiveZoneRule
        {
            get
            {
                if (zoneMode == VisitorZoneMode.Unrestricted || visitorZone == null)
                {
                    return false;
                }

                if (map?.areaManager?.AllAreas == null || !map.areaManager.AllAreas.Contains(visitorZone))
                {
                    visitorZone = null;
                    zoneMode = VisitorZoneMode.Unrestricted;
                    return false;
                }

                return visitorZone.TrueCount > 0;
            }
        }

        public bool IsCellAllowed(IntVec3 cell)
        {
            if (!HasActiveZoneRule || !cell.InBounds(map))
            {
                return true;
            }

            bool inZone = visitorZone[cell];
            switch (zoneMode)
            {
                case VisitorZoneMode.AllowOnlyInZone:
                    return inZone;
                case VisitorZoneMode.BlockZone:
                    return !inZone;
                default:
                    return true;
            }
        }

        public Area CreateDefaultVisitorArea()
        {
            if (map?.areaManager == null)
            {
                return null;
            }

            if (map.areaManager.TryMakeNewAllowed(out Area_Allowed newArea))
            {
                newArea.SetLabel("GTFO_DefaultVisitorAreaName".Translate());
                visitorZone = newArea;
                if (zoneMode == VisitorZoneMode.Unrestricted)
                {
                    zoneMode = VisitorZoneMode.AllowOnlyInZone;
                }
                return newArea;
            }

            return null;
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (Find.TickManager.TicksGame % EnforcementIntervalTicks != 0)
            {
                return;
            }

            EnforceRulesOnActiveVisitors();
        }

        private void EnforceRulesOnActiveVisitors()
        {
            GTFO_Settings settings = GTFO_Mod.Settings;
            if (settings == null || map == null)
            {
                return;
            }

            List<Pawn> visitors = VisitorUtility.GetVisitorsOnMap(map);
            bool enforceZone = HasActiveZoneRule;

            for (int i = 0; i < visitors.Count; i++)
            {
                Pawn pawn = visitors[i];
                if (pawn == null || !pawn.Spawned || pawn.Downed || pawn.Dead || VisitorUtility.IsLeavingMap(pawn))
                {
                    continue;
                }

                // Kick healthy visitors out of colony beds if colony beds are disallowed
                if (!settings.allowVisitorsUseColonyBeds && pawn.InBed())
                {
                    Building_Bed bed = pawn.CurrentBed();
                    if (bed != null && bed.Faction == Faction.OfPlayer)
                    {
                        RestUtility.WakeUp(pawn, false);
                        pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced, true);
                        continue;
                    }
                }

                // Redirect visitors standing in or heading to a disallowed cell
                if (enforceZone)
                {
                    IntVec3 dest = pawn.pather != null && pawn.pather.Moving
                        ? pawn.pather.Destination.Cell
                        : pawn.Position;

                    if (!IsCellAllowed(pawn.Position) || (dest.IsValid && !IsCellAllowed(dest)))
                    {
                        if (VisitorUtility.TryFindAllowedCellNear(map, pawn.Position, pawn, out IntVec3 safeCell))
                        {
                            if (pawn.CurJobDef != JobDefOf.Goto || !IsCellAllowed(dest))
                            {
                                Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, safeCell);
                                gotoJob.locomotionUrgency = LocomotionUrgency.Walk;
                                pawn.jobs?.StartJob(gotoJob, JobCondition.InterruptForced);
                            }
                        }
                    }
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref visitorZone, "visitorZone");
            Scribe_Values.Look(ref zoneMode, "zoneMode", VisitorZoneMode.Unrestricted);
        }
    }
}
