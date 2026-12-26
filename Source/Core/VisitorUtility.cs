using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace GetTheFuckOutOfMyHouse
{
    public static class VisitorUtility
    {
        private static readonly AccessTools.FieldRef<LordJob_VisitColony, int?> VisitDurationRef =
            AccessTools.FieldRefAccess<LordJob_VisitColony, int?>("durationTicks");

        private static readonly AccessTools.FieldRef<LordJob_VisitColony, IntVec3> VisitChillSpotRef =
            AccessTools.FieldRefAccess<LordJob_VisitColony, IntVec3>("chillSpot");

        public static VisitorControlMapComponent GetMapComp(Map map)
        {
            return map?.GetComponent<VisitorControlMapComponent>();
        }

        public static bool IsManagedVisitor(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Dead)
            {
                return false;
            }

            if (pawn.Faction == null || pawn.Faction == Faction.OfPlayer)
            {
                return false;
            }

            if (pawn.HostileTo(Faction.OfPlayer) || pawn.IsPrisoner || pawn.IsSlave)
            {
                return false;
            }

            Lord lord = pawn.GetLord();
            return lord != null && lord.LordJob is LordJob_VisitColony;
        }

        public static bool IsLeavingMap(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            Lord lord = pawn.GetLord();
            if (lord != null)
            {
                if (lord.LordJob is LordJob_ExitMapBest || lord.LordJob is LordJob_ExitMapNear)
                {
                    return true;
                }

                if (lord.CurLordToil is LordToil_ExitMap)
                {
                    return true;
                }
            }

            if (pawn.CurJob != null && pawn.CurJob.exitMapOnArrival)
            {
                return true;
            }

            return false;
        }

        public static List<Pawn> GetVisitorsOnMap(Map map)
        {
            List<Pawn> result = new List<Pawn>();
            if (map?.mapPawns == null)
            {
                return result;
            }

            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (IsManagedVisitor(p))
                {
                    result.Add(p);
                }
            }

            return result;
        }

        public static int CountVisitorsOnMap(Map map)
        {
            int count = 0;
            if (map?.mapPawns == null)
            {
                return 0;
            }

            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                if (IsManagedVisitor(allPawns[i]))
                {
                    count++;
                }
            }

            return count;
        }

        public static bool IsCellAllowedForVisitor(IntVec3 cell, Map map)
        {
            VisitorControlMapComponent comp = GetMapComp(map);
            return comp == null || comp.IsCellAllowed(cell);
        }

        public static bool TryFindAllowedCellNear(Map map, IntVec3 origin, Pawn pawn, out IntVec3 result)
        {
            result = origin;
            VisitorControlMapComponent comp = GetMapComp(map);
            if (comp == null || !comp.HasActiveZoneRule)
            {
                return true;
            }

            bool Validator(IntVec3 c)
            {
                if (!c.InBounds(map) || !c.Standable(map) || !comp.IsCellAllowed(c))
                {
                    return false;
                }

                if (pawn != null && pawn.Spawned && !pawn.CanReach(c, PathEndMode.OnCell, Danger.Some))
                {
                    return false;
                }

                return true;
            }

            if (CellFinder.TryFindRandomCellNear(origin, map, 40, Validator, out result))
            {
                return true;
            }

            if (comp.zoneMode == VisitorZoneMode.AllowOnlyInZone && comp.visitorZone != null)
            {
                IntVec3 bestCell = IntVec3.Invalid;
                int bestDistSq = int.MaxValue;
                foreach (IntVec3 c in comp.visitorZone.ActiveCells)
                {
                    if (!Validator(c))
                    {
                        continue;
                    }

                    int distSq = (c - origin).LengthHorizontalSquared;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestCell = c;
                    }
                }

                if (bestCell.IsValid)
                {
                    result = bestCell;
                    return true;
                }
            }

            return false;
        }

        public static bool IsColonyFood(Thing food)
        {
            if (food == null)
            {
                return false;
            }

            // Food carried in a pawn's inventory is their own food
            if (food.holdingOwner?.Owner is Pawn_InventoryTracker)
            {
                return false;
            }

            if (food is Building_NutrientPasteDispenser && food.Faction == Faction.OfPlayer)
            {
                return true;
            }

            if (!food.Spawned || food.Map == null)
            {
                return false;
            }

            if (food.Faction == Faction.OfPlayer)
            {
                return true;
            }

            if (food.IsInAnyStorage())
            {
                return true;
            }

            if (food.Map.areaManager?.Home != null && food.Map.areaManager.Home[food.Position])
            {
                return true;
            }

            Room room = food.Position.GetRoom(food.Map);
            if (room != null && !room.PsychologicallyOutdoors)
            {
                return true;
            }

            return false;
        }

        public static void RelocateChillSpotIfNeeded(LordJob_VisitColony job, Map map)
        {
            if (job == null || map == null)
            {
                return;
            }

            VisitorControlMapComponent comp = GetMapComp(map);
            if (comp == null || !comp.HasActiveZoneRule)
            {
                return;
            }

            IntVec3 currentSpot = VisitChillSpotRef(job);
            if (!comp.IsCellAllowed(currentSpot))
            {
                if (TryFindAllowedCellNear(map, currentSpot, null, out IntVec3 safeSpot))
                {
                    VisitChillSpotRef(job) = safeSpot;
                }
            }
        }

        public static int GetRemainingStayTicks(Pawn pawn)
        {
            Lord lord = pawn?.GetLord();
            if (lord == null || !(lord.LordJob is LordJob_VisitColony visitJob))
            {
                return -1;
            }

            if (IsLeavingMap(pawn))
            {
                return 0;
            }

            int? duration = VisitDurationRef(visitJob);
            if (!duration.HasValue)
            {
                return -1;
            }

            int remaining = duration.Value - lord.ticksInToil;
            return remaining < 0 ? 0 : remaining;
        }

        public static void SendVisitorAway(Pawn pawn, bool showMessage = true)
        {
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map == null)
            {
                return;
            }

            Map map = pawn.Map;
            Faction faction = pawn.Faction;

            if (pawn.InBed())
            {
                RestUtility.WakeUp(pawn, false);
            }

            Lord oldLord = pawn.GetLord();
            if (oldLord != null)
            {
                oldLord.Notify_PawnLost(pawn, PawnLostCondition.ForcedByPlayerAction);
                if (oldLord.ownedPawns.Count == 0)
                {
                    map.lordManager.RemoveLord(oldLord);
                }
            }

            LordJob_ExitMapBest exitJob = new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: false, canDefendSelf: true);
            LordMaker.MakeNewLord(faction, exitJob, map, new List<Pawn> { pawn });

            pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced, true);

            if (showMessage)
            {
                Messages.Message(
                    "GTFO_Message_VisitorSentAway".Translate(pawn.LabelShortCap),
                    pawn,
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }

        public static void SendGroupAway(Lord lord, bool showMessage = true)
        {
            if (lord == null || lord.Map == null)
            {
                return;
            }

            Map map = lord.Map;
            Faction faction = lord.faction;
            List<Pawn> pawns = new List<Pawn>(lord.ownedPawns);
            List<Pawn> validPawns = new List<Pawn>();

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p == null || !p.Spawned || p.Dead)
                {
                    continue;
                }

                if (p.InBed())
                {
                    RestUtility.WakeUp(p, false);
                }

                lord.Notify_PawnLost(p, PawnLostCondition.ForcedByPlayerAction);
                validPawns.Add(p);
            }

            map.lordManager.RemoveLord(lord);

            if (validPawns.Count == 0)
            {
                return;
            }

            LordJob_ExitMapBest exitJob = new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: false, canDefendSelf: true);
            LordMaker.MakeNewLord(faction, exitJob, map, validPawns);

            for (int i = 0; i < validPawns.Count; i++)
            {
                validPawns[i].jobs?.EndCurrentJob(JobCondition.InterruptForced, true);
            }

            if (showMessage)
            {
                string factionName = faction != null ? faction.Name : "GTFO_UnknownFaction".Translate().ToString();
                Messages.Message(
                    "GTFO_Message_GroupSentAway".Translate(validPawns.Count, factionName),
                    validPawns[0],
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }

        public static int SendAllVisitorsAway(Map map)
        {
            if (map == null)
            {
                return 0;
            }

            List<Pawn> visitors = GetVisitorsOnMap(map);
            if (visitors.Count == 0)
            {
                return 0;
            }

            HashSet<Lord> lords = new HashSet<Lord>();
            for (int i = 0; i < visitors.Count; i++)
            {
                Lord lord = visitors[i].GetLord();
                if (lord != null)
                {
                    lords.Add(lord);
                }
            }

            int total = visitors.Count;
            foreach (Lord lord in lords)
            {
                SendGroupAway(lord, showMessage: false);
            }

            Messages.Message(
                "GTFO_Message_AllVisitorsSentAway".Translate(total),
                MessageTypeDefOf.NeutralEvent,
                false);

            return total;
        }
    }
}
