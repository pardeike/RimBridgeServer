using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimBridgeServer;

// World map selection. A tile picker, for example the Odyssey gravship destination, confirms the selected tile with its
// Next button, which rimworld/get_ui_layout lists on the tile_picker surface.
internal static class RimWorldWorld
{
    public static object SelectWorldTileResponse(string tile, bool selectObject)
    {
        if (Current.Game == null || Find.World == null)
            return new { success = false, message = "No game is currently loaded." };

        PlanetTile target;
        if (string.IsNullOrWhiteSpace(tile))
        {
            var map = Find.CurrentMap;
            if (map == null)
                return new { success = false, message = "Pass a tile, because there is no current map whose tile could be used." };
            target = map.Tile;
        }
        else if (!PlanetTile.TryParse(tile.Trim(), out target) || !target.Valid)
        {
            return new { success = false, message = $"'{tile}' is not a world tile. Pass a tile as the game writes it, for example selection.currentMapTile from an earlier reply of this tool." };
        }

        // The camera jump sets PlanetLayer.Selected, which resets the world selection, so it comes first.
        CameraJumper.TryShowWorld();
        Find.WorldCameraDriver.JumpTo(target);
        var objects = Find.WorldObjects.ObjectsAt(target).ToList();
        Find.WorldSelector.ClearSelection();
        var objectToSelect = selectObject ? objects.FirstOrDefault(worldObject => worldObject.SelectableNow) : null;
        if (objectToSelect != null)
            Find.WorldSelector.Select(objectToSelect, playSound: false);
        else
            Find.WorldInterface.SelectedTile = target;

        return new
        {
            success = true,
            tile = target.ToString(),
            selectedObject = objectToSelect == null ? null : DescribeWorldObject(objectToSelect),
            objectsAtTile = objects.Select(DescribeWorldObject).ToList(),
            tilePickerActive = Find.TilePicker?.Active ?? false,
            selection = DescribeSelection()
        };
    }

    public static object DescribeSelection()
    {
        if (Current.Game == null || Find.World == null)
            return null;

        var selectedTile = Find.WorldInterface.SelectedTile;
        return new
        {
            selectedTile = selectedTile.Valid ? selectedTile.ToString() : null,
            selectedObjects = Find.WorldSelector.SelectedObjects.Select(DescribeWorldObject).ToList(),
            currentMapTile = Find.CurrentMap == null ? null : Find.CurrentMap.Tile.ToString(),
            tilePickerActive = Find.TilePicker?.Active ?? false
        };
    }

    private static object DescribeWorldObject(WorldObject worldObject)
    {
        return new
        {
            id = worldObject.GetUniqueLoadID(),
            defName = worldObject.def?.defName,
            label = worldObject.LabelCap.ToString(),
            faction = worldObject.Faction?.Name,
            tile = worldObject.Tile.ToString()
        };
    }
}
