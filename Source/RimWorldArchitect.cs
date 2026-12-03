using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimBridgeServer.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimBridgeServer;

internal static class RimWorldArchitect
{
    private sealed class CellSearchCriteria
    {
        public int Width { get; set; } = 1;

        public int Height { get; set; } = 1;

        public string FootprintAnchor { get; set; } = "top_left";

        public bool RequireWalkable { get; set; }

        public bool RequireStandable { get; set; }

        public bool RequireNotFogged { get; set; }

        public bool RequireNoImpassableThings { get; set; }

        public Pawn ReachablePawn { get; set; }

        public string ReachablePawnName { get; set; }

        public string ReachablePawnId { get; set; }

        public ArchitectDesignatorDescriptor DesignatorDescriptor { get; set; }
    }

    private sealed class ArchitectSelectionState
    {
        public Designator SelectedRootDesignator { get; set; }

        public Designator SelectedActionDesignator { get; set; }
    }

    private sealed class ArchitectCategoryDescriptor
    {
        public DesignationCategoryDef Definition { get; set; }

        public string Id { get; set; } = string.Empty;

        public bool Visible { get; set; }

        public List<ArchitectDesignatorDescriptor> Designators { get; set; } = [];
    }

    private sealed class ArchitectDesignatorDescriptor
    {
        public DesignationCategoryDef Category { get; set; }

        public Designator Designator { get; set; }

        public string Id { get; set; } = string.Empty;

        public string CategoryId { get; set; } = string.Empty;

        public string ParentId { get; set; }

        public Designator ContainerDesignator { get; set; }

        public string Kind { get; set; } = string.Empty;

        public int Index { get; set; }

        public int? ChildIndex { get; set; }

        public int ChildCount { get; set; }

        public bool Visible { get; set; }

        public bool Actionable { get; set; }

        public bool SupportsCellApplication { get; set; }

        public bool SupportsRectangleApplication { get; set; }

        public string ApplicationKind { get; set; } = string.Empty;

        public Designator EffectiveRootDesignator => ContainerDesignator ?? Designator;
    }

    public static object GetDesignatorStateResponse()
    {
        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            godMode = DebugSettings.godMode,
            designatorState = CreateDesignatorStatePayload(Current.Game == null ? [] : null),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object SetGodModeResponse(bool enabled)
    {
        var previous = DebugSettings.godMode;
        DebugSettings.godMode = enabled;
        // A multiplayer mod keeps god mode per player and applies it while the player's commands run. Tell it, as
        // its own dev-mode buttons do.
        if (RimBridgeMultiplayer.InSession && previous != enabled)
            RimBridgeMultiplayer.Adapter.NotifyGodMode(enabled);

        bool? selectionStillValid = null;
        var manager = TryGetDesignatorManager();
        if (manager != null)
            selectionStillValid = manager.CheckSelectedDesignatorValid();

        return new
        {
            success = true,
            changed = previous != DebugSettings.godMode,
            previousGodMode = previous,
            godMode = DebugSettings.godMode,
            devModeEnabled = Prefs.DevMode,
            selectionStillValid,
            designatorState = CreateDesignatorStatePayload(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ListArchitectCategoriesResponse(bool includeHidden = false, bool includeEmpty = false)
    {
        if (!TryGetMapContext(out _, out var error))
            return Failure(error);

        var categories = EnumerateArchitectCategories(includeHidden, includeEmpty);
        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            godMode = DebugSettings.godMode,
            categoryCount = categories.Count,
            categories = categories.Select(DescribeCategory).ToList(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ListArchitectDesignatorsResponse(string categoryId, bool includeHidden = false, bool includeDetails = false, int offset = 0)
    {
        if (!TryGetMapContext(out _, out var error))
            return Failure(error);

        if (!TryResolveCategory(categoryId, includeHidden, out var category, out error))
            return Failure(error);

        var selectionState = CaptureSelectionState();
        var designators = ResponseBudget.TakePage(
            category.Designators,
            offset,
            descriptor => includeDetails ? DescribeDesignator(descriptor, selectionState) : DescribeDesignatorCompact(descriptor, selectionState),
            out var page);
        return new
        {
            success = true,
            devModeEnabled = Prefs.DevMode,
            godMode = DebugSettings.godMode,
            category = DescribeCategory(category),
            designatorCount = category.Designators.Count,
            includeDetails,
            page,
            designators,
            designatorState = includeDetails ? CreateDesignatorStatePayload(category.Designators, selectionState) : null,
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    // What an agent needs to pick and apply a designator: identity, what it places, footprint and material options.
    private static object DescribeDesignatorCompact(ArchitectDesignatorDescriptor descriptor, ArchitectSelectionState selectionState)
    {
        var build = descriptor.Designator as Designator_Build;
        var thingDef = build?.PlacingDef as ThingDef;
        return new
        {
            id = descriptor.Id,
            parentId = descriptor.ParentId,
            kind = descriptor.Kind,
            applicationKind = descriptor.ApplicationKind,
            label = descriptor.Designator.Label,
            className = descriptor.Designator.GetType().FullName ?? descriptor.Designator.GetType().Name,
            buildableDefName = build?.PlacingDef?.defName,
            size = thingDef != null && (thingDef.size.x != 1 || thingDef.size.z != 1) ? $"{thingDef.size.x}x{thingDef.size.z}" : null,
            rotatable = thingDef?.rotatable == true ? true : (bool?)null,
            madeFromStuff = thingDef?.MadeFromStuff == true ? true : (bool?)null,
            stuffDefName = thingDef?.MadeFromStuff == true ? build.StuffDef?.defName : null,
            actionable = descriptor.Actionable ? (bool?)null : false,
            supportsRectangleApplication = descriptor.SupportsRectangleApplication ? (bool?)null : false,
            childCount = descriptor.ChildCount > 0 ? descriptor.ChildCount : (int?)null,
            visible = descriptor.Visible ? (bool?)null : false,
            selected = IsSelectedDescriptor(descriptor, selectionState) ? true : (bool?)null
        };
    }

    public static object SelectArchitectDesignatorResponse(string designatorId)
    {
        if (!TryGetMapContext(out _, out var error))
            return Failure(error);

        if (!TryResolveDesignator(designatorId, out var descriptor, out error))
            return Failure(error);

        if (!IsDesignatorVisible(descriptor.Designator))
            return Failure($"Architect designator '{designatorId}' is not available now, for example because its research is not finished. RimWorld hides it in the Architect menu. Enable god mode to use it anyway.");

        if (!TrySelectDescriptor(descriptor, out error))
            return Failure(error);

        var selectionState = CaptureSelectionState();
        return new
        {
            success = true,
            designator = DescribeDesignator(descriptor, selectionState),
            designatorState = CreateDesignatorStatePayload(GetAllDesignatorDescriptors(), selectionState),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ApplyArchitectDesignatorResponse(string designatorId, int x, int z, int width = 1, int height = 1, bool dryRun = false, bool keepSelected = true, string stuffDefName = null, string rotation = null)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (width <= 0 || height <= 0)
            return Failure("Width and height must be positive.");
        if (!TryResolveDesignator(designatorId, out var descriptor, out error))
            return Failure(error);
        if (!descriptor.Actionable || !descriptor.SupportsCellApplication)
            return Failure($"Architect designator '{designatorId}' does not support direct cell application.");
        if ((width > 1 || height > 1) && !descriptor.SupportsRectangleApplication)
            return Failure($"Architect designator '{designatorId}' places one thing per click, as in the game. Apply it to one cell with width and height 1.");
        // The Architect menu hides a designator whose research, tech level, prerequisite building or other rule
        // is not met. Colonists build a blueprint without checking these rules again, so refuse a hidden one.
        if (!IsDesignatorVisible(descriptor.Designator))
            return Failure($"Architect designator '{designatorId}' is not available now, for example because its research is not finished. RimWorld hides it in the Architect menu. Enable god mode to use it anyway.");
        if (!TrySelectDescriptor(descriptor, out error))
            return Failure(error);
        if (!TryApplyBuildOptions(descriptor.Designator, stuffDefName, rotation, out error))
            return Failure(error);

        // Designator_ZoneAdd.SelectedZone is simply the currently selected zone, and RimWorld selects every zone it
        // creates. Only targets set through set_zone_target expand an existing zone; otherwise start a new zone.
        Zone explicitTargetZone = null;
        var zonesBefore = new HashSet<Zone>(map.zoneManager?.AllZones ?? []);
        if (descriptor.Designator is Designator_ZoneAdd zoneAddDesignator)
        {
            explicitTargetZone = ResolveExplicitZoneTarget(map, zoneAddDesignator);
            var selectedZone = Find.Selector.SelectedZone;
            if (explicitTargetZone == null && selectedZone != null)
                Find.Selector.Deselect(selectedZone);
        }

        var requestedCells = EnumerateCells(x, z, width, height).ToList();
        var acceptedCells = new List<IntVec3>(requestedCells.Count);
        var rejectedCells = new List<object>();

        foreach (var cell in requestedCells)
        {
            if (!cell.InBounds(map))
            {
                rejectedCells.Add(new
                {
                    x = cell.x,
                    z = cell.z,
                    accepted = false,
                    reason = "Cell is out of bounds."
                });
                continue;
            }

            var report = descriptor.Designator.CanDesignateCell(cell);
            if (report.Accepted)
            {
                acceptedCells.Add(cell);
                continue;
            }

            rejectedCells.Add(new
            {
                x = cell.x,
                z = cell.z,
                accepted = false,
                reason = string.IsNullOrWhiteSpace(report.Reason) ? "The designator rejected this cell." : report.Reason
            });
        }

        // RimWorld's visible stockpile tool can still create a fresh zone on empty cells even when an existing zone
        // target is selected. For automation, an explicit target only expands: it takes unzoned cells that connect to
        // it, as Designator_ZoneAdd does, and never cells of another zone or a new zone. With only such cells and the
        // target selected, Designator_ZoneAdd.DesignateMultiCell adds them all to the target. Multiplayer mods sync
        // that call.
        List<IntVec3> targetZoneCellsToAdd = null;
        if (explicitTargetZone != null)
        {
            targetZoneCellsToAdd = PlanTargetZoneExpansion(map, explicitTargetZone, acceptedCells, out var skippedCells);
            foreach (var skipped in skippedCells)
            {
                acceptedCells.Remove(skipped.Cell);
                rejectedCells.Add(new { x = skipped.Cell.x, z = skipped.Cell.z, accepted = false, reason = skipped.Reason });
            }
        }

        var zoneBefore = descriptor.Designator is Designator_ZoneAdd
            ? acceptedCells.ToDictionary(cell => cell, cell => map.zoneManager?.ZoneAt(cell))
            : null;

        Exception applyException = null;
        if (!dryRun && acceptedCells.Count > 0)
        {
            try
            {
                if (explicitTargetZone != null)
                {
                    // Designator_ZoneAdd.SelectedZone is the selected zone. Select the target as its setter does.
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(explicitTargetZone, playSound: false, forceDesignatorDeselect: false);
                    if (targetZoneCellsToAdd.Count > 0)
                        descriptor.Designator.DesignateMultiCell(targetZoneCellsToAdd);
                }
                // Mirror DesignatorManager.ProcessInputEvents: only designators without a drag style take single-cell
                // clicks. Zones and other drag designators implement only DesignateMultiCell, which finalizes itself.
                else if (acceptedCells.Count == 1 && Find.DesignatorManager.SelectedStyle == null)
                {
                    descriptor.Designator.DesignateSingleCell(acceptedCells[0]);
                    descriptor.Designator.Finalize(true);
                }
                else
                    descriptor.Designator.DesignateMultiCell(acceptedCells);
            }
            catch (Exception ex)
            {
                applyException = ex;
                descriptor.Designator.Finalize(false);
            }
        }

        if (!keepSelected)
            Find.DesignatorManager?.Deselect();

        // In a multiplayer session, the designator call is a command that runs some frames later. Count the cells
        // after it ran.
        return RimBridgeMultiplayer.Settle(settled => DescribeAppliedDesignator(
            designatorId, descriptor, map, dryRun, keepSelected, requestedCells, acceptedCells, rejectedCells,
            explicitTargetZone, zonesBefore, zoneBefore, applyException, settled));
    }

    private static object DescribeAppliedDesignator(
        string designatorId,
        ArchitectDesignatorDescriptor descriptor,
        Map map,
        bool dryRun,
        bool keepSelected,
        List<IntVec3> requestedCells,
        List<IntVec3> acceptedCells,
        List<object> rejectedCells,
        Zone explicitTargetZone,
        HashSet<Zone> zonesBefore,
        Dictionary<IntVec3, Zone> zoneBefore,
        Exception applyException,
        bool settled)
    {
        var selectionState = CaptureSelectionState();
        var sampleCell = requestedCells.Count == 1 ? CreateCellInfoPayload(map, requestedCells[0]) : null;
        // The cells that this apply put into a zone of the placed type. A rectangle over two zones and the gap
        // between them adds only the gap, to a zone of its own, so the result zone is the zone that gained cells.
        var placedZoneType = (descriptor.Designator as Designator_ZoneAdd)?.zoneTypeToPlace;
        var gainedCells = !dryRun && applyException == null && zoneBefore != null
            ? acceptedCells.Where(cell => map.zoneManager?.ZoneAt(cell) is Zone after && after != zoneBefore[cell] && after.GetType() == placedZoneType).ToList()
            : [];
        var resultZone = !dryRun && acceptedCells.Count > 0 && descriptor.Designator is Designator_ZoneAdd
            ? gainedCells.Select(cell => map.zoneManager.ZoneAt(cell)).GroupBy(zone => zone).OrderByDescending(group => group.Count()).Select(group => group.Key).FirstOrDefault()
                ?? explicitTargetZone
                ?? map.zoneManager?.ZoneAt(acceptedCells[0])
            : null;
        var zoneResult = resultZone == null
            ? null
            : new
            {
                id = resultZone.GetUniqueLoadID(),
                label = resultZone.RenamableLabel,
                cellCount = resultZone.CellCount,
                created = !zonesBefore.Contains(resultZone)
            };
        const int maxListedCells = 25;
        var listedAccepted = acceptedCells.Count <= maxListedCells ? acceptedCells.Select(ToCellPayload).ToList() : null;
        var listedRejected = rejectedCells.Take(maxListedCells).ToList();

        // Count the accepted cells that really lie in a zone of the placed type; fishing zones split by water body.
        int? zonedCellCount = !dryRun && applyException == null && descriptor.Designator is Designator_ZoneAdd placedZoneAdd
            ? acceptedCells.Count(cell => map.zoneManager?.ZoneAt(cell)?.GetType() == placedZoneAdd.zoneTypeToPlace)
            : null;
        var zoneMissing = acceptedCells.Count > 0 && zonedCellCount == 0;
        return new
        {
            success = applyException == null && acceptedCells.Count > 0 && !zoneMissing,
            pending = zoneMissing && !settled ? true : (bool?)null,
            message = applyException != null
                ? $"Applying architect designator '{designatorId}' failed: {applyException.Message}"
                : zoneMissing && !settled ? RimBridgeMultiplayer.PendingMessage("the designator")
                : zoneMissing ? $"Architect designator '{designatorId}' accepted {acceptedCells.Count} cell(s) but none of them is in a zone afterwards." : null,
            dryRun,
            designator = DescribeDesignator(descriptor, selectionState),
            requestedCellCount = requestedCells.Count,
            acceptedCellCount = acceptedCells.Count,
            appliedCellCount = dryRun || applyException != null ? 0 : zoneBefore != null ? gainedCells.Count : acceptedCells.Count,
            zonedCellCount,
            rejectedCellCount = rejectedCells.Count,
            acceptedCells = listedAccepted,
            acceptedCellsOmitted = listedAccepted == null ? (bool?)true : null,
            rejectedCells = listedRejected,
            rejectedCellsOmittedCount = rejectedCells.Count > listedRejected.Count ? rejectedCells.Count - listedRejected.Count : (int?)null,
            zone = zoneResult,
            keepSelected,
            sampleCell,
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    private readonly struct SkippedZoneCell
    {
        public SkippedZoneCell(IntVec3 cell, string reason)
        {
            Cell = cell;
            Reason = reason;
        }

        public IntVec3 Cell { get; }

        public string Reason { get; }
    }

    // Mirrors Designator_ZoneAdd.DesignateMultiCell for a fixed target zone: zoned cells are skipped, and an unzoned
    // cell is added once it touches the target or a cell added before it. A fishing zone takes only cells of its own
    // water type, as Designator_ZoneAdd_Fishing splits salt water from fresh water.
    private static List<IntVec3> PlanTargetZoneExpansion(Map map, Zone target, IEnumerable<IntVec3> cells, out List<SkippedZoneCell> skipped)
    {
        skipped = [];
        var zoneCells = new HashSet<IntVec3>(target.Cells);
        WaterBodyType? targetWaterType = target is Zone_Fishing && target.Cells.Count > 0 ? target.Cells[0].GetWaterBodyType(map) : null;
        var pending = new List<IntVec3>();
        foreach (var cell in cells)
        {
            var zone = map.zoneManager.ZoneAt(cell);
            if (zone == target)
                continue;
            if (zone != null)
                skipped.Add(new SkippedZoneCell(cell, $"The cell belongs to the zone '{zone.label}'."));
            else if (targetWaterType != null && cell.GetWaterBodyType(map) != targetWaterType)
                skipped.Add(new SkippedZoneCell(cell, $"The cell has another water type than the fishing zone '{target.label}'."));
            else
                pending.Add(cell);
        }

        var toAdd = new List<IntVec3>();
        var progress = true;
        while (progress && pending.Count > 0)
        {
            progress = false;
            for (var index = pending.Count - 1; index >= 0; index--)
            {
                var cell = pending[index];
                if (!GenAdj.CardinalDirections.Any(direction => zoneCells.Contains(cell + direction)))
                    continue;

                zoneCells.Add(cell);
                toAdd.Add(cell);
                pending.RemoveAt(index);
                progress = true;
            }
        }

        foreach (var cell in pending)
            skipped.Add(new SkippedZoneCell(cell, $"The cell does not connect to the target zone '{target.label}'."));

        return toAdd;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Designator_ZoneAdd, Zone> ExplicitZoneTargets = new();

    private static Zone ResolveExplicitZoneTarget(Map map, Designator_ZoneAdd zoneAdd)
    {
        if (!ExplicitZoneTargets.TryGetValue(zoneAdd, out var zone))
            return null;

        var alive = zone != null
            && zone.CellCount > 0
            && map.zoneManager?.AllZones?.Contains(zone) == true
            && (zoneAdd.zoneTypeToPlace == null || zoneAdd.zoneTypeToPlace.IsInstanceOfType(zone));
        if (alive)
            return zone;

        ExplicitZoneTargets.Remove(zoneAdd);
        return null;
    }

    private static bool TryApplyBuildOptions(Designator designator, string stuffDefName, string rotation, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(stuffDefName) && string.IsNullOrWhiteSpace(rotation))
            return true;

        if (!string.IsNullOrWhiteSpace(stuffDefName))
        {
            if (designator is not Designator_Build build || build.PlacingDef is not ThingDef thingDef)
            {
                error = "stuffDefName only applies to build designators that place a thing.";
                return false;
            }

            if (!thingDef.MadeFromStuff)
            {
                error = $"'{thingDef.defName}' is not made from a material; omit stuffDefName.";
                return false;
            }

            var allowed = GenStuff.AllowedStuffsFor(thingDef).ToList();
            var stuff = allowed.FirstOrDefault(candidate => string.Equals(candidate.defName, stuffDefName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (stuff == null)
            {
                error = $"'{stuffDefName}' is not an allowed material for '{thingDef.defName}'. Allowed: {string.Join(", ", allowed.Select(candidate => candidate.defName).Take(30))}.";
                return false;
            }

            build.SetStuffDef(stuff);
        }

        if (!string.IsNullOrWhiteSpace(rotation))
        {
            if (designator is not Designator_Place place)
            {
                error = "rotation only applies to placement designators such as buildings.";
                return false;
            }

            if (!TryParseRotation(rotation, out var rot))
            {
                error = $"Unknown rotation '{rotation}'. Use north, east, south, west or 0-3.";
                return false;
            }

            place.placingRot = rot;
        }

        return true;
    }

    internal static string DescribeRotation(Rot4 rotation)
    {
        return rotation.AsInt switch { 0 => "north", 1 => "east", 2 => "south", _ => "west" };
    }

    private static bool TryParseRotation(string value, out Rot4 rotation)
    {
        rotation = Rot4.North;
        switch (value.Trim().ToLowerInvariant())
        {
            case "north": case "n": case "up": case "0": rotation = Rot4.North; return true;
            case "east": case "e": case "right": case "1": rotation = Rot4.East; return true;
            case "south": case "s": case "down": case "2": rotation = Rot4.South; return true;
            case "west": case "w": case "left": case "3": rotation = Rot4.West; return true;
            default: return false;
        }
    }

    public static object ListPlansResponse(bool includeCells = false)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);

        var plans = map.planManager?.AllPlans?.Where(plan => plan != null).ToList() ?? [];
        return new
        {
            success = true,
            count = plans.Count,
            plans = plans.Select(plan => DescribePlan(plan, includeCells)).ToList(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    // Plans (1.6 planning designations) are often drawn as outlines; bounds describe the marked area either way.
    private static object DescribePlan(Plan plan, bool includeCells)
    {
        var cells = plan.cells ?? [];
        int minX = 0, maxX = 0, minZ = 0, maxZ = 0;
        if (cells.Count > 0)
        {
            minX = cells.Min(cell => cell.x);
            maxX = cells.Max(cell => cell.x);
            minZ = cells.Min(cell => cell.z);
            maxZ = cells.Max(cell => cell.z);
        }

        var width = cells.Count == 0 ? 0 : maxX - minX + 1;
        var height = cells.Count == 0 ? 0 : maxZ - minZ + 1;
        return new
        {
            id = plan.GetUniqueLoadID(),
            label = plan.RenamableLabel,
            color = plan.Color?.defName,
            hidden = plan.Hidden,
            cellCount = cells.Count,
            bounds = cells.Count == 0 ? null : new { x = minX, z = minZ, width, height, maxX, maxZ },
            shape = PlanShapes.Classify(cells.Select(cell => (cell.x, cell.z)).Distinct().ToList()),
            cells = includeCells ? cells.OrderBy(cell => cell.z).ThenBy(cell => cell.x).Select(ToCellPayload).ToList() : null
        };
    }

    private static object DescribePlanReference(Map map, IntVec3 cell)
    {
        var plan = map.planManager?.PlanAt(cell);
        return plan == null ? null : new { id = plan.GetUniqueLoadID(), label = plan.RenamableLabel };
    }

    public static object GetCellInfoResponse(int x, int z)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        var cell = new IntVec3(x, 0, z);
        if (!cell.InBounds(map))
            return Failure($"Cell ({x}, {z}) is out of bounds for the current map.");

        return new
        {
            success = true,
            cell = CreateCellInfoPayload(map, cell),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object GetCellsInfoResponse(int x, int z, int width = 1, int height = 1, int offset = 0)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (width <= 0 || height <= 0)
            return Failure("Width and height must be positive.");

        const int maxCells = 1024;
        var requestedCellCount = (long)width * height;
        if (requestedCellCount > maxCells)
            return Failure($"Requested rectangle contains {requestedCellCount} cells, which exceeds the limit of {maxCells}.");

        var requestedCells = EnumerateCells(x, z, width, height).ToList();
        foreach (var cell in requestedCells)
        {
            if (!cell.InBounds(map))
                return Failure($"Cell ({cell.x}, {cell.z}) is out of bounds for the current map.");
        }

        var zones = new Dictionary<string, object>(StringComparer.Ordinal);
        var areas = new Dictionary<string, object>(StringComparer.Ordinal);
        var cells = ResponseBudget.TakePage(requestedCells, offset, cell => CreateCompactCellInfoPayload(map, cell, zones, areas), out var page);

        return new
        {
            success = true,
            rect = new
            {
                x,
                z,
                width,
                height
            },
            cellCount = requestedCells.Count,
            page,
            zones,
            areas,
            cells,
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    // Rectangle variant: zones and areas are described once at the top level and referenced per cell
    // by id and label; empty per-cell lists are omitted while the counts stay explicit.
    private static object CreateCompactCellInfoPayload(Map map, IntVec3 cell, Dictionary<string, object> zones, Dictionary<string, object> areas)
    {
        var things = map.thingGrid.ThingsListAt(cell).Where(thing => thing != null).ToList();
        var designations = map.designationManager.AllDesignationsAt(cell).Where(designation => designation != null).ToList();
        var zone = map.zoneManager?.ZoneAt(cell);
        var cellAreas = map.areaManager?.AllAreas
            ?.Where(area => area != null && area[cell])
            .OrderBy(area => area.ListPriority)
            .ThenBy(area => area.Label, StringComparer.Ordinal)
            .ToList() ?? [];

        string zoneId = null;
        if (zone != null)
        {
            zoneId = zone.GetUniqueLoadID();
            if (!zones.ContainsKey(zoneId))
                zones[zoneId] = DescribeZone(zone);
        }

        foreach (var area in cellAreas)
        {
            var areaId = area.GetUniqueLoadID();
            if (!areas.ContainsKey(areaId))
                areas[areaId] = DescribeArea(area);
        }

        return new
        {
            x = cell.x,
            z = cell.z,
            terrain = map.terrainGrid.TerrainAt(cell)?.defName,
            underTerrain = map.terrainGrid.UnderTerrainAt(cell)?.defName,
            foundation = map.terrainGrid.FoundationAt(cell)?.defName,
            polluted = ModsConfig.BiotechActive && cell.IsPolluted(map) ? true : (bool?)null,
            vacuum = ReadVacuum(map, cell),
            roof = map.roofGrid.RoofAt(cell)?.defName,
            fogged = cell.Fogged(map),
            walkable = cell.Walkable(map),
            thingCount = things.Count,
            things = things.Count == 0 ? null : things.Select(DescribeCompactThingAtCell).ToList(),
            designationCount = designations.Count,
            designations = designations.Count == 0 ? null : designations.Select(DescribeDesignationAtCell).ToList(),
            zone = zone == null ? null : new { id = zoneId, label = zone.RenamableLabel },
            plan = DescribePlanReference(map, cell),
            areas = cellAreas.Count == 0 ? null : cellAreas.Select(area => new { id = area.GetUniqueLoadID(), label = area.Label }).ToList()
        };
    }

    private static object DescribeCompactThingAtCell(Thing thing)
    {
        var blueprint = thing as Blueprint_Build;
        var frame = thing as Frame;
        return new
        {
            defName = thing.def?.defName,
            label = thing.LabelCap.ToString(),
            stuffDefName = thing.Stuff?.defName,
            blueprintBuildDefName = blueprint?.BuildDef?.defName,
            frameBuildDefName = frame?.BuildDef?.defName,
            rotation = thing.def?.rotatable == true ? DescribeRotation(thing.Rotation) : null,
            hitPoints = thing.HitPoints,
            forbidden = thing.TryGetComp<CompForbiddable>()?.Forbidden,
            door = RimWorldBuildings.DescribeDoor(thing)
        };
    }

    public static object FindRandomCellNearResponse(
        int x,
        int z,
        int startingSearchRadius = 5,
        int maxSearchRadius = 60,
        int width = 1,
        int height = 1,
        string footprintAnchor = "top_left",
        bool requireWalkable = false,
        bool requireStandable = false,
        bool requireNotFogged = false,
        bool requireNoImpassableThings = false,
        string reachablePawnName = null,
        string reachablePawnId = null,
        string designatorId = null)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (startingSearchRadius <= 0)
            return Failure("startingSearchRadius must be positive.");
        if (maxSearchRadius < startingSearchRadius)
            return Failure("maxSearchRadius must be greater than or equal to startingSearchRadius.");
        if (!TryCreateCellSearchCriteria(
                map,
                width,
                height,
                footprintAnchor,
                requireWalkable,
                requireStandable,
                requireNotFogged,
                requireNoImpassableThings,
                reachablePawnName,
                reachablePawnId,
                designatorId,
                out var criteria,
                out error))
        {
            return Failure(error);
        }

        var near = new IntVec3(x, 0, z);
        if (!near.InBounds(map))
            return Failure($"Cell ({x}, {z}) is out of bounds for the current map.");

        var found = RCellFinder.TryFindRandomCellNearWith(
            near,
            cell => CellSatisfiesCriteria(map, cell, criteria),
            map,
            out var result,
            startingSearchRadius,
            maxSearchRadius);

        if (!found)
        {
            return new
            {
                success = false,
                message = $"Could not find a nearby cell that satisfied the requested criteria near ({x}, {z}).",
                method = "RimWorld.RCellFinder.TryFindRandomCellNearWith",
                near = ToCellPayload(near),
                startingSearchRadius,
                maxSearchRadius,
                criteria = CreateCellSearchCriteriaPayload(criteria),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        return new
        {
            success = true,
            method = "RimWorld.RCellFinder.TryFindRandomCellNearWith",
            near = ToCellPayload(near),
            cell = ToCellPayload(result),
            cellInfo = CreateCellInfoPayload(map, result),
            footprint = CreateFootprintPayload(result, criteria.Width, criteria.Height, criteria.FootprintAnchor),
            startingSearchRadius,
            maxSearchRadius,
            criteria = CreateCellSearchCriteriaPayload(criteria),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object FloodFillCellsResponse(
        int x,
        int z,
        int maxCellsToProcess = 256,
        int minimumCellCount = 0,
        int maxReturnedCells = 64,
        int width = 1,
        int height = 1,
        string footprintAnchor = "top_left",
        bool requireWalkable = false,
        bool requireStandable = false,
        bool requireNotFogged = false,
        bool requireNoImpassableThings = false,
        string reachablePawnName = null,
        string reachablePawnId = null,
        string designatorId = null)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (maxCellsToProcess <= 0)
            return Failure("maxCellsToProcess must be positive.");
        if (minimumCellCount < 0)
            return Failure("minimumCellCount cannot be negative.");
        if (maxReturnedCells < 0)
            return Failure("maxReturnedCells cannot be negative.");
        if (!TryCreateCellSearchCriteria(
                map,
                width,
                height,
                footprintAnchor,
                requireWalkable,
                requireStandable,
                requireNotFogged,
                requireNoImpassableThings,
                reachablePawnName,
                reachablePawnId,
                designatorId,
                out var criteria,
                out error))
        {
            return Failure(error);
        }

        var root = new IntVec3(x, 0, z);
        if (!root.InBounds(map))
            return Failure($"Cell ({x}, {z}) is out of bounds for the current map.");

        var rootAccepted = CellSatisfiesCriteria(map, root, criteria);
        var returnedCells = new List<IntVec3>(Math.Min(maxReturnedCells, maxCellsToProcess));
        var visitedCellCount = 0;
        var maxTraversalDistance = 0;
        var stoppedEarly = false;
        var boundsInitialized = false;
        var minX = 0;
        var maxX = 0;
        var minZ = 0;
        var maxZ = 0;

        if (rootAccepted)
        {
            map.floodFiller.FloodFill(
                root,
                cell => CellSatisfiesCriteria(map, cell, criteria),
                (cell, traversalDistance) =>
                {
                    visitedCellCount++;
                    if (returnedCells.Count < maxReturnedCells)
                        returnedCells.Add(cell);

                    maxTraversalDistance = Math.Max(maxTraversalDistance, traversalDistance);
                    if (!boundsInitialized)
                    {
                        minX = maxX = cell.x;
                        minZ = maxZ = cell.z;
                        boundsInitialized = true;
                    }
                    else
                    {
                        minX = Math.Min(minX, cell.x);
                        maxX = Math.Max(maxX, cell.x);
                        minZ = Math.Min(minZ, cell.z);
                        maxZ = Math.Max(maxZ, cell.z);
                    }

                    if (minimumCellCount > 0 && visitedCellCount >= minimumCellCount)
                    {
                        stoppedEarly = true;
                        return true;
                    }

                    return false;
                },
                maxCellsToProcess,
                rememberParents: false,
                extraRoots: null);
        }

        var meetsMinimum = minimumCellCount <= 0
            ? visitedCellCount > 0
            : visitedCellCount >= minimumCellCount;
        var message = rootAccepted
            ? (meetsMinimum
                ? null
                : $"Flood fill found {visitedCellCount} matching cells, below the requested minimum of {minimumCellCount}.")
            : "The root cell did not satisfy the requested criteria.";

        return new
        {
            success = meetsMinimum,
            message,
            method = "Verse.FloodFiller.FloodFill",
            root = ToCellPayload(root),
            rootAccepted,
            visitedCellCount,
            minimumCellCount,
            maxCellsToProcess,
            hitCellProcessingLimit = rootAccepted && !stoppedEarly && visitedCellCount >= maxCellsToProcess,
            maxTraversalDistance,
            stoppedEarly,
            returnedCellCount = returnedCells.Count,
            returnedCellsTruncated = returnedCells.Count < visitedCellCount,
            cells = returnedCells.Select(ToCellPayload).ToList(),
            bounds = boundsInitialized
                ? new
                {
                    minX,
                    maxX,
                    minZ,
                    maxZ,
                    width = maxX - minX + 1,
                    height = maxZ - minZ + 1
                }
                : null,
            criteria = CreateCellSearchCriteriaPayload(criteria),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ListZonesResponse(bool includeHidden = false, bool includeEmpty = false)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);

        var zones = map.zoneManager?.AllZones
            ?.Where(zone => zone != null)
            .Where(zone => includeHidden || !zone.Hidden)
            .Where(zone => includeEmpty || zone.CellCount > 0)
            .OrderBy(zone => zone.BaseLabel, StringComparer.Ordinal)
            .ThenBy(zone => zone.GetUniqueLoadID(), StringComparer.Ordinal)
            .ToList() ?? [];

        return new
        {
            success = true,
            count = zones.Count,
            zones = zones.Select(DescribeZone).ToList(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ListAreasResponse(bool includeEmpty = false, bool includeAssignableOnly = false)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);

        var areas = map.areaManager?.AllAreas
            ?.Where(area => area != null)
            .Where(area => includeEmpty || area.TrueCount > 0)
            .Where(area => !includeAssignableOnly || area.AssignableAsAllowed())
            .OrderBy(area => area.ListPriority)
            .ThenBy(area => area.Label, StringComparer.Ordinal)
            .ThenBy(area => area.GetUniqueLoadID(), StringComparer.Ordinal)
            .ToList() ?? [];

        return new
        {
            success = true,
            count = areas.Count,
            selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
            areas = areas.Select(DescribeArea).ToList(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object CreateAllowedAreaResponse(string label = null, bool select = true)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);

        var areaManager = map.areaManager;
        if (areaManager == null)
            return Failure("The current map does not expose an area manager.");
        // In a multiplayer session, TryMakeNewAllowed becomes a command and returns false. The new area is the one
        // that is not in this list after the command ran.
        var areasBefore = new HashSet<Area>(areaManager.AllAreas);
        areaManager.TryMakeNewAllowed(out _);

        return RimBridgeMultiplayer.Settle(settled =>
        {
            var area = areaManager.AllAreas.OfType<Area_Allowed>().FirstOrDefault(candidate => !areasBefore.Contains(candidate));
            if (area == null)
                return settled ? Failure("RimWorld could not create a new allowed area for the current map.") : new { success = false, pending = true, message = RimBridgeMultiplayer.PendingMessage("the new area") };

            // The rename dialog sets RenamableLabel, which multiplayer mods sync. The label then follows as a second command.
            if (!string.IsNullOrWhiteSpace(label))
                area.RenamableLabel = label.Trim();

            return RimBridgeMultiplayer.Settle(_ =>
            {
                if (select)
                    Designator_AreaAllowed.selectedArea = area;

                return (object)new
                {
                    success = true,
                    created = true,
                    area = DescribeArea(area),
                    selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
                    designatorState = CreateDesignatorStatePayload(),
                    state = RimWorldState.ToolStateSnapshot()
                };
            });
        });
    }

    public static object SelectAllowedAreaResponse(string areaId = null)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);

        if (string.IsNullOrWhiteSpace(areaId))
        {
            Designator_AreaAllowed.ClearSelectedArea();
            return new
            {
                success = true,
                cleared = true,
                selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
                designatorState = CreateDesignatorStatePayload(),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        if (!TryResolveArea(map, areaId, out var area, out error))
            return Failure(error);
        if (!area.AssignableAsAllowed())
            return Failure($"Area '{areaId}' cannot be used as an allowed area.");

        Designator_AreaAllowed.selectedArea = area;
        return new
        {
            success = true,
            selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
            area = DescribeArea(area),
            designatorState = CreateDesignatorStatePayload(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object SetZoneTargetResponse(string designatorId, string zoneId = null)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (!TryResolveDesignator(designatorId, out var descriptor, out error))
            return Failure(error);
        if (descriptor.Designator is not Designator_ZoneAdd zoneAdd)
            return Failure($"Architect designator '{designatorId}' does not support explicit existing-zone targeting.");
        if (!TrySelectDescriptor(descriptor, out error))
            return Failure(error);

        if (string.IsNullOrWhiteSpace(zoneId))
        {
            ExplicitZoneTargets.Remove(zoneAdd);
            zoneAdd.SelectedZone = null;
            var clearedSelectionState = CaptureSelectionState();
            return new
            {
                success = true,
                cleared = true,
                designator = DescribeDesignator(descriptor, clearedSelectionState),
                designatorState = CreateDesignatorStatePayload(GetAllDesignatorDescriptors(), clearedSelectionState),
                state = RimWorldState.ToolStateSnapshot()
            };
        }

        if (!TryResolveZone(map, zoneId, out var zone, out error))
            return Failure(error);
        if (zoneAdd.zoneTypeToPlace != null && !zoneAdd.zoneTypeToPlace.IsInstanceOfType(zone))
            return Failure($"Zone '{zoneId}' is not compatible with architect designator '{designatorId}'.");

        ExplicitZoneTargets.Remove(zoneAdd);
        ExplicitZoneTargets.Add(zoneAdd, zone);
        zoneAdd.SelectedZone = zone;
        var selectionState = CaptureSelectionState();
        return new
        {
            success = true,
            designator = DescribeDesignator(descriptor, selectionState),
            zone = DescribeZone(zone),
            designatorState = CreateDesignatorStatePayload(GetAllDesignatorDescriptors(), selectionState),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object ClearAreaResponse(string areaId)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (!TryResolveArea(map, areaId, out var area, out error))
            return Failure(error);
        if (!area.Mutable)
            return Failure($"Area '{areaId}' is not mutable and cannot be cleared through this helper.");

        var previousCellCount = area.TrueCount;
        RimBridgeSyncedActions.ClearArea(area);

        return RimBridgeMultiplayer.Settle(settled => new
        {
            success = area.TrueCount == 0,
            pending = area.TrueCount == 0 || settled ? (bool?)null : true,
            message = area.TrueCount == 0 ? null : settled ? $"Area '{areaId}' still has {area.TrueCount} cell(s)." : RimBridgeMultiplayer.PendingMessage("the area change"),
            previousCellCount,
            area = DescribeArea(area),
            selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
            designatorState = CreateDesignatorStatePayload(),
            state = RimWorldState.ToolStateSnapshot()
        });
    }

    public static object DeleteAreaResponse(string areaId)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (!TryResolveArea(map, areaId, out var area, out error))
            return Failure(error);
        if (!area.Mutable)
            return Failure($"Area '{areaId}' is not mutable and cannot be deleted through this helper.");

        var deletedArea = DescribeArea(area);
        var wasSelectedAllowedArea = ReferenceEquals(Designator_AreaAllowed.SelectedArea, area);
        area.Delete();
        if (wasSelectedAllowedArea)
            Designator_AreaAllowed.ClearSelectedArea();

        return new
        {
            success = true,
            deletedArea,
            selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
            designatorState = CreateDesignatorStatePayload(),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    public static object DeleteZoneResponse(string zoneId)
    {
        if (!TryGetMapContext(out var map, out var error))
            return Failure(error);
        if (!TryResolveZone(map, zoneId, out var zone, out error))
            return Failure(error);

        var deletedZone = DescribeZone(zone);
        foreach (var zoneAdd in GetAllDesignatorDescriptors()
                     .Select(descriptor => descriptor.Designator)
                     .OfType<Designator_ZoneAdd>()
                     .Where(zoneAdd => ReferenceEquals(zoneAdd.SelectedZone, zone)))
        {
            zoneAdd.SelectedZone = null;
        }

        foreach (var zoneAdd in GetAllDesignatorDescriptors().Select(descriptor => descriptor.Designator).OfType<Designator_ZoneAdd>())
        {
            if (ExplicitZoneTargets.TryGetValue(zoneAdd, out var target) && ReferenceEquals(target, zone))
                ExplicitZoneTargets.Remove(zoneAdd);
        }

        zone.Delete();
        var selectionState = CaptureSelectionState();
        return new
        {
            success = true,
            deletedZone,
            designatorState = CreateDesignatorStatePayload(GetAllDesignatorDescriptors(), selectionState),
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    private static object Failure(string message)
    {
        return new
        {
            success = false,
            message,
            devModeEnabled = Prefs.DevMode,
            godMode = DebugSettings.godMode,
            state = RimWorldState.ToolStateSnapshot()
        };
    }

    private static bool TryResolveCategory(string categoryId, bool includeHidden, out ArchitectCategoryDescriptor category, out string error)
    {
        category = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(categoryId))
        {
            error = "A category id is required.";
            return false;
        }

        category = EnumerateArchitectCategories(includeHidden, includeEmpty: true)
            .FirstOrDefault(candidate => ArchitectDesignatorIds.CategoryMatches(categoryId, candidate.Definition.defName));
        if (category != null)
            return true;

        error = $"Could not find architect category '{categoryId}'.";
        return false;
    }

    private static bool TryResolveDesignator(string designatorId, out ArchitectDesignatorDescriptor descriptor, out string error)
    {
        descriptor = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(designatorId))
        {
            error = "A designator id is required.";
            return false;
        }

        descriptor = GetAllDesignatorDescriptors()
            .FirstOrDefault(candidate => string.Equals(candidate.Id, designatorId.Trim(), StringComparison.Ordinal));
        if (descriptor != null)
            return true;

        error = $"Could not find architect designator '{designatorId}'.";
        return false;
    }

    private static bool TryResolveZone(Map map, string zoneId, out Zone zone, out string error)
    {
        zone = null;
        error = string.Empty;
        if (map.zoneManager == null)
        {
            error = "The current map does not expose a zone manager.";
            return false;
        }

        if (!TryResolveByIdentity(
                map.zoneManager.AllZones?.Where(candidate => candidate != null).Cast<Zone>() ?? [],
                zoneId,
                candidate => candidate.GetUniqueLoadID(),
                candidate => candidate.RenamableLabel,
                candidate => candidate.BaseLabel,
                out zone,
                out error))
        {
            return false;
        }

        return true;
    }

    private static bool TryResolveArea(Map map, string areaId, out Area area, out string error)
    {
        area = null;
        error = string.Empty;
        if (map.areaManager == null)
        {
            error = "The current map does not expose an area manager.";
            return false;
        }

        if (!TryResolveByIdentity(
                map.areaManager.AllAreas?.Where(candidate => candidate != null).Cast<Area>() ?? [],
                areaId,
                candidate => candidate.GetUniqueLoadID(),
                candidate => candidate.RenamableLabel,
                candidate => candidate.Label,
                out area,
                out error))
        {
            return false;
        }

        return true;
    }

    private static bool TryResolveByIdentity<T>(
        IEnumerable<T> candidates,
        string requestedId,
        Func<T, string> identitySelector,
        Func<T, string> primaryLabelSelector,
        Func<T, string> secondaryLabelSelector,
        out T value,
        out string error)
        where T : class
    {
        value = default;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(requestedId))
        {
            error = "An id is required.";
            return false;
        }

        var trimmed = requestedId.Trim();
        var allCandidates = candidates.ToList();
        var exact = allCandidates.FirstOrDefault(candidate => string.Equals(identitySelector(candidate), trimmed, StringComparison.Ordinal));
        if (exact != null)
        {
            value = exact;
            return true;
        }

        var labelMatches = allCandidates
            .Where(candidate =>
                string.Equals(primaryLabelSelector(candidate), trimmed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(secondaryLabelSelector(candidate), trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (labelMatches.Count == 1)
        {
            value = labelMatches[0];
            return true;
        }

        if (labelMatches.Count > 1)
        {
            error = $"'{requestedId}' matched multiple entries. Use the exact unique id instead.";
            return false;
        }

        error = $"Could not find '{requestedId}'.";
        return false;
    }

    private static bool TrySelectDescriptor(ArchitectDesignatorDescriptor descriptor, out string error)
    {
        error = string.Empty;
        var manager = TryGetDesignatorManager();
        if (manager == null)
        {
            error = "RimWorld's designator manager is not available.";
            return false;
        }

        // As in the game's dropdown menu, the chosen child becomes the active child and the selected designator.
        // A selected dropdown has no drag style, so a map click would call Designator_Dropdown.DesignateSingleCell,
        // which throws NotImplementedException.
        if (descriptor.ContainerDesignator is Designator_Dropdown dropdown)
            dropdown.SetActiveDesignator(descriptor.Designator, true);

        manager.Select(descriptor.Designator);
        manager.CheckSelectedDesignatorValid();
        return true;
    }

    private static List<ArchitectCategoryDescriptor> EnumerateArchitectCategories(bool includeHidden, bool includeEmpty)
    {
        var categories = new List<ArchitectCategoryDescriptor>();
        foreach (var category in DefDatabase<DesignationCategoryDef>.AllDefsListForReading
                     .Where(definition => definition != null)
                     .OrderBy(definition => definition.order)
                     .ThenBy(definition => definition.defName, StringComparer.Ordinal))
        {
            var visibleRoots = GetVisibleRootDesignators(category);
            var visibleDesignators = CreateVisibleDesignatorSet(visibleRoots);
            var roots = includeHidden ? GetAllRootDesignators(category) : visibleRoots;
            var designators = BuildDesignatorDescriptors(category, roots, visibleDesignators);
            // Filter after the ids are built, so an id is the same with and without includeHidden.
            if (!includeHidden)
                designators = designators.Where(designator => designator.Visible).ToList();
            var categoryVisible = category.Visible;

            if (!includeHidden && !categoryVisible)
                continue;
            if (!includeEmpty && designators.Count == 0)
                continue;

            categories.Add(new ArchitectCategoryDescriptor
            {
                Definition = category,
                Id = ArchitectDesignatorIds.CreateCategoryId(category.defName),
                Visible = categoryVisible,
                Designators = designators
            });
        }

        return categories;
    }

    private static List<ArchitectDesignatorDescriptor> GetAllDesignatorDescriptors()
    {
        if (Current.Game == null)
            return [];

        return EnumerateArchitectCategories(includeHidden: true, includeEmpty: true)
            .SelectMany(category => category.Designators)
            .ToList();
    }

    private static List<Designator> GetVisibleRootDesignators(DesignationCategoryDef category)
    {
        return category.ResolvedAllowedDesignators
            .Cast<Designator>()
            .Concat(category.AllIdeoDesignators.Cast<Designator>())
            .Where(designator => designator != null)
            .Distinct()
            .ToList();
    }

    private static List<Designator> GetAllRootDesignators(DesignationCategoryDef category)
    {
        return category.AllResolvedAndIdeoDesignators
            .Cast<Designator>()
            .Where(designator => designator != null)
            .Distinct()
            .ToList();
    }

    private static HashSet<Designator> CreateVisibleDesignatorSet(IEnumerable<Designator> visibleRoots)
    {
        var visible = new HashSet<Designator>();
        foreach (var root in visibleRoots)
        {
            if (root == null)
                continue;

            if (!IsDesignatorVisible(root))
                continue;

            visible.Add(root);
            if (root is not Designator_Dropdown dropdown)
                continue;

            foreach (var child in dropdown.Elements ?? [])
            {
                if (child != null && IsDesignatorVisible(child))
                    visible.Add(child);
            }
        }

        return visible;
    }

    // Designator.Visible holds the game's availability rules, as GizmoGridDrawer uses them for the Architect menu.
    // Some rules read the current map, so a failure counts as visible rather than hiding every designator.
    private static bool IsDesignatorVisible(Designator designator)
    {
        try
        {
            return designator.Visible;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static List<ArchitectDesignatorDescriptor> BuildDesignatorDescriptors(DesignationCategoryDef category, IEnumerable<Designator> roots, HashSet<Designator> visibleDesignators)
    {
        var results = new List<ArchitectDesignatorDescriptor>();
        var rootKeys = new Dictionary<string, int>(StringComparer.Ordinal);
        var rootIndex = 0;
        foreach (var root in roots)
        {
            if (root == null)
                continue;

            rootIndex++;
            var rootKey = CreateUniqueKey(rootKeys, BuildStableDesignatorKey(root));
            var rootId = ArchitectDesignatorIds.CreateDesignatorId(category.defName, rootKey);
            var childCount = root is Designator_Dropdown dropdown ? dropdown.Elements?.Count ?? 0 : 0;

            results.Add(new ArchitectDesignatorDescriptor
            {
                Category = category,
                Designator = root,
                Id = rootId,
                CategoryId = ArchitectDesignatorIds.CreateCategoryId(category.defName),
                Kind = ResolveDesignatorKind(root),
                ApplicationKind = ResolveDesignatorApplicationKind(root),
                Index = rootIndex,
                ChildCount = childCount,
                Visible = visibleDesignators.Contains(root),
                Actionable = root is not Designator_Dropdown,
                SupportsCellApplication = root is not Designator_Dropdown,
                SupportsRectangleApplication = ResolveSupportsRectangleApplication(root)
            });

            if (root is not Designator_Dropdown dropdownWithChildren || childCount == 0)
                continue;

            var childKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            var childIndex = 0;
            foreach (var child in dropdownWithChildren.Elements ?? [])
            {
                if (child == null)
                    continue;

                childIndex++;
                var childKey = CreateUniqueKey(childKeys, BuildStableDesignatorKey(child));
                results.Add(new ArchitectDesignatorDescriptor
                {
                    Category = category,
                    Designator = child,
                    ContainerDesignator = dropdownWithChildren,
                    Id = ArchitectDesignatorIds.CreateDropdownChildDesignatorId(category.defName, rootKey, childKey),
                    CategoryId = ArchitectDesignatorIds.CreateCategoryId(category.defName),
                    ParentId = rootId,
                    Kind = ResolveDesignatorKind(child),
                    ApplicationKind = ResolveDesignatorApplicationKind(child),
                    Index = rootIndex,
                    ChildIndex = childIndex,
                    Visible = visibleDesignators.Contains(child),
                    Actionable = true,
                    SupportsCellApplication = true,
                    SupportsRectangleApplication = ResolveSupportsRectangleApplication(child)
                });
            }
        }

        return results;
    }

    private static string CreateUniqueKey(Dictionary<string, int> counts, string baseKey)
    {
        if (!counts.TryGetValue(baseKey, out var count))
        {
            counts[baseKey] = 1;
            return baseKey;
        }

        count++;
        counts[baseKey] = count;
        return baseKey + "-" + count.ToString(CultureInfo.InvariantCulture);
    }

    private static string BuildStableDesignatorKey(Designator designator)
    {
        if (designator is Designator_Build build && !string.IsNullOrWhiteSpace(build.PlacingDef?.defName))
            return "build-" + build.PlacingDef.defName;

        // A dropdown's label is the label of its active child, which changes when another child is applied. Its
        // children share one dropdown group def, and that name stays the same.
        if (designator is Designator_Dropdown dropdown)
        {
            var groupDefName = dropdown.Elements?
                .OfType<Designator_Build>()
                .Select(child => child.PlacingDef?.designatorDropdown?.defName)
                .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));
            return "dropdown-" + (groupDefName ?? BuildStableDesignatorLabelKey(designator));
        }

        return BuildStableDesignatorLabelKey(designator);
    }

    // Labels are translated, so a key from a label differs between languages. The tutor tag and the type name do not.
    // Two designators of one type in a category get a numeric suffix in category order.
    private static string BuildStableDesignatorLabelKey(Designator designator)
    {
        if (!string.IsNullOrWhiteSpace(designator.HighlightTag))
            return "highlight-" + designator.HighlightTag;

        return "type-" + designator.GetType().Name;
    }

    private static string ResolveDesignatorKind(Designator designator)
    {
        return designator switch
        {
            Designator_Dropdown => "dropdown",
            Designator_Build => "build",
            _ => "designator"
        };
    }

    private static string ResolveDesignatorApplicationKind(Designator designator)
    {
        if (designator is Designator_Build)
            return "build";

        var typeName = designator.GetType().Name;
        if (typeName.StartsWith("Designator_Zone", StringComparison.Ordinal))
            return "zone";
        if (typeName.StartsWith("Designator_Area", StringComparison.Ordinal))
            return "area";

        return "designation";
    }

    private static bool ResolveSupportsRectangleApplication(Designator designator)
    {
        if (designator is Designator_Dropdown)
            return false;

        // The game drags a build designator only when its def has a draw style category, such as walls or floors.
        // Other buildings, for example a 1x2 bed, are placed one per click. A rectangle would use each cell as the
        // anchor of an overlapping building.
        if (designator is Designator_Build)
        {
            try
            {
                return designator.DrawStyleCategory != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        if (designator.DragDrawMeasurements)
            return true;

        return ResolveDesignatorApplicationKind(designator) is "zone" or "area";
    }

    // The game selects a dropdown child, not the dropdown, so the dropdown of a selected child is looked up.
    private static Designator_Dropdown FindContainingDropdown(Designator designator)
    {
        if (designator is Designator_Dropdown)
            return null;

        foreach (var category in DefDatabase<DesignationCategoryDef>.AllDefsListForReading)
        {
            foreach (var dropdown in category?.AllResolvedAndIdeoDesignators?.OfType<Designator_Dropdown>() ?? [])
            {
                if (dropdown.Elements?.Contains(designator) == true)
                    return dropdown;
            }
        }

        return null;
    }

    private static ArchitectSelectionState CaptureSelectionState()
    {
        var manager = TryGetDesignatorManager();
        var selectedDesignator = manager?.SelectedDesignator;
        var selectedRoot = selectedDesignator == null ? null : FindContainingDropdown(selectedDesignator) ?? selectedDesignator;
        var selectedAction = selectedDesignator is Designator_Dropdown dropdown && dropdown.activeDesignator != null
            ? dropdown.activeDesignator
            : selectedDesignator;

        return new ArchitectSelectionState
        {
            SelectedRootDesignator = selectedRoot,
            SelectedActionDesignator = selectedAction
        };
    }

    private static object CreateDesignatorStatePayload(IEnumerable<ArchitectDesignatorDescriptor> knownDesignators = null, ArchitectSelectionState selectionState = null)
    {
        var descriptors = knownDesignators?.ToList() ?? GetAllDesignatorDescriptors();
        var currentSelection = selectionState ?? CaptureSelectionState();
        ArchitectDesignatorDescriptor selected = null;
        ArchitectDesignatorDescriptor selectedContainer = null;

        foreach (var descriptor in descriptors)
        {
            if (selected == null && IsSelectedDescriptor(descriptor, currentSelection))
                selected = descriptor;

            if (selectedContainer == null && IsSelectedContainerDescriptor(descriptor, currentSelection))
                selectedContainer = descriptor;

            if (selected != null && selectedContainer != null)
                break;
        }

        var selectedRoot = currentSelection.SelectedRootDesignator;
        return new
        {
            hasSelection = selectedRoot != null,
            selectedDesignatorId = selected?.Id,
            selectedDesignator = selected == null ? null : DescribeDesignator(selected, currentSelection),
            selectedContainerDesignatorId = selectedContainer?.Id,
            selectedContainerDesignator = selectedContainer == null ? null : DescribeDesignator(selectedContainer, currentSelection),
            selectedAllowedArea = DescribeArea(Designator_AreaAllowed.SelectedArea),
            unmappedSelectedDesignator = selected == null && selectedRoot != null ? DescribeUnmappedSelectedDesignator(selectedRoot) : null
        };
    }

    private static bool IsSelectedDescriptor(ArchitectDesignatorDescriptor descriptor, ArchitectSelectionState selectionState)
    {
        if (descriptor.ContainerDesignator != null)
        {
            return ReferenceEquals(selectionState.SelectedRootDesignator, descriptor.ContainerDesignator)
                && ReferenceEquals(selectionState.SelectedActionDesignator, descriptor.Designator);
        }

        return ReferenceEquals(selectionState.SelectedActionDesignator, descriptor.Designator);
    }

    private static bool IsSelectedContainerDescriptor(ArchitectDesignatorDescriptor descriptor, ArchitectSelectionState selectionState)
    {
        return ReferenceEquals(selectionState.SelectedRootDesignator, descriptor.Designator);
    }

    private static object DescribeCategory(ArchitectCategoryDescriptor category)
    {
        return new
        {
            id = category.Id,
            categoryDefName = category.Definition.defName,
            label = category.Definition.LabelCap.ToString(),
            visible = category.Visible,
            order = category.Definition.order,
            preferredColumn = category.Definition.preferredColumn,
            showPowerGrid = category.Definition.showPowerGrid,
            designatorCount = category.Designators.Count(designator => designator.ParentId == null),
            actionableDesignatorCount = category.Designators.Count(designator => designator.Actionable),
            dropdownCount = category.Designators.Count(designator => designator.Kind == "dropdown"),
            buildDesignatorCount = category.Designators.Count(designator => designator.Kind == "build")
        };
    }

    private static object DescribeDesignator(ArchitectDesignatorDescriptor descriptor, ArchitectSelectionState selectionState)
    {
        var build = descriptor.Designator as Designator_Build;
        var activeChildId = descriptor.Designator is Designator_Dropdown dropdown
            ? ResolveActiveDropdownChildId(descriptor, dropdown)
            : null;

        return new
        {
            id = descriptor.Id,
            parentId = descriptor.ParentId,
            categoryId = descriptor.CategoryId,
            categoryDefName = descriptor.Category.defName,
            categoryLabel = descriptor.Category.LabelCap.ToString(),
            kind = descriptor.Kind,
            applicationKind = descriptor.ApplicationKind,
            actionable = descriptor.Actionable,
            supportsCellApplication = descriptor.SupportsCellApplication,
            supportsRectangleApplication = descriptor.SupportsRectangleApplication,
            dragDrawMeasurements = descriptor.Designator.DragDrawMeasurements,
            drawStyleCategoryDefName = descriptor.Designator.DrawStyleCategory?.defName,
            visible = descriptor.Visible,
            selected = IsSelectedDescriptor(descriptor, selectionState),
            selectedContainer = IsSelectedContainerDescriptor(descriptor, selectionState),
            index = descriptor.Index,
            childIndex = descriptor.ChildIndex,
            childCount = descriptor.ChildCount,
            label = descriptor.Designator.Label,
            description = descriptor.Designator.Desc,
            className = descriptor.Designator.GetType().FullName ?? descriptor.Designator.GetType().Name,
            highlightTag = descriptor.Designator.HighlightTag,
            hotKey = descriptor.Designator.hotKey?.defName,
            designationDefName = descriptor.Designator.Designation?.defName,
            buildableDefName = build?.PlacingDef?.defName,
            buildableLabel = build?.PlacingDef?.LabelCap.ToString(),
            stuffDefName = build?.StuffDef?.defName,
            zoneTypeName = descriptor.Designator is Designator_ZoneAdd zoneAdd && zoneAdd.zoneTypeToPlace != null
                ? zoneAdd.zoneTypeToPlace.FullName ?? zoneAdd.zoneTypeToPlace.Name
                : null,
            selectedZone = descriptor.Designator is Designator_ZoneAdd activeZoneAdd
                ? DescribeZone(activeZoneAdd.SelectedZone)
                : null,
            selectedAllowedArea = descriptor.ApplicationKind == "area"
                ? DescribeArea(Designator_AreaAllowed.SelectedArea)
                : null,
            dropdownActiveChildId = activeChildId
        };
    }

    private static string ResolveActiveDropdownChildId(ArchitectDesignatorDescriptor parentDescriptor, Designator_Dropdown dropdown)
    {
        var activeChild = dropdown.activeDesignator;
        if (activeChild == null)
            return string.Empty;

        return GetAllDesignatorDescriptors()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.ParentId, parentDescriptor.Id, StringComparison.Ordinal)
                && ReferenceEquals(candidate.Designator, activeChild))
            ?.Id ?? string.Empty;
    }

    private static object DescribeUnmappedSelectedDesignator(Designator designator)
    {
        return new
        {
            label = designator.Label,
            className = designator.GetType().FullName ?? designator.GetType().Name,
            highlightTag = designator.HighlightTag,
            designationDefName = designator.Designation?.defName
        };
    }

    private static bool TryCreateCellSearchCriteria(
        Map map,
        int width,
        int height,
        string footprintAnchor,
        bool requireWalkable,
        bool requireStandable,
        bool requireNotFogged,
        bool requireNoImpassableThings,
        string reachablePawnName,
        string reachablePawnId,
        string designatorId,
        out CellSearchCriteria criteria,
        out string error)
    {
        criteria = null;
        error = string.Empty;

        if (width <= 0 || height <= 0)
        {
            error = "Width and height must be positive.";
            return false;
        }

        if (!TryNormalizeFootprintAnchor(footprintAnchor, out var normalizedAnchor, out error))
            return false;

        Pawn reachablePawn = null;
        if (!string.IsNullOrWhiteSpace(reachablePawnName) || !string.IsNullOrWhiteSpace(reachablePawnId))
        {
            try
            {
                reachablePawn = RimWorldState.ResolveCurrentMapPawn(reachablePawnName, reachablePawnId);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        ArchitectDesignatorDescriptor designatorDescriptor = null;
        if (!string.IsNullOrWhiteSpace(designatorId))
        {
            if (!TryResolveDesignator(designatorId, out designatorDescriptor, out error))
                return false;
            if (!designatorDescriptor.Actionable || !designatorDescriptor.SupportsCellApplication)
            {
                error = $"Architect designator '{designatorId}' does not support direct cell validation.";
                return false;
            }
        }

        criteria = new CellSearchCriteria
        {
            Width = width,
            Height = height,
            FootprintAnchor = normalizedAnchor,
            RequireWalkable = requireWalkable,
            RequireStandable = requireStandable,
            RequireNotFogged = requireNotFogged,
            RequireNoImpassableThings = requireNoImpassableThings,
            ReachablePawn = reachablePawn,
            ReachablePawnName = reachablePawnName,
            ReachablePawnId = reachablePawnId,
            DesignatorDescriptor = designatorDescriptor
        };
        return true;
    }

    private static bool TryNormalizeFootprintAnchor(string footprintAnchor, out string normalizedAnchor, out string error)
    {
        error = string.Empty;
        normalizedAnchor = "top_left";
        if (string.IsNullOrWhiteSpace(footprintAnchor))
            return true;

        var trimmed = footprintAnchor.Trim();
        if (string.Equals(trimmed, "top_left", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "top-left", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "origin", StringComparison.OrdinalIgnoreCase))
        {
            normalizedAnchor = "top_left";
            return true;
        }

        if (string.Equals(trimmed, "center", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "centre", StringComparison.OrdinalIgnoreCase))
        {
            normalizedAnchor = "center";
            return true;
        }

        error = $"Unsupported footprintAnchor '{footprintAnchor}'. Use 'top_left' or 'center'.";
        return false;
    }

    private static bool CellSatisfiesCriteria(Map map, IntVec3 anchorCell, CellSearchCriteria criteria)
    {
        var footprintOrigin = GetFootprintOrigin(anchorCell, criteria.Width, criteria.Height, criteria.FootprintAnchor);
        if (criteria.ReachablePawn != null)
        {
            var traverseParms = TraverseParms.For(criteria.ReachablePawn);
            if (!map.reachability.CanReach(criteria.ReachablePawn.Position, anchorCell, PathEndMode.OnCell, traverseParms))
                return false;
        }

        foreach (var footprintCell in EnumerateCells(footprintOrigin.x, footprintOrigin.z, criteria.Width, criteria.Height))
        {
            if (!footprintCell.InBounds(map))
                return false;
            if (criteria.RequireNotFogged && footprintCell.Fogged(map))
                return false;
            if (criteria.RequireWalkable && !footprintCell.Walkable(map))
                return false;
            if (criteria.RequireStandable && !footprintCell.Standable(map))
                return false;
            if (criteria.RequireNoImpassableThings && footprintCell.Impassable(map))
                return false;

            if (criteria.DesignatorDescriptor != null)
            {
                var report = criteria.DesignatorDescriptor.Designator.CanDesignateCell(footprintCell);
                if (!report.Accepted)
                    return false;
            }
        }

        return true;
    }

    private static IntVec3 GetFootprintOrigin(IntVec3 anchorCell, int width, int height, string footprintAnchor)
    {
        if (string.Equals(footprintAnchor, "center", StringComparison.Ordinal))
        {
            return new IntVec3(
                anchorCell.x - (width / 2),
                0,
                anchorCell.z - (height / 2));
        }

        return anchorCell;
    }

    private static object CreateFootprintPayload(IntVec3 anchorCell, int width, int height, string footprintAnchor)
    {
        var origin = GetFootprintOrigin(anchorCell, width, height, footprintAnchor);
        var cells = EnumerateCells(origin.x, origin.z, width, height)
            .Select(ToCellPayload)
            .ToList();

        return new
        {
            anchor = ToCellPayload(anchorCell),
            anchorMode = footprintAnchor,
            origin = ToCellPayload(origin),
            width,
            height,
            cellCount = cells.Count,
            cells
        };
    }

    private static object CreateCellSearchCriteriaPayload(CellSearchCriteria criteria)
    {
        return new
        {
            width = criteria.Width,
            height = criteria.Height,
            footprintAnchor = criteria.FootprintAnchor,
            requireWalkable = criteria.RequireWalkable,
            requireStandable = criteria.RequireStandable,
            requireNotFogged = criteria.RequireNotFogged,
            requireNoImpassableThings = criteria.RequireNoImpassableThings,
            reachablePawnName = criteria.ReachablePawnName,
            reachablePawnId = criteria.ReachablePawnId,
            designator = criteria.DesignatorDescriptor == null
                ? null
                : new
                {
                    id = criteria.DesignatorDescriptor.Id,
                    label = criteria.DesignatorDescriptor.Designator.Label,
                    className = criteria.DesignatorDescriptor.Designator.GetType().FullName ?? criteria.DesignatorDescriptor.Designator.GetType().Name,
                    applicationKind = criteria.DesignatorDescriptor.ApplicationKind
                }
        };
    }

    private static IEnumerable<IntVec3> EnumerateCells(int x, int z, int width, int height)
    {
        for (var offsetZ = 0; offsetZ < height; offsetZ++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
                yield return new IntVec3(x + offsetX, 0, z + offsetZ);
        }
    }

    private static object ToCellPayload(IntVec3 cell)
    {
        return new
        {
            x = cell.x,
            z = cell.z
        };
    }

    // Odyssey: the vacuum of a cell on a space map, 0 for air and 1 for open space. Null when the map has no vacuum.
    private static float? ReadVacuum(Map map, IntVec3 cell)
    {
        if (!ModsConfig.OdysseyActive)
            return null;

        var vacuum = cell.GetVacuum(map);
        return vacuum > 0f ? (float)Math.Round(vacuum, 3) : null;
    }

    private static object CreateCellInfoPayload(Map map, IntVec3 cell)
    {
        var things = map.thingGrid.ThingsListAt(cell)
            .Where(thing => thing != null)
            .ToList();
        var designations = map.designationManager.AllDesignationsAt(cell)
            .Where(designation => designation != null)
            .ToList();
        var blueprintBuildDefs = things
            .OfType<Blueprint_Build>()
            .Select(blueprint => blueprint.BuildDef?.defName)
            .Where(defName => string.IsNullOrWhiteSpace(defName) == false)
            .Distinct()
            .OrderBy(defName => defName, StringComparer.Ordinal)
            .ToList();
        var frameBuildDefs = things
            .OfType<Frame>()
            .Select(frame => frame.BuildDef?.defName)
            .Where(defName => string.IsNullOrWhiteSpace(defName) == false)
            .Distinct()
            .OrderBy(defName => defName, StringComparer.Ordinal)
            .ToList();
        var solidThingDefs = things
            .Where(thing => thing is not Blueprint && thing is not Frame)
            .Select(thing => thing.def?.defName)
            .Where(defName => string.IsNullOrWhiteSpace(defName) == false)
            .Distinct()
            .OrderBy(defName => defName, StringComparer.Ordinal)
            .ToList();
        var zone = map.zoneManager?.ZoneAt(cell);
        var areas = map.areaManager?.AllAreas
            ?.Where(area => area != null && area[cell])
            .OrderBy(area => area.ListPriority)
            .ThenBy(area => area.Label, StringComparer.Ordinal)
            .ToList() ?? [];

        return new
        {
            x = cell.x,
            z = cell.z,
            terrainDefName = map.terrainGrid.TerrainAt(cell)?.defName,
            underTerrainDefName = map.terrainGrid.UnderTerrainAt(cell)?.defName,
            foundationDefName = map.terrainGrid.FoundationAt(cell)?.defName,
            polluted = ModsConfig.BiotechActive ? cell.IsPolluted(map) : (bool?)null,
            vacuum = ReadVacuum(map, cell),
            roofDefName = map.roofGrid.RoofAt(cell)?.defName,
            fogged = cell.Fogged(map),
            walkable = cell.Walkable(map),
            thingCount = things.Count,
            designationCount = designations.Count,
            blueprintBuildDefs,
            frameBuildDefs,
            solidThingDefs,
            zone = DescribeZone(zone),
            plan = DescribePlanReference(map, cell),
            areaCount = areas.Count,
            areas = areas.Select(DescribeArea).ToList(),
            things = things.Select(DescribeThingAtCell).ToList(),
            designations = designations.Select(DescribeDesignationAtCell).ToList()
        };
    }

    private static object DescribeZone(Zone zone)
    {
        if (zone == null)
            return null;

        return new
        {
            id = zone.GetUniqueLoadID(),
            label = zone.RenamableLabel,
            baseLabel = zone.BaseLabel,
            inspectLabel = zone.InspectLabel,
            className = zone.GetType().FullName ?? zone.GetType().Name,
            cellCount = zone.CellCount,
            hidden = zone.Hidden,
            position = new
            {
                x = zone.Position.x,
                z = zone.Position.z
            }
        };
    }

    private static object DescribeArea(Area area)
    {
        if (area == null)
            return null;

        return new
        {
            id = area.GetUniqueLoadID(),
            label = area.Label,
            baseLabel = area.BaseLabel,
            renamableLabel = area.RenamableLabel,
            className = area.GetType().FullName ?? area.GetType().Name,
            cellCount = area.TrueCount,
            listPriority = area.ListPriority,
            mutable = area.Mutable,
            assignableAsAllowed = area.AssignableAsAllowed()
        };
    }

    private static object DescribeThingAtCell(Thing thing)
    {
        var blueprint = thing as Blueprint_Build;
        var frame = thing as Frame;
        return new
        {
            defName = thing.def?.defName,
            label = thing.LabelCap.ToString(),
            className = thing.GetType().FullName ?? thing.GetType().Name,
            stuffDefName = thing.Stuff?.defName,
            isBlueprint = thing is Blueprint,
            isBlueprintBuild = blueprint != null,
            blueprintBuildDefName = blueprint?.BuildDef?.defName,
            isFrame = frame != null,
            frameBuildDefName = frame?.BuildDef?.defName,
            rotation = thing.def?.rotatable == true ? DescribeRotation(thing.Rotation) : null,
            hitPoints = thing.HitPoints,
            forbidden = thing.TryGetComp<CompForbiddable>()?.Forbidden,
            door = RimWorldBuildings.DescribeDoor(thing)
        };
    }

    private static object DescribeDesignationAtCell(Designation designation)
    {
        return new
        {
            defName = designation.def?.defName,
            targetCell = designation.target.Cell.IsValid
                ? new { x = designation.target.Cell.x, z = designation.target.Cell.z }
                : null,
            targetThingDefName = designation.target.HasThing ? designation.target.Thing?.def?.defName : null
        };
    }

    private static bool TryGetMapContext(out Map map, out string error)
    {
        map = null;
        error = string.Empty;

        if (Current.Game == null)
        {
            error = "No game is currently loaded.";
            return false;
        }

        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
        {
            error = "Architect tools require an active map.";
            return false;
        }

        map = Find.CurrentMap;
        return true;
    }

    private static DesignatorManager TryGetDesignatorManager()
    {
        if (!TryGetMapContext(out _, out _))
            return null;

        try
        {
            return Find.DesignatorManager;
        }
        catch
        {
            return null;
        }
    }
}
