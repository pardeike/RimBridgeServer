using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace RimBridgeServer.LiveSmoke;

internal static partial class SmokeScenarioCatalog
{
    public const string MultiplayerHostSessionScenarioName = "multiplayer-host-session";
    private const string StockpileDesignatorId = "architect-designator:zone:highlight-designator-zoneaddstockpile-resources";
    private const string AllowedAreaExpandDesignatorId = "architect-designator:zone:highlight-designator-areaallowedexpand";

    private static IEnumerable<KeyValuePair<string, SmokeScenarioDefinition>> MultiplayerScenarios()
    {
        yield return new(MultiplayerHostSessionScenarioName, new SmokeScenarioDefinition
        {
            Name = MultiplayerHostSessionScenarioName,
            Description = "Needs the Multiplayer mod and the Multiplayer companion. Host a local session with dev mode and drive the tools that Multiplayer turns into commands: a stockpile, an explicit zone target, a new allowed area with a label, an area clear, a spawn, a map-target debug action, the draft toggle and the clock. Each tool must report the result after its command ran. Tick stepping must refuse. The session must not desync. Leave the session at the end.",
            RunAsync = RunMultiplayerHostSessionAsync
        });
    }

    private static async Task RunMultiplayerHostSessionAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("multiplayer.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"multiplayer.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        var status = await context.CallGameToolAsync(Step("status"), "multiplayer/status", new { }, cancellationToken);
        if (!status.Success || JsonNodeHelpers.ReadBoolean(status.StructuredContent, "available") != true)
        {
            context.Note("The Multiplayer mod or its companion is not installed, so the session checks did not run.");
            return;
        }

        if (JsonNodeHelpers.ReadBoolean(status.StructuredContent, "sessionActive") != true)
        {
            await CallAsync("host", "multiplayer/host_local", new { username = "SmokeHost", devMode = true }, "Hosting a local Multiplayer session");
            for (var attempt = 0; attempt < 100 && JsonNodeHelpers.ReadBoolean(status.StructuredContent, "hostReady") != true; attempt++)
            {
                await Task.Delay(200, cancellationToken);
                status = await context.CallGameToolAsync(Step("host_status"), "multiplayer/status", new { }, cancellationToken);
            }

            if (JsonNodeHelpers.ReadBoolean(status.StructuredContent, "hostReady") != true)
                throw new InvalidOperationException($"The local Multiplayer host did not get ready: {status.StructuredContent?.ToJsonString()}");

            // Multiplayer reloads the game to host it. Its Map.Biome read then fails in a post-long-event action.
            await Task.Delay(500, cancellationToken);
            await AcknowledgeAttentionAsync(context, Step("host_attention"), "Could not execute post-long-event action", cancellationToken);
        }

        try
        {
            var bridge = await CallAsync("bridge_status", "rimbridge/get_bridge_status", new { }, "Reading the bridge status");
            if (JsonNodeHelpers.ReadBoolean(bridge, "multiplayer", "inSession") != true)
                throw new InvalidOperationException($"The bridge must see the Multiplayer session: {JsonNodeHelpers.GetPath(bridge, "multiplayer")?.ToJsonString()}");

            var colonist = JsonNodeHelpers.ReadArray(await CallAsync("colonists", "rimworld/list_colonists", new { }, "Listing colonists"), "colonists").First();
            var pawnName = ReadRequiredString(colonist, "name");
            var x = (int)(JsonNodeHelpers.ReadDouble(colonist, "position", "x") ?? 0) + 3;
            var z = (int)(JsonNodeHelpers.ReadDouble(colonist, "position", "z") ?? 0) + 2;

            // Issue #36: the designator call is a command. The result must count the zone cells after it ran.
            var stockpile = await CallAsync("stockpile", "rimworld/apply_architect_designator", new { designatorId = StockpileDesignatorId, x, z, width = 3, height = 3, keepSelected = false }, "Placing a stockpile in the session");
            var accepted = JsonNodeHelpers.ReadDouble(stockpile, "acceptedCellCount") ?? 0;
            if (accepted <= 0 || JsonNodeHelpers.ReadDouble(stockpile, "zonedCellCount") != accepted || JsonNodeHelpers.ReadBoolean(stockpile, "zone", "created") != true)
                throw new InvalidOperationException($"The stockpile result must count every accepted cell in a new zone: {stockpile?.ToJsonString()}");
            var zoneId = ReadRequiredString(stockpile, "zone", "id");
            var zoneCells = JsonNodeHelpers.ReadDouble(stockpile, "zone", "cellCount") ?? 0;

            await CallAsync("zone_target", "rimworld/set_zone_target", new { designatorId = StockpileDesignatorId, zoneId }, "Choosing the stockpile as zone target");
            var grown = await CallAsync("zone_grow", "rimworld/apply_architect_designator", new { designatorId = StockpileDesignatorId, x = x + 3, z, width = 2, height = 3, keepSelected = false }, "Growing the stockpile");
            if (ReadRequiredString(grown, "zone", "id") != zoneId || (JsonNodeHelpers.ReadDouble(grown, "zone", "cellCount") ?? 0) <= zoneCells || JsonNodeHelpers.ReadBoolean(grown, "zone", "created") == true)
                throw new InvalidOperationException($"The zone target must grow the stockpile '{zoneId}': {grown?.ToJsonString()}");

            // TryMakeNewAllowed returns false in a session. The new area and its label follow as two commands.
            var area = await CallAsync("area", "rimworld/create_allowed_area", new { label = "Smoke area" }, "Creating an allowed area");
            if (JsonNodeHelpers.ReadString(area, "area", "label") != "Smoke area")
                throw new InvalidOperationException($"The new allowed area must have its label: {area?.ToJsonString()}");
            var areaId = ReadRequiredString(area, "area", "id");
            await CallAsync("area_paint", "rimworld/apply_architect_designator", new { designatorId = AllowedAreaExpandDesignatorId, x = x - 6, z, width = 3, height = 3, keepSelected = false }, "Painting the allowed area");
            var cleared = await CallAsync("area_clear", "rimworld/clear_area", new { areaId }, "Clearing the allowed area");
            if ((JsonNodeHelpers.ReadDouble(cleared, "previousCellCount") ?? 0) <= 0 || JsonNodeHelpers.ReadDouble(cleared, "area", "cellCount") != 0)
                throw new InvalidOperationException($"clear_area must clear the painted cells: {cleared?.ToJsonString()}");

            // A bridge sync method spawns the steel. A map-target debug action then destroys it through Enter.
            var steelX = x - 3;
            var steelZ = z - 3;
            var spawned = await CallAsync("spawn", "rimworld/spawn_thing", new { defName = "Steel", x = steelX, z = steelZ, stackCount = 25 }, "Spawning steel");
            ReadRequiredString(spawned, "thingId");
            await CallAsync("destroy", "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", x = steelX, z = steelZ }, "Destroying the steel with a debug tool");
            var cell = await CallAsync("steel_cell", "rimworld/get_cell_info", new { x = steelX, z = steelZ }, "Reading the steel cell");
            if (JsonNodeHelpers.ReadArray(cell, "cell", "things").Any(thing => JsonNodeHelpers.ReadString(thing, "defName") == "Steel"))
                throw new InvalidOperationException($"The debug tool must destroy the steel: {cell?.ToJsonString()}");

            foreach (var drafted in new[] { true, false })
            {
                var draft = await CallAsync("draft", "rimworld/set_draft", new { pawnName, drafted }, "Changing the draft");
                if (JsonNodeHelpers.ReadBoolean(draft, "drafted") != drafted)
                    throw new InvalidOperationException($"set_draft must report the draft after its command ran: {draft?.ToJsonString()}");
            }

            var played = await CallAsync("play_for", "rimworld/play_for", new { durationMs = 1000, speed = "Fast" }, "Playing through the Multiplayer clock");
            if ((JsonNodeHelpers.ReadDouble(played, "advancedTicks") ?? 0) <= 0 || JsonNodeHelpers.ReadBoolean(played, "paused") != true)
                throw new InvalidOperationException($"play_for must advance and pause the Multiplayer clock: {played?.ToJsonString()}");
            await ExpectRefusalAsync(context, Step("step"), "rimworld/step_game_ticks", new { ticks = 5, pauseFirst = true }, "play_for", cancellationToken);

            var session = await CallAsync("final_status", "multiplayer/status", new { }, "Reading the session status");
            if (JsonNodeHelpers.ReadBoolean(session, "desynced") != false)
                throw new InvalidOperationException($"The session must not desync: {session?.ToJsonString()}");
            context.Note($"Session checks passed at tick {JsonNodeHelpers.ReadDouble(session, "worldTicks")}.");
        }
        finally
        {
            // Later scenarios need a single-player game. go_to_main_menu leaves through Multiplayer's cleanup.
            await context.CallGameToolAsync(Step("leave"), "rimworld/go_to_main_menu", new { }, cancellationToken);
            await context.WaitForLongEventIdleAsync("multiplayer.leave_wait", cancellationToken);
        }
    }
}
