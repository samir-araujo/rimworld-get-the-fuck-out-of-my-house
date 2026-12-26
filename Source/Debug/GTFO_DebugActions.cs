using System.Collections.Generic;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace GetTheFuckOutOfMyHouse
{
    public static class GTFO_DebugActions
    {
        private const string Category = "GTFO - Visitors";

        [DebugAction(Category, "Spawn visitor group (normal)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnVisitorGroup()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, map);
            bool result = IncidentDefOf.VisitorGroup.Worker.TryExecute(parms);
            GTFO_Mod.DebugLog($"Triggered VisitorGroup incident -> result={result}");
        }

        [DebugAction(Category, "Spawn wanderer join (normal)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SpawnWandererJoin()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, map);
            bool result = IncidentDefOf.WandererJoin.Worker.TryExecute(parms);
            GTFO_Mod.DebugLog($"Triggered WandererJoin incident -> result={result}");
        }

        [DebugAction(Category, "Make all visitors hungry (clear carried food)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void MakeVisitorsHungry()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            List<Pawn> visitors = VisitorUtility.GetVisitorsOnMap(map);
            int removedItems = 0;
            for (int i = 0; i < visitors.Count; i++)
            {
                Pawn p = visitors[i];
                if (p.inventory?.innerContainer != null)
                {
                    for (int j = p.inventory.innerContainer.Count - 1; j >= 0; j--)
                    {
                        Thing item = p.inventory.innerContainer[j];
                        if (item != null && item.def.IsNutritionGivingIngestible)
                        {
                            p.inventory.innerContainer.Remove(item);
                            item.Destroy(DestroyMode.Vanish);
                            removedItems++;
                        }
                    }
                }

                if (p.needs?.food != null)
                {
                    p.needs.food.CurLevelPercentage = 0.05f;
                }

                if (GTFO_Mod.Settings != null && GTFO_Mod.Settings.enableDebugLogging)
                {
                    bool found = FoodUtility.TryFindBestFoodSourceFor(p, p, true, out Thing foodSource, out ThingDef foodDef);
                    GTFO_Mod.DebugLog($"{p.LabelCap}: allowColonyFood={GTFO_Mod.Settings.allowVisitorsEatColonyFood}, foundFood={found}, source={foodSource?.LabelCap ?? "NONE"} (at {foodSource?.Position}), def={foodDef?.defName ?? "NONE"}, duty={p.mindState?.duty?.def?.defName}, dutyFocus={p.mindState?.duty?.focus.Cell}");
                }

                p.jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced, true);
            }

            Messages.Message(
                $"[GTFO Debug] Set food to 5% and cleared {removedItems} carried food item(s) for {visitors.Count} visitor(s).",
                MessageTypeDefOf.NeutralEvent,
                false);
        }

        [DebugAction(Category, "Make all visitors tired", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void MakeVisitorsTired()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            List<Pawn> visitors = VisitorUtility.GetVisitorsOnMap(map);
            for (int i = 0; i < visitors.Count; i++)
            {
                if (visitors[i].needs?.rest != null)
                {
                    visitors[i].needs.rest.CurLevelPercentage = 0.05f;
                }
                visitors[i].jobs?.EndCurrentJob(Verse.AI.JobCondition.InterruptForced, true);
            }

            Messages.Message($"[GTFO Debug] Set rest to 5% for {visitors.Count} visitor(s).", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Send all visitors away", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SendAllVisitorsAway()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            int count = VisitorUtility.SendAllVisitorsAway(map);
            GTFO_Mod.DebugLog($"Sent away {count} visitor(s).");
        }

        [DebugAction(Category, "Build test colony base (click map)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void BuildTestColonyBase()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IntVec3 origin = UI.MouseCell();
            if (!origin.InBounds(map))
            {
                origin = map.Center;
            }

            // Total footprint: 15x13 centered around origin
            // Left room (7x7): Kitchen & Dining (meals, baby food, shelves, table, chairs)
            // Right room (7x7): Bedroom (4 unassigned colony beds)
            // South patio (15x5): Painted as "Visitor Area" for instant zone testing
            CellRect kitchenRect = new CellRect(origin.x - 7, origin.z, 7, 7);
            CellRect bedroomRect = new CellRect(origin.x, origin.z, 8, 7);
            CellRect patioRect = new CellRect(origin.x - 7, origin.z - 5, 15, 5);
            CellRect fullRect = new CellRect(origin.x - 7, origin.z - 5, 15, 12);

            if (!fullRect.InBounds(map))
            {
                Messages.Message("[GTFO Debug] Click closer to the center of the map so the test base fits.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            ThingDef wallDef = ThingDefOf.Wall;
            ThingDef doorDef = ThingDefOf.Door;
            ThingDef woodDef = ThingDefOf.WoodLog;
            ThingDef steelDef = ThingDefOf.Steel;
            ThingDef bedDef = ThingDefOf.Bed;
            ThingDef tableDef = DefDatabase<ThingDef>.GetNamedSilentFail("Table2x2c");
            ThingDef chairDef = DefDatabase<ThingDef>.GetNamedSilentFail("DiningChair");
            ThingDef shelfDef = DefDatabase<ThingDef>.GetNamedSilentFail("Shelf");
            ThingDef mealSimpleDef = DefDatabase<ThingDef>.GetNamedSilentFail("MealSimple");
            ThingDef mealLavishDef = DefDatabase<ThingDef>.GetNamedSilentFail("MealLavish");
            ThingDef babyFoodDef = DefDatabase<ThingDef>.GetNamedSilentFail("BabyFood");
            TerrainDef woodFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("WoodPlankFloor");
            TerrainDef flagstone = DefDatabase<TerrainDef>.GetNamedSilentFail("FlagstoneGranite") ?? TerrainDefOf.Concrete;

            // 1. Clear obstacles & lay floors + roofs
            foreach (IntVec3 c in fullRect)
            {
                ClearCellForTestBase(c, map);
            }

            foreach (IntVec3 c in kitchenRect)
            {
                if (woodFloor != null) map.terrainGrid.SetTerrain(c, woodFloor);
                map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
                map.areaManager.Home[c] = true;
            }

            foreach (IntVec3 c in bedroomRect)
            {
                if (woodFloor != null) map.terrainGrid.SetTerrain(c, woodFloor);
                map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
                map.areaManager.Home[c] = true;
            }

            foreach (IntVec3 c in patioRect)
            {
                if (flagstone != null) map.terrainGrid.SetTerrain(c, flagstone);
            }

            // 2. Build walls & doors for Kitchen (left) and Bedroom (right)
            IntVec3 kitchenDoor = new IntVec3(kitchenRect.minX + 3, 0, kitchenRect.minZ);
            IntVec3 bedroomDoor = new IntVec3(bedroomRect.minX + 3, 0, bedroomRect.minZ);
            IntVec3 innerDoor = new IntVec3(bedroomRect.minX, 0, bedroomRect.minZ + 3);

            foreach (IntVec3 c in kitchenRect.EdgeCells)
            {
                if (c == kitchenDoor || c == innerDoor) continue;
                SpawnBuilding(wallDef, woodDef, c, Rot4.North, map);
            }
            foreach (IntVec3 c in bedroomRect.EdgeCells)
            {
                if (c == bedroomDoor || c == innerDoor) continue;
                if (c.GetEdifice(map) != null) continue;
                SpawnBuilding(wallDef, woodDef, c, Rot4.North, map);
            }

            SpawnBuilding(doorDef, woodDef, kitchenDoor, Rot4.North, map);
            SpawnBuilding(doorDef, woodDef, bedroomDoor, Rot4.North, map);
            SpawnBuilding(doorDef, woodDef, innerDoor, Rot4.East, map);

            // 3. Furnish Kitchen: table, chairs, shelves, meals & baby food
            if (tableDef != null)
            {
                SpawnBuilding(tableDef, woodDef, new IntVec3(kitchenRect.minX + 2, 0, kitchenRect.minZ + 2), Rot4.North, map);
            }
            if (chairDef != null)
            {
                SpawnBuilding(chairDef, woodDef, new IntVec3(kitchenRect.minX + 1, 0, kitchenRect.minZ + 2), Rot4.East, map);
                SpawnBuilding(chairDef, woodDef, new IntVec3(kitchenRect.minX + 1, 0, kitchenRect.minZ + 3), Rot4.East, map);
                SpawnBuilding(chairDef, woodDef, new IntVec3(kitchenRect.minX + 4, 0, kitchenRect.minZ + 2), Rot4.West, map);
                SpawnBuilding(chairDef, woodDef, new IntVec3(kitchenRect.minX + 4, 0, kitchenRect.minZ + 3), Rot4.West, map);
            }

            if (shelfDef != null)
            {
                SpawnBuilding(shelfDef, woodDef, new IntVec3(kitchenRect.minX + 2, 0, kitchenRect.maxZ - 1), Rot4.South, map);
                SpawnBuilding(shelfDef, woodDef, new IntVec3(kitchenRect.minX + 4, 0, kitchenRect.maxZ - 1), Rot4.South, map);
            }

            SpawnStack(mealSimpleDef, 10, new IntVec3(kitchenRect.minX + 2, 0, kitchenRect.maxZ - 1), map);
            SpawnStack(mealLavishDef, 10, new IntVec3(kitchenRect.minX + 3, 0, kitchenRect.maxZ - 1), map);
            SpawnStack(babyFoodDef ?? mealSimpleDef, 20, new IntVec3(kitchenRect.minX + 4, 0, kitchenRect.maxZ - 1), map);
            SpawnStack(mealSimpleDef, 10, new IntVec3(kitchenRect.minX + 5, 0, kitchenRect.maxZ - 1), map);

            // 4. Furnish Bedroom: 4 unassigned colony beds
            if (bedDef != null)
            {
                SpawnBuilding(bedDef, woodDef, new IntVec3(bedroomRect.minX + 2, 0, bedroomRect.maxZ - 2), Rot4.South, map);
                SpawnBuilding(bedDef, woodDef, new IntVec3(bedroomRect.minX + 4, 0, bedroomRect.maxZ - 2), Rot4.South, map);
                SpawnBuilding(bedDef, woodDef, new IntVec3(bedroomRect.minX + 6, 0, bedroomRect.maxZ - 2), Rot4.South, map);
                SpawnBuilding(bedDef, woodDef, new IntVec3(bedroomRect.minX + 6, 0, bedroomRect.minZ + 2), Rot4.North, map);
            }

            // 5. Create/paint Visitor Area on the south patio (leave mode Unrestricted until player chooses)
            VisitorControlMapComponent comp = VisitorUtility.GetMapComp(map);
            if (comp != null)
            {
                Area area = comp.visitorZone;
                if (area == null && map.areaManager.TryMakeNewAllowed(out Area_Allowed newArea))
                {
                    newArea.SetLabel("GTFO_DefaultVisitorAreaName".Translate());
                    area = newArea;
                    comp.visitorZone = area;
                }

                if (area != null)
                {
                    foreach (IntVec3 c in patioRect)
                    {
                        area[c] = true;
                    }
                }
            }

            // Put a small dining table on the patio too
            if (tableDef != null)
            {
                SpawnBuilding(tableDef, steelDef, new IntVec3(patioRect.CenterCell.x, 0, patioRect.CenterCell.z), Rot4.North, map);
            }

            Messages.Message(
                "[GTFO Debug] Test colony base built (Kitchen w/ meals & baby food, Bedroom w/ 4 beds, and painted Visitor Patio).",
                new TargetInfo(origin, map),
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        private static void ClearCellForTestBase(IntVec3 cell, Map map)
        {
            List<Thing> things = cell.GetThingList(map);
            for (int i = things.Count - 1; i >= 0; i--)
            {
                Thing t = things[i];
                if (t is Pawn) continue;
                if (t.def.destroyable)
                {
                    t.Destroy(DestroyMode.Vanish);
                }
            }
        }

        private static void SpawnBuilding(ThingDef def, ThingDef stuff, IntVec3 cell, Rot4 rot, Map map)
        {
            if (def == null || !cell.InBounds(map)) return;
            ThingDef useStuff = def.MadeFromStuff ? (stuff ?? GenStuff.DefaultStuffFor(def)) : null;
            Thing thing = ThingMaker.MakeThing(def, useStuff);
            thing.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(thing, cell, map, rot, WipeMode.Vanish);
        }

        private static void SpawnStack(ThingDef def, int count, IntVec3 cell, Map map)
        {
            if (def == null || !cell.InBounds(map)) return;
            Thing thing = ThingMaker.MakeThing(def);
            thing.stackCount = UnityEngine.Mathf.Min(count, def.stackLimit);
            GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
        }

        [DebugAction(Category, "Log visitor status", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void LogVisitorStatus()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            GTFO_Settings s = GTFO_Mod.Settings;
            VisitorControlMapComponent comp = VisitorUtility.GetMapComp(map);
            List<Pawn> visitors = VisitorUtility.GetVisitorsOnMap(map);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[GTFO Debug] === Visitor Status ===");
            sb.AppendLine($"Settings: Food={s.allowVisitorsEatColonyFood}, Beds={s.allowVisitorsUseColonyBeds}, CallAhead={s.requireCallAhead}, MaxLimit={s.limitMaxVisitors} ({s.maxSimultaneousVisitors}), Stay={s.customStayDuration} ({s.minStayHours}-{s.maxStayHours}h), JoinApproval={s.requireApprovalToJoin}");
            sb.AppendLine($"Map Zone: Mode={comp?.zoneMode}, Area={comp?.visitorZone?.Label ?? "None"}, Active={comp?.HasActiveZoneRule}");
            sb.AppendLine($"Active Visitors: {visitors.Count}");

            for (int i = 0; i < visitors.Count; i++)
            {
                Pawn p = visitors[i];
                Lord lord = p.GetLord();
                int rem = VisitorUtility.GetRemainingStayTicks(p);
                sb.AppendLine($"  - {p.LabelCap} | Faction={p.Faction?.Name} | Pos={p.Position} | Job={p.CurJobDef?.defName} | RemainingTicks={rem} | Leaving={VisitorUtility.IsLeavingMap(p)} | Lord={lord?.LordJob?.GetType().Name}");
            }

            Log.Message(sb.ToString());
        }
    }
}
