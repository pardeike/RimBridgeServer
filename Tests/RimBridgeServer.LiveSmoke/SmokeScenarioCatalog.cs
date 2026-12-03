using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace RimBridgeServer.LiveSmoke;

internal delegate Task SmokeScenarioRunner(SmokeScenarioContext context, CancellationToken cancellationToken);

internal sealed class SmokeScenarioDefinition
{
    public required string Name { get; init; }

    public required string Description { get; init; }

    public required SmokeScenarioRunner RunAsync { get; init; }
}

internal static partial class SmokeScenarioCatalog
{
    public const string DebugGameLoadScenarioName = "debug-game-load";
    public const string DebugGamePauseOnLoadScenarioName = "debug-game-pause-on-load";
    public const string ContextMenuCancelRoundTripScenarioName = "context-menu-cancel-roundtrip";
    public const string DebugActionDiscoveryScenarioName = "debug-action-discovery";
    public const string DebugActionMapTargetScenarioName = "debug-action-map-target";
    public const string DebugActionPawnTargetScenarioName = "debug-action-pawn-target";
    public const string ArchitectFloorDropdownScenarioName = "architect-floor-dropdown";
    public const string ArchitectStatefulTargetingScenarioName = "architect-stateful-targeting";
    public const string ArchitectWallPlacementScenarioName = "architect-wall-placement";
    public const string ArchitectZoneAreaDragScenarioName = "architect-zone-area-drag";
    public const string ScreenTargetClickRoundTripScenarioName = "screen-target-click-roundtrip";
    public const string ScreenTargetClipScenarioName = "screen-target-clip";
    public const string ScriptColonistPrisonScenarioName = "script-colonist-prison";
    public const string ScriptWallSequenceScenarioName = "script-wall-sequence";
    public const string SelectionRoundTripScenarioName = "selection-roundtrip";
    public const string SemanticDiagnosticsRoundTripScenarioName = "semantic-diagnostics-roundtrip";
    public const string ModConfigurationRoundTripScenarioName = "mod-configuration-roundtrip";
    public const string TimeSpeedBoostRoundTripScenarioName = "time-speed-boost-roundtrip";
    public const string CameraZoomExtensionRoundTripScenarioName = "camera-zoom-extension-roundtrip";
    public const string MainTabNavigationScenarioName = "main-tab-navigation";
    public const string UiLayoutRoundTripScenarioName = "ui-layout-roundtrip";
    public const string SaveLoadRoundTripScenarioName = "save-load-roundtrip";
    public const string SaveModCompatibilityGuardScenarioName = "save-mod-compatibility-guard";
    public const string SaveModCompatibilityOverrideScenarioName = "save-mod-compatibility-override";
    public const string ScreenshotCaptureScenarioName = "screenshot-capture";
    public const string CameraStateWithoutMapScenarioName = "camera-state-without-map";
    public const string MissingMapTargetScenarioName = "missing-map-target";
    public const string ArchitectSingleCellZoneScenarioName = "architect-single-cell-zone";
    public const string MapLeftClickSelectionScenarioName = "map-left-click-selection";
    public const string MapShiftRightClickQueueScenarioName = "map-shift-right-click-queue";
    public const string UltrafastBoostOptInScenarioName = "ultrafast-boost-opt-in";
    public const string WorldMainTabScenarioName = "world-main-tab";
    public const string RepeatedRowClickScenarioName = "repeated-row-click";
    public const string PawnAndPowerDetailsScenarioName = "pawn-and-power-details";
    public const string SpawnPawnScenarioName = "spawn-pawn";
    public const string ListPawnsScenarioName = "list-pawns";
    public const string ListBuildingsScenarioName = "list-buildings";
    public const string DoorStateScenarioName = "door-state";
    public const string MapSummaryScenarioName = "map-summary";
    public const string UiLayoutListingScenarioName = "ui-layout-listing";
    public const string DlcPawnStatesScenarioName = "dlc-pawn-states";
    private const string SaveLoadRoundTripSaveName = "rimbridge_live_smoke_save_load_roundtrip";
    private const string SaveModCompatibilityFixtureName = "rimbridge_live_smoke_missing_mod_guard";
    private const string SaveModCompatibilityOverrideFixtureName = "rimbridge_live_smoke_missing_mod_override";
    private const string SaveModCompatibilitySteamFixtureName = "rimbridge_live_smoke_steam_mod_identity";
    private const string SaveModCompatibilityMissingPackageId = "rimbridge.live-smoke.missing-mod";
    private const string SaveModCompatibilityMissingModName = "RimBridge Live Smoke Missing Mod";
    private const string RimBridgePackageId = "brrainz.rimbridgeserver";
    private const string RimBridgeSteamPackageId = "brrainz.rimbridgeserver_steam";

    private static readonly IReadOnlyDictionary<string, SmokeScenarioDefinition> Definitions = WithRegressionScenarios(CoreDefinitions);

    private static IReadOnlyDictionary<string, SmokeScenarioDefinition> WithRegressionScenarios(Dictionary<string, SmokeScenarioDefinition> definitions)
    {
        foreach (var (name, definition) in RegressionScenarios().Concat(UiScenarios()).Concat(MultiplayerScenarios()))
            definitions.Add(name, definition);
        return definitions;
    }

    private static Dictionary<string, SmokeScenarioDefinition> CoreDefinitions =>
        new Dictionary<string, SmokeScenarioDefinition>(StringComparer.Ordinal)
        {
            [DebugGameLoadScenarioName] = new SmokeScenarioDefinition
            {
                Name = DebugGameLoadScenarioName,
                Description = "Start RimWorld's debug colony from the main menu and capture the resulting operation/log window.",
                RunAsync = RunDebugGameLoadAsync
            },
            [DebugGamePauseOnLoadScenarioName] = new SmokeScenarioDefinition
            {
                Name = DebugGamePauseOnLoadScenarioName,
                Description = "Verify both debug-game start commands honor RimWorld's effective Pause on load preference without adding an automation pause.",
                RunAsync = RunDebugGamePauseOnLoadAsync
            },
            [ContextMenuCancelRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = ContextMenuCancelRoundTripScenarioName,
                Description = "Ensure a playable game exists, open a real context menu, and dismiss it again through background-safe semantic input.",
                RunAsync = RunContextMenuCancelRoundTripAsync
            },
            [DebugActionDiscoveryScenarioName] = new SmokeScenarioDefinition
            {
                Name = DebugActionDiscoveryScenarioName,
                Description = "Ensure a playable game exists, discover debug-action roots and children, execute one low-side-effect direct leaf action by stable path, flip and restore one debug setting, and page through the children of the generated Spawn thing... submenu with rimworld/list_debug_action_children and rimworld/get_debug_action.",
                RunAsync = RunDebugActionDiscoveryAsync
            },
            [DebugActionMapTargetScenarioName] = new SmokeScenarioDefinition
            {
                Name = DebugActionMapTargetScenarioName,
                Description = "Ensure a playable game exists, discover a non-destructive map-target debug action, then execute it at both a supplied cell and a supplied thing id.",
                RunAsync = RunDebugActionMapTargetAsync
            },
            [DebugActionPawnTargetScenarioName] = new SmokeScenarioDefinition
            {
                Name = DebugActionPawnTargetScenarioName,
                Description = "Ensure a playable game exists, then globally search for pawn-target debug actions such as Toggle Job Logging and Log Job Details before executing them by stable path.",
                RunAsync = RunDebugActionPawnTargetAsync
            },
            [ArchitectFloorDropdownScenarioName] = new SmokeScenarioDefinition
            {
                Name = ArchitectFloorDropdownScenarioName,
                Description = "Ensure a playable game exists, then verify a dropdown child floor designator can be selected and applied over a rectangle.",
                RunAsync = RunArchitectFloorDropdownAsync
            },
            [ArchitectStatefulTargetingScenarioName] = new SmokeScenarioDefinition
            {
                Name = ArchitectStatefulTargetingScenarioName,
                Description = "Ensure a playable game exists, then verify explicit allowed-area selection, existing-zone targeting, and cleanup helpers.",
                RunAsync = RunArchitectStatefulTargetingAsync
            },
            [ArchitectWallPlacementScenarioName] = new SmokeScenarioDefinition
            {
                Name = ArchitectWallPlacementScenarioName,
                Description = "Ensure a playable game exists, then verify wall placement becomes blueprint-based versus direct-build depending on god mode.",
                RunAsync = RunArchitectWallPlacementAsync
            },
            [ArchitectZoneAreaDragScenarioName] = new SmokeScenarioDefinition
            {
                Name = ArchitectZoneAreaDragScenarioName,
                Description = "Ensure a playable game exists, then verify stockpile zones and home areas can be created through rectangle drag semantics.",
                RunAsync = RunArchitectZoneAreaDragAsync
            },
            [ScreenTargetClickRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = ScreenTargetClickRoundTripScenarioName,
                Description = "Ensure a playable game exists, then click real dismiss and option target ids returned by rimworld/get_screen_targets.",
                RunAsync = RunScreenTargetClickRoundTripAsync
            },
            [ScreenTargetClipScenarioName] = new SmokeScenarioDefinition
            {
                Name = ScreenTargetClipScenarioName,
                Description = "Ensure a playable game exists, then capture a screenshot clipped to a real target id returned by rimworld/get_screen_targets.",
                RunAsync = RunScreenTargetClipAsync
            },
            [ScriptColonistPrisonScenarioName] = new SmokeScenarioDefinition
            {
                Name = ScriptColonistPrisonScenarioName,
                Description = "Ensure a playable game exists, then use a file-backed Lua fixture to draft colonists, group them, wall them in, and release them inside the prison as one scripted acceptance flow.",
                RunAsync = RunScriptColonistPrisonAsync
            },
            [ScriptWallSequenceScenarioName] = new SmokeScenarioDefinition
            {
                Name = ScriptWallSequenceScenarioName,
                Description = "Ensure a playable game exists, then execute a JSON script that toggles god mode, places two walls, and captures a screenshot as one batch.",
                RunAsync = RunScriptWallSequenceAsync
            },
            [SelectionRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = SelectionRoundTripScenarioName,
                Description = "Ensure a playable game exists, then exercise selection and camera tools around a real colonist.",
                RunAsync = RunSelectionRoundTripAsync
            },
            [SemanticDiagnosticsRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = SemanticDiagnosticsRoundTripScenarioName,
                Description = "Ensure a playable game exists, then smoke the newer discovery, stable-id, selection semantics, notification, alert, wait, and observability surfaces in one roundtrip.",
                RunAsync = RunSemanticDiagnosticsRoundTripAsync
            },
            [ModConfigurationRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = ModConfigurationRoundTripScenarioName,
                Description = "Inspect installed mod inventory, disable and re-enable one active non-core mod, restore its original load-order slot, and verify restart-needed semantics against the loaded session.",
                RunAsync = RunModConfigurationRoundTripAsync
            },
            [TimeSpeedBoostRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = TimeSpeedBoostRoundTripScenarioName,
                Description = "Flip RimWorld's private ultrafast speed boost in both directions, verify each response reports the post-update value, and restore the original boost state.",
                RunAsync = RunTimeSpeedBoostRoundTripAsync
            },
            [CameraZoomExtensionRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = CameraZoomExtensionRoundTripScenarioName,
                Description = "Verify the extended camera zoom range is opt-in, survives rendered frames only while enabled, and restores the exact session baseline range when disabled.",
                RunAsync = RunCameraZoomExtensionRoundTripAsync
            },
            [MainTabNavigationScenarioName] = new SmokeScenarioDefinition
            {
                Name = MainTabNavigationScenarioName,
                Description = "Ensure a playable game exists, then open the Work main tab, verify it through UI state and screen targets, capture a clipped screenshot, and close it again.",
                RunAsync = RunMainTabNavigationAsync
            },
            [UiLayoutRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = UiLayoutRoundTripScenarioName,
                Description = "Ensure a playable game exists, capture a generic layout snapshot for the Work tab, clip to a real control target, click it, verify the state change, and restore it.",
                RunAsync = RunUiLayoutRoundTripAsync
            },
            [SaveLoadRoundTripScenarioName] = new SmokeScenarioDefinition
            {
                Name = SaveLoadRoundTripScenarioName,
                Description = "Ensure a playable game exists, save it to a stable test slot, load it again, and verify the colony comes back.",
                RunAsync = RunSaveLoadRoundTripAsync
            },
            [SaveModCompatibilityGuardScenarioName] = new SmokeScenarioDefinition
            {
                Name = SaveModCompatibilityGuardScenarioName,
                Description = "Ensure a playable game exists, verify both load commands reject a copied save with a fake required mod, then prove a local/Steam package-id variant remains compatible.",
                RunAsync = RunSaveModCompatibilityGuardAsync
            },
            [SaveModCompatibilityOverrideScenarioName] = new SmokeScenarioDefinition
            {
                Name = SaveModCompatibilityOverrideScenarioName,
                Description = "Ensure a playable game exists, filter a copied save with a fake required mod from the compatible-save list, then load it through the explicit compatibility override.",
                RunAsync = RunSaveModCompatibilityOverrideAsync
            },
            [ScreenshotCaptureScenarioName] = new SmokeScenarioDefinition
            {
                Name = ScreenshotCaptureScenarioName,
                Description = "Ensure a playable game exists, frame a real pawn, capture a screenshot, and verify the file artifact.",
                RunAsync = RunScreenshotCaptureAsync
            },
            [CameraStateWithoutMapScenarioName] = new SmokeScenarioDefinition
            {
                Name = CameraStateWithoutMapScenarioName,
                Description = "Return to the main menu, verify the camera state reports an unavailable camera without opening blocking attention, then read it again in a playable game.",
                RunAsync = RunCameraStateWithoutMapAsync
            },
            [MissingMapTargetScenarioName] = new SmokeScenarioDefinition
            {
                Name = MissingMapTargetScenarioName,
                Description = "Look up a thing id at the main menu and then one that is not on the current map, verify ordinary failures without blocking attention, and verify that pausing still works.",
                RunAsync = RunMissingMapTargetAsync
            },
            [ArchitectSingleCellZoneScenarioName] = new SmokeScenarioDefinition
            {
                Name = ArchitectSingleCellZoneScenarioName,
                Description = "Apply the stockpile zone designator to one cell, verify that a zone was created there, and delete it again.",
                RunAsync = RunArchitectSingleCellZoneAsync
            },
            [MapLeftClickSelectionScenarioName] = new SmokeScenarioDefinition
            {
                Name = MapLeftClickSelectionScenarioName,
                Description = "Clear the selection, left-click a visible colonist's cell through the live map click path, and verify that the colonist is selected.",
                RunAsync = RunMapLeftClickSelectionAsync
            },
            [MapShiftRightClickQueueScenarioName] = new SmokeScenarioDefinition
            {
                Name = MapShiftRightClickQueueScenarioName,
                Description = "Give a drafted colonist a move order, then a Shift right-click move order, and verify from job-tracker logs that the second order was queued instead of replacing the first.",
                RunAsync = RunMapShiftRightClickQueueAsync
            },
            [UltrafastBoostOptInScenarioName] = new SmokeScenarioDefinition
            {
                Name = UltrafastBoostOptInScenarioName,
                Description = "Verify that a freshly started game leaves the ultrafast speed boost off, and that Ultrafast playback restores the boost value it found.",
                RunAsync = RunUltrafastBoostOptInAsync
            },
            [WorldMainTabScenarioName] = new SmokeScenarioDefinition
            {
                Name = WorldMainTabScenarioName,
                Description = "Open the World main button through rimworld/open_main_tab, verify the world view opens without blocking attention, and close it again.",
                RunAsync = RunWorldMainTabAsync
            },
            [RepeatedRowClickScenarioName] = new SmokeScenarioDefinition
            {
                Name = RepeatedRowClickScenarioName,
                Description = "Add two bills to a crafting spot, click the second bill's delete button, and verify that the first bill remains. Each bill draws its controls at the same local rect, so the click must not land on the first bill.",
                RunAsync = RunRepeatedRowClickAsync
            },
            [PawnAndPowerDetailsScenarioName] = new SmokeScenarioDefinition
            {
                Name = PawnAndPowerDetailsScenarioName,
                Description = "Read every colonist with rimworld/get_pawn_details and check the skill levels against the base level, aptitude and disabled state. Place two adjacent batteries with god mode and verify that rimworld/list_power_nets reports one net with both batteries.",
                RunAsync = RunPawnAndPowerDetailsAsync
            },
            [SpawnPawnScenarioName] = new SmokeScenarioDefinition
            {
                Name = SpawnPawnScenarioName,
                Description = "Spawn a Muffalo by its race ThingDef and a colonist by its PawnKindDef with rimworld/spawn_thing, and verify that both are generated pawns. Verify that the ambiguous Human race fails with a clear message instead of an exception.",
                RunAsync = RunSpawnPawnAsync
            },
            [ListPawnsScenarioName] = new SmokeScenarioDefinition
            {
                Name = ListPawnsScenarioName,
                Description = "List every current-map pawn with rimworld/list_pawns, check that the colonists from rimworld/list_colonists come back as colonist or slave, spawn a Muffalo and find it with role animal, and verify that the role filter ignores case and rejects an unknown value without opening attention. Then build a prison cell with rimworld/spawn_thing, set its bed for prisoners through the bed gizmo and add a prisoner. Verify the roles and hostility of a prisoner, a prisoner in a prison break, a manhunter and visitors, then destroy the spawned things.",
                RunAsync = RunListPawnsAsync
            },
            [ListBuildingsScenarioName] = new SmokeScenarioDefinition
            {
                Name = ListBuildingsScenarioName,
                Description = "Place a wall blueprint with god mode off and a finished wall with god mode on, then check that rimworld/list_buildings lists the wall and not the blueprint, that the defName, category and playerOnly filters hold, and that an offset past the end returns an empty page.",
                RunAsync = RunListBuildingsAsync
            },
            [DoorStateScenarioName] = new SmokeScenarioDefinition
            {
                Name = DoorStateScenarioName,
                Description = "Spawn a door, a wall and a wild Muffalo near a colonist with rimworld/spawn_thing. Check that rimworld/list_buildings shows the door shut, that the wall row has no door and no forbidden field, and that door.pawnCanOpen is true for the colonist by id and by name and false for the Muffalo. Check that an unknown pawn fails without opening attention. Turn on Hold open and Forbid with the door gizmos and read them back, then allow the door again. Walk the drafted colonist into the door and away, and check that the held door stays open with free passage. Then destroy the spawned things.",
                RunAsync = RunDoorStateAsync
            },
            [MapSummaryScenarioName] = new SmokeScenarioDefinition
            {
                Name = MapSummaryScenarioName,
                Description = "Read rimworld/get_map_summary with the game paused, check the tick against rimworld/get_game_info and the colonist count against rimworld/list_colonists, and check the ranges of the date, weather and wealth fields.",
                RunAsync = RunMapSummaryAsync
            },
            [UiLayoutListingScenarioName] = new SmokeScenarioDefinition
            {
                Name = UiLayoutListingScenarioName,
                Description = "Open Dialog_AddPreferredName and Dialog_Options, and verify with rimworld/get_ui_layout that a Listing_Standard label is listed once and that the listing controls of the options dialog lie inside the window.",
                RunAsync = RunUiLayoutListingAsync
            },
            [DlcPawnStatesScenarioName] = new SmokeScenarioDefinition
            {
                Name = DlcPawnStatesScenarioName,
                Description = "Needs Royalty, Ideology, Biotech and Anomaly. Make DLC pawn states with the game's debug actions: a pacifist gene, a recruited Knight, an enslaved villager, a child, a colony ghoul, a shambler, a hostile and a recruited lifter mech, each Ideology role, a bliss lobotomy, a newborn, a Pyromaniac trait that a FireTerror gene suppresses, a berserk colonist and a slave rebellion. The roles and the hediff come from the debug option dialog, which the scenario drives with rimworld/get_ui_layout and rimworld/click_ui_target. Verify the roles and hostility of rimworld/list_pawns, the disabled and permanently disabled work types and skills, the suppressed traits and the identity of rimworld/get_pawn_details and the role counts of rimworld/get_map_summary. Verify that rimworld/set_draft drafts the ghoul and finds the mech, that rimworld/execute_gizmo refuses the hemogen bar, and that the child's growth moment letter has plain text and growthMoment. Then destroy the spawned pawns.",
                RunAsync = RunDlcPawnStatesAsync
            }
        };

    public static string DefaultScenarioName => DebugGameLoadScenarioName;

    public static IReadOnlyList<string> ScenarioNames => List().Select(definition => definition.Name).ToList();

    public static IReadOnlyList<SmokeScenarioDefinition> List()
    {
        return Definitions.Values.OrderBy(definition => definition.Name, StringComparer.Ordinal).ToList();
    }

    public static SmokeScenarioDefinition GetOrThrow(string scenarioName)
    {
        if (Definitions.TryGetValue(scenarioName, out var definition))
            return definition;

        throw new InvalidOperationException($"Unknown scenario '{scenarioName}'. Use --list-scenarios to see the available options.");
    }

    private static async Task RunDebugGameLoadAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.WaitForLongEventIdleAsync("wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("snapshot_bridge_status", cancellationToken);

        var startDebugGame = await context.CallGameToolAsync("start_debug_game", "rimworld/start_debug_game", new { }, cancellationToken);
        context.EnsureSucceeded(startDebugGame, "Starting RimWorld debug game");

        var operationId = context.RequireOperationId(startDebugGame, "Starting RimWorld debug game");
        await context.WaitForOperationAsync("wait_for_operation", operationId, cancellationToken);
        await context.WaitForGameLoadedAsync("wait_for_game_loaded", cancellationToken);

        var colonists = await context.CallGameToolAsync("list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");

        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");
        if (context.Report.ColonistCount.GetValueOrDefault() <= 0)
            throw new InvalidOperationException("The debug game loaded but did not expose any colonists on the current map.");

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.debug_game_loaded",
                "debug_game_loaded",
                "Loaded debug colony after the harness waited for the game to become playable.",
                [
                    "A playable RimWorld colony should be visible on the map.",
                    "At least one colonist should be present on screen or selectable in the colony.",
                    "This image is taken after the harness verified that a debug quick-test colony finished loading."
                ],
                cancellationToken);
        }

        context.SetScenarioData("colonists", JsonNodeHelpers.GetPath(colonists.StructuredContent, "colonists"));

        var observation = await observationWindow.CaptureAsync(
            "final_bridge_status",
            "collect_operation_events",
            "collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunDebugGamePauseOnLoadAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await EnsureDebugGameEntrySceneAsync(context, "debug_game_pause.initial_entry", cancellationToken);
        var observationWindow = await context.BeginObservationWindowAsync("debug_game_pause.snapshot_bridge_status", cancellationToken);

        var readyStart = await context.CallGameToolAsync("debug_game_pause.start_ready", "rimworld/start_debug_game_ready", new
        {
            timeoutMs = 180000,
            pollIntervalMs = 50,
            readiness = "visual",
            pauseIfNeeded = false
        }, cancellationToken);
        context.EnsureSucceeded(readyStart, "Starting a debug game and waiting without an automation pause");

        var pauseOnLoad = JsonNodeHelpers.ReadBoolean(readyStart.StructuredContent, "start", "pauseOnLoad")
            ?? throw new InvalidOperationException("The ready debug-game response did not report RimWorld's effective Pause on load preference.");
        AssertDebugGamePauseState(readyStart.StructuredContent, pauseOnLoad, "The ready debug-game start");

        await EnsureDebugGameEntrySceneAsync(context, "debug_game_pause.entry_before_queued_start", cancellationToken);

        var queuedStart = await context.CallGameToolAsync("debug_game_pause.start_queued", "rimworld/start_debug_game", new { }, cancellationToken);
        context.EnsureSucceeded(queuedStart, "Queueing a debug game without an automation pause");

        var operationId = context.RequireOperationId(queuedStart, "Queueing a debug game without an automation pause");
        await context.WaitForOperationAsync("debug_game_pause.wait_for_queued_start", operationId, cancellationToken);

        var queuedWait = await context.CallGameToolAsync("debug_game_pause.wait_for_queued_game", "rimbridge/wait_for_game_loaded", new
        {
            timeoutMs = 180000,
            pollIntervalMs = 50,
            readiness = "visual",
            pauseIfNeeded = false
        }, cancellationToken);
        context.EnsureSucceeded(queuedWait, "Waiting for the queued debug game without an automation pause");
        AssertDebugGamePauseState(queuedWait.StructuredContent, pauseOnLoad, "The queued debug-game start");

        context.SetSummaryValue("pauseOnLoad", pauseOnLoad.ToString());
        context.SetSummaryValue("readyStartPaused", pauseOnLoad.ToString());
        context.SetSummaryValue("queuedStartPaused", pauseOnLoad.ToString());
        context.SetScenarioData("readyStart", readyStart.StructuredContent);
        context.SetScenarioData("queuedStart", queuedStart.StructuredContent);
        context.SetScenarioData("queuedWait", queuedWait.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "debug_game_pause.final_bridge_status",
            "debug_game_pause.collect_operation_events",
            "debug_game_pause.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task EnsureDebugGameEntrySceneAsync(
        SmokeScenarioContext context,
        string stepPrefix,
        CancellationToken cancellationToken)
    {
        var status = await context.CallGameToolAsync($"{stepPrefix}.status", "rimbridge/get_bridge_status", new { }, cancellationToken);
        context.EnsureSucceeded(status, "Reading RimWorld state before preparing the debug-game entry scene");
        if (IsDebugGameEntryScene(status.StructuredContent))
            return;

        await context.WaitForLongEventIdleAsync($"{stepPrefix}.wait_for_idle", cancellationToken);

        var goToMainMenu = await context.CallGameToolAsync($"{stepPrefix}.go_to_main_menu", "rimworld/go_to_main_menu", new { }, cancellationToken);
        context.EnsureSucceeded(goToMainMenu, "Returning to RimWorld's main menu for a debug-game start");

        var operationId = context.RequireOperationId(goToMainMenu, "Returning to RimWorld's main menu for a debug-game start");
        await context.WaitForOperationAsync($"{stepPrefix}.wait_for_main_menu_operation", operationId, cancellationToken);
        await context.WaitForLongEventIdleAsync($"{stepPrefix}.wait_for_main_menu_idle", cancellationToken);

        var entryStatus = await context.CallGameToolAsync($"{stepPrefix}.entry_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
        context.EnsureSucceeded(entryStatus, "Reading RimWorld state after returning to the main menu");
        if (!IsDebugGameEntryScene(entryStatus.StructuredContent))
        {
            var state = JsonNodeHelpers.GetPath(entryStatus.StructuredContent, "state");
            throw new InvalidOperationException(
                $"RimWorld did not reach the debug-game entry scene after returning to the main menu. " +
                $"programState={JsonNodeHelpers.ReadString(state, "programState")}, " +
                $"inEntryScene={JsonNodeHelpers.ReadBoolean(state, "inEntryScene")}, " +
                $"hasCurrentGame={JsonNodeHelpers.ReadBoolean(state, "hasCurrentGame")}.");
        }
    }

    private static bool IsDebugGameEntryScene(JsonNode? response)
    {
        return string.Equals(JsonNodeHelpers.ReadString(response, "state", "programState"), "Entry", StringComparison.OrdinalIgnoreCase)
            && JsonNodeHelpers.ReadBoolean(response, "state", "inEntryScene") == true
            && JsonNodeHelpers.ReadBoolean(response, "state", "hasCurrentGame") == false;
    }

    private static void AssertDebugGamePauseState(JsonNode? response, bool expectedPaused, string actionDescription)
    {
        var paused = JsonNodeHelpers.ReadBoolean(response, "state", "paused");
        var timeSpeed = JsonNodeHelpers.ReadString(response, "state", "timeSpeed");
        if (paused != expectedPaused)
        {
            throw new InvalidOperationException(
                $"{actionDescription} reported paused={paused?.ToString() ?? "null"}; expected {expectedPaused}. timeSpeed={timeSpeed}.");
        }

        if (expectedPaused && !string.Equals(timeSpeed, "Paused", StringComparison.Ordinal))
            throw new InvalidOperationException($"{actionDescription} reported timeSpeed='{timeSpeed}' instead of 'Paused'.");
        if (!expectedPaused && string.Equals(timeSpeed, "Paused", StringComparison.Ordinal))
            throw new InvalidOperationException($"{actionDescription} remained at timeSpeed='Paused' despite pause-on-load being disabled.");
    }

    private static async Task RunDebugActionDiscoveryAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("debug_actions.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("debug_actions.snapshot_bridge_status", cancellationToken);

        var roots = await context.CallGameToolAsync("debug_actions.list_roots", "rimworld/list_debug_action_roots", new
        {
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(roots, "Listing RimWorld debug-action roots");

        var rootArray = JsonNodeHelpers.ReadArray(roots.StructuredContent, "roots");
        if (rootArray.Count == 0)
            throw new InvalidOperationException("Debug-action discovery returned no visible roots.");

        var outputRootPath = ResolveDebugActionRootPath(rootArray, "Outputs");
        var outputChildren = await context.CallGameToolAsync("debug_actions.list_output_children", "rimworld/list_debug_action_children", new
        {
            path = outputRootPath,
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(outputChildren, $"Listing debug-action children under '{outputRootPath}'");

        var outputChildArray = JsonNodeHelpers.ReadArray(outputChildren.StructuredContent, "children");
        if (outputChildArray.Count == 0)
            throw new InvalidOperationException($"Debug-action root '{outputRootPath}' did not expose any visible child nodes.");

        var executablePath = ResolveExecutableDebugActionPath(outputChildArray);
        var executableNode = await context.CallGameToolAsync("debug_actions.get_executable", "rimworld/get_debug_action", new
        {
            path = executablePath,
            includeChildren = false
        }, cancellationToken);
        context.EnsureSucceeded(executableNode, $"Reading debug-action metadata for '{executablePath}'");

        if (JsonNodeHelpers.ReadBoolean(executableNode.StructuredContent, "node", "execution", "supported") != true)
            throw new InvalidOperationException($"Debug action '{executablePath}' was not reported as directly executable.");

        var execute = await context.CallGameToolAsync("debug_actions.execute", "rimworld/execute_debug_action", new
        {
            path = executablePath
        }, cancellationToken);
        context.EnsureSucceeded(execute, $"Executing debug action '{executablePath}'");

        var executedPath = JsonNodeHelpers.ReadString(execute.StructuredContent, "path");
        if (!string.Equals(executablePath, executedPath, StringComparison.Ordinal))
            throw new InvalidOperationException($"Debug action execution returned path '{executedPath}' instead of '{executablePath}'.");

        var executeEffects = JsonNodeHelpers.GetPath(execute.StructuredContent, "effects");
        if (executeEffects == null)
            throw new InvalidOperationException($"Debug action '{executablePath}' did not return execution effects.");

        var settingsRootPath = ResolveDebugActionRootPath(rootArray, "Settings");
        var settingChildren = await context.CallGameToolAsync("debug_actions.list_setting_children", "rimworld/list_debug_action_children", new
        {
            path = settingsRootPath,
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(settingChildren, $"Listing debug-action children under '{settingsRootPath}'");

        var settingChildArray = JsonNodeHelpers.ReadArray(settingChildren.StructuredContent, "children");
        var settingPath = ResolveSafeDebugSettingPath(settingChildArray);
        var settingNode = await context.CallGameToolAsync("debug_actions.get_setting", "rimworld/get_debug_action", new
        {
            path = settingPath,
            includeChildren = false
        }, cancellationToken);
        context.EnsureSucceeded(settingNode, $"Reading debug setting '{settingPath}'");

        var originalSettingValue = JsonNodeHelpers.ReadBoolean(settingNode.StructuredContent, "node", "on") == true;

        var flipSetting = await context.CallGameToolAsync("debug_actions.flip_setting", "rimworld/set_debug_setting", new
        {
            path = settingPath,
            enabled = !originalSettingValue
        }, cancellationToken);
        context.EnsureSucceeded(flipSetting, $"Setting debug toggle '{settingPath}' to '{!originalSettingValue}'");

        if (JsonNodeHelpers.ReadBoolean(flipSetting.StructuredContent, "value") != !originalSettingValue)
            throw new InvalidOperationException($"Debug setting '{settingPath}' did not report the requested value after the first toggle.");

        var restoreSetting = await context.CallGameToolAsync("debug_actions.restore_setting", "rimworld/set_debug_setting", new
        {
            path = settingPath,
            enabled = originalSettingValue
        }, cancellationToken);
        context.EnsureSucceeded(restoreSetting, $"Restoring debug toggle '{settingPath}' to '{originalSettingValue}'");

        if (JsonNodeHelpers.ReadBoolean(restoreSetting.StructuredContent, "value") != originalSettingValue)
            throw new InvalidOperationException($"Debug setting '{settingPath}' did not restore its original value.");

        // A generated submenu can hold thousands of children, so both child lists page within the response budget.
        const string largeMenuPath = "Actions\\Spawn thing...";
        var seenPaths = new HashSet<string>(StringComparer.Ordinal);
        int? childOffset = 0;
        var childTotal = 0;
        for (var pageIndex = 0; pageIndex < 3 && childOffset.HasValue; pageIndex++)
        {
            var childPage = await context.CallGameToolAsync($"debug_actions.large_menu_page_{pageIndex}", "rimworld/list_debug_action_children", new { path = largeMenuPath, offset = childOffset.Value }, cancellationToken);
            context.EnsureSucceeded(childPage, $"Listing the children of '{largeMenuPath}' from offset {childOffset.Value}");
            if (childPage.StructuredContent?.ToJsonString().Length > 48000)
                throw new InvalidOperationException($"A page of '{largeMenuPath}' must stay within the response budget, not {childPage.StructuredContent?.ToJsonString().Length} characters.");
            childTotal = JsonNodeHelpers.ReadInt32(childPage.StructuredContent, "childCount") ?? 0;
            if (JsonNodeHelpers.ReadInt32(childPage.StructuredContent, "page", "total") != childTotal || JsonNodeHelpers.ReadInt32(childPage.StructuredContent, "page", "offset") != childOffset)
                throw new InvalidOperationException($"page.total must equal childCount and page.offset the requested offset: {childPage.StructuredContent?["page"]?.ToJsonString()}");
            var pageChildren = JsonNodeHelpers.ReadArray(childPage.StructuredContent, "children");
            if (pageChildren.Count == 0 || pageChildren.Any(child => seenPaths.Add(ReadRequiredString(child, "path")) == false))
                throw new InvalidOperationException($"Each page of '{largeMenuPath}' must list new children: {childPage.StructuredContent?["page"]?.ToJsonString()}");
            childOffset = JsonNodeHelpers.ReadInt32(childPage.StructuredContent, "page", "nextOffset");
            if (pageIndex == 0 && childOffset == null)
                throw new InvalidOperationException($"'{largeMenuPath}' must need more than one page: {childPage.StructuredContent?["page"]?.ToJsonString()}");
        }

        var lastChild = await context.CallGameToolAsync("debug_actions.large_menu_last", "rimworld/get_debug_action", new { path = largeMenuPath, offset = childTotal - 1 }, cancellationToken);
        context.EnsureSucceeded(lastChild, $"Reading the last child of '{largeMenuPath}' with rimworld/get_debug_action");
        if (JsonNodeHelpers.ReadArray(lastChild.StructuredContent, "children").Count != 1
            || JsonNodeHelpers.ReadInt32(lastChild.StructuredContent, "childCount") != childTotal
            || JsonNodeHelpers.ReadInt32(lastChild.StructuredContent, "page", "nextOffset") != null)
            throw new InvalidOperationException($"get_debug_action must page the children too and return only the last child at offset {childTotal - 1}: {lastChild.StructuredContent?["page"]?.ToJsonString()}");

        context.SetSummaryValue("outputRootPath", outputRootPath);
        context.SetSummaryValue("executedPath", executablePath);
        context.SetSummaryValue("settingsRootPath", settingsRootPath);
        context.SetSummaryValue("settingPath", settingPath);
        context.SetSummaryValue("rootCount", rootArray.Count.ToString());
        context.SetSummaryValue("outputChildCount", outputChildArray.Count.ToString());
        context.SetSummaryValue("settingChildCount", settingChildArray.Count.ToString());
        context.SetScenarioData("roots", new JsonArray(rootArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("outputChildren", new JsonArray(outputChildArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("settingChildren", new JsonArray(settingChildArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("execute", execute.StructuredContent);
        context.SetScenarioData("flipSetting", flipSetting.StructuredContent);
        context.SetScenarioData("restoreSetting", restoreSetting.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "debug_actions.final_bridge_status",
            "debug_actions.collect_operation_events",
            "debug_actions.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunDebugActionMapTargetAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        const string actionLabel = "Log lights affecting cell";

        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("debug_actions_map.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("debug_actions_map.snapshot_bridge_status", cancellationToken);

        var search = await context.CallGameToolAsync("debug_actions_map.search", "rimworld/search_debug_actions", new
        {
            query = actionLabel,
            limit = 10,
            includeHidden = false,
            supportedOnly = true,
            requiredTargetKind = "map"
        }, cancellationToken);
        context.EnsureSucceeded(search, $"Searching globally for the {actionLabel} debug action");

        var matches = JsonNodeHelpers.ReadArray(search.StructuredContent, "matches");
        var actionMatch = matches.FirstOrDefault(match =>
            string.Equals(JsonNodeHelpers.ReadString(match, "node", "source", "name"), actionLabel, StringComparison.Ordinal));
        if (actionMatch is null)
            throw new InvalidOperationException($"Debug-action search did not return an exact supported map-target match for '{actionLabel}'.");

        var actionPath = ReadRequiredString(actionMatch, "path");
        AssertMapTargetDebugActionNode(JsonNodeHelpers.GetPath(actionMatch, "node"), actionPath);

        var actionNode = await context.CallGameToolAsync("debug_actions_map.get_action", "rimworld/get_debug_action", new
        {
            path = actionPath,
            includeChildren = false
        }, cancellationToken);
        context.EnsureSucceeded(actionNode, $"Reading debug-action metadata for '{actionPath}'");
        AssertMapTargetDebugActionNode(JsonNodeHelpers.GetPath(actionNode.StructuredContent, "node"), actionPath);

        var colonists = await context.CallGameToolAsync("debug_actions_map.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for the map-target debug-action scenario");

        var colonist = ResolveFirstColonist(colonists.StructuredContent);
        var pawnId = ReadRequiredString(colonist, "pawnId");
        var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x")
            ?? throw new InvalidOperationException($"Colonist '{pawnId}' did not report a map x coordinate.");
        var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z")
            ?? throw new InvalidOperationException($"Colonist '{pawnId}' did not report a map z coordinate.");
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var cellExecution = await context.CallGameToolAsync("debug_actions_map.execute_cell", "rimworld/execute_debug_action", new
        {
            path = actionPath,
            x,
            z
        }, cancellationToken);
        context.EnsureSucceeded(cellExecution, $"Executing '{actionPath}' at cell ({x}, {z})");
        AssertMapTargetDebugActionExecution(cellExecution, actionPath, "cell", x, z, expectedThingId: null);

        var thingExecution = await context.CallGameToolAsync("debug_actions_map.execute_thing", "rimworld/execute_debug_action", new
        {
            path = actionPath,
            thingId = pawnId
        }, cancellationToken);
        context.EnsureSucceeded(thingExecution, $"Executing '{actionPath}' against thing '{pawnId}'");
        AssertMapTargetDebugActionExecution(thingExecution, actionPath, "thing", x, z, pawnId);

        var finalStatus = await context.CallGameToolAsync("debug_actions_map.final_bridge_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
        context.EnsureSucceeded(finalStatus, "Checking bridge status after both map-target debug actions");
        if (JsonNodeHelpers.ReadBoolean(finalStatus.StructuredContent, "state", "automationReady") != true)
            throw new InvalidOperationException("The game was no longer automation-ready after executing both map-target debug actions.");

        context.SetSummaryValue("actionPath", actionPath);
        context.SetSummaryValue("targetPawnId", pawnId);
        context.SetSummaryValue("targetCell", $"{x},{z}");
        context.SetSummaryValue("searchMatchCount", matches.Count.ToString());
        context.SetScenarioData("search", search.StructuredContent);
        context.SetScenarioData("actionNode", actionNode.StructuredContent);
        context.SetScenarioData("cellExecution", cellExecution.StructuredContent);
        context.SetScenarioData("thingExecution", thingExecution.StructuredContent);
        context.SetScenarioData("finalBridgeState", JsonNodeHelpers.GetPath(finalStatus.StructuredContent, "state"));

        var observation = await observationWindow.CaptureAsync(
            "debug_actions_map.observation_final_bridge_status",
            "debug_actions_map.collect_operation_events",
            "debug_actions_map.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunModConfigurationRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.WaitForLongEventIdleAsync("mod_configuration.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("mod_configuration.snapshot_bridge_status", cancellationToken);
        string targetModId = string.Empty;
        string targetPackageId = string.Empty;
        string baselineConfigurationHash = string.Empty;
        string baselineLoadedSessionHash = string.Empty;
        var baselineRestartRequired = false;
        int? baselineIndex = null;
        var restoreReached = false;

        try
        {
            var listMods = await context.CallGameToolAsync("mod_configuration.list_mods", "rimworld/list_mods", new
            {
                includeInactive = true
            }, cancellationToken);
            context.EnsureSucceeded(listMods, "Listing installed mods for configuration discovery");

            var allMods = JsonNodeHelpers.ReadArray(listMods.StructuredContent, "mods");
            if (allMods.Count == 0)
                throw new InvalidOperationException("Mod configuration discovery returned no installed mods.");

            var initialStatus = await context.CallGameToolAsync("mod_configuration.get_status_initial", "rimworld/get_mod_configuration_status", new { }, cancellationToken);
            context.EnsureSucceeded(initialStatus, "Reading the initial mod configuration status");

            baselineConfigurationHash = ReadRequiredString(initialStatus.StructuredContent, "currentConfigurationHash");
            baselineLoadedSessionHash = ReadRequiredString(initialStatus.StructuredContent, "loadedSessionHash");
            baselineRestartRequired = JsonNodeHelpers.ReadBoolean(initialStatus.StructuredContent, "restartRequired") == true;

            var initialActiveMods = JsonNodeHelpers.ReadArray(initialStatus.StructuredContent, "activeMods");
            var targetMod = ResolvePreferredActiveNonCoreMod(initialActiveMods, "brrainz.rimbridgeserver");
            targetModId = ReadRequiredString(targetMod, "modId");
            targetPackageId = ReadRequiredString(targetMod, "packageId");
            baselineIndex = JsonNodeHelpers.ReadInt32(targetMod, "activeLoadOrder");
            if (!baselineIndex.HasValue)
                throw new InvalidOperationException("The chosen mod did not report an active load-order index.");

            var disableMod = await context.CallGameToolAsync("mod_configuration.disable", "rimworld/set_mod_enabled", new
            {
                modId = targetModId,
                enabled = false,
                save = true
            }, cancellationToken);
            context.EnsureSucceeded(disableMod, $"Disabling active mod '{targetPackageId}'");

            if (JsonNodeHelpers.ReadBoolean(disableMod.StructuredContent, "currentEnabled") != false)
                throw new InvalidOperationException("Disabling the target mod did not report currentEnabled=false.");
            if (JsonNodeHelpers.ReadBoolean(disableMod.StructuredContent, "mod", "enabled") != false)
                throw new InvalidOperationException("The disabled mod payload still reported enabled=true.");
            if (JsonNodeHelpers.ReadBoolean(disableMod.StructuredContent, "mod", "loadedInSession") != true)
                throw new InvalidOperationException("Disabling a loaded mod should still report loadedInSession=true until RimWorld is restarted.");

            var disabledStatus = JsonNodeHelpers.GetPath(disableMod.StructuredContent, "configurationStatus");
            if (disabledStatus == null)
                throw new InvalidOperationException("Disabling a mod did not return an embedded configurationStatus payload.");

            var disabledConfigurationHash = ReadRequiredString(disabledStatus, "currentConfigurationHash");
            if (string.Equals(disabledConfigurationHash, baselineConfigurationHash, StringComparison.Ordinal))
                throw new InvalidOperationException("Disabling the target mod did not change the configuration hash.");

            var reenableMod = await context.CallGameToolAsync("mod_configuration.reenable", "rimworld/set_mod_enabled", new
            {
                modId = targetModId,
                enabled = true,
                save = true
            }, cancellationToken);
            context.EnsureSucceeded(reenableMod, $"Re-enabling active mod '{targetPackageId}'");

            if (JsonNodeHelpers.ReadBoolean(reenableMod.StructuredContent, "currentEnabled") != true)
                throw new InvalidOperationException("Re-enabling the target mod did not report currentEnabled=true.");

            var reenabledIndex = JsonNodeHelpers.ReadInt32(reenableMod.StructuredContent, "mod", "activeLoadOrder");
            if (!reenabledIndex.HasValue)
                throw new InvalidOperationException("Re-enabling the target mod did not report an active load-order index.");

            JsonNode? finalStatusNode;
            ToolInvocationResult? reorderMod = null;
            if (reenabledIndex.Value != baselineIndex.Value)
            {
                reorderMod = await context.CallGameToolAsync("mod_configuration.reorder", "rimworld/reorder_mod", new
                {
                    modId = targetModId,
                    targetIndex = baselineIndex.Value,
                    save = true
                }, cancellationToken);
                context.EnsureSucceeded(reorderMod, $"Restoring mod '{targetPackageId}' to load-order index {baselineIndex.Value}");
                finalStatusNode = JsonNodeHelpers.GetPath(reorderMod.StructuredContent, "configurationStatus");
                if (finalStatusNode == null)
                    throw new InvalidOperationException("Reordering a mod did not return an embedded configurationStatus payload.");
            }
            else
            {
                finalStatusNode = JsonNodeHelpers.GetPath(reenableMod.StructuredContent, "configurationStatus");
                if (finalStatusNode == null)
                    throw new InvalidOperationException("Re-enabling a mod did not return an embedded configurationStatus payload.");
            }

            var finalStatus = await context.CallGameToolAsync("mod_configuration.get_status_final", "rimworld/get_mod_configuration_status", new { }, cancellationToken);
            context.EnsureSucceeded(finalStatus, "Reading final mod configuration status after restoration");

            var finalConfigurationHash = ReadRequiredString(finalStatus.StructuredContent, "currentConfigurationHash");
            if (!string.Equals(finalConfigurationHash, baselineConfigurationHash, StringComparison.Ordinal))
                throw new InvalidOperationException("Restoring the mod configuration did not recover the original configuration hash.");

            var finalLoadedSessionHash = ReadRequiredString(finalStatus.StructuredContent, "loadedSessionHash");
            if (!string.Equals(finalLoadedSessionHash, baselineLoadedSessionHash, StringComparison.Ordinal))
                throw new InvalidOperationException("The loaded-session hash changed while exercising the mod configuration surface.");

            var finalRestartRequired = JsonNodeHelpers.ReadBoolean(finalStatus.StructuredContent, "restartRequired") == true;
            if (finalRestartRequired != baselineRestartRequired)
                throw new InvalidOperationException("Restoring the mod configuration did not return restartRequired to its original state.");

            var finalActiveMods = JsonNodeHelpers.ReadArray(finalStatus.StructuredContent, "activeMods");
            var finalTargetMod = ResolveModById(finalActiveMods, targetModId);
            if (JsonNodeHelpers.ReadInt32(finalTargetMod, "activeLoadOrder") != baselineIndex)
                throw new InvalidOperationException("The restored mod did not return to its original active load-order index.");

            restoreReached = true;
            await RunModReorderDownCheckAsync(context, cancellationToken);

            context.SetSummaryValue("modId", targetModId);
            context.SetSummaryValue("packageId", targetPackageId);
            context.SetSummaryValue("baselineIndex", baselineIndex.Value.ToString());
            context.SetSummaryValue("baselineRestartRequired", baselineRestartRequired.ToString());
            context.SetScenarioData("listMods", listMods.StructuredContent);
            context.SetScenarioData("initialStatus", initialStatus.StructuredContent);
            context.SetScenarioData("disableMod", disableMod.StructuredContent);
            context.SetScenarioData("reenableMod", reenableMod.StructuredContent);
            context.SetScenarioData("reorderMod", reorderMod?.StructuredContent);
            context.SetScenarioData("finalStatus", finalStatus.StructuredContent);
        }
        finally
        {
            if (!restoreReached && !string.IsNullOrWhiteSpace(targetModId) && baselineIndex.HasValue)
            {
                try
                {
                    var cleanupEnable = await context.CallGameToolAsync("mod_configuration.cleanup_enable", "rimworld/set_mod_enabled", new
                    {
                        modId = targetModId,
                        enabled = true,
                        save = true
                    }, cancellationToken);
                    if (!cleanupEnable.Success)
                    {
                        context.Note($"Cleanup warning: enabling mod '{targetModId}' did not succeed.");
                    }
                    else
                    {
                        var cleanupReorder = await context.CallGameToolAsync("mod_configuration.cleanup_reorder", "rimworld/reorder_mod", new
                        {
                            modId = targetModId,
                            targetIndex = baselineIndex.Value,
                            save = true
                        }, cancellationToken);
                        if (!cleanupReorder.Success)
                            context.Note($"Cleanup warning: reordering mod '{targetModId}' back to index {baselineIndex.Value} did not succeed.");
                    }
                }
                catch (Exception ex)
                {
                    context.Note($"Cleanup warning: restoring mod configuration for '{targetModId}' failed: {ex.Message}");
                }
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "mod_configuration.final_bridge_status",
            "mod_configuration.collect_operation_events",
            "mod_configuration.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunTimeSpeedBoostRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("time_speed_boost.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("time_speed_boost.snapshot_bridge_status", cancellationToken);
        var baselineStatus = await context.CallGameToolAsync("time_speed_boost.read_baseline_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
        context.EnsureSucceeded(baselineStatus, "Reading the baseline playback state");

        var baselineSpeed = JsonNodeHelpers.ReadString(baselineStatus.StructuredContent, "state", "timeSpeed");
        if (string.IsNullOrWhiteSpace(baselineSpeed))
            throw new InvalidOperationException("The baseline bridge status did not report the current RimWorld time speed.");

        var baselineProbe = await context.CallGameToolAsync("time_speed_boost.read_baseline_boost", "rimworld/set_time_speed", new
        {
            speed = baselineSpeed,
            ultraSpeedBoost = (bool?)null
        }, cancellationToken);
        context.EnsureSucceeded(baselineProbe, "Reading the baseline ultrafast speed boost");

        if (JsonNodeHelpers.ReadBoolean(baselineProbe.StructuredContent, "ultraSpeedBoostAvailable") != true)
            throw new InvalidOperationException("RimWorld's private ultrafast speed boost field was not available.");

        var baselineBoost = JsonNodeHelpers.ReadBoolean(baselineProbe.StructuredContent, "currentUltraSpeedBoost");
        if (!baselineBoost.HasValue)
            throw new InvalidOperationException("The baseline time-speed response did not report currentUltraSpeedBoost.");

        var oppositeBoost = !baselineBoost.Value;
        context.SetScenarioData("baselineStatus", baselineStatus.StructuredContent);
        context.SetScenarioData("baselineBoost", baselineProbe.StructuredContent);

        try
        {
            var setOpposite = await context.CallGameToolAsync("time_speed_boost.set_opposite", "rimworld/set_time_speed", new
            {
                speed = baselineSpeed,
                ultraSpeedBoost = oppositeBoost
            }, cancellationToken);
            context.EnsureSucceeded(setOpposite, $"Setting the ultrafast speed boost to {oppositeBoost}");
            AssertUltraSpeedBoostTransition(setOpposite.StructuredContent, baselineBoost.Value, oppositeBoost, "Setting the opposite boost value");

            var restoreBaseline = await context.CallGameToolAsync("time_speed_boost.restore_baseline", "rimworld/set_time_speed", new
            {
                speed = baselineSpeed,
                ultraSpeedBoost = baselineBoost.Value
            }, cancellationToken);
            context.EnsureSucceeded(restoreBaseline, $"Restoring the ultrafast speed boost to {baselineBoost.Value}");
            AssertUltraSpeedBoostTransition(restoreBaseline.StructuredContent, oppositeBoost, baselineBoost.Value, "Restoring the baseline boost value");

            context.SetSummaryValue("timeSpeed", baselineSpeed);
            context.SetSummaryValue("baselineUltraSpeedBoost", baselineBoost.Value.ToString());
            context.SetSummaryValue("oppositeUltraSpeedBoost", oppositeBoost.ToString());
            context.SetScenarioData("setOppositeBoost", setOpposite.StructuredContent);
            context.SetScenarioData("restoreBaselineBoost", restoreBaseline.StructuredContent);
        }
        finally
        {
            try
            {
                var cleanupRestore = await context.CallGameToolAsync("time_speed_boost.cleanup_restore_baseline", "rimworld/set_time_speed", new
                {
                    speed = baselineSpeed,
                    ultraSpeedBoost = baselineBoost.Value
                }, cancellationToken);
                context.SetScenarioData("cleanupRestoreBaselineBoost", cleanupRestore.StructuredContent);

                if (!cleanupRestore.Success)
                {
                    context.Note($"Cleanup warning: restoring the baseline ultrafast speed boost to {baselineBoost.Value} did not succeed.");
                }
                else if (JsonNodeHelpers.ReadBoolean(cleanupRestore.StructuredContent, "currentUltraSpeedBoost") != baselineBoost.Value)
                {
                    context.Note($"Cleanup warning: the final response did not confirm currentUltraSpeedBoost={baselineBoost.Value}.");
                }
            }
            catch (Exception ex)
            {
                context.Note($"Cleanup warning: restoring the baseline ultrafast speed boost failed: {ex.Message}");
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "time_speed_boost.final_bridge_status",
            "time_speed_boost.collect_operation_events",
            "time_speed_boost.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static void AssertUltraSpeedBoostTransition(JsonNode? response, bool expectedPrevious, bool expectedCurrent, string action)
    {
        if (JsonNodeHelpers.ReadBoolean(response, "ultraSpeedBoostAvailable") != true)
            throw new InvalidOperationException($"{action} reported that the ultrafast speed boost field was unavailable.");

        var requested = JsonNodeHelpers.ReadBoolean(response, "requestedUltraSpeedBoost");
        if (requested != expectedCurrent)
            throw new InvalidOperationException($"{action} reported requestedUltraSpeedBoost={requested?.ToString() ?? "null"} instead of {expectedCurrent}.");

        var previous = JsonNodeHelpers.ReadBoolean(response, "previousUltraSpeedBoost");
        if (previous != expectedPrevious)
            throw new InvalidOperationException($"{action} reported previousUltraSpeedBoost={previous?.ToString() ?? "null"} instead of {expectedPrevious}.");

        var current = JsonNodeHelpers.ReadBoolean(response, "currentUltraSpeedBoost");
        if (current != expectedCurrent)
            throw new InvalidOperationException($"{action} reported currentUltraSpeedBoost={current?.ToString() ?? "null"} instead of the post-update value {expectedCurrent}.");
    }

    private static async Task RunCameraZoomExtensionRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("camera_zoom_extension.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("camera_zoom_extension.snapshot_bridge_status", cancellationToken);
        double? baselineRangeMinimum = null;
        double? baselineRangeMaximum = null;
        double? baselineRootSize = null;

        try
        {
            var baseline = await context.CallGameToolAsync("camera_zoom_extension.read_baseline", "rimworld/get_camera_state", new { }, cancellationToken);
            context.EnsureSucceeded(baseline, "Reading the baseline camera state");

            if (JsonNodeHelpers.ReadBoolean(baseline.StructuredContent, "cameraZoomExtensionEnabled") != false)
                throw new InvalidOperationException("The camera zoom extension was enabled before it was explicitly requested.");

            baselineRangeMinimum = ReadRequiredCameraNumber(baseline.StructuredContent, "Reading the baseline camera state", "sizeRange", "min");
            baselineRangeMaximum = ReadRequiredCameraNumber(baseline.StructuredContent, "Reading the baseline camera state", "sizeRange", "max");
            baselineRootSize = ReadRequiredCameraNumber(baseline.StructuredContent, "Reading the baseline camera state", "rootSize");
            if (baselineRangeMaximum.Value < baselineRangeMinimum.Value)
                throw new InvalidOperationException("The baseline camera size range reported a maximum below its minimum.");

            context.SetScenarioData("baseline", baseline.StructuredContent);

            await WaitForRenderedCameraFramesAsync(
                context,
                "camera_zoom_extension.baseline_frames",
                baseline.StructuredContent,
                baselineRootSize.Value,
                cancellationToken);

            var baselineAfterFrames = await context.CallGameToolAsync("camera_zoom_extension.read_baseline_after_frames", "rimworld/get_camera_state", new { }, cancellationToken);
            context.EnsureSucceeded(baselineAfterFrames, "Reading the default camera state after rendered frames");
            AssertCameraZoomExtensionState(
                baselineAfterFrames.StructuredContent,
                expectedEnabled: false,
                baselineRangeMinimum.Value,
                baselineRangeMaximum.Value,
                baselineRootSize.Value,
                "The default camera state after rendered frames");

            var enableExtension = await context.CallGameToolAsync("camera_zoom_extension.enable", "rimworld/set_camera_zoom_extension", new
            {
                enabled = true
            }, cancellationToken);
            context.EnsureSucceeded(enableExtension, "Enabling the extended camera zoom range");
            AssertCameraZoomExtensionTransition(
                enableExtension.StructuredContent,
                expectedChanged: true,
                expectedPreviousEnabled: false,
                expectedEnabled: true,
                expectedPreviousMinimum: baselineRangeMinimum.Value,
                expectedPreviousMaximum: baselineRangeMaximum.Value,
                expectedMinimum: 0d,
                expectedMaximum: 100d,
                expectedRootSize: baselineRootSize.Value,
                expectedRootSizeClamped: false,
                "Enabling the camera zoom extension");

            var enabledCamera = JsonNodeHelpers.GetPath(enableExtension.StructuredContent, "camera")
                ?? throw new InvalidOperationException("Enabling the camera zoom extension did not return the resulting camera state.");
            await WaitForRenderedCameraFramesAsync(
                context,
                "camera_zoom_extension.enabled_frames",
                enabledCamera,
                baselineRootSize.Value,
                cancellationToken);

            var enabledAfterFrames = await context.CallGameToolAsync("camera_zoom_extension.read_enabled_after_frames", "rimworld/get_camera_state", new { }, cancellationToken);
            context.EnsureSucceeded(enabledAfterFrames, "Reading the enabled camera extension state after rendered frames");
            AssertCameraZoomExtensionState(
                enabledAfterFrames.StructuredContent,
                expectedEnabled: true,
                expectedMinimum: 0d,
                expectedMaximum: 100d,
                expectedRootSize: baselineRootSize.Value,
                "The enabled camera extension state after rendered frames");

            var setExtendedRootSize = await context.CallGameToolAsync("camera_zoom_extension.set_extended_root_size", "rimworld/set_camera_zoom", new
            {
                rootSize = 100d
            }, cancellationToken);
            context.EnsureSucceeded(setExtendedRootSize, "Setting the camera root size to the extended maximum");
            var extendedRootSize = ReadRequiredCameraNumber(setExtendedRootSize.StructuredContent, "Setting the camera root size to the extended maximum", "rootSize");
            if (extendedRootSize != 100d)
                throw new InvalidOperationException($"Setting the extended camera root size to 100 reported {extendedRootSize} instead.");

            var disableExtension = await context.CallGameToolAsync("camera_zoom_extension.disable", "rimworld/set_camera_zoom_extension", new
            {
                enabled = false
            }, cancellationToken);
            context.EnsureSucceeded(disableExtension, "Disabling the extended camera zoom range");
            var expectedRestoredRootSize = Math.Clamp(100d, baselineRangeMinimum.Value, baselineRangeMaximum.Value);
            AssertCameraZoomExtensionTransition(
                disableExtension.StructuredContent,
                expectedChanged: true,
                expectedPreviousEnabled: true,
                expectedEnabled: false,
                expectedPreviousMinimum: 0d,
                expectedPreviousMaximum: 100d,
                expectedMinimum: baselineRangeMinimum.Value,
                expectedMaximum: baselineRangeMaximum.Value,
                expectedRootSize: expectedRestoredRootSize,
                expectedRootSizeClamped: expectedRestoredRootSize != 100d,
                "Disabling the camera zoom extension");

            var disabledCamera = JsonNodeHelpers.GetPath(disableExtension.StructuredContent, "camera")
                ?? throw new InvalidOperationException("Disabling the camera zoom extension did not return the resulting camera state.");
            await WaitForRenderedCameraFramesAsync(
                context,
                "camera_zoom_extension.disabled_frames",
                disabledCamera,
                expectedRestoredRootSize,
                cancellationToken);

            var disabledAfterFrames = await context.CallGameToolAsync("camera_zoom_extension.read_disabled_after_frames", "rimworld/get_camera_state", new { }, cancellationToken);
            context.EnsureSucceeded(disabledAfterFrames, "Reading the disabled camera extension state after rendered frames");
            AssertCameraZoomExtensionState(
                disabledAfterFrames.StructuredContent,
                expectedEnabled: false,
                baselineRangeMinimum.Value,
                baselineRangeMaximum.Value,
                expectedRestoredRootSize,
                "The disabled camera extension state after rendered frames");

            context.SetSummaryValue("baselineSizeRange", $"{baselineRangeMinimum.Value}..{baselineRangeMaximum.Value}");
            context.SetSummaryValue("baselineRootSize", baselineRootSize.Value.ToString());
            context.SetSummaryValue("extendedSizeRange", "0..100");
            context.SetSummaryValue("disabledRootSize", expectedRestoredRootSize.ToString());
            context.SetSummaryValue("stableAfterRenderedFrames", "true");
            context.SetScenarioData("baselineAfterFrames", baselineAfterFrames.StructuredContent);
            context.SetScenarioData("enableExtension", enableExtension.StructuredContent);
            context.SetScenarioData("enabledAfterFrames", enabledAfterFrames.StructuredContent);
            context.SetScenarioData("setExtendedRootSize", setExtendedRootSize.StructuredContent);
            context.SetScenarioData("disableExtension", disableExtension.StructuredContent);
            context.SetScenarioData("disabledAfterFrames", disabledAfterFrames.StructuredContent);
        }
        finally
        {
            try
            {
                var cleanupDisable = await context.CallGameToolAsync("camera_zoom_extension.cleanup_disable", "rimworld/set_camera_zoom_extension", new
                {
                    enabled = false
                }, cancellationToken);
                context.SetScenarioData("cleanupDisableExtension", cleanupDisable.StructuredContent);
                if (!cleanupDisable.Success || JsonNodeHelpers.ReadBoolean(cleanupDisable.StructuredContent, "enabled") != false)
                    context.Note("Cleanup warning: disabling the camera zoom extension did not report enabled=false.");
            }
            catch (Exception ex)
            {
                context.Note($"Cleanup warning: disabling the camera zoom extension failed: {ex.Message}");
            }

            if (baselineRootSize.HasValue)
            {
                try
                {
                    var cleanupRootSize = await context.CallGameToolAsync("camera_zoom_extension.cleanup_restore_root_size", "rimworld/set_camera_zoom", new
                    {
                        rootSize = baselineRootSize.Value
                    }, cancellationToken);
                    context.SetScenarioData("cleanupRestoreRootSize", cleanupRootSize.StructuredContent);
                    if (!cleanupRootSize.Success
                        || ReadRequiredCameraNumber(cleanupRootSize.StructuredContent, "Restoring the baseline camera root size", "rootSize") != baselineRootSize.Value)
                    {
                        context.Note($"Cleanup warning: restoring the baseline camera root size to {baselineRootSize.Value} did not succeed.");
                    }
                }
                catch (Exception ex)
                {
                    context.Note($"Cleanup warning: restoring the baseline camera root size failed: {ex.Message}");
                }
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "camera_zoom_extension.final_bridge_status",
            "camera_zoom_extension.collect_operation_events",
            "camera_zoom_extension.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task WaitForRenderedCameraFramesAsync(
        SmokeScenarioContext context,
        string stepName,
        JsonNode? camera,
        double rootSize,
        CancellationToken cancellationToken)
    {
        var mapX = ReadRequiredCameraNumber(camera, "Preparing to wait for rendered camera frames", "mapPosition", "x");
        var mapZ = ReadRequiredCameraNumber(camera, "Preparing to wait for rendered camera frames", "mapPosition", "z");
        var cellX = Math.Max(0, checked((int)Math.Floor(mapX)));
        var cellZ = Math.Max(0, checked((int)Math.Floor(mapZ)));

        var frame = await context.CallGameToolAsync(stepName, "rimworld/frame_cell_rect", new
        {
            x = cellX,
            z = cellZ,
            width = 1,
            height = 1,
            paddingCells = 0,
            rootSize
        }, cancellationToken);
        context.EnsureSucceeded(frame, "Waiting for two rendered camera frames");
    }

    private static void AssertCameraZoomExtensionTransition(
        JsonNode? response,
        bool expectedChanged,
        bool expectedPreviousEnabled,
        bool expectedEnabled,
        double expectedPreviousMinimum,
        double expectedPreviousMaximum,
        double expectedMinimum,
        double expectedMaximum,
        double expectedRootSize,
        bool expectedRootSizeClamped,
        string action)
    {
        if (JsonNodeHelpers.ReadBoolean(response, "changed") != expectedChanged)
            throw new InvalidOperationException($"{action} did not report changed={expectedChanged}.");
        if (JsonNodeHelpers.ReadBoolean(response, "previousEnabled") != expectedPreviousEnabled)
            throw new InvalidOperationException($"{action} did not report previousEnabled={expectedPreviousEnabled}.");
        if (JsonNodeHelpers.ReadBoolean(response, "enabled") != expectedEnabled)
            throw new InvalidOperationException($"{action} did not report enabled={expectedEnabled}.");

        AssertExactCameraRange(response, "previousSizeRange", expectedPreviousMinimum, expectedPreviousMaximum, action);
        AssertExactCameraRange(response, "sizeRange", expectedMinimum, expectedMaximum, action);

        var rootSize = ReadRequiredCameraNumber(response, action, "rootSize");
        if (rootSize != expectedRootSize)
            throw new InvalidOperationException($"{action} reported rootSize={rootSize} instead of {expectedRootSize}.");
        if (JsonNodeHelpers.ReadBoolean(response, "rootSizeClamped") != expectedRootSizeClamped)
            throw new InvalidOperationException($"{action} did not report rootSizeClamped={expectedRootSizeClamped}.");

        var camera = JsonNodeHelpers.GetPath(response, "camera")
            ?? throw new InvalidOperationException($"{action} did not return the resulting camera state.");
        AssertCameraZoomExtensionState(camera, expectedEnabled, expectedMinimum, expectedMaximum, expectedRootSize, action);
    }

    private static void AssertCameraZoomExtensionState(
        JsonNode? camera,
        bool expectedEnabled,
        double expectedMinimum,
        double expectedMaximum,
        double expectedRootSize,
        string action)
    {
        if (JsonNodeHelpers.ReadBoolean(camera, "cameraZoomExtensionEnabled") != expectedEnabled)
            throw new InvalidOperationException($"{action} did not report cameraZoomExtensionEnabled={expectedEnabled}.");

        AssertExactCameraRange(camera, "sizeRange", expectedMinimum, expectedMaximum, action);
        var rootSize = ReadRequiredCameraNumber(camera, action, "rootSize");
        if (rootSize != expectedRootSize)
            throw new InvalidOperationException($"{action} reported rootSize={rootSize} instead of {expectedRootSize}.");
    }

    private static void AssertExactCameraRange(JsonNode? node, string propertyName, double expectedMinimum, double expectedMaximum, string action)
    {
        var minimum = ReadRequiredCameraNumber(node, action, propertyName, "min");
        var maximum = ReadRequiredCameraNumber(node, action, propertyName, "max");
        if (minimum != expectedMinimum || maximum != expectedMaximum)
        {
            throw new InvalidOperationException(
                $"{action} reported {propertyName}={minimum}..{maximum} instead of {expectedMinimum}..{expectedMaximum}.");
        }
    }

    private static double ReadRequiredCameraNumber(JsonNode? node, string action, params string[] path)
    {
        return JsonNodeHelpers.ReadDouble(node, path)
            ?? throw new InvalidOperationException($"{action} did not report the required numeric field '{string.Join(".", path)}'.");
    }

    private static async Task RunMainTabNavigationAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("main_tab.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("main_tab.snapshot_bridge_status", cancellationToken);

        var listMainTabs = await context.CallGameToolAsync("main_tab.list_main_tabs", "rimworld/list_main_tabs", new
        {
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(listMainTabs, "Listing visible RimWorld main tabs");

        var tabs = JsonNodeHelpers.ReadArray(listMainTabs.StructuredContent, "tabs");
        if (tabs.Count == 0)
            throw new InvalidOperationException("Main-tab discovery returned no visible tabs.");

        var workTab = ResolveMainTabNode(tabs, "Work", "RimWorld.MainTabWindow_Work");
        var mainTabId = ReadRequiredString(workTab, "targetId");

        var openMainTab = await context.CallGameToolAsync("main_tab.open", "rimworld/open_main_tab", new
        {
            mainTabId
        }, cancellationToken);
        context.EnsureSucceeded(openMainTab, $"Opening main tab '{mainTabId}'");

        var uiState = await context.CallGameToolAsync("main_tab.get_ui_state", "rimworld/get_ui_state", new { }, cancellationToken);
        context.EnsureSucceeded(uiState, "Reading UI state after opening the Work main tab");

        if (JsonNodeHelpers.ReadBoolean(uiState.StructuredContent, "mainTabOpen") != true)
            throw new InvalidOperationException("UI state did not report an open main tab after opening Work.");
        if (!string.Equals(JsonNodeHelpers.ReadString(uiState.StructuredContent, "openMainTabId"), mainTabId, StringComparison.Ordinal))
            throw new InvalidOperationException("UI state did not report the expected main-tab target id after opening Work.");
        if (!string.Equals(JsonNodeHelpers.ReadString(uiState.StructuredContent, "openMainTabType"), "RimWorld.MainTabWindow_Work", StringComparison.Ordinal))
            throw new InvalidOperationException("UI state did not report the Work main-tab window type.");

        var screenTargets = await context.CallGameToolAsync("main_tab.get_screen_targets", "rimworld/get_screen_targets", new { }, cancellationToken);
        context.EnsureSucceeded(screenTargets, "Reading screen targets after opening the Work main tab");

        var mainTabTarget = JsonNodeHelpers.GetPath(screenTargets.StructuredContent, "targets", "mainTab");
        if (mainTabTarget == null)
            throw new InvalidOperationException("Screen targets did not expose the open main tab.");
        if (!string.Equals(JsonNodeHelpers.ReadString(mainTabTarget, "targetId"), mainTabId, StringComparison.Ordinal))
            throw new InvalidOperationException("Screen targets did not return the expected Work main-tab target id.");

        var screenshotFileName = BuildScreenshotFileName(context.Report.StartedAtUtc) + "_work_tab";
        var screenshot = await context.CallGameToolAsync("main_tab.take_screenshot", "rimworld/take_screenshot", new
        {
            fileName = screenshotFileName,
            includeTargets = true,
            clipTargetId = mainTabId
        }, cancellationToken);
        context.EnsureSucceeded(screenshot, $"Capturing clipped screenshot for main tab '{mainTabId}'");

        if (JsonNodeHelpers.ReadBoolean(screenshot.StructuredContent, "clipped") != true)
            throw new InvalidOperationException("The main-tab screenshot was not reported as clipped.");
        if (!string.Equals(JsonNodeHelpers.ReadString(screenshot.StructuredContent, "clipTargetId"), mainTabId, StringComparison.Ordinal))
            throw new InvalidOperationException("The main-tab screenshot did not preserve the expected clip target id.");
        if (JsonNodeHelpers.ReadInt64(screenshot.StructuredContent, "sizeBytes").GetValueOrDefault() <= 0)
            throw new InvalidOperationException("The main-tab screenshot did not report a valid file artifact.");

        if (context.HumanVerificationEnabled)
        {
            var screenshotPath = ReadRequiredString(screenshot.StructuredContent, "path");
            await context.ExportHumanVerificationArtifactAsync(
                "work_tab_screenshot",
                screenshotPath,
                "Clipped screenshot of the open RimWorld Work main tab.",
                [
                    "The screenshot should show the Work/Priorities tab clipped to the tab window area.",
                    "This verifies that built-in main tabs can be opened and clipped just like modal windows."
                ],
                cancellationToken);
        }

        var closeMainTab = await context.CallGameToolAsync("main_tab.close", "rimworld/close_main_tab", new
        {
            mainTabId
        }, cancellationToken);
        context.EnsureSucceeded(closeMainTab, $"Closing main tab '{mainTabId}'");

        var closedUiState = await context.CallGameToolAsync("main_tab.get_ui_state_closed", "rimworld/get_ui_state", new { }, cancellationToken);
        context.EnsureSucceeded(closedUiState, "Reading UI state after closing the Work main tab");

        if (JsonNodeHelpers.ReadBoolean(closedUiState.StructuredContent, "mainTabOpen") == true)
            throw new InvalidOperationException("UI state still reported an open main tab after closing Work.");

        context.SetSummaryValue("mainTabId", mainTabId);
        context.SetSummaryValue("mainTabType", ReadRequiredString(mainTabTarget, "type"));
        context.SetScenarioData("mainTabs", new JsonArray(tabs.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("openMainTab", openMainTab.StructuredContent);
        context.SetScenarioData("uiState", uiState.StructuredContent);
        context.SetScenarioData("screenTargets", JsonNodeHelpers.GetPath(screenTargets.StructuredContent, "targets"));
        context.SetScenarioData("screenshot", screenshot.StructuredContent);
        context.SetScenarioData("closeMainTab", closeMainTab.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "main_tab.final_bridge_status",
            "main_tab.collect_operation_events",
            "main_tab.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunUiLayoutRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("ui_layout.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("ui_layout.snapshot_bridge_status", cancellationToken);

        var openMainTab = await context.CallGameToolAsync("ui_layout.open_work_tab", "rimworld/open_main_tab", new
        {
            mainTabId = "main-tab:Work"
        }, cancellationToken);
        context.EnsureSucceeded(openMainTab, "Opening the Work main tab before capturing UI layout");

        var (surface, checkbox) = await CaptureWorkTabCheckboxAsync(context, "ui_layout.capture_initial", "Capturing the initial Work main-tab layout", cancellationToken);
        AssertNoDuplicateLabels(surface);
        var initialTargetId = ReadRequiredString(checkbox, "targetId");
        var initialChecked = JsonNodeHelpers.ReadBoolean(checkbox, "isChecked");
        if (!initialChecked.HasValue)
            throw new InvalidOperationException("The captured Work-tab checkbox did not expose a boolean checked state.");

        var setUiHover = await context.CallGameToolAsync("ui_layout.set_ui_hover", "rimworld/set_hover_target", new
        {
            targetId = initialTargetId
        }, cancellationToken);
        context.EnsureSucceeded(setUiHover, $"Setting UI hover target '{initialTargetId}'");

        var hoveredTargets = await context.CallGameToolAsync("ui_layout.capture_hover_targets", "rimworld/get_screen_targets", new
        {
        }, cancellationToken);
        context.EnsureSucceeded(hoveredTargets, "Capturing screen targets after setting the UI hover target");

        var uiHoverTarget = JsonNodeHelpers.GetPath(hoveredTargets.StructuredContent, "targets", "hoverTarget");
        if (uiHoverTarget == null)
            throw new InvalidOperationException("Screen targets did not report an active UI hover target.");
        if (!string.Equals(ReadRequiredString(uiHoverTarget, "kind"), "ui_element", StringComparison.Ordinal))
            throw new InvalidOperationException("Screen targets reported the wrong hover target kind for the UI hover check.");
        if (!string.Equals(ReadRequiredString(uiHoverTarget, "targetId"), initialTargetId, StringComparison.Ordinal))
            throw new InvalidOperationException("Screen targets reported a different UI hover target id than the one requested.");

        var clippedScreenshot = await context.CallGameToolAsync("ui_layout.clip_checkbox", "rimworld/take_screenshot", new
        {
            fileName = BuildScreenshotFileName(context.Report.StartedAtUtc) + "_ui_checkbox",
            includeTargets = true,
            clipTargetId = initialTargetId
        }, cancellationToken);
        context.EnsureSucceeded(clippedScreenshot, $"Capturing a screenshot clipped to UI target '{initialTargetId}'");
        if (JsonNodeHelpers.ReadBoolean(clippedScreenshot.StructuredContent, "clipped") != true)
            throw new InvalidOperationException("The UI control screenshot was not reported as clipped.");

        var clearUiHover = await context.CallGameToolAsync("ui_layout.clear_ui_hover", "rimworld/clear_hover_target", new
        {
        }, cancellationToken);
        context.EnsureSucceeded(clearUiHover, "Clearing the UI hover target after the screenshot capture");

        var clearedHoverTargets = await context.CallGameToolAsync("ui_layout.capture_cleared_hover_targets", "rimworld/get_screen_targets", new
        {
        }, cancellationToken);
        context.EnsureSucceeded(clearedHoverTargets, "Capturing screen targets after clearing the UI hover target");
        if (JsonNodeHelpers.GetPath(clearedHoverTargets.StructuredContent, "targets", "hoverTarget") != null)
            throw new InvalidOperationException("Screen targets still reported a hover target after the UI hover target was cleared.");

        var clickCheckbox = await context.CallGameToolAsync("ui_layout.click_checkbox", "rimworld/click_ui_target", new
        {
            targetId = initialTargetId,
            timeoutMs = 3000
        }, cancellationToken);
        context.EnsureSucceeded(clickCheckbox, $"Clicking UI target '{initialTargetId}'");

        var (_, toggledCheckbox) = await CaptureWorkTabCheckboxAsync(context, "ui_layout.capture_toggled", "Capturing the Work main-tab layout after clicking the checkbox", cancellationToken);
        var toggledChecked = JsonNodeHelpers.ReadBoolean(toggledCheckbox, "isChecked");
        if (!toggledChecked.HasValue)
            throw new InvalidOperationException("The toggled Work-tab checkbox did not expose a boolean checked state.");
        if (toggledChecked.Value == initialChecked.Value)
            throw new InvalidOperationException("Clicking the captured Work-tab checkbox did not change its checked state.");

        var restoreTargetId = ReadRequiredString(toggledCheckbox, "targetId");
        var restoreCheckbox = await context.CallGameToolAsync("ui_layout.restore_checkbox", "rimworld/click_ui_target", new
        {
            targetId = restoreTargetId,
            timeoutMs = 3000
        }, cancellationToken);
        context.EnsureSucceeded(restoreCheckbox, $"Restoring UI target '{restoreTargetId}' to its original state");

        var (_, restoredCheckbox) = await CaptureWorkTabCheckboxAsync(context, "ui_layout.capture_restored", "Capturing the Work main-tab layout after restoring the checkbox", cancellationToken);
        var restoredChecked = JsonNodeHelpers.ReadBoolean(restoredCheckbox, "isChecked");
        if (restoredChecked != initialChecked)
            throw new InvalidOperationException("Restoring the Work-tab checkbox did not return it to the original checked state.");

        var closeMainTab = await context.CallGameToolAsync("ui_layout.close_work_tab", "rimworld/close_main_tab", new
        {
            mainTabId = "main-tab:Work"
        }, cancellationToken);
        context.EnsureSucceeded(closeMainTab, "Closing the Work main tab after the UI layout roundtrip");

        var colonists = await context.CallGameToolAsync("ui_layout.list_colonists_for_hover", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for the hover roundtrip check");

        var firstColonist = ResolveFirstColonist(colonists.StructuredContent);
        var firstColonistId = ReadRequiredString(firstColonist, "pawnId");
        var setPawnHover = await context.CallGameToolAsync("ui_layout.set_pawn_hover", "rimworld/set_hover_target", new
        {
            pawnId = firstColonistId
        }, cancellationToken);
        context.EnsureSucceeded(setPawnHover, $"Setting a pawn hover target for '{firstColonistId}'");

        var mapHoverTargets = await context.CallGameToolAsync("ui_layout.capture_map_hover_targets", "rimworld/get_screen_targets", new
        {
        }, cancellationToken);
        context.EnsureSucceeded(mapHoverTargets, "Capturing screen targets after setting the pawn hover target");

        var pawnHoverTarget = JsonNodeHelpers.GetPath(mapHoverTargets.StructuredContent, "targets", "hoverTarget");
        if (pawnHoverTarget == null)
            throw new InvalidOperationException("Screen targets did not report an active pawn hover target.");
        if (!string.Equals(ReadRequiredString(pawnHoverTarget, "kind"), "pawn", StringComparison.Ordinal))
            throw new InvalidOperationException("Screen targets reported the wrong hover target kind for the pawn hover check.");
        if (!string.Equals(ReadRequiredString(pawnHoverTarget, "targetId"), firstColonistId, StringComparison.Ordinal))
            throw new InvalidOperationException("Screen targets reported a different pawn hover target id than the one requested.");

        var clearPawnHover = await context.CallGameToolAsync("ui_layout.clear_pawn_hover", "rimworld/clear_hover_target", new
        {
        }, cancellationToken);
        context.EnsureSucceeded(clearPawnHover, "Clearing the pawn hover target after the map hover roundtrip");

        context.SetSummaryValue("uiTargetId", initialTargetId);
        context.SetSummaryValue("checkboxSource", ReadRequiredString(checkbox, "source"));
        context.SetScenarioData("initialCheckbox", checkbox);
        context.SetScenarioData("setUiHover", setUiHover.StructuredContent);
        context.SetScenarioData("hoveredTargets", hoveredTargets.StructuredContent);
        context.SetScenarioData("clippedScreenshot", clippedScreenshot.StructuredContent);
        context.SetScenarioData("clearUiHover", clearUiHover.StructuredContent);
        context.SetScenarioData("clearedHoverTargets", clearedHoverTargets.StructuredContent);
        context.SetScenarioData("clickCheckbox", clickCheckbox.StructuredContent);
        context.SetScenarioData("toggledCheckbox", toggledCheckbox);
        context.SetScenarioData("restoreCheckbox", restoreCheckbox.StructuredContent);
        context.SetScenarioData("restoredCheckbox", restoredCheckbox);
        context.SetScenarioData("setPawnHover", setPawnHover.StructuredContent);
        context.SetScenarioData("mapHoverTargets", mapHoverTargets.StructuredContent);
        context.SetScenarioData("clearPawnHover", clearPawnHover.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "ui_layout.final_bridge_status",
            "ui_layout.collect_operation_events",
            "ui_layout.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunDebugActionPawnTargetAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("debug_actions_pawn.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("debug_actions_pawn.snapshot_bridge_status", cancellationToken);

        var toggleSearch = await context.CallGameToolAsync("debug_actions_pawn.search_toggle", "rimworld/search_debug_actions", new
        {
            query = "Toggle Job Logging",
            limit = 10,
            includeHidden = false,
            supportedOnly = true,
            requiredTargetKind = "pawn"
        }, cancellationToken);
        context.EnsureSucceeded(toggleSearch, "Searching globally for the Toggle Job Logging debug action");

        var toggleMatches = JsonNodeHelpers.ReadArray(toggleSearch.StructuredContent, "matches");
        var toggleJobLoggingPath = ResolveDebugActionSearchPath(toggleMatches, @"Actions\T: Toggle Job Logging");

        var detailsSearch = await context.CallGameToolAsync("debug_actions_pawn.search_log_job_details", "rimworld/search_debug_actions", new
        {
            query = "Log Job Details",
            limit = 10,
            includeHidden = false,
            supportedOnly = true,
            requiredTargetKind = "pawn"
        }, cancellationToken);
        context.EnsureSucceeded(detailsSearch, "Searching globally for the Log Job Details debug action");

        var detailsMatches = JsonNodeHelpers.ReadArray(detailsSearch.StructuredContent, "matches");
        var logJobDetailsPath = ResolveDebugActionSearchPath(detailsMatches, @"Actions\T: Log Job Details");

        // Log Job Details logs nothing for a pawn without a current job, for example in a paused game that an earlier
        // scenario left behind. Advance the game until a colonist has a job.
        string? pawnName = null;
        for (var attempt = 0; attempt < 10 && pawnName == null; attempt++)
        {
            var colonists = await context.CallGameToolAsync($"debug_actions_pawn.list_colonists_{attempt}", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for the pawn-target debug-action scenario");
            pawnName = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists")
                .Where(colonist => !string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(colonist, "job")))
                .Select(colonist => JsonNodeHelpers.ReadString(colonist, "name"))
                .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));
            if (pawnName != null)
                break;

            var step = await context.CallGameToolAsync($"debug_actions_pawn.step_{attempt}", "rimworld/step_game_ticks", new { ticks = 60 }, cancellationToken);
            context.EnsureSucceeded(step, "Advancing the game until a colonist has a current job");
        }

        if (pawnName == null)
            throw new InvalidOperationException("No current-map colonist had a current job within 600 ticks.");

        var toggleNode = await context.CallGameToolAsync("debug_actions_pawn.get_toggle", "rimworld/get_debug_action", new
        {
            path = toggleJobLoggingPath,
            includeChildren = false
        }, cancellationToken);
        context.EnsureSucceeded(toggleNode, $"Reading debug-action metadata for '{toggleJobLoggingPath}'");

        if (!string.Equals(JsonNodeHelpers.ReadString(toggleNode.StructuredContent, "node", "execution", "kind"), "PawnTarget", StringComparison.Ordinal))
            throw new InvalidOperationException($"Debug action '{toggleJobLoggingPath}' was not reported as a pawn-target action.");
        if (JsonNodeHelpers.ReadBoolean(toggleNode.StructuredContent, "node", "execution", "supported") != true)
            throw new InvalidOperationException($"Debug action '{toggleJobLoggingPath}' was not reported as executable with a pawn target.");
        if (!string.Equals(JsonNodeHelpers.ReadString(toggleNode.StructuredContent, "node", "execution", "requiredTargetKind"), "pawn", StringComparison.Ordinal))
            throw new InvalidOperationException($"Debug action '{toggleJobLoggingPath}' did not report the required target kind as 'pawn'.");

        var originalToggleState = JsonNodeHelpers.ReadBoolean(toggleNode.StructuredContent, "node", "on") == true;
        var currentToggleState = originalToggleState;

        try
        {
            if (currentToggleState)
            {
                var disableToggle = await context.CallGameToolAsync("debug_actions_pawn.disable_toggle", "rimworld/execute_debug_action", new
                {
                    path = toggleJobLoggingPath,
                    pawnName
                }, cancellationToken);
                context.EnsureSucceeded(disableToggle, $"Disabling pawn job logging for '{pawnName}'");
                currentToggleState = false;
            }

            var enableToggle = await context.CallGameToolAsync("debug_actions_pawn.enable_toggle", "rimworld/execute_debug_action", new
            {
                path = toggleJobLoggingPath,
                pawnName
            }, cancellationToken);
            context.EnsureSucceeded(enableToggle, $"Enabling pawn job logging for '{pawnName}'");
            currentToggleState = true;

            var toggleTargetName = JsonNodeHelpers.ReadString(enableToggle.StructuredContent, "targetPawn", "name");
            if (!string.Equals(toggleTargetName, pawnName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Debug-action execution targeted '{toggleTargetName}' instead of '{pawnName}'.");

            var logJobDetails = await context.CallGameToolAsync("debug_actions_pawn.log_job_details", "rimworld/execute_debug_action", new
            {
                path = logJobDetailsPath,
                pawnName
            }, cancellationToken);
            context.EnsureSucceeded(logJobDetails, $"Logging job details for '{pawnName}'");

            var detailLogArray = JsonNodeHelpers.ReadArray(logJobDetails.StructuredContent, "effects", "logs");
            if (detailLogArray.Count == 0)
                throw new InvalidOperationException($"Debug action '{logJobDetailsPath}' did not emit any captured logs for '{pawnName}'.");

            context.SetSummaryValue("targetPawn", pawnName);
            context.SetSummaryValue("toggleJobLoggingPath", toggleJobLoggingPath);
            context.SetSummaryValue("logJobDetailsPath", logJobDetailsPath);
            context.SetSummaryValue("toggleSearchCount", toggleMatches.Count.ToString());
            context.SetSummaryValue("detailsSearchCount", detailsMatches.Count.ToString());
            context.SetSummaryValue("jobDetailLogCount", detailLogArray.Count.ToString());
            context.SetScenarioData("toggleSearch", new JsonArray(toggleMatches.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("detailsSearch", new JsonArray(detailsMatches.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("toggleNode", toggleNode.StructuredContent);
            context.SetScenarioData("enableToggle", enableToggle.StructuredContent);
            context.SetScenarioData("logJobDetails", logJobDetails.StructuredContent);
        }
        finally
        {
            if (currentToggleState != originalToggleState)
            {
                var restoreToggle = await context.CallGameToolAsync("debug_actions_pawn.restore_toggle", "rimworld/execute_debug_action", new
                {
                    path = toggleJobLoggingPath,
                    pawnName
                }, cancellationToken);
                context.EnsureSucceeded(restoreToggle, $"Restoring pawn job logging for '{pawnName}'");
                context.SetScenarioData("restoreToggle", restoreToggle.StructuredContent);
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "debug_actions_pawn.final_bridge_status",
            "debug_actions_pawn.collect_operation_events",
            "debug_actions_pawn.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunContextMenuCancelRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("context_menu.wait_for_long_event_idle", cancellationToken);

        var baselineUiState = await EnsureNoDialogWindowsAsync(context, "context_menu.normalize", cancellationToken);
        var baselineWindowCount = JsonNodeHelpers.ReadInt32(baselineUiState, "windowCount").GetValueOrDefault();

        var colonists = await context.CallGameToolAsync("context_menu.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for the context-menu cancel roundtrip");

        var pawnName = ResolveFirstColonistName(colonists.StructuredContent);
        var pawnPosition = ResolvePawnPosition(colonists.StructuredContent, pawnName);
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var selectPawn = await context.CallGameToolAsync("context_menu.select_pawn", "rimworld/select_pawn", new
        {
            pawnName,
            append = false
        }, cancellationToken);
        context.EnsureSucceeded(selectPawn, $"Selecting colonist '{pawnName}' before opening a context menu");

        var observationWindow = await context.BeginObservationWindowAsync("context_menu.snapshot_bridge_status", cancellationToken);

        var openContextMenuResult = await OpenVanillaContextMenuNearPawnAsync(
            context,
            "context_menu",
            pawnName,
            pawnPosition,
            cancellationToken);
        var openContextMenu = openContextMenuResult.OpenContextMenu;
        var openedCell = openContextMenuResult.Cell;

        var uiStateAfterOpen = await context.CallGameToolAsync("context_menu.get_ui_state_after_open", "rimworld/get_ui_state", new { }, cancellationToken);
        context.EnsureSucceeded(uiStateAfterOpen, "Reading RimWorld UI state after opening a context menu");

        var floatMenuOpenAfterOpen = JsonNodeHelpers.ReadBoolean(uiStateAfterOpen.StructuredContent, "floatMenuOpen") == true;
        if (!floatMenuOpenAfterOpen)
            throw new InvalidOperationException("Opening the context menu did not expose a float menu on the RimWorld window stack.");

        var screenTargets = await context.CallGameToolAsync("context_menu.get_screen_targets", "rimworld/get_screen_targets", new { }, cancellationToken);
        context.EnsureSucceeded(screenTargets, "Reading screen-space target metadata after opening a context menu");
        var contextMenuTargets = JsonNodeHelpers.GetPath(screenTargets.StructuredContent, "targets", "contextMenu");
        if (contextMenuTargets == null)
            throw new InvalidOperationException("Screen target metadata did not expose the active context menu.");

        var targetOptionCount = JsonNodeHelpers.ReadInt32(contextMenuTargets, "optionCount").GetValueOrDefault();
        var openedOptionCount = JsonNodeHelpers.ReadInt32(openContextMenu.StructuredContent, "optionCount").GetValueOrDefault();
        if (targetOptionCount != openedOptionCount)
            throw new InvalidOperationException("Screen target metadata did not report the same number of context-menu options as the open-context-menu call.");

        var optionTargets = JsonNodeHelpers.ReadArray(contextMenuTargets, "options");
        var firstOptionRect = optionTargets.Count > 0 ? JsonNodeHelpers.GetPath(optionTargets[0], "rect") : null;
        if (firstOptionRect == null
            || JsonNodeHelpers.ReadDouble(firstOptionRect, "width").GetValueOrDefault() <= 0
            || JsonNodeHelpers.ReadDouble(firstOptionRect, "height").GetValueOrDefault() <= 0)
        {
            throw new InvalidOperationException("Context-menu target metadata did not include a valid rect for the first option.");
        }

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.context_menu_open",
                "context_menu_open",
                "Active float menu before the harness closes it with semantic cancel input.",
                [
                    $"The colonist '{pawnName}' should be selected.",
                    "A float menu should be visible near the upper-left area of the game view.",
                    "This image is the state the harness validates before sending rimworld/press_cancel."
                ],
                cancellationToken);
        }

        var pressCancel = await context.CallGameToolAsync("context_menu.press_cancel", "rimworld/press_cancel", new { }, cancellationToken);
        context.EnsureSucceeded(pressCancel, "Sending semantic cancel input to close the context menu");

        var afterCancel = JsonNodeHelpers.GetPath(pressCancel.StructuredContent, "after");
        var floatMenuOpenAfterCancel = JsonNodeHelpers.ReadBoolean(afterCancel, "floatMenuOpen") == true;
        var closedWindowTypes = JsonNodeHelpers.ReadArray(pressCancel.StructuredContent, "closedWindowTypes");
        if (floatMenuOpenAfterCancel || closedWindowTypes.Any(type => IsFloatMenuWindowType(JsonNodeHelpers.ReadString(type))) == false)
            throw new InvalidOperationException("Semantic cancel input did not close the context-menu float menu.");

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.context_menu_after_cancel",
                "context_menu_after_cancel",
                "Scene immediately after semantic cancel input closed the float menu.",
                [
                    "The float menu should be gone.",
                    $"The colonist '{pawnName}' should still be selected.",
                    "This confirms the menu was dismissed without depending on desktop focus."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("selectedPawn", pawnName);
        context.SetSummaryValue("targetCell", $"{openedCell.X},{openedCell.Z}");
        context.SetSummaryValue("openedWindowType", JsonNodeHelpers.ReadString(uiStateAfterOpen.StructuredContent, "topWindowType"));
        context.SetSummaryValue("windowCountBeforeOpen", baselineWindowCount.ToString());
        context.SetSummaryValue("windowCountAfterOpen", JsonNodeHelpers.ReadString(uiStateAfterOpen.StructuredContent, "windowCount"));
        context.SetSummaryValue("windowCountAfterCancel", JsonNodeHelpers.ReadString(afterCancel, "windowCount"));
        context.SetScenarioData("baselineUiState", baselineUiState);
        context.SetScenarioData("openContextMenu", openContextMenu.StructuredContent);
        context.SetScenarioData("uiStateAfterOpen", uiStateAfterOpen.StructuredContent);
        context.SetScenarioData("screenTargets", JsonNodeHelpers.GetPath(screenTargets.StructuredContent, "targets"));
        context.SetScenarioData("pressCancel", pressCancel.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "context_menu.final_bridge_status",
            "context_menu.collect_operation_events",
            "context_menu.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunScreenTargetClickRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("target_click.wait_for_long_event_idle", cancellationToken);

        await EnsureNoDialogWindowsAsync(context, "target_click.normalize", cancellationToken);

        var colonists = await context.CallGameToolAsync("target_click.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for the screen-target click roundtrip");

        var pawnName = ResolveFirstColonistName(colonists.StructuredContent);
        var pawnPosition = ResolvePawnPosition(colonists.StructuredContent, pawnName);
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var selectPawn = await context.CallGameToolAsync("target_click.select_pawn", "rimworld/select_pawn", new
        {
            pawnName,
            append = false
        }, cancellationToken);
        context.EnsureSucceeded(selectPawn, $"Selecting colonist '{pawnName}' before clicking screen targets");

        var observationWindow = await context.BeginObservationWindowAsync("target_click.snapshot_bridge_status", cancellationToken);

        var dismissMenu = await OpenVanillaContextMenuNearPawnAsync(
            context,
            "target_click.dismiss",
            pawnName,
            pawnPosition,
            cancellationToken);
        var dismissTargets = await context.CallGameToolAsync("target_click.dismiss.get_screen_targets", "rimworld/get_screen_targets", new { }, cancellationToken);
        context.EnsureSucceeded(dismissTargets, "Reading screen targets before clicking a dismiss target");

        var dismissContextMenuTargets = JsonNodeHelpers.GetPath(dismissTargets.StructuredContent, "targets", "contextMenu");
        if (dismissContextMenuTargets == null)
            throw new InvalidOperationException("Screen target metadata did not expose the active context menu before clicking its dismiss target.");

        var dismissTargetId = JsonNodeHelpers.ReadString(dismissContextMenuTargets, "dismissTargetId");
        if (string.IsNullOrWhiteSpace(dismissTargetId))
            throw new InvalidOperationException("Screen target metadata did not expose a dismiss target id for the active context menu.");

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.screen_target_dismiss_open",
                "screen_target_dismiss_open",
                "Float menu just before the harness clicks its dismiss target id.",
                [
                    "A float menu should be visible.",
                    "The next automated step clicks the menu's dismissTargetId instead of sending a generic cancel input.",
                    "This shows the exact UI state referenced by the actionable target metadata."
                ],
                cancellationToken);
        }

        var clickDismiss = await context.CallGameToolAsync("target_click.dismiss.click_screen_target", "rimworld/click_screen_target", new
        {
            targetId = dismissTargetId
        }, cancellationToken);
        context.EnsureSucceeded(clickDismiss, "Clicking the context-menu dismiss target");

        if (JsonNodeHelpers.ReadBoolean(clickDismiss.StructuredContent, "after", "floatMenuOpen") == true)
            throw new InvalidOperationException("Clicking the dismiss target did not close the float menu.");
        if (!string.Equals(JsonNodeHelpers.ReadString(clickDismiss.StructuredContent, "targetKind"), "window_dismiss", StringComparison.Ordinal))
            throw new InvalidOperationException("Clicking the dismiss target did not report a window_dismiss target kind.");
        if (!string.Equals(JsonNodeHelpers.ReadString(clickDismiss.StructuredContent, "actionKind"), "dismiss_window", StringComparison.Ordinal))
            throw new InvalidOperationException("Clicking the dismiss target did not report a dismiss_window action kind.");

        var dismissClosedWindowTypes = JsonNodeHelpers.ReadArray(clickDismiss.StructuredContent, "closedWindowTypes");
        if (!dismissClosedWindowTypes.Any(type => IsFloatMenuWindowType(JsonNodeHelpers.ReadString(type))))
            throw new InvalidOperationException("Clicking the dismiss target did not close a Verse.FloatMenu window.");

        var optionMenu = await OpenVanillaContextMenuNearPawnAsync(
            context,
            "target_click.option",
            pawnName,
            pawnPosition,
            cancellationToken,
            requireDirectExecutableOption: true);
        var optionTargets = await context.CallGameToolAsync("target_click.option.get_screen_targets", "rimworld/get_screen_targets", new { }, cancellationToken);
        context.EnsureSucceeded(optionTargets, "Reading screen targets before clicking a context-menu option target");

        var optionContextMenuTargets = JsonNodeHelpers.GetPath(optionTargets.StructuredContent, "targets", "contextMenu");
        if (optionContextMenuTargets == null)
            throw new InvalidOperationException("Screen target metadata did not expose the active context menu before clicking an option target.");

        var optionTargetNodes = JsonNodeHelpers.ReadArray(optionContextMenuTargets, "options");
        if (optionMenu.DirectOptionIndex <= 0 || optionMenu.DirectOptionIndex > optionTargetNodes.Count)
            throw new InvalidOperationException("Could not align the resolved executable menu option with the current screen target metadata.");

        var optionTarget = optionTargetNodes[optionMenu.DirectOptionIndex - 1];
        var optionTargetId = JsonNodeHelpers.ReadString(optionTarget, "targetId");
        var optionLabel = JsonNodeHelpers.ReadString(optionTarget, "label");
        if (string.IsNullOrWhiteSpace(optionTargetId))
            throw new InvalidOperationException("Screen target metadata did not expose a target id for the executable context-menu option.");

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.screen_target_option_open",
                "screen_target_option_open",
                "Reopened float menu just before the harness clicks a specific context-menu option target id.",
                [
                    "A float menu should be visible again.",
                    $"The harness is about to click the option labeled '{optionLabel}' through rimworld/click_screen_target.",
                    "This demonstrates target-id-based action dispatch rather than generic UI input."
                ],
                cancellationToken);
        }

        var clickOption = await context.CallGameToolAsync("target_click.option.click_screen_target", "rimworld/click_screen_target", new
        {
            targetId = optionTargetId
        }, cancellationToken);
        context.EnsureSucceeded(clickOption, $"Clicking context-menu option target '{optionLabel}'");

        if (JsonNodeHelpers.ReadBoolean(clickOption.StructuredContent, "after", "floatMenuOpen") == true)
            throw new InvalidOperationException("Clicking the context-menu option target did not close the float menu.");
        if (!string.Equals(JsonNodeHelpers.ReadString(clickOption.StructuredContent, "targetKind"), "context_menu_option", StringComparison.Ordinal))
            throw new InvalidOperationException("Clicking the option target did not report a context_menu_option target kind.");
        if (!string.Equals(JsonNodeHelpers.ReadString(clickOption.StructuredContent, "actionKind"), "execute_context_menu_option", StringComparison.Ordinal))
            throw new InvalidOperationException("Clicking the option target did not report an execute_context_menu_option action kind.");
        if (JsonNodeHelpers.ReadInt32(clickOption.StructuredContent, "executedOptionIndex") != optionMenu.DirectOptionIndex)
            throw new InvalidOperationException("Clicking the option target did not execute the expected menu option index.");
        if (!string.Equals(JsonNodeHelpers.ReadString(clickOption.StructuredContent, "executedLabel"), optionLabel, StringComparison.Ordinal))
            throw new InvalidOperationException("Clicking the option target did not report the expected menu option label.");

        await context.WaitForLongEventIdleAsync("target_click.wait_for_long_event_idle_after_option_click", cancellationToken);

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.screen_target_after_option_click",
                "screen_target_after_option_click",
                "Scene after the harness clicked the specific context-menu option target id.",
                [
                    "The float menu should now be closed.",
                    $"The clicked option was '{optionLabel}'.",
                    "This image is captured after the target-id click path completed and the game returned to idle."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("selectedPawn", pawnName);
        context.SetSummaryValue("dismissTargetId", dismissTargetId);
        context.SetSummaryValue("dismissCell", $"{dismissMenu.Cell.X},{dismissMenu.Cell.Z}");
        context.SetSummaryValue("optionTargetId", optionTargetId);
        context.SetSummaryValue("optionCell", $"{optionMenu.Cell.X},{optionMenu.Cell.Z}");
        context.SetSummaryValue("executedOptionLabel", optionLabel);
        context.SetScenarioData("dismissScreenTargets", JsonNodeHelpers.GetPath(dismissTargets.StructuredContent, "targets"));
        context.SetScenarioData("dismissClick", clickDismiss.StructuredContent);
        context.SetScenarioData("optionScreenTargets", JsonNodeHelpers.GetPath(optionTargets.StructuredContent, "targets"));
        context.SetScenarioData("optionClick", clickOption.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "target_click.final_bridge_status",
            "target_click.collect_operation_events",
            "target_click.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunSelectionRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("selection.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("selection.snapshot_bridge_status", cancellationToken);

        var colonists = await context.CallGameToolAsync("selection.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for selection roundtrip");

        var pawnName = ResolveFirstColonistName(colonists.StructuredContent);
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");
        context.SetSummaryValue("selectedPawn", pawnName);

        var selectPawn = await context.CallGameToolAsync("selection.select_pawn", "rimworld/select_pawn", new
        {
            pawnName,
            append = false
        }, cancellationToken);
        context.EnsureSucceeded(selectPawn, $"Selecting colonist '{pawnName}'");
        var selectedCount = JsonNodeHelpers.ReadInt32(selectPawn.StructuredContent, "selectedCount");
        if (selectedCount != 1)
            throw new InvalidOperationException($"Selecting colonist '{pawnName}' did not produce exactly one selected pawn.");

        var selectedPawnName = JsonNodeHelpers.ReadString(selectPawn.StructuredContent, "selected", "name");
        if (!string.Equals(selectedPawnName, pawnName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"The selected colonist response did not match '{pawnName}'.");

        var jumpCamera = await context.CallGameToolAsync("selection.jump_camera_to_pawn", "rimworld/jump_camera_to_pawn", new
        {
            pawnName
        }, cancellationToken);
        context.EnsureSucceeded(jumpCamera, $"Jumping camera to colonist '{pawnName}'");

        var cameraState = await context.CallGameToolAsync("selection.get_camera_state", "rimworld/get_camera_state", new { }, cancellationToken);
        context.EnsureSucceeded(cameraState, "Reading camera state after jumping to the selected pawn");

        var clearSelection = await context.CallGameToolAsync("selection.clear_selection", "rimworld/clear_selection", new { }, cancellationToken);
        context.EnsureSucceeded(clearSelection, "Clearing the current selection");
        if (JsonNodeHelpers.ReadInt32(clearSelection.StructuredContent, "selectedCount") != 0)
            throw new InvalidOperationException("Clearing the current selection did not leave RimWorld with zero selected pawns.");

        context.SetSummaryValue("cameraMap", JsonNodeHelpers.ReadString(cameraState.StructuredContent, "map"));
        context.SetSummaryValue("cameraRootSize", JsonNodeHelpers.ReadString(cameraState.StructuredContent, "rootSize"));
        context.SetSummaryValue("selectionCleared", "true");
        context.SetScenarioData("selectedPawn", JsonValue.Create(pawnName));
        context.SetScenarioData("cameraState", cameraState.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "selection.final_bridge_status",
            "selection.collect_operation_events",
            "selection.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunSemanticDiagnosticsRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("semantic.wait_for_long_event_idle", cancellationToken);

        var baselineUiState = await EnsureNoDialogWindowsAsync(context, "semantic.normalize", cancellationToken);
        var observationWindow = await context.BeginObservationWindowAsync(
            "semantic.snapshot_bridge_status",
            cancellationToken,
            new SmokeObservationWindowOptions
            {
                IncludeDiagnosticEvents = true
            });

        var bridgeStatus = await context.CallGameToolAsync("semantic.bridge_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
        context.EnsureSucceeded(bridgeStatus, "Reading bridge status for the semantic diagnostics roundtrip");
        if (JsonNodeHelpers.ReadBoolean(bridgeStatus.StructuredContent, "state", "automationReady") != true)
            throw new InvalidOperationException("The semantic diagnostics roundtrip requires an automation-ready game.");

        var capabilityList = await context.CallGameToolAsync("semantic.list_capabilities", "rimbridge/list_capabilities", new
        {
            query = "notification",
            includeParameters = true,
            limit = 32
        }, cancellationToken);
        context.EnsureSucceeded(capabilityList, "Listing bridge capabilities for discovery smoke coverage");

        var notificationCapabilities = JsonNodeHelpers.ReadArray(capabilityList.StructuredContent, "capabilities");
        if (notificationCapabilities.Count < 6)
            throw new InvalidOperationException("Capability discovery did not return the expected notification-related capabilities.");
        if (!notificationCapabilities.Any(capability => string.Equals(JsonNodeHelpers.ReadString(capability, "id"), "rimbridge.core/notifications/list-messages", StringComparison.Ordinal)))
            throw new InvalidOperationException("Capability discovery did not include the list-messages notification capability.");
        if (!notificationCapabilities.Any(capability => JsonNodeHelpers.ReadArray(capability, "aliases").Any(alias => string.Equals(JsonNodeHelpers.ReadString(alias), "rimworld/activate_alert", StringComparison.Ordinal))))
            throw new InvalidOperationException("Capability discovery did not include the activate-alert alias.");

        var capabilityDetail = await context.CallGameToolAsync("semantic.get_capability", "rimbridge/get_capability", new
        {
            capabilityIdOrAlias = "rimworld/execute_gizmo"
        }, cancellationToken);
        context.EnsureSucceeded(capabilityDetail, "Reading a single capability descriptor for alias resolution");

        var resolvedCapabilityId = JsonNodeHelpers.ReadString(capabilityDetail.StructuredContent, "capability", "id");
        var capabilityParameterNames = JsonNodeHelpers.ReadArray(capabilityDetail.StructuredContent, "capability", "parameters")
            .Select(parameter => JsonNodeHelpers.ReadString(parameter, "name"))
            .ToList();
        if (string.IsNullOrWhiteSpace(resolvedCapabilityId) || !capabilityParameterNames.Contains("gizmoId", StringComparer.Ordinal))
            throw new InvalidOperationException("Capability detail lookup did not return the expected execute-gizmo descriptor.");

        var colonists = await context.CallGameToolAsync("semantic.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for stable-id smoke coverage");

        var firstColonist = ResolveFirstColonist(colonists.StructuredContent);
        var pawnId = ReadRequiredString(firstColonist, "pawnId");
        var pawnName = ReadRequiredString(firstColonist, "name");
        var mapId = ReadRequiredString(firstColonist, "mapId");
        var initialDrafted = JsonNodeHelpers.ReadBoolean(firstColonist, "drafted") == true;
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var selectPawn = await context.CallGameToolAsync("semantic.select_pawn", "rimworld/select_pawn", new
        {
            pawnId,
            append = false
        }, cancellationToken);
        context.EnsureSucceeded(selectPawn, $"Selecting colonist '{pawnName}' by stable pawn id");
        if (!string.Equals(JsonNodeHelpers.ReadString(selectPawn.StructuredContent, "selected", "pawnId"), pawnId, StringComparison.Ordinal))
            throw new InvalidOperationException("Selecting a colonist by stable pawn id did not return the expected pawn.");

        var selectionSemantics = await context.CallGameToolAsync("semantic.get_selection_semantics", "rimworld/get_selection_semantics", new { }, cancellationToken);
        context.EnsureSucceeded(selectionSemantics, "Reading selection semantics for the selected colonist");
        if (JsonNodeHelpers.ReadBoolean(selectionSemantics.StructuredContent, "hasSelection") != true
            || JsonNodeHelpers.ReadInt32(selectionSemantics.StructuredContent, "selectedCount") != 1)
        {
            throw new InvalidOperationException("Selection semantics did not report exactly one selected object.");
        }

        var selectedObjects = JsonNodeHelpers.ReadArray(selectionSemantics.StructuredContent, "selectedObjects");
        if (selectedObjects.Count == 0)
            throw new InvalidOperationException("Selection semantics did not return a selected object payload.");
        if (!string.Equals(JsonNodeHelpers.ReadString(selectedObjects[0], "details", "pawnId"), pawnId, StringComparison.Ordinal)
            || !string.Equals(JsonNodeHelpers.ReadString(selectedObjects[0], "details", "mapId"), mapId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Selection semantics did not preserve the selected pawn's stable identity and map id.");
        }

        var gizmos = await context.CallGameToolAsync("semantic.list_selected_gizmos", "rimworld/list_selected_gizmos", new { }, cancellationToken);
        context.EnsureSucceeded(gizmos, "Listing grouped gizmos for the selected colonist");

        var gizmoNodes = JsonNodeHelpers.ReadArray(gizmos.StructuredContent, "gizmos");
        var draftGizmo = ResolveDraftGizmo(gizmoNodes);
        var draftGizmoId = ReadRequiredString(draftGizmo, "id");
        var draftGizmoLabel = ReadRequiredString(draftGizmo, "label");

        var executeGizmo = await context.CallGameToolAsync("semantic.execute_gizmo", "rimworld/execute_gizmo", new
        {
            gizmoId = draftGizmoId
        }, cancellationToken);
        context.EnsureSucceeded(executeGizmo, $"Executing grouped gizmo '{draftGizmoLabel}'");

        var colonistsAfterGizmo = await context.CallGameToolAsync("semantic.list_colonists_after_gizmo", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonistsAfterGizmo, "Listing colonists after executing the grouped draft gizmo");

        var draftedAfterGizmo = ResolveColonistDrafted(colonistsAfterGizmo.StructuredContent, pawnId);
        if (draftedAfterGizmo == initialDrafted)
            throw new InvalidOperationException("Executing the grouped draft gizmo did not change the selected pawn's draft state.");

        var restoreDraft = await context.CallGameToolAsync("semantic.restore_draft_state", "rimworld/set_draft", new
        {
            pawnId,
            drafted = initialDrafted
        }, cancellationToken);
        context.EnsureSucceeded(restoreDraft, $"Restoring colonist '{pawnName}' to its original draft state");
        if (JsonNodeHelpers.ReadBoolean(restoreDraft.StructuredContent, "drafted") != initialDrafted)
            throw new InvalidOperationException("Restoring the selected pawn's draft state did not succeed.");

        var jumpCamera = await context.CallGameToolAsync("semantic.jump_camera_to_pawn", "rimworld/jump_camera_to_pawn", new
        {
            pawnId
        }, cancellationToken);
        context.EnsureSucceeded(jumpCamera, $"Jumping the camera to colonist '{pawnName}' by stable pawn id");

        var cameraState = await context.CallGameToolAsync("semantic.get_camera_state", "rimworld/get_camera_state", new { }, cancellationToken);
        context.EnsureSucceeded(cameraState, "Reading camera state after jumping to the selected colonist");
        if (!string.Equals(JsonNodeHelpers.ReadString(cameraState.StructuredContent, "mapId"), mapId, StringComparison.Ordinal))
            throw new InvalidOperationException("Camera state did not stay on the selected pawn's map after jumping by stable pawn id.");

        var baselineMessageIds = ReadIdSet(
            await context.CallGameToolAsync("semantic.list_messages_before", "rimworld/list_messages", new { limit = 20 }, cancellationToken),
            "messages");
        var baselineLetterIds = ReadIdSet(
            await context.CallGameToolAsync("semantic.list_letters_before", "rimworld/list_letters", new { limit = 40 }, cancellationToken),
            "letters");

        var screenshotFileName = BuildScreenshotFileName(context.Report.StartedAtUtc) + "_semantic_notifications";
        var screenshot = await context.CallGameToolAsync("semantic.take_screenshot", "rimworld/take_screenshot", new
        {
            fileName = screenshotFileName,
            includeTargets = false,
            suppressMessage = false
        }, cancellationToken);
        context.EnsureSucceeded(screenshot, "Capturing a screenshot to generate a deterministic live message");

        var messagesAfterScreenshot = await context.CallGameToolAsync("semantic.list_messages_after", "rimworld/list_messages", new
        {
            limit = 20
        }, cancellationToken);
        context.EnsureSucceeded(messagesAfterScreenshot, "Listing live messages after capturing a screenshot");

        var screenshotMessage = ResolveNewNodeById(messagesAfterScreenshot.StructuredContent, "messages", baselineMessageIds, node =>
            JsonNodeHelpers.ReadString(node, "text").IndexOf(screenshotFileName, StringComparison.OrdinalIgnoreCase) >= 0);
        var screenshotMessageId = ReadRequiredString(screenshotMessage, "id");

        var wandererJoin = await context.CallGameToolAsync("semantic.debug_action_wanderer_join", "rimworld/execute_debug_action", new
        {
            path = @"Actions\Do incident\WandererJoin"
        }, cancellationToken);
        context.EnsureSucceeded(wandererJoin, "Executing the WandererJoin debug action to create a deterministic choice letter");

        var lettersAfterChoice = await context.CallGameToolAsync("semantic.list_letters_after_choice", "rimworld/list_letters", new
        {
            limit = 40
        }, cancellationToken);
        context.EnsureSucceeded(lettersAfterChoice, "Listing letters after the WandererJoin debug action");

        var choiceLetter = ResolveNewNodeById(lettersAfterChoice.StructuredContent, "letters", baselineLetterIds, node =>
            JsonNodeHelpers.ReadInt32(node, "choiceCount").GetValueOrDefault() > 0
            && JsonNodeHelpers.ReadBoolean(node, "canDismissWithRightClick") == false);
        var choiceLetterId = ReadRequiredString(choiceLetter, "id");
        var choiceLetterLabel = ReadRequiredString(choiceLetter, "label");
        if (JsonNodeHelpers.ReadInt32(choiceLetter, "choiceCount").GetValueOrDefault() <= 0
            || string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(choiceLetter, "text")))
        {
            throw new InvalidOperationException("The deterministic choice letter did not expose its semantic text and options.");
        }

        var openLetter = await context.CallGameToolAsync("semantic.open_letter", "rimworld/open_letter", new
        {
            letterId = choiceLetterId
        }, cancellationToken);
        context.EnsureSucceeded(openLetter, $"Opening choice letter '{choiceLetterLabel}'");

        if (JsonNodeHelpers.ReadInt32(openLetter.StructuredContent, "effects", "windowCountDelta").GetValueOrDefault() <= 0
            && JsonNodeHelpers.ReadBoolean(openLetter.StructuredContent, "effects", "topWindowChanged") != true)
        {
            throw new InvalidOperationException("Opening the choice letter did not visibly change the RimWorld window stack.");
        }

        // Answer the letter with Reject. Closing only its window keeps the letter, which then opens itself again, and
        // its dialog ignores cancel input, so every later UI scenario would find it in the way.
        var letterLayout = await context.CallGameToolAsync("semantic.choice_letter_layout", "rimworld/get_ui_layout", new { timeoutMs = 3000 }, cancellationToken);
        context.EnsureSucceeded(letterLayout, $"Capturing the layout of choice letter '{choiceLetterLabel}'");
        var rejectTargetId = JsonNodeHelpers.ReadArray(letterLayout.StructuredContent, "surfaces")
            .SelectMany(surface => JsonNodeHelpers.ReadArray(surface, "elements"))
            .Where(element => JsonNodeHelpers.ReadBoolean(element, "actionable") == true
                && string.Equals(JsonNodeHelpers.ReadString(element, "label"), "Reject", StringComparison.Ordinal))
            .Select(element => JsonNodeHelpers.ReadString(element, "targetId"))
            .FirstOrDefault(targetId => !string.IsNullOrWhiteSpace(targetId))
            ?? throw new InvalidOperationException($"Choice letter '{choiceLetterLabel}' shows no Reject option.");
        var rejectLetter = await context.CallGameToolAsync("semantic.reject_choice_letter", "rimworld/click_ui_target", new
        {
            targetId = rejectTargetId
        }, cancellationToken);
        context.EnsureSucceeded(rejectLetter, $"Rejecting choice letter '{choiceLetterLabel}'");

        var lettersAfterReject = await context.CallGameToolAsync("semantic.list_letters_after_reject", "rimworld/list_letters", new { limit = 40 }, cancellationToken);
        context.EnsureSucceeded(lettersAfterReject, "Listing letters after rejecting the choice letter");
        if (ReadIdSet(lettersAfterReject, "letters").Contains(choiceLetterId))
            throw new InvalidOperationException($"Rejecting choice letter '{choiceLetterLabel}' did not remove it from the letter stack.");

        await EnsureNoDialogWindowsAsync(context, "semantic.after_open_letter", cancellationToken);

        var letterIdsAfterChoice = ReadIdSet(lettersAfterChoice, "letters");
        var traderCaravan = await context.CallGameToolAsync("semantic.debug_action_trader_caravan", "rimworld/execute_debug_action", new
        {
            path = @"Actions\Do incident\TraderCaravanArrival"
        }, cancellationToken);
        context.EnsureSucceeded(traderCaravan, "Executing the TraderCaravanArrival debug action to create a dismissible standard letter");

        var lettersAfterStandard = await context.CallGameToolAsync("semantic.list_letters_after_standard", "rimworld/list_letters", new
        {
            limit = 40
        }, cancellationToken);
        context.EnsureSucceeded(lettersAfterStandard, "Listing letters after the trader caravan debug action");

        var dismissibleLetter = ResolveNewNodeById(lettersAfterStandard.StructuredContent, "letters", letterIdsAfterChoice, node =>
            JsonNodeHelpers.ReadBoolean(node, "canDismissWithRightClick") == true);
        var dismissibleLetterId = ReadRequiredString(dismissibleLetter, "id");
        var dismissibleLetterLabel = ReadRequiredString(dismissibleLetter, "label");

        var dismissLetter = await context.CallGameToolAsync("semantic.dismiss_letter", "rimworld/dismiss_letter", new
        {
            letterId = dismissibleLetterId
        }, cancellationToken);
        context.EnsureSucceeded(dismissLetter, $"Dismissing standard letter '{dismissibleLetterLabel}'");
        if (JsonNodeHelpers.ReadBoolean(dismissLetter.StructuredContent, "dismissed") != true)
            throw new InvalidOperationException("Dismissing the standard letter did not remove it from the letter stack.");

        var lettersAfterDismiss = await context.CallGameToolAsync("semantic.list_letters_after_dismiss", "rimworld/list_letters", new
        {
            limit = 40
        }, cancellationToken);
        context.EnsureSucceeded(lettersAfterDismiss, "Listing letters after dismissing the standard letter");
        if (ReadIdSet(lettersAfterDismiss, "letters").Contains(dismissibleLetterId))
            throw new InvalidOperationException("The dismissed standard letter still appeared in the letter stack.");

        await EnsureNoDialogWindowsAsync(context, "semantic.before_alerts", cancellationToken);

        ToolInvocationResult alerts = await context.CallGameToolAsync("semantic.list_alerts_initial", "rimworld/list_alerts", new
        {
            limit = 20
        }, cancellationToken);
        context.EnsureSucceeded(alerts, "Listing active alerts before alert activation");

        for (var attempt = 1; JsonNodeHelpers.ReadInt32(alerts.StructuredContent, "returnedCount").GetValueOrDefault() == 0 && attempt <= 8; attempt++)
        {
            context.Note($"No alerts were active yet. Letting the colony run briefly before retrying alert activation (attempt {attempt}).");

            var unpause = await context.CallGameToolAsync($"semantic.unpause_for_alerts_{attempt}", "rimworld/pause_game", new
            {
                pause = false
            }, cancellationToken);
            context.EnsureSucceeded(unpause, "Unpausing the game to surface startup-delayed alerts");

            await Task.Delay(3000, cancellationToken);

            var repause = await context.CallGameToolAsync($"semantic.repause_after_alerts_{attempt}", "rimworld/pause_game", new
            {
                pause = true
            }, cancellationToken);
            context.EnsureSucceeded(repause, "Re-pausing the game after allowing alerts to populate");

            alerts = await context.CallGameToolAsync($"semantic.list_alerts_retry_{attempt}", "rimworld/list_alerts", new
            {
                limit = 20
            }, cancellationToken);
            context.EnsureSucceeded(alerts, "Listing active alerts after advancing in-game time");
        }

        var alertNodes = JsonNodeHelpers.ReadArray(alerts.StructuredContent, "alerts");
        var alert = alertNodes.FirstOrDefault(node =>
            JsonNodeHelpers.ReadBoolean(node, "activatable") == true
            && JsonNodeHelpers.ReadBoolean(node, "anyCulpritValid") == true)
            ?? alertNodes.FirstOrDefault(node => JsonNodeHelpers.ReadBoolean(node, "activatable") == true);
        if (alert == null)
            throw new InvalidOperationException("No activatable alert was available to smoke the alert activation surface.");

        var alertId = ReadRequiredString(alert, "id");
        var alertLabel = ReadRequiredString(alert, "label");
        var activateAlert = await context.CallGameToolAsync("semantic.activate_alert", "rimworld/activate_alert", new
        {
            alertId
        }, cancellationToken);
        context.EnsureSucceeded(activateAlert, $"Activating alert '{alertLabel}'");

        var threatPoints = await context.CallGameToolAsync("semantic.debug_action_current_threat_points", "rimworld/execute_debug_action", new
        {
            path = @"Outputs\Current Threat Points"
        }, cancellationToken);
        context.EnsureSucceeded(threatPoints, "Executing the Current Threat Points debug action for observability coverage");

        var threatPointsOperationId = context.RequireOperationId(threatPoints, "Executing the Current Threat Points debug action");
        await context.WaitForOperationAsync("semantic.wait_for_threat_points_operation", threatPointsOperationId, cancellationToken);

        var trackedOperation = await context.CallGameToolAsync("semantic.get_operation", "rimbridge/get_operation", new
        {
            operationId = threatPointsOperationId
        }, cancellationToken);
        context.EnsureSucceeded(trackedOperation, $"Reading retained operation '{threatPointsOperationId}'");
        if (!string.Equals(JsonNodeHelpers.ReadString(trackedOperation.StructuredContent, "trackedOperation", "OperationId"), threatPointsOperationId, StringComparison.Ordinal)
            || JsonNodeHelpers.ReadBoolean(trackedOperation.StructuredContent, "trackedOperation", "Success") != true
            || !HasCompletedOperationStatus(trackedOperation.StructuredContent, "trackedOperation", "Status"))
        {
            throw new InvalidOperationException("The retained operation lookup did not return the completed debug-action operation.");
        }

        var recentOperations = await context.CallGameToolAsync("semantic.list_operations", "rimbridge/list_operations", new
        {
            limit = 20,
            includeResults = true
        }, cancellationToken);
        context.EnsureSucceeded(recentOperations, "Listing recent operations with retained result payloads");

        var operationNodes = JsonNodeHelpers.ReadArray(recentOperations.StructuredContent, "operations");
        var listedOperation = operationNodes.FirstOrDefault(operation =>
            string.Equals(JsonNodeHelpers.ReadString(operation, "OperationId"), threatPointsOperationId, StringComparison.Ordinal));
        if (listedOperation == null
            || JsonNodeHelpers.ReadBoolean(listedOperation, "HasResult") != true
            || string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(listedOperation, "CapabilityId")))
        {
            throw new InvalidOperationException("The recent operations listing did not retain the expected completed debug-action operation.");
        }

        var operationEvents = await context.CallGameToolAsync("semantic.list_operation_events", "rimbridge/list_operation_events", new
        {
            operationId = threatPointsOperationId,
            limit = 20
        }, cancellationToken);
        context.EnsureSucceeded(operationEvents, "Listing operation events for the debug-action operation");

        var operationEventNodes = JsonNodeHelpers.ReadArray(operationEvents.StructuredContent, "events");
        if (!operationEventNodes.Any(operationEvent =>
            string.Equals(JsonNodeHelpers.ReadString(operationEvent, "OperationId"), threatPointsOperationId, StringComparison.Ordinal)
            && string.Equals(JsonNodeHelpers.ReadString(operationEvent, "EventType"), "operation.completed", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("The operation event journal did not include a completion event for the debug-action operation.");
        }

        var logs = await context.CallGameToolAsync("semantic.list_logs", "rimbridge/list_logs", new
        {
            operationId = threatPointsOperationId,
            limit = 20,
            minimumLevel = "info"
        }, cancellationToken);
        context.EnsureSucceeded(logs, "Listing correlated logs for the debug-action operation");

        var logNodes = JsonNodeHelpers.ReadArray(logs.StructuredContent, "logs");
        if (!logNodes.Any(log =>
            string.Equals(JsonNodeHelpers.ReadString(log, "OperationId"), threatPointsOperationId, StringComparison.Ordinal)
            && string.Equals(JsonNodeHelpers.ReadString(log, "CapabilityId"), "rimbridge.core/debug_actions/execute-debug-action", StringComparison.Ordinal)
            && string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(log, "Message")) == false))
        {
            throw new InvalidOperationException("The correlated log journal did not return the expected debug-action log entry.");
        }

        context.SetSummaryValue("selectedPawn", pawnName);
        context.SetSummaryValue("selectedPawnId", pawnId);
        context.SetSummaryValue("selectedMapId", mapId);
        context.SetSummaryValue("draftGizmoLabel", draftGizmoLabel);
        context.SetSummaryValue("screenshotMessageId", screenshotMessageId);
        context.SetSummaryValue("choiceLetterId", choiceLetterId);
        context.SetSummaryValue("dismissedLetterId", dismissibleLetterId);
        context.SetSummaryValue("activatedAlertId", alertId);
        context.SetSummaryValue("observedOperationId", threatPointsOperationId);
        context.SetSummaryValue("baselineWindowCount", JsonNodeHelpers.ReadString(baselineUiState, "windowCount"));
        context.SetSummaryValue("finalAlertCount", JsonNodeHelpers.ReadString(alerts.StructuredContent, "returnedCount"));

        context.SetScenarioData("bridgeStatus", bridgeStatus.StructuredContent);
        context.SetScenarioData("capabilityList", capabilityList.StructuredContent);
        context.SetScenarioData("capabilityDetail", capabilityDetail.StructuredContent);
        context.SetScenarioData("colonists", colonists.StructuredContent);
        context.SetScenarioData("selectionSemantics", selectionSemantics.StructuredContent);
        context.SetScenarioData("selectedGizmos", gizmos.StructuredContent);
        context.SetScenarioData("executeGizmo", executeGizmo.StructuredContent);
        context.SetScenarioData("cameraState", cameraState.StructuredContent);
        context.SetScenarioData("messagesAfterScreenshot", messagesAfterScreenshot.StructuredContent);
        context.SetScenarioData("lettersAfterChoice", lettersAfterChoice.StructuredContent);
        context.SetScenarioData("openLetter", openLetter.StructuredContent);
        context.SetScenarioData("lettersAfterStandard", lettersAfterStandard.StructuredContent);
        context.SetScenarioData("dismissLetter", dismissLetter.StructuredContent);
        context.SetScenarioData("alerts", alerts.StructuredContent);
        context.SetScenarioData("trackedOperation", trackedOperation.StructuredContent);
        context.SetScenarioData("recentOperations", recentOperations.StructuredContent);
        context.SetScenarioData("operationEventsByOperation", operationEvents.StructuredContent);
        context.SetScenarioData("logsByOperation", logs.StructuredContent);

        var clearSelection = await context.CallGameToolAsync("semantic.clear_selection", "rimworld/clear_selection", new { }, cancellationToken);
        context.EnsureSucceeded(clearSelection, "Clearing the selection at the end of the semantic diagnostics roundtrip");

        var observation = await observationWindow.CaptureAsync(
            "semantic.final_bridge_status",
            "semantic.collect_operation_events",
            "semantic.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunScreenTargetClipAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("target_clip.wait_for_long_event_idle", cancellationToken);

        await EnsureNoDialogWindowsAsync(context, "target_clip.normalize", cancellationToken);

        var colonists = await context.CallGameToolAsync("target_clip.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for the screen-target clip scenario");

        var pawnName = ResolveFirstColonistName(colonists.StructuredContent);
        var pawnPosition = ResolvePawnPosition(colonists.StructuredContent, pawnName);
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var selectPawn = await context.CallGameToolAsync("target_clip.select_pawn", "rimworld/select_pawn", new
        {
            pawnName,
            append = false
        }, cancellationToken);
        context.EnsureSucceeded(selectPawn, $"Selecting colonist '{pawnName}' before clipping a target screenshot");

        var observationWindow = await context.BeginObservationWindowAsync("target_clip.snapshot_bridge_status", cancellationToken);

        var optionMenu = await OpenVanillaContextMenuNearPawnAsync(
            context,
            "target_clip.option",
            pawnName,
            pawnPosition,
            cancellationToken,
            requireDirectExecutableOption: true);
        var optionTargets = await context.CallGameToolAsync("target_clip.option.get_screen_targets", "rimworld/get_screen_targets", new { }, cancellationToken);
        context.EnsureSucceeded(optionTargets, "Reading screen targets before taking a clipped screenshot");

        var optionContextMenuTargets = JsonNodeHelpers.GetPath(optionTargets.StructuredContent, "targets", "contextMenu");
        if (optionContextMenuTargets == null)
            throw new InvalidOperationException("Screen target metadata did not expose the active context menu before clipping a screenshot.");

        var optionTargetNodes = JsonNodeHelpers.ReadArray(optionContextMenuTargets, "options");
        if (optionMenu.DirectOptionIndex <= 0 || optionMenu.DirectOptionIndex > optionTargetNodes.Count)
            throw new InvalidOperationException("Could not align the executable context-menu option with the current screen target metadata for clipping.");

        var optionTarget = optionTargetNodes[optionMenu.DirectOptionIndex - 1];
        var optionTargetId = JsonNodeHelpers.ReadString(optionTarget, "targetId");
        var optionLabel = JsonNodeHelpers.ReadString(optionTarget, "label");
        var optionRect = JsonNodeHelpers.GetPath(optionTarget, "rect");
        if (string.IsNullOrWhiteSpace(optionTargetId) || optionRect == null)
            throw new InvalidOperationException("Screen target metadata did not expose a target id and rect for the clip target.");

        var clipPadding = 12;
        var screenshotFileName = BuildScreenshotFileName(context.Report.StartedAtUtc) + "_target_clip";
        var screenshot = await context.CallGameToolAsync("target_clip.take_screenshot", "rimworld/take_screenshot", new
        {
            fileName = screenshotFileName,
            includeTargets = true,
            clipTargetId = optionTargetId,
            clipPadding
        }, cancellationToken);
        context.EnsureSucceeded(screenshot, $"Capturing clipped screenshot for target '{optionTargetId}'");

        var clipped = JsonNodeHelpers.ReadBoolean(screenshot.StructuredContent, "clipped") == true;
        var screenshotPath = JsonNodeHelpers.ReadString(screenshot.StructuredContent, "path");
        var sourcePath = JsonNodeHelpers.ReadString(screenshot.StructuredContent, "sourcePath");
        var clipTargetKind = JsonNodeHelpers.ReadString(screenshot.StructuredContent, "clipTargetKind");
        var clipRect = JsonNodeHelpers.GetPath(screenshot.StructuredContent, "clipRect");
        if (!clipped
            || string.IsNullOrWhiteSpace(screenshotPath)
            || string.IsNullOrWhiteSpace(sourcePath)
            || string.Equals(sourcePath, screenshotPath, StringComparison.Ordinal)
            || clipRect == null)
        {
            throw new InvalidOperationException("The clipped screenshot response did not include the expected clipped path and clip metadata.");
        }

        if (!File.Exists(screenshotPath) || !File.Exists(sourcePath))
            throw new InvalidOperationException("The clipped screenshot response did not point to valid on-disk artifacts.");

        if (!string.Equals(JsonNodeHelpers.ReadString(screenshot.StructuredContent, "clipTargetId"), optionTargetId, StringComparison.Ordinal)
            || !string.Equals(clipTargetKind, "context_menu_option", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The clipped screenshot response did not preserve the requested target identity.");
        }

        var clippedImageSize = ReadPngDimensions(screenshotPath);
        var fullImageSize = ReadPngDimensions(sourcePath);
        var clipWidth = JsonNodeHelpers.ReadInt32(clipRect, "width").GetValueOrDefault();
        var clipHeight = JsonNodeHelpers.ReadInt32(clipRect, "height").GetValueOrDefault();
        if (clippedImageSize.Width != clipWidth || clippedImageSize.Height != clipHeight)
            throw new InvalidOperationException("The clipped screenshot image dimensions did not match the reported clip rect.");
        if (clippedImageSize.Width >= fullImageSize.Width || clippedImageSize.Height >= fullImageSize.Height)
            throw new InvalidOperationException("The clipped screenshot was not smaller than the full source screenshot.");

        if (context.HumanVerificationEnabled)
        {
            await context.ExportHumanVerificationArtifactAsync(
                "screen_target_option_clip",
                screenshotPath,
                "The clipped screenshot artifact produced from a real context-menu option target id.",
                [
                    $"The clipped image should focus on the option labeled '{optionLabel}'.",
                    "Only a small area around the target should be visible because the screenshot was cropped to the target rect plus padding.",
                    "This proves that target-id metadata can drive focused visual assertions without relying on full-frame screenshots."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("selectedPawn", pawnName);
        context.SetSummaryValue("clipTargetId", optionTargetId);
        context.SetSummaryValue("clipTargetKind", clipTargetKind);
        context.SetSummaryValue("clipPadding", clipPadding.ToString());
        context.SetSummaryValue("clipWidth", clipWidth.ToString());
        context.SetSummaryValue("clipHeight", clipHeight.ToString());
        context.SetSummaryValue("clipLabel", optionLabel);
        context.SetScenarioData("optionScreenTargets", JsonNodeHelpers.GetPath(optionTargets.StructuredContent, "targets"));
        context.SetScenarioData("clippedScreenshot", screenshot.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "target_clip.final_bridge_status",
            "target_clip.collect_operation_events",
            "target_clip.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunScriptWallSequenceAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("script_wall.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("script_wall.snapshot_bridge_status", cancellationToken);
        var initialDesignatorState = await context.CallGameToolAsync("script_wall.get_designator_state_before", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(initialDesignatorState, "Reading initial architect state for the script wall sequence");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initialDesignatorState.StructuredContent, "godMode") == true;

        Exception? scenarioError = null;

        try
        {
            var categories = await context.CallGameToolAsync("script_wall.list_categories", "rimworld/list_architect_categories", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories for the script wall sequence");

            var categoryArray = JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories");
            var structureCategoryId = ResolveArchitectCategoryId(categoryArray, "Structure");

            var designators = await context.CallGameToolAsync("script_wall.list_structure_designators", "rimworld/list_architect_designators", new
            {
                categoryId = structureCategoryId,
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing structure designators for the script wall sequence");

            var designatorArray = JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators");
            var wallDesignatorId = ResolveArchitectBuildDesignatorId(designatorArray, "Wall");

            var colonists = await context.CallGameToolAsync("script_wall.list_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for the script wall sequence");

            var blockedCells = new HashSet<string>(StringComparer.Ordinal);
            var firstWallCell = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "script_wall.find_first_cell",
                wallDesignatorId,
                colonists.StructuredContent,
                blockedCells,
                cancellationToken,
                minRadius: 18,
                maxRadius: 30);
            var secondWallCell = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "script_wall.find_second_cell",
                wallDesignatorId,
                colonists.StructuredContent,
                blockedCells,
                cancellationToken,
                minRadius: 18,
                maxRadius: 34);

            var screenshotFileName = "rimbridge_script_wall_sequence_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            var scriptJson = new JsonObject
            {
                ["name"] = "script-wall-sequence",
                ["continueOnError"] = false,
                ["steps"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = "god_on",
                        ["call"] = "rimworld/set_god_mode",
                        ["arguments"] = new JsonObject
                        {
                            ["enabled"] = true
                        }
                    },
                    new JsonObject
                    {
                        ["id"] = "wall_a",
                        ["call"] = "rimworld/apply_architect_designator",
                        ["arguments"] = new JsonObject
                        {
                            ["designatorId"] = wallDesignatorId,
                            ["x"] = firstWallCell.X,
                            ["z"] = firstWallCell.Z,
                            ["keepSelected"] = false
                        }
                    },
                    new JsonObject
                    {
                        ["id"] = "wall_b",
                        ["call"] = "rimworld/apply_architect_designator",
                        ["arguments"] = new JsonObject
                        {
                            ["designatorId"] = wallDesignatorId,
                            ["x"] = secondWallCell.X,
                            ["z"] = secondWallCell.Z,
                            ["keepSelected"] = false
                        }
                    },
                    new JsonObject
                    {
                        ["id"] = "capture",
                        ["call"] = "rimworld/take_screenshot",
                        ["arguments"] = new JsonObject
                        {
                            ["fileName"] = screenshotFileName,
                            ["includeTargets"] = false
                        }
                    }
                }
            }.ToJsonString();

            var runScript = await context.CallGameToolAsync("script_wall.run_script", "rimbridge/run_script", new
            {
                scriptJson,
                includeStepResults = true
            }, cancellationToken);
            context.EnsureSucceeded(runScript, "Running the script-driven wall placement sequence");

            var scriptReport = JsonNodeHelpers.ReadObject(runScript.StructuredContent, "script");
            if (JsonNodeHelpers.ReadInt32(scriptReport, "stepCount").GetValueOrDefault() != 4)
                throw new InvalidOperationException("Expected the wall sequence script to report exactly four steps.");
            if (JsonNodeHelpers.ReadInt32(scriptReport, "executedStepCount").GetValueOrDefault() != 4)
                throw new InvalidOperationException("Expected the wall sequence script to execute all four steps.");
            if (JsonNodeHelpers.ReadBoolean(scriptReport, "success") != true)
                throw new InvalidOperationException("Expected the wall sequence script report to succeed.");

            var scriptSteps = JsonNodeHelpers.ReadArray(scriptReport, "steps");
            var captureStep = scriptSteps.FirstOrDefault(step => string.Equals(JsonNodeHelpers.ReadString(step, "id"), "capture", StringComparison.Ordinal));
            var scriptScreenshotPath = JsonNodeHelpers.ReadString(captureStep, "result", "path");
            if (string.IsNullOrWhiteSpace(scriptScreenshotPath) || !File.Exists(scriptScreenshotPath))
                throw new InvalidOperationException("Expected the capture step to produce a valid screenshot artifact.");

            var firstCellInfo = await context.CallGameToolAsync("script_wall.get_first_cell_info", "rimworld/get_cell_info", new
            {
                x = firstWallCell.X,
                z = firstWallCell.Z
            }, cancellationToken);
            context.EnsureSucceeded(firstCellInfo, $"Reading cell info for script-placed wall cell ({firstWallCell.X}, {firstWallCell.Z})");
            AssertCellDoesNotContainBuildBlueprint(firstCellInfo.StructuredContent, "Wall");
            AssertCellContainsSolidThing(firstCellInfo.StructuredContent, "Wall");

            var secondCellInfo = await context.CallGameToolAsync("script_wall.get_second_cell_info", "rimworld/get_cell_info", new
            {
                x = secondWallCell.X,
                z = secondWallCell.Z
            }, cancellationToken);
            context.EnsureSucceeded(secondCellInfo, $"Reading cell info for script-placed wall cell ({secondWallCell.X}, {secondWallCell.Z})");
            AssertCellDoesNotContainBuildBlueprint(secondCellInfo.StructuredContent, "Wall");
            AssertCellContainsSolidThing(secondCellInfo.StructuredContent, "Wall");

            if (context.HumanVerificationEnabled)
            {
                await context.ExportHumanVerificationArtifactAsync(
                    "script_wall_sequence",
                    scriptScreenshotPath,
                    "The script-driven wall sequence should have produced two directly built walls and captured its own screenshot artifact.",
                    [
                        "Two freshly placed walls should be visible near the center region of the view.",
                        "This image was produced by the script itself through a rimworld/take_screenshot step rather than by a separate harness capture."
                    ],
                    cancellationToken);
            }

            context.SetSummaryValue("structureCategoryId", structureCategoryId);
            context.SetSummaryValue("wallDesignatorId", wallDesignatorId);
            context.SetSummaryValue("firstWallCell", $"{firstWallCell.X},{firstWallCell.Z}");
            context.SetSummaryValue("secondWallCell", $"{secondWallCell.X},{secondWallCell.Z}");
            context.SetSummaryValue("scriptScreenshotPath", scriptScreenshotPath);
            context.SetScenarioData("architectCategories", new JsonArray(categoryArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("structureDesignators", new JsonArray(designatorArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("runScript", runScript.StructuredContent);
            context.SetScenarioData("firstWallCellInfo", firstCellInfo.StructuredContent);
            context.SetScenarioData("secondWallCellInfo", secondCellInfo.StructuredContent);
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                await EnsureGodModeAsync(context, "script_wall.restore_god_mode", originalGodMode, cancellationToken);
            }
            catch (Exception restoreError)
            {
                if (scenarioError is null)
                    throw;

                context.Note($"Failed to restore god mode after the script wall sequence: {restoreError.Message}");
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "script_wall.final_bridge_status",
            "script_wall.collect_operation_events",
            "script_wall.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunScriptColonistPrisonAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("script_prison.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("script_prison.snapshot_bridge_status", cancellationToken);
        var initialDesignatorState = await context.CallGameToolAsync("script_prison.get_designator_state_before", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(initialDesignatorState, "Reading initial architect state for the script colonist prison scenario");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initialDesignatorState.StructuredContent, "godMode") == true;

        Exception? scenarioError = null;

        try
        {
            var screenshotFileName = "rimbridge_script_colonist_prison_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            var scriptPath = GetLuaFixturePath("script-colonist-prison.lua");
            var parameters = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["screenshotFileName"] = screenshotFileName
            };

            var compileLua = await context.CallGameToolAsync("script_prison.compile_lua_file", "rimbridge/compile_lua_file", new
            {
                scriptPath,
                parameters
            }, cancellationToken);
            context.EnsureSucceeded(compileLua, "Compiling the file-backed Lua colonist prison sequence");

            var resolvedCompilePath = JsonNodeHelpers.ReadString(compileLua.StructuredContent, "resolvedScriptPath");
            if (!string.Equals(resolvedCompilePath, scriptPath, StringComparison.Ordinal))
                throw new InvalidOperationException($"Expected compile_lua_file to resolve '{scriptPath}' but received '{resolvedCompilePath}'.");

            var compiledScript = JsonNodeHelpers.ReadObject(compileLua.StructuredContent, "script");
            var compiledSteps = JsonNodeHelpers.ReadArray(compiledScript, "Steps");
            if (compiledSteps.Count == 0)
                throw new InvalidOperationException("Expected compile_lua_file to produce at least one lowered script step.");

            var runLua = await context.CallGameToolAsync("script_prison.run_lua_file", "rimbridge/run_lua_file", new
            {
                scriptPath,
                parameters,
                includeStepResults = true
            }, cancellationToken);
            context.EnsureSucceeded(runLua, "Running the file-backed Lua colonist prison sequence");

            var resolvedRunPath = JsonNodeHelpers.ReadString(runLua.StructuredContent, "resolvedScriptPath");
            if (!string.Equals(resolvedRunPath, scriptPath, StringComparison.Ordinal))
                throw new InvalidOperationException($"Expected run_lua_file to resolve '{scriptPath}' but received '{resolvedRunPath}'.");

            if (JsonNodeHelpers.ReadBoolean(runLua.StructuredContent, "returned") != true)
                throw new InvalidOperationException("Expected the Lua colonist prison script to end with a return value.");

            var scriptResult = JsonNodeHelpers.ReadObject(runLua.StructuredContent, "result");
            var scriptReport = JsonNodeHelpers.ReadObject(runLua.StructuredContent, "script");
            if (JsonNodeHelpers.ReadBoolean(scriptReport, "success") != true)
                throw new InvalidOperationException("Expected the colonist prison Lua script report to succeed.");

            var scriptSteps = JsonNodeHelpers.ReadArray(scriptReport, "steps");
            if (!scriptSteps.Any(step => (JsonNodeHelpers.ReadString(step, "id") ?? string.Empty).Contains("#2", StringComparison.Ordinal)))
                throw new InvalidOperationException("Expected the Lua colonist prison script report to include repeated loop or poll step ids.");

            var scriptOutput = JsonNodeHelpers.ReadArray(runLua.StructuredContent, "output");
            if (scriptOutput.Count < 3)
                throw new InvalidOperationException("Expected the Lua colonist prison script to emit structured output rows for planning and execution.");

            var outputMessages = scriptOutput
                .Select(entry => JsonNodeHelpers.ReadString(entry, "message"))
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToHashSet(StringComparer.Ordinal);
            if (!outputMessages.Contains("planning_attempts")
                || !outputMessages.Contains("rally")
                || !outputMessages.Contains("grouped_attempts"))
            {
                throw new InvalidOperationException("Expected the Lua colonist prison script output to include 'planning_attempts', 'rally', and 'grouped_attempts' trace rows.");
            }

            if (!scriptSteps.Any(step => string.Equals(JsonNodeHelpers.ReadString(step, "call"), "rimworld/find_random_cell_near", StringComparison.Ordinal)))
                throw new InvalidOperationException("Expected the Lua colonist prison script to resolve the rally cell inside the script through rimworld/find_random_cell_near.");

            if (!scriptSteps.Any(step => string.Equals(JsonNodeHelpers.ReadString(step, "call"), "rimworld/list_architect_designators", StringComparison.Ordinal)))
                throw new InvalidOperationException("Expected the Lua colonist prison script to resolve the wall designator inside the script.");

            var captureStep = scriptSteps.FirstOrDefault(step =>
                string.Equals(JsonNodeHelpers.ReadString(step, "call"), "rimworld/take_screenshot", StringComparison.Ordinal));
            var scriptScreenshotPath = JsonNodeHelpers.ReadString(scriptResult, "screenshotPath");
            var captureScreenshotPath = JsonNodeHelpers.ReadString(captureStep, "result", "path");
            if (string.IsNullOrWhiteSpace(scriptScreenshotPath) || !File.Exists(scriptScreenshotPath))
                throw new InvalidOperationException("Expected the capture step to produce a valid screenshot artifact.");
            if (!string.Equals(scriptScreenshotPath, captureScreenshotPath, StringComparison.Ordinal))
                throw new InvalidOperationException("Expected the Lua script return value to surface the same screenshot path returned by the capture step.");
            var wallDesignatorId = JsonNodeHelpers.ReadString(scriptResult, "wallDesignatorId");
            var rallyX = JsonNodeHelpers.ReadInt32(scriptResult, "rallyX");
            var rallyZ = JsonNodeHelpers.ReadInt32(scriptResult, "rallyZ");
            var interiorMinX = JsonNodeHelpers.ReadInt32(scriptResult, "interiorMinX");
            var interiorMaxX = JsonNodeHelpers.ReadInt32(scriptResult, "interiorMaxX");
            var interiorMinZ = JsonNodeHelpers.ReadInt32(scriptResult, "interiorMinZ");
            var interiorMaxZ = JsonNodeHelpers.ReadInt32(scriptResult, "interiorMaxZ");
            if (string.IsNullOrWhiteSpace(wallDesignatorId))
                throw new InvalidOperationException("Expected the Lua script to return the resolved wall designator id.");
            if (!rallyX.HasValue || !rallyZ.HasValue || !interiorMinX.HasValue || !interiorMaxX.HasValue || !interiorMinZ.HasValue || !interiorMaxZ.HasValue)
                throw new InvalidOperationException("Expected the Lua script to return rally and interior bounds.");
            if (JsonNodeHelpers.ReadInt32(scriptResult, "planningAttempts").GetValueOrDefault() < 1)
                throw new InvalidOperationException("Expected the Lua script return value to include planningAttempts >= 1.");
            if (JsonNodeHelpers.ReadInt32(scriptResult, "groupedAttempts").GetValueOrDefault() < 1)
                throw new InvalidOperationException("Expected the Lua script return value to include groupedAttempts >= 1.");
            if (JsonNodeHelpers.ReadInt32(scriptResult, "capturedAttempts").GetValueOrDefault() < 1)
                throw new InvalidOperationException("Expected the Lua script return value to include capturedAttempts >= 1.");

            foreach (var perimeterCell in new[]
                     {
                         (rallyX.Value, interiorMinZ.Value - 1),
                         (rallyX.Value, interiorMaxZ.Value + 1),
                         (interiorMinX.Value - 1, rallyZ.Value),
                         (interiorMaxX.Value + 1, rallyZ.Value)
                     })
            {
                var cellInfo = await context.CallGameToolAsync($"script_prison.verify_wall_{perimeterCell.Item1}_{perimeterCell.Item2}", "rimworld/get_cell_info", new
                {
                    x = perimeterCell.Item1,
                    z = perimeterCell.Item2
                }, cancellationToken);
                context.EnsureSucceeded(cellInfo, $"Reading prison perimeter cell info for ({perimeterCell.Item1}, {perimeterCell.Item2})");
                AssertCellContainsSolidThing(cellInfo.StructuredContent, "Wall");
                AssertCellDoesNotContainBuildBlueprint(cellInfo.StructuredContent, "Wall");
            }

            var finalColonists = await context.CallGameToolAsync("script_prison.final_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(finalColonists, "Listing final colonists after the script colonist prison sequence");

            var finalColonistArray = JsonNodeHelpers.ReadArray(finalColonists.StructuredContent, "colonists");
            if (finalColonistArray.Count < 3)
                throw new InvalidOperationException("Expected at least three colonists after the script colonist prison sequence.");

            foreach (var colonist in finalColonistArray.Take(3))
            {
                if (JsonNodeHelpers.ReadBoolean(colonist, "drafted") == true)
                    throw new InvalidOperationException($"Colonist '{JsonNodeHelpers.ReadString(colonist, "name")}' was still drafted after the prison script.");

                var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x");
                var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z");
                if (!x.HasValue || !z.HasValue || x.Value < interiorMinX.Value || x.Value > interiorMaxX.Value || z.Value < interiorMinZ.Value || z.Value > interiorMaxZ.Value)
                    throw new InvalidOperationException($"Colonist '{JsonNodeHelpers.ReadString(colonist, "name")}' was not inside the prison interior after the script.");
            }

            var interiorFlood = await context.CallGameToolAsync("script_prison.verify_interior_flood", "rimworld/flood_fill_cells", new
            {
                x = rallyX.Value,
                z = rallyZ.Value,
                maxCellsToProcess = 16,
                minimumCellCount = 9,
                maxReturnedCells = 16,
                requireWalkable = true,
                requireStandable = true,
                requireNoImpassableThings = true
            }, cancellationToken);
            context.EnsureSucceeded(interiorFlood, "Flood-filling the enclosed prison interior");

            if (JsonNodeHelpers.ReadInt32(interiorFlood.StructuredContent, "visitedCellCount").GetValueOrDefault() != 9)
                throw new InvalidOperationException("Expected the final prison interior flood fill to contain exactly 9 reachable interior cells.");

            if (context.HumanVerificationEnabled)
            {
                await context.ExportHumanVerificationArtifactAsync(
                    "script_colonist_prison",
                    scriptScreenshotPath,
                    "The script-driven colonist prison scenario should show the starting colonists enclosed by a full wall perimeter after the script grouped, enclosed, and undrafted them.",
                    [
                        "A full wall ring should enclose the default starting colonists.",
                        "The colonists should be inside the prison rather than standing on the wall perimeter.",
                        "This image was produced by the script itself after the final unpause and capture steps."
                    ],
                    cancellationToken);
            }

            context.SetSummaryValue("wallDesignatorId", wallDesignatorId);
            context.SetSummaryValue("rallyCell", $"{rallyX.Value},{rallyZ.Value}");
            context.SetSummaryValue("interiorRect", $"{interiorMinX.Value},{interiorMinZ.Value}..{interiorMaxX.Value},{interiorMaxZ.Value}");
            context.SetSummaryValue("scriptScreenshotPath", scriptScreenshotPath);
            context.SetScenarioData("compileLua", compileLua.StructuredContent);
            context.SetScenarioData("runLua", runLua.StructuredContent);
            context.SetScenarioData("finalColonists", finalColonists.StructuredContent);
            context.SetScenarioData("interiorFlood", interiorFlood.StructuredContent);
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                await EnsureGodModeAsync(context, "script_prison.restore_god_mode", originalGodMode, cancellationToken);
            }
            catch (Exception restoreError)
            {
                if (scenarioError is null)
                    throw;

                context.Note($"Failed to restore god mode after the script colonist prison sequence: {restoreError.Message}");
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "script_prison.final_bridge_status",
            "script_prison.collect_operation_events",
            "script_prison.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunSaveLoadRoundTripAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("save_load.wait_for_long_event_idle_before_save", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("save_load.snapshot_bridge_status", cancellationToken);

        var saveGame = await context.CallGameToolAsync("save_load.save_game", "rimworld/save_game", new
        {
            saveName = SaveLoadRoundTripSaveName
        }, cancellationToken);
        context.EnsureSucceeded(saveGame, $"Saving RimWorld game to '{SaveLoadRoundTripSaveName}'");

        var savePath = JsonNodeHelpers.ReadString(saveGame.StructuredContent, "path");
        var saveExists = JsonNodeHelpers.ReadBoolean(saveGame.StructuredContent, "exists");
        var sizeBytes = JsonNodeHelpers.ReadInt64(saveGame.StructuredContent, "sizeBytes");
        if (string.IsNullOrWhiteSpace(savePath) || saveExists != true || sizeBytes.GetValueOrDefault() <= 0)
            throw new InvalidOperationException($"Save '{SaveLoadRoundTripSaveName}' did not produce a valid on-disk artifact.");

        var listSaves = await context.CallGameToolAsync("save_load.list_saves", "rimworld/list_saves", new { }, cancellationToken);
        context.EnsureSucceeded(listSaves, "Listing saves after writing the live smoke save");
        if (!SaveListContains(listSaves.StructuredContent, SaveLoadRoundTripSaveName))
            throw new InvalidOperationException($"Save '{SaveLoadRoundTripSaveName}' was not returned by rimworld/list_saves after being written.");

        await context.LoadGameReadyAsync("save_load.load_game_ready", SaveLoadRoundTripSaveName, cancellationToken);

        var colonists = await context.CallGameToolAsync("save_load.list_colonists_after_load", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing colonists after reloading the save");

        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");
        if (context.Report.ColonistCount.GetValueOrDefault() <= 0)
            throw new InvalidOperationException($"Reloading save '{SaveLoadRoundTripSaveName}' did not restore any current-map colonists.");

        if (context.HumanVerificationEnabled)
        {
            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.save_load_after_reload",
                "save_load_after_reload",
                "Loaded colony after the harness completed a save and load roundtrip.",
                [
                    "A playable colony should be visible after the save was loaded back in.",
                    "This screenshot is taken only after the harness waited for idle and verified that colonists exist on the current map.",
                    "If you see the map here, the load finished before any optional cleanup happened."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("saveName", SaveLoadRoundTripSaveName);
        context.SetSummaryValue("savePath", savePath);
        context.SetSummaryValue("saveSizeBytes", sizeBytes?.ToString() ?? "0");
        context.SetScenarioData("saveGame", saveGame.StructuredContent);
        context.SetScenarioData("listSaves", JsonNodeHelpers.GetPath(listSaves.StructuredContent, "saves"));
        context.SetScenarioData("colonistsAfterLoad", JsonNodeHelpers.GetPath(colonists.StructuredContent, "colonists"));

        var observation = await observationWindow.CaptureAsync(
            "save_load.final_bridge_status",
            "save_load.collect_operation_events",
            "save_load.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunSaveModCompatibilityGuardAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("save_mod_guard.wait_for_long_event_idle_before_save", cancellationToken);

        var saveGame = await context.CallGameToolAsync("save_mod_guard.save_game", "rimworld/save_game", new
        {
            saveName = SaveLoadRoundTripSaveName
        }, cancellationToken);
        context.EnsureSucceeded(saveGame, $"Saving RimWorld game to '{SaveLoadRoundTripSaveName}' for the compatibility-guard fixture");
        await context.WaitForLongEventIdleAsync("save_mod_guard.wait_for_long_event_idle_after_save", cancellationToken);

        var sourcePath = JsonNodeHelpers.ReadString(saveGame.StructuredContent, "path");
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            throw new InvalidOperationException($"Save '{SaveLoadRoundTripSaveName}' did not produce a source artifact for the compatibility-guard fixture.");

        var saveDirectory = Path.GetDirectoryName(sourcePath);
        if (string.IsNullOrWhiteSpace(saveDirectory))
            throw new InvalidOperationException($"Could not resolve the save directory from '{sourcePath}'.");

        var saveExtension = Path.GetExtension(sourcePath);
        var fixturePath = Path.Combine(saveDirectory, SaveModCompatibilityFixtureName + saveExtension);
        var steamFixturePath = Path.Combine(saveDirectory, SaveModCompatibilitySteamFixtureName + saveExtension);
        Exception? scenarioError = null;

        try
        {
            CreateSaveWithInjectedMetadataMod(
                sourcePath,
                fixturePath,
                SaveModCompatibilityMissingPackageId,
                SaveModCompatibilityMissingModName);
            CreateSaveWithReplacedMetadataPackageId(
                sourcePath,
                steamFixturePath,
                RimBridgePackageId,
                RimBridgeSteamPackageId);

            var loadGame = await context.CallGameToolAsync("save_mod_guard.load_game", "rimworld/load_game", new
            {
                saveName = SaveModCompatibilityFixtureName
            }, cancellationToken);
            AssertMissingModCompatibilityFailure(loadGame, "rimworld/load_game");

            var loadGameReady = await context.CallGameToolAsync("save_mod_guard.load_game_ready", "rimworld/load_game_ready", new
            {
                saveName = SaveModCompatibilityFixtureName,
                timeoutMs = 120000,
                pollIntervalMs = 50,
                readiness = "visual",
                pauseIfNeeded = true
            }, cancellationToken);
            AssertMissingModCompatibilityFailure(loadGameReady, "rimworld/load_game_ready");

            var steamIdentityLoad = await context.CallGameToolAsync("save_mod_guard.load_game_ready_steam_identity", "rimworld/load_game_ready", new
            {
                saveName = SaveModCompatibilitySteamFixtureName,
                timeoutMs = 120000,
                pollIntervalMs = 50,
                readiness = "visual",
                pauseIfNeeded = true
            }, cancellationToken);
            AssertCompatibleSaveLoad(steamIdentityLoad, "rimworld/load_game_ready with the Steam package-id suffix");

            var finalStatus = await context.CallGameToolAsync("save_mod_guard.final_bridge_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
            context.EnsureSucceeded(finalStatus, "Checking bridge status after the local/Steam-compatible save was loaded");
            if (JsonNodeHelpers.ReadBoolean(finalStatus.StructuredContent, "state", "automationReady") != true)
                throw new InvalidOperationException("The game was no longer automation-ready after loading the local/Steam-compatible save fixture.");

            context.SetSummaryValue("sourceSaveName", SaveLoadRoundTripSaveName);
            context.SetSummaryValue("fixtureSaveName", SaveModCompatibilityFixtureName);
            context.SetSummaryValue("steamIdentityFixtureSaveName", SaveModCompatibilitySteamFixtureName);
            context.SetSummaryValue("missingPackageId", SaveModCompatibilityMissingPackageId);
            context.SetScenarioData("loadGame", loadGame.StructuredContent);
            context.SetScenarioData("loadGameReady", loadGameReady.StructuredContent);
            context.SetScenarioData("steamIdentityLoadGameReady", steamIdentityLoad.StructuredContent);
            context.SetScenarioData("finalBridgeState", JsonNodeHelpers.GetPath(finalStatus.StructuredContent, "state"));
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            var cleanupErrors = new List<Exception>();
            foreach (var disposableFixturePath in new[] { fixturePath, steamFixturePath })
            {
                try
                {
                    if (File.Exists(disposableFixturePath))
                    {
                        File.Delete(disposableFixturePath);
                        context.Note($"Deleted compatibility-guard fixture '{disposableFixturePath}'.");
                    }
                }
                catch (Exception cleanupError)
                {
                    cleanupErrors.Add(cleanupError);
                    context.Note($"Failed to delete compatibility-guard fixture '{disposableFixturePath}': {cleanupError.Message}");
                }
            }

            if (scenarioError is null && cleanupErrors.Count > 0)
                throw new AggregateException("Failed to delete one or more compatibility-guard fixtures.", cleanupErrors);
        }
    }

    private static async Task RunSaveModCompatibilityOverrideAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("save_mod_override.wait_for_long_event_idle_before_save", cancellationToken);

        var saveGame = await context.CallGameToolAsync("save_mod_override.save_game", "rimworld/save_game", new
        {
            saveName = SaveLoadRoundTripSaveName
        }, cancellationToken);
        context.EnsureSucceeded(saveGame, $"Saving RimWorld game to '{SaveLoadRoundTripSaveName}' for the compatibility-override fixture");
        await context.WaitForLongEventIdleAsync("save_mod_override.wait_for_long_event_idle_after_save", cancellationToken);

        var sourcePath = JsonNodeHelpers.ReadString(saveGame.StructuredContent, "path");
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            throw new InvalidOperationException($"Save '{SaveLoadRoundTripSaveName}' did not produce a source artifact for the compatibility-override fixture.");

        var saveDirectory = Path.GetDirectoryName(sourcePath);
        if (string.IsNullOrWhiteSpace(saveDirectory))
            throw new InvalidOperationException($"Could not resolve the save directory from '{sourcePath}'.");

        var fixturePath = Path.Combine(
            saveDirectory,
            SaveModCompatibilityOverrideFixtureName + Path.GetExtension(sourcePath));
        Exception? scenarioError = null;

        try
        {
            CreateSaveWithInjectedMetadataMod(
                sourcePath,
                fixturePath,
                SaveModCompatibilityMissingPackageId,
                SaveModCompatibilityMissingModName);

            var allSaves = await context.CallGameToolAsync("save_mod_override.list_all_saves", "rimworld/list_saves", new
            {
                compatibleOnly = false
            }, cancellationToken);
            context.EnsureSucceeded(allSaves, "Listing all saves with mod-compatibility details");

            var fixtureEntry = FindSaveEntry(allSaves.StructuredContent, SaveModCompatibilityOverrideFixtureName);
            if (fixtureEntry is null)
                throw new InvalidOperationException($"Unfiltered save listing did not include fixture '{SaveModCompatibilityOverrideFixtureName}'.");
            AssertInjectedMissingModCompatibility(
                JsonNodeHelpers.GetPath(fixtureEntry, "compatibility"),
                $"Unfiltered save entry '{SaveModCompatibilityOverrideFixtureName}'");

            var compatibleSaves = await context.CallGameToolAsync("save_mod_override.list_compatible_saves", "rimworld/list_saves", new
            {
                compatibleOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(compatibleSaves, "Listing saves compatible with the current active mod list");

            if (FindSaveEntry(compatibleSaves.StructuredContent, SaveModCompatibilityOverrideFixtureName) is not null)
                throw new InvalidOperationException($"Compatible-only save listing unexpectedly included fixture '{SaveModCompatibilityOverrideFixtureName}'.");

            var sourceEntry = FindSaveEntry(compatibleSaves.StructuredContent, SaveLoadRoundTripSaveName);
            if (sourceEntry is null)
                throw new InvalidOperationException($"Compatible-only save listing did not retain source save '{SaveLoadRoundTripSaveName}'.");
            AssertCompatibleSaveEntry(sourceEntry, $"Compatible-only source save '{SaveLoadRoundTripSaveName}'");

            var overrideLoad = await context.CallGameToolAsync("save_mod_override.load_game_ready", "rimworld/load_game_ready", new
            {
                saveName = SaveModCompatibilityOverrideFixtureName,
                timeoutMs = 120000,
                pollIntervalMs = 50,
                readiness = "visual",
                pauseIfNeeded = true,
                ignoreModCompatibility = true
            }, cancellationToken);
            context.EnsureSucceeded(overrideLoad, $"Loading incompatible save '{SaveModCompatibilityOverrideFixtureName}' through the explicit override");
            if (JsonNodeHelpers.ReadBoolean(overrideLoad.StructuredContent, "success") != true)
                throw new InvalidOperationException($"Compatibility-override load did not return structured success:true. {overrideLoad.Message}".Trim());
            if (JsonNodeHelpers.ReadBoolean(overrideLoad.StructuredContent, "compatibilityCheckIgnored") != true)
                throw new InvalidOperationException("Compatibility-override load did not report compatibilityCheckIgnored=true.");
            if (JsonNodeHelpers.ReadBoolean(overrideLoad.StructuredContent, "load", "compatibilityCheckIgnored") != true)
                throw new InvalidOperationException("Compatibility-override load details did not report compatibilityCheckIgnored=true.");
            AssertInjectedMissingModCompatibility(
                JsonNodeHelpers.GetPath(overrideLoad.StructuredContent, "compatibility"),
                "Compatibility-override load response");

            var finalStatus = await context.CallGameToolAsync("save_mod_override.final_bridge_status", "rimbridge/get_bridge_status", new { }, cancellationToken);
            context.EnsureSucceeded(finalStatus, "Checking bridge status after the incompatible save was loaded through the override");
            if (JsonNodeHelpers.ReadBoolean(finalStatus.StructuredContent, "state", "automationReady") != true)
                throw new InvalidOperationException("The game was no longer automation-ready after loading the incompatible save through the explicit override.");

            context.SetSummaryValue("sourceSaveName", SaveLoadRoundTripSaveName);
            context.SetSummaryValue("fixtureSaveName", SaveModCompatibilityOverrideFixtureName);
            context.SetSummaryValue("missingPackageId", SaveModCompatibilityMissingPackageId);
            context.SetScenarioData("saveGame", saveGame.StructuredContent);
            context.SetScenarioData("allSaves", allSaves.StructuredContent);
            context.SetScenarioData("compatibleSaves", compatibleSaves.StructuredContent);
            context.SetScenarioData("overrideLoadGameReady", overrideLoad.StructuredContent);
            context.SetScenarioData("finalBridgeState", JsonNodeHelpers.GetPath(finalStatus.StructuredContent, "state"));
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                if (File.Exists(fixturePath))
                {
                    File.Delete(fixturePath);
                    context.Note($"Deleted compatibility-override fixture '{fixturePath}'.");
                }
            }
            catch (Exception cleanupError)
            {
                context.Note($"Failed to delete compatibility-override fixture '{fixturePath}': {cleanupError.Message}");
                if (scenarioError is null)
                    throw;
            }
        }
    }

    private static async Task RunScreenshotCaptureAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);

        var colonists = await context.CallGameToolAsync("screenshot.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists before capturing a screenshot");

        var pawnName = ResolveFirstColonistName(colonists.StructuredContent);
        context.Report.ColonistCount = JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count");

        var jumpCamera = await context.CallGameToolAsync("screenshot.jump_camera_to_pawn", "rimworld/jump_camera_to_pawn", new
        {
            pawnName
        }, cancellationToken);
        context.EnsureSucceeded(jumpCamera, $"Jumping camera to colonist '{pawnName}' before capturing a screenshot");

        await context.WaitForLongEventIdleAsync("screenshot.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("screenshot.snapshot_bridge_status", cancellationToken);
        var screenshotFileName = BuildScreenshotFileName(context.Report.StartedAtUtc);

        var screenshot = await context.CallGameToolAsync("screenshot.take_screenshot", "rimworld/take_screenshot", new
        {
            fileName = screenshotFileName,
            includeTargets = true
        }, cancellationToken);
        context.EnsureSucceeded(screenshot, $"Capturing screenshot '{screenshotFileName}'");

        var screenshotPath = JsonNodeHelpers.ReadString(screenshot.StructuredContent, "path");
        var screenshotSizeBytes = JsonNodeHelpers.ReadInt64(screenshot.StructuredContent, "sizeBytes");
        if (string.IsNullOrWhiteSpace(screenshotPath) || screenshotSizeBytes.GetValueOrDefault() <= 0)
            throw new InvalidOperationException($"Screenshot '{screenshotFileName}' did not report a valid file artifact.");

        var screenshotTargets = JsonNodeHelpers.GetPath(screenshot.StructuredContent, "screenTargets");
        if (screenshotTargets == null)
            throw new InvalidOperationException($"Screenshot '{screenshotFileName}' did not include screen target metadata.");

        var screenshotWindowCount = JsonNodeHelpers.ReadInt32(screenshotTargets, "uiState", "windowCount").GetValueOrDefault();
        if (screenshotWindowCount <= 0)
            throw new InvalidOperationException($"Screenshot '{screenshotFileName}' did not report any live UI windows in its target metadata.");

        var selectedPawns = JsonNodeHelpers.ReadArray(screenshotTargets, "selectedPawns");
        if (selectedPawns.Count == 0)
            throw new InvalidOperationException($"Screenshot '{screenshotFileName}' did not preserve the current selection in its target metadata.");

        if (context.HumanVerificationEnabled)
        {
            await context.ExportHumanVerificationArtifactAsync(
                "captured_screenshot",
                screenshotPath,
                "The actual image file produced by rimworld/take_screenshot during the live smoke run.",
                [
                    $"The colonist '{pawnName}' should be framed near the center of the image.",
                    "This file was created by the screenshot tool itself and then copied to the Desktop for inspection.",
                    "It should match the reported screenshot artifact from the live test."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("selectedPawn", pawnName);
        context.SetSummaryValue("screenshotFileName", screenshotFileName);
        context.SetSummaryValue("screenshotPath", screenshotPath);
        context.SetSummaryValue("screenshotSizeBytes", screenshotSizeBytes?.ToString() ?? "0");
        context.SetScenarioData("camera", JsonNodeHelpers.GetPath(jumpCamera.StructuredContent, "camera"));
        context.SetScenarioData("screenTargets", screenshotTargets);
        context.SetScenarioData("screenshot", screenshot.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "screenshot.final_bridge_status",
            "screenshot.collect_operation_events",
            "screenshot.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunArchitectWallPlacementAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("architect.snapshot_bridge_status", cancellationToken);
        var initialDesignatorState = await context.CallGameToolAsync("architect.get_designator_state", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(initialDesignatorState, "Reading initial architect state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initialDesignatorState.StructuredContent, "godMode") == true;

        Exception? scenarioError = null;
        try
        {
            var categories = await context.CallGameToolAsync("architect.list_categories", "rimworld/list_architect_categories", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories");

            var categoryArray = JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories");
            var structureCategoryId = ResolveArchitectCategoryId(categoryArray, "Structure");

            var designators = await context.CallGameToolAsync("architect.list_structure_designators", "rimworld/list_architect_designators", new
            {
                categoryId = structureCategoryId,
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing structure designators");

            var designatorArray = JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators");
            var wallDesignatorId = ResolveArchitectBuildDesignatorId(designatorArray, "Wall");

            var colonists = await context.CallGameToolAsync("architect.list_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for architect placement");

            await EnsureGodModeAsync(context, "architect.disable_god_mode", false, cancellationToken);

            var blockedCells = new HashSet<string>(StringComparer.Ordinal);
            var blueprintCell = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "architect.find_blueprint_cell",
                wallDesignatorId,
                colonists.StructuredContent,
                blockedCells,
                cancellationToken);
            blockedCells.Add(CellKey(blueprintCell.X, blueprintCell.Z));

            var blueprintPlacement = await context.CallGameToolAsync("architect.apply_blueprint_wall", "rimworld/apply_architect_designator", new
            {
                designatorId = wallDesignatorId,
                x = blueprintCell.X,
                z = blueprintCell.Z,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(blueprintPlacement, "Applying wall designator with god mode disabled");

            var blueprintCellInfo = await context.CallGameToolAsync("architect.get_blueprint_cell_info", "rimworld/get_cell_info", new
            {
                x = blueprintCell.X,
                z = blueprintCell.Z
            }, cancellationToken);
            context.EnsureSucceeded(blueprintCellInfo, $"Reading cell info for blueprint wall cell ({blueprintCell.X}, {blueprintCell.Z})");

            AssertCellContainsBuildBlueprint(blueprintCellInfo.StructuredContent, "Wall");
            AssertCellDoesNotContainSolidThing(blueprintCellInfo.StructuredContent, "Wall");

            if (context.HumanVerificationEnabled)
            {
                var jumpBlueprintCell = await context.CallGameToolAsync("architect.jump_camera_to_blueprint_cell", "rimworld/jump_camera_to_cell", new
                {
                    x = blueprintCell.X,
                    z = blueprintCell.Z
                }, cancellationToken);
                context.EnsureSucceeded(jumpBlueprintCell, $"Jumping camera to architect blueprint cell ({blueprintCell.X}, {blueprintCell.Z})");

                await context.CaptureHumanVerificationScreenshotAsync(
                    "human_verify.architect_blueprint_wall",
                    "architect_blueprint_wall",
                    "A wall placed with god mode disabled should remain a blueprint while the game is paused.",
                    [
                        "A translucent wooden wall blueprint should be visible near the center of the view.",
                        "There should not be a fully built wooden wall at that exact target cell.",
                        "This confirms the non-god-mode Architect path creates blueprints instead of instant structures."
                    ],
                    cancellationToken);
            }

            await EnsureGodModeAsync(context, "architect.enable_god_mode", true, cancellationToken);

            var directCell = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "architect.find_direct_cell",
                wallDesignatorId,
                colonists.StructuredContent,
                blockedCells,
                cancellationToken);
            blockedCells.Add(CellKey(directCell.X, directCell.Z));

            var directPlacement = await context.CallGameToolAsync("architect.apply_direct_wall", "rimworld/apply_architect_designator", new
            {
                designatorId = wallDesignatorId,
                x = directCell.X,
                z = directCell.Z,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(directPlacement, "Applying wall designator with god mode enabled");

            var directCellInfo = await context.CallGameToolAsync("architect.get_direct_cell_info", "rimworld/get_cell_info", new
            {
                x = directCell.X,
                z = directCell.Z
            }, cancellationToken);
            context.EnsureSucceeded(directCellInfo, $"Reading cell info for direct wall cell ({directCell.X}, {directCell.Z})");

            AssertCellContainsSolidThing(directCellInfo.StructuredContent, "Wall");
            AssertCellDoesNotContainBuildBlueprint(directCellInfo.StructuredContent, "Wall");

            if (context.HumanVerificationEnabled)
            {
                var jumpDirectCell = await context.CallGameToolAsync("architect.jump_camera_to_direct_cell", "rimworld/jump_camera_to_cell", new
                {
                    x = directCell.X,
                    z = directCell.Z
                }, cancellationToken);
                context.EnsureSucceeded(jumpDirectCell, $"Jumping camera to architect direct-build cell ({directCell.X}, {directCell.Z})");

                await context.CaptureHumanVerificationScreenshotAsync(
                    "human_verify.architect_direct_wall",
                    "architect_direct_wall",
                    "A wall placed with god mode enabled should appear immediately as a finished structure.",
                    [
                        "A solid wooden wall should be visible near the center of the view.",
                        "There should not be a translucent blueprint overlay at that exact target cell.",
                        "This confirms the god-mode Architect path creates the finished structure directly."
                    ],
                    cancellationToken);
            }

            context.SetSummaryValue("structureCategoryId", structureCategoryId);
            context.SetSummaryValue("wallDesignatorId", wallDesignatorId);
            context.SetSummaryValue("blueprintCell", $"{blueprintCell.X},{blueprintCell.Z}");
            context.SetSummaryValue("directCell", $"{directCell.X},{directCell.Z}");
            context.SetScenarioData("architectCategories", new JsonArray(categoryArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("structureDesignators", new JsonArray(designatorArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("blueprintPlacement", blueprintPlacement.StructuredContent);
            context.SetScenarioData("blueprintCellInfo", blueprintCellInfo.StructuredContent);
            context.SetScenarioData("directPlacement", directPlacement.StructuredContent);
            context.SetScenarioData("directCellInfo", directCellInfo.StructuredContent);
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                await EnsureGodModeAsync(context, "architect.restore_god_mode", originalGodMode, cancellationToken);
            }
            catch (Exception restoreError)
            {
                if (scenarioError is null)
                    throw;

                context.Note($"Failed to restore god mode after architect wall placement scenario: {restoreError.Message}");
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "architect.final_bridge_status",
            "architect.collect_operation_events",
            "architect.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunArchitectFloorDropdownAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect_floor.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("architect_floor.snapshot_bridge_status", cancellationToken);
        var initialDesignatorState = await context.CallGameToolAsync("architect_floor.get_designator_state", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(initialDesignatorState, "Reading initial architect state for the floor dropdown scenario");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initialDesignatorState.StructuredContent, "godMode") == true;

        Exception? scenarioError = null;
        try
        {
            // The metal tiles need Smithing. The Architect lists and applies only designators that the game shows,
            // and god mode shows all of them.
            await EnsureGodModeAsync(context, "architect_floor.enable_god_mode_for_listing", true, cancellationToken);

            var categories = await context.CallGameToolAsync("architect_floor.list_categories", "rimworld/list_architect_categories", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories for the floor dropdown scenario");

            var categoryArray = JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories");
            var floorsCategoryId = ResolveArchitectCategoryId(categoryArray, "Floors");

            var designators = await context.CallGameToolAsync("architect_floor.list_floor_designators", "rimworld/list_architect_designators", new
            {
                categoryId = floorsCategoryId,
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing floor designators");

            var designatorArray = JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators");
            var dropdownFloorDesignatorId = ResolveArchitectBuildDesignatorId(designatorArray, "MetalTile", requireDropdownChild: true);
            var dropdownParentId = ResolveArchitectParentId(designatorArray, dropdownFloorDesignatorId);

            var selectFloor = await context.CallGameToolAsync("architect_floor.select_floor_designator", "rimworld/select_architect_designator", new
            {
                designatorId = dropdownFloorDesignatorId
            }, cancellationToken);
            context.EnsureSucceeded(selectFloor, "Selecting the dropdown child floor designator");

            var selectedFloorState = await context.CallGameToolAsync("architect_floor.get_selected_state", "rimworld/get_designator_state", new { }, cancellationToken);
            context.EnsureSucceeded(selectedFloorState, "Reading architect selection state after selecting the floor designator");

            var selectedDesignatorId = JsonNodeHelpers.ReadString(selectedFloorState.StructuredContent, "designatorState", "selectedDesignatorId");
            var selectedContainerId = JsonNodeHelpers.ReadString(selectedFloorState.StructuredContent, "designatorState", "selectedContainerDesignatorId");
            if (!string.Equals(selectedDesignatorId, dropdownFloorDesignatorId, StringComparison.Ordinal))
                throw new InvalidOperationException($"Expected selected floor designator '{dropdownFloorDesignatorId}', but got '{selectedDesignatorId ?? "<null>"}'.");
            if (!string.Equals(selectedContainerId, dropdownParentId, StringComparison.Ordinal))
                throw new InvalidOperationException($"Expected selected floor dropdown container '{dropdownParentId}', but got '{selectedContainerId ?? "<null>"}'.");

            var colonists = await context.CallGameToolAsync("architect_floor.list_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for floor placement");

            await EnsureGodModeAsync(context, "architect_floor.enable_god_mode", true, cancellationToken);

            var blockedCells = new HashSet<string>(StringComparer.Ordinal);
            var floorRect = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "architect_floor.find_rect",
                dropdownFloorDesignatorId,
                colonists.StructuredContent,
                blockedCells,
                cancellationToken,
                width: 2,
                height: 2,
                minRadius: 20,
                maxRadius: 34);

            var floorPlacement = await context.CallGameToolAsync("architect_floor.apply_direct_floor", "rimworld/apply_architect_designator", new
            {
                designatorId = dropdownFloorDesignatorId,
                x = floorRect.X,
                z = floorRect.Z,
                width = 2,
                height = 2,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(floorPlacement, "Applying the dropdown child floor designator");

            var floorCellInfos = await ReadRectangleCellInfosAsync(
                context,
                "architect_floor.get_floor_cell_info",
                floorRect.X,
                floorRect.Z,
                2,
                2,
                cancellationToken);

            foreach (var floorCellInfo in floorCellInfos)
            {
                var terrainDefName = JsonNodeHelpers.ReadString(floorCellInfo.StructuredContent, "cell", "terrainDefName");
                if (!string.Equals(terrainDefName, "MetalTile", StringComparison.Ordinal))
                    throw new InvalidOperationException($"Expected MetalTile terrain after direct floor placement, but got '{terrainDefName ?? "<null>"}'.");

                AssertCellDoesNotContainBuildBlueprint(floorCellInfo.StructuredContent, "MetalTile");
            }

            if (context.HumanVerificationEnabled)
            {
                var jumpFloorCell = await context.CallGameToolAsync("architect_floor.jump_camera_to_floor", "rimworld/jump_camera_to_cell", new
                {
                    x = floorRect.X,
                    z = floorRect.Z
                }, cancellationToken);
                context.EnsureSucceeded(jumpFloorCell, $"Jumping camera to dropdown floor cell ({floorRect.X}, {floorRect.Z})");

                await context.CaptureHumanVerificationScreenshotAsync(
                    "human_verify.architect_dropdown_floor",
                    "architect_dropdown_floor",
                    "A dropdown-selected steel floor should be placed directly over a 2x2 rectangle when god mode is enabled.",
                    [
                        "A small 2x2 patch of steel tiles should be visible near the center of the view.",
                        "This floor came from a dropdown child designator, not from a top-level Architect button.",
                        "There should not be blueprint overlays on those four floor cells."
                    ],
                    cancellationToken);
            }

            await RunDropdownChildChecksAsync(context, floorsCategoryId, designatorArray, dropdownParentId, dropdownFloorDesignatorId, floorRect, colonists.StructuredContent, cancellationToken);

            context.SetSummaryValue("floorsCategoryId", floorsCategoryId);
            context.SetSummaryValue("dropdownParentId", dropdownParentId);
            context.SetSummaryValue("dropdownFloorDesignatorId", dropdownFloorDesignatorId);
            context.SetSummaryValue("floorRect", $"{floorRect.X},{floorRect.Z} 2x2");
            context.SetScenarioData("floorCategories", new JsonArray(categoryArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("floorDesignators", new JsonArray(designatorArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("floorPlacement", floorPlacement.StructuredContent);
            context.SetScenarioData("floorCellInfos", new JsonArray(floorCellInfos.Select(response => JsonNodeHelpers.CloneNode(response.StructuredContent)).ToArray()));
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                await EnsureGodModeAsync(context, "architect_floor.restore_god_mode", originalGodMode, cancellationToken);
            }
            catch (Exception restoreError)
            {
                if (scenarioError is null)
                    throw;

                context.Note($"Failed to restore god mode after the floor dropdown scenario: {restoreError.Message}");
            }
        }

        var observation = await observationWindow.CaptureAsync(
            "architect_floor.final_bridge_status",
            "architect_floor.collect_operation_events",
            "architect_floor.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunArchitectZoneAreaDragAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect_zone.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("architect_zone.snapshot_bridge_status", cancellationToken);

        var categories = await context.CallGameToolAsync("architect_zone.list_categories", "rimworld/list_architect_categories", new
        {
            includeHidden = false,
            includeEmpty = false
        }, cancellationToken);
        context.EnsureSucceeded(categories, "Listing architect categories for the zone/area scenario");

        var categoryArray = JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories");
        var zoneCategoryId = ResolveArchitectCategoryId(categoryArray, "Zone");

        var designators = await context.CallGameToolAsync("architect_zone.list_zone_designators", "rimworld/list_architect_designators", new
        {
            categoryId = zoneCategoryId,
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(designators, "Listing zone designators");

        var designatorArray = JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators");
        var stockpileDesignatorId = ResolveArchitectDesignatorIdByClassName(designatorArray, "RimWorld.Designator_ZoneAddStockpile_Resources");
        var homeAreaDesignatorId = ResolveArchitectDesignatorIdByClassName(designatorArray, "RimWorld.Designator_AreaHomeExpand");

        var colonists = await context.CallGameToolAsync("architect_zone.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for zone placement");

        var zonesBefore = await context.CallGameToolAsync("architect_zone.list_zones_before", "rimworld/list_zones", new
        {
            includeHidden = false,
            includeEmpty = false
        }, cancellationToken);
        context.EnsureSucceeded(zonesBefore, "Listing zones before stockpile placement");
        var zoneCountBefore = JsonNodeHelpers.ReadInt32(zonesBefore.StructuredContent, "count").GetValueOrDefault();
        var zoneArrayBefore = JsonNodeHelpers.ReadArray(zonesBefore.StructuredContent, "zones");

        var areasBefore = await context.CallGameToolAsync("architect_zone.list_areas_before", "rimworld/list_areas", new
        {
            includeEmpty = true,
            includeAssignableOnly = false
        }, cancellationToken);
        context.EnsureSucceeded(areasBefore, "Listing areas before home-area placement");
        var areaArrayBefore = JsonNodeHelpers.ReadArray(areasBefore.StructuredContent, "areas");
        var homeAreaBefore = ResolveAreaByClassName(areaArrayBefore, "RimWorld.Area_Home");
        var homeAreaCellCountBefore = JsonNodeHelpers.ReadInt32(homeAreaBefore, "cellCount").GetValueOrDefault();

        var blockedCells = new HashSet<string>(StringComparer.Ordinal);
        var stockpileRect = await FindAcceptedArchitectPlacementCellAsync(
            context,
            "architect_zone.find_stockpile_rect",
            stockpileDesignatorId,
            colonists.StructuredContent,
            blockedCells,
            cancellationToken,
            width: 3,
            height: 2,
            minRadius: 20,
            maxRadius: 34,
            preflightAsync: RectangleHasNoZoneAsync);

        var stockpilePlacement = await context.CallGameToolAsync("architect_zone.apply_stockpile_zone", "rimworld/apply_architect_designator", new
        {
            designatorId = stockpileDesignatorId,
            x = stockpileRect.X,
            z = stockpileRect.Z,
            width = 3,
            height = 2,
            keepSelected = false
        }, cancellationToken);
        context.EnsureSucceeded(stockpilePlacement, "Applying the stockpile zone designator");

        var stockpileCellInfo = await context.CallGameToolAsync("architect_zone.get_stockpile_cell_info", "rimworld/get_cell_info", new
        {
            x = stockpileRect.X,
            z = stockpileRect.Z
        }, cancellationToken);
        context.EnsureSucceeded(stockpileCellInfo, $"Reading cell info for stockpile zone cell ({stockpileRect.X}, {stockpileRect.Z})");

        var stockpileZone = JsonNodeHelpers.ReadObject(stockpileCellInfo.StructuredContent, "cell", "zone");
        var stockpileZoneId = JsonNodeHelpers.ReadString(stockpileZone, "id");
        if (string.IsNullOrWhiteSpace(stockpileZoneId))
            throw new InvalidOperationException("Expected the stockpile zone cell to report a zone id after placement.");
        if (!string.Equals(JsonNodeHelpers.ReadString(stockpileZone, "className"), "RimWorld.Zone_Stockpile", StringComparison.Ordinal))
            throw new InvalidOperationException("Expected the stockpile zone cell to report a RimWorld.Zone_Stockpile.");

        var zonesAfter = await context.CallGameToolAsync("architect_zone.list_zones_after", "rimworld/list_zones", new
        {
            includeHidden = false,
            includeEmpty = false
        }, cancellationToken);
        context.EnsureSucceeded(zonesAfter, "Listing zones after stockpile placement");
        var zoneCountAfter = JsonNodeHelpers.ReadInt32(zonesAfter.StructuredContent, "count").GetValueOrDefault();
        if (zoneCountAfter <= zoneCountBefore)
            throw new InvalidOperationException("Expected stockpile zone placement to increase the visible zone count.");

        var zoneArrayAfter = JsonNodeHelpers.ReadArray(zonesAfter.StructuredContent, "zones");
        var stockpileZoneDescriptor = ResolveZoneById(zoneArrayAfter, stockpileZoneId);
        if (JsonNodeHelpers.ReadInt32(stockpileZoneDescriptor, "cellCount").GetValueOrDefault() < 6)
            throw new InvalidOperationException("Expected the created stockpile zone to cover the full 3x2 rectangle.");
        if (zoneArrayBefore.Any(zone => string.Equals(JsonNodeHelpers.ReadString(zone, "id"), stockpileZoneId, StringComparison.Ordinal)))
            throw new InvalidOperationException("Expected the stockpile zone to be newly created rather than reusing a pre-existing zone.");

        var homeAreaRect = await FindAcceptedArchitectPlacementCellAsync(
            context,
            "architect_zone.find_home_area_rect",
            homeAreaDesignatorId,
            colonists.StructuredContent,
            blockedCells,
            cancellationToken,
            width: 2,
            height: 2,
            minRadius: 24,
            maxRadius: 40,
            preflightAsync: RectangleHasNoHomeAreaAsync);

        var homeAreaPlacement = await context.CallGameToolAsync("architect_zone.apply_home_area", "rimworld/apply_architect_designator", new
        {
            designatorId = homeAreaDesignatorId,
            x = homeAreaRect.X,
            z = homeAreaRect.Z,
            width = 2,
            height = 2,
            keepSelected = false
        }, cancellationToken);
        context.EnsureSucceeded(homeAreaPlacement, "Applying the home-area designator");

        var homeAreaCellInfo = await context.CallGameToolAsync("architect_zone.get_home_area_cell_info", "rimworld/get_cell_info", new
        {
            x = homeAreaRect.X,
            z = homeAreaRect.Z
        }, cancellationToken);
        context.EnsureSucceeded(homeAreaCellInfo, $"Reading cell info for home-area cell ({homeAreaRect.X}, {homeAreaRect.Z})");
        AssertCellContainsArea(homeAreaCellInfo.StructuredContent, "RimWorld.Area_Home");

        var areasAfter = await context.CallGameToolAsync("architect_zone.list_areas_after", "rimworld/list_areas", new
        {
            includeEmpty = true,
            includeAssignableOnly = false
        }, cancellationToken);
        context.EnsureSucceeded(areasAfter, "Listing areas after home-area placement");
        var areaArrayAfter = JsonNodeHelpers.ReadArray(areasAfter.StructuredContent, "areas");
        var homeAreaAfter = ResolveAreaByClassName(areaArrayAfter, "RimWorld.Area_Home");
        var homeAreaCellCountAfter = JsonNodeHelpers.ReadInt32(homeAreaAfter, "cellCount").GetValueOrDefault();
        if (homeAreaCellCountAfter < homeAreaCellCountBefore + 4)
            throw new InvalidOperationException("Expected the home area to grow by at least the full 2x2 drag rectangle.");

        if (context.HumanVerificationEnabled)
        {
            var jumpStockpileCell = await context.CallGameToolAsync("architect_zone.jump_camera_to_stockpile", "rimworld/jump_camera_to_cell", new
            {
                x = stockpileRect.X,
                z = stockpileRect.Z
            }, cancellationToken);
            context.EnsureSucceeded(jumpStockpileCell, $"Jumping camera to stockpile zone cell ({stockpileRect.X}, {stockpileRect.Z})");

            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.architect_stockpile_zone",
                "architect_stockpile_zone",
                "A 3x2 stockpile zone should be visible near the center of the map after rectangle drag placement.",
                [
                    "A tinted stockpile zone overlay should cover a small rectangular patch of cells near the center of the view.",
                    "This confirms rectangle drag placement created a new stockpile zone rather than a single-cell designation."
                ],
                cancellationToken);

            var jumpHomeAreaCell = await context.CallGameToolAsync("architect_zone.jump_camera_to_home_area", "rimworld/jump_camera_to_cell", new
            {
                x = homeAreaRect.X,
                z = homeAreaRect.Z
            }, cancellationToken);
            context.EnsureSucceeded(jumpHomeAreaCell, $"Jumping camera to home-area cell ({homeAreaRect.X}, {homeAreaRect.Z})");

            await context.CaptureHumanVerificationScreenshotAsync(
                "human_verify.architect_home_area",
                "architect_home_area",
                "A 2x2 home area should be visible after rectangle drag placement.",
                [
                    "A small home-area overlay should be visible near the center of the view.",
                    "This confirms area designators are reachable through the same Architect automation seam as build and zone tools."
                ],
                cancellationToken);
        }

        context.SetSummaryValue("zoneCategoryId", zoneCategoryId);
        context.SetSummaryValue("stockpileDesignatorId", stockpileDesignatorId);
        context.SetSummaryValue("homeAreaDesignatorId", homeAreaDesignatorId);
        context.SetSummaryValue("stockpileRect", $"{stockpileRect.X},{stockpileRect.Z} 3x2");
        context.SetSummaryValue("homeAreaRect", $"{homeAreaRect.X},{homeAreaRect.Z} 2x2");
        context.SetScenarioData("zoneCategories", new JsonArray(categoryArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("zoneDesignators", new JsonArray(designatorArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
        context.SetScenarioData("zonesBefore", zonesBefore.StructuredContent);
        context.SetScenarioData("zonesAfter", zonesAfter.StructuredContent);
        context.SetScenarioData("areasBefore", areasBefore.StructuredContent);
        context.SetScenarioData("areasAfter", areasAfter.StructuredContent);
        context.SetScenarioData("stockpilePlacement", stockpilePlacement.StructuredContent);
        context.SetScenarioData("stockpileCellInfo", stockpileCellInfo.StructuredContent);
        context.SetScenarioData("homeAreaPlacement", homeAreaPlacement.StructuredContent);
        context.SetScenarioData("homeAreaCellInfo", homeAreaCellInfo.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "architect_zone.final_bridge_status",
            "architect_zone.collect_operation_events",
            "architect_zone.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static async Task RunArchitectStatefulTargetingAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect_state.wait_for_long_event_idle", cancellationToken);

        var observationWindow = await context.BeginObservationWindowAsync("architect_state.snapshot_bridge_status", cancellationToken);

        string? createdAllowedAreaId = null;
        string? createdZoneId = null;
        string? stockpileDesignatorId = null;
        (int X, int Z)? allowedAreaRect = null;
        ((int X, int Z) First, (int X, int Z) Second)? zoneRects = null;
        Exception? scenarioError = null;

        try
        {
            var categories = await context.CallGameToolAsync("architect_state.list_categories", "rimworld/list_architect_categories", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories for the stateful targeting scenario");

            var categoryArray = JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories");
            var zoneCategoryId = ResolveArchitectCategoryId(categoryArray, "Zone");

            var designators = await context.CallGameToolAsync("architect_state.list_zone_designators", "rimworld/list_architect_designators", new
            {
                categoryId = zoneCategoryId,
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing zone designators for the stateful targeting scenario");

            var designatorArray = JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators");
            stockpileDesignatorId = ResolveArchitectDesignatorIdByClassName(designatorArray, "RimWorld.Designator_ZoneAddStockpile_Resources");
            var allowedAreaExpandDesignatorId = ResolveArchitectDesignatorIdByClassName(designatorArray, "RimWorld.Designator_AreaAllowedExpand");

            var colonists = await context.CallGameToolAsync("architect_state.list_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for the stateful targeting scenario");

            var zonesBefore = await context.CallGameToolAsync("architect_state.list_zones_before", "rimworld/list_zones", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(zonesBefore, "Listing zones before the stateful targeting scenario");
            var zoneCountBefore = JsonNodeHelpers.ReadInt32(zonesBefore.StructuredContent, "count").GetValueOrDefault();

            var areasBefore = await context.CallGameToolAsync("architect_state.list_areas_before", "rimworld/list_areas", new
            {
                includeEmpty = true,
                includeAssignableOnly = false
            }, cancellationToken);
            context.EnsureSucceeded(areasBefore, "Listing areas before the stateful targeting scenario");
            var areaArrayBefore = JsonNodeHelpers.ReadArray(areasBefore.StructuredContent, "areas");
            var areaCountBefore = JsonNodeHelpers.ReadInt32(areasBefore.StructuredContent, "count").GetValueOrDefault();

            var allowedAreaLabel = "RimBridge Live Allowed " + DateTime.UtcNow.ToString("HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            var createAllowedArea = await context.CallGameToolAsync("architect_state.create_allowed_area", "rimworld/create_allowed_area", new
            {
                label = allowedAreaLabel,
                select = true
            }, cancellationToken);
            context.EnsureSucceeded(createAllowedArea, $"Creating allowed area '{allowedAreaLabel}'");

            createdAllowedAreaId = JsonNodeHelpers.ReadString(createAllowedArea.StructuredContent, "area", "id");
            if (string.IsNullOrWhiteSpace(createdAllowedAreaId))
                throw new InvalidOperationException("Expected create_allowed_area to return the new area id.");

            var selectAllowedArea = await context.CallGameToolAsync("architect_state.select_allowed_area", "rimworld/select_allowed_area", new
            {
                areaId = createdAllowedAreaId
            }, cancellationToken);
            context.EnsureSucceeded(selectAllowedArea, $"Selecting allowed area '{createdAllowedAreaId}'");
            if (!string.Equals(JsonNodeHelpers.ReadString(selectAllowedArea.StructuredContent, "selectedAllowedArea", "id"), createdAllowedAreaId, StringComparison.Ordinal))
                throw new InvalidOperationException("select_allowed_area did not report the requested allowed area as selected.");

            var designatorState = await context.CallGameToolAsync("architect_state.get_designator_state_after_select_area", "rimworld/get_designator_state", new { }, cancellationToken);
            context.EnsureSucceeded(designatorState, "Reading architect state after selecting the allowed area");
            if (!string.Equals(JsonNodeHelpers.ReadString(designatorState.StructuredContent, "designatorState", "selectedAllowedArea", "id"), createdAllowedAreaId, StringComparison.Ordinal))
                throw new InvalidOperationException("get_designator_state did not surface the selected allowed area.");

            var allowedAreaCandidateSet = new HashSet<string>(StringComparer.Ordinal);
            allowedAreaRect = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "architect_state.find_allowed_area_rect",
                allowedAreaExpandDesignatorId,
                colonists.StructuredContent,
                allowedAreaCandidateSet,
                cancellationToken,
                width: 2,
                height: 2,
                minRadius: 28,
                maxRadius: 44,
                preflightAsync: (innerContext, x, z, width, height, token) => RectangleHasNoAreaAsync(innerContext, x, z, width, height, createdAllowedAreaId, token));

            var allowedAreaPlacement = await context.CallGameToolAsync("architect_state.apply_allowed_area", "rimworld/apply_architect_designator", new
            {
                designatorId = allowedAreaExpandDesignatorId,
                x = allowedAreaRect.Value.X,
                z = allowedAreaRect.Value.Z,
                width = 2,
                height = 2,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(allowedAreaPlacement, "Applying the selected allowed-area designator");

            var allowedAreaCellInfo = await context.CallGameToolAsync("architect_state.get_allowed_area_cell_info", "rimworld/get_cell_info", new
            {
                x = allowedAreaRect.Value.X,
                z = allowedAreaRect.Value.Z
            }, cancellationToken);
            context.EnsureSucceeded(allowedAreaCellInfo, $"Reading cell info for allowed-area cell ({allowedAreaRect.Value.X}, {allowedAreaRect.Value.Z})");
            AssertCellContainsAreaId(allowedAreaCellInfo.StructuredContent, createdAllowedAreaId);

            var areasAfterPlacement = await context.CallGameToolAsync("architect_state.list_areas_after_place", "rimworld/list_areas", new
            {
                includeEmpty = true,
                includeAssignableOnly = false
            }, cancellationToken);
            context.EnsureSucceeded(areasAfterPlacement, "Listing areas after allowed-area placement");
            var areaCountAfterCreate = JsonNodeHelpers.ReadInt32(areasAfterPlacement.StructuredContent, "count").GetValueOrDefault();
            if (areaCountAfterCreate <= areaCountBefore)
                throw new InvalidOperationException("Expected creating a custom allowed area to increase the visible area count.");

            var areaArrayAfterPlacement = JsonNodeHelpers.ReadArray(areasAfterPlacement.StructuredContent, "areas");
            var createdAreaAfterPlacement = ResolveAreaById(areaArrayAfterPlacement, createdAllowedAreaId);
            if (JsonNodeHelpers.ReadInt32(createdAreaAfterPlacement, "cellCount").GetValueOrDefault() < 4)
                throw new InvalidOperationException("Expected the created allowed area to cover the full 2x2 placement rectangle.");

            var zoneCandidateSet = new HashSet<string>(StringComparer.Ordinal);
            var firstZoneRect = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "architect_state.find_first_zone_rect",
                stockpileDesignatorId,
                colonists.StructuredContent,
                zoneCandidateSet,
                cancellationToken,
                width: 3,
                height: 2,
                minRadius: 20,
                maxRadius: 34,
                preflightAsync: RectangleHasNoZoneAsync);

            var firstZonePlacement = await context.CallGameToolAsync("architect_state.apply_first_zone", "rimworld/apply_architect_designator", new
            {
                designatorId = stockpileDesignatorId,
                x = firstZoneRect.X,
                z = firstZoneRect.Z,
                width = 3,
                height = 2,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(firstZonePlacement, "Creating the initial stockpile zone");

            var firstZoneCellInfo = await context.CallGameToolAsync("architect_state.get_first_zone_cell_info", "rimworld/get_cell_info", new
            {
                x = firstZoneRect.X,
                z = firstZoneRect.Z
            }, cancellationToken);
            context.EnsureSucceeded(firstZoneCellInfo, $"Reading cell info for initial stockpile zone cell ({firstZoneRect.X}, {firstZoneRect.Z})");

            createdZoneId = JsonNodeHelpers.ReadString(firstZoneCellInfo.StructuredContent, "cell", "zone", "id");
            if (string.IsNullOrWhiteSpace(createdZoneId))
                throw new InvalidOperationException("Expected the initial stockpile zone cell to return a zone id.");

            var zonesAfterCreate = await context.CallGameToolAsync("architect_state.list_zones_after_create", "rimworld/list_zones", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(zonesAfterCreate, "Listing zones after creating the first stockpile zone");
            var zoneCountAfterCreate = JsonNodeHelpers.ReadInt32(zonesAfterCreate.StructuredContent, "count").GetValueOrDefault();
            if (zoneCountAfterCreate <= zoneCountBefore)
                throw new InvalidOperationException("Expected the first stockpile zone to increase the zone count.");

            var zonesAfterCreateArray = JsonNodeHelpers.ReadArray(zonesAfterCreate.StructuredContent, "zones");
            var createdZoneAfterCreate = ResolveZoneById(zonesAfterCreateArray, createdZoneId);
            var createdZoneCellCountBeforeExpand = JsonNodeHelpers.ReadInt32(createdZoneAfterCreate, "cellCount").GetValueOrDefault();
            if (createdZoneCellCountBeforeExpand < 6)
                throw new InvalidOperationException("Expected the initial stockpile zone to cover the full 3x2 rectangle.");

            var setZoneTarget = await context.CallGameToolAsync("architect_state.set_zone_target", "rimworld/set_zone_target", new
            {
                designatorId = stockpileDesignatorId,
                zoneId = createdZoneId
            }, cancellationToken);
            context.EnsureSucceeded(setZoneTarget, $"Selecting existing zone '{createdZoneId}' as the stockpile target");
            if (!string.Equals(JsonNodeHelpers.ReadString(setZoneTarget.StructuredContent, "zone", "id"), createdZoneId, StringComparison.Ordinal))
                throw new InvalidOperationException("set_zone_target did not report the expected zone id.");

            // A target zone grows as in the game: by unzoned cells that connect to it. So the second rectangle
            // touches the 3x2 stockpile on one side.
            (int X, int Z)? adjacentRect = null;
            foreach (var (dx, dz) in new[] { (3, 0), (-2, 0), (0, 2), (0, -2) })
            {
                var candidate = (X: firstZoneRect.X + dx, Z: firstZoneRect.Z + dz);
                if (!await RectangleHasNoZoneAsync(context, candidate.X, candidate.Z, 2, 2, cancellationToken))
                    continue;
                var dryRun = await context.CallGameToolAsync($"architect_state.dry_run_adjacent_{dx}_{dz}", "rimworld/apply_architect_designator", new
                {
                    designatorId = stockpileDesignatorId,
                    x = candidate.X,
                    z = candidate.Z,
                    width = 2,
                    height = 2,
                    dryRun = true
                }, cancellationToken);
                if (dryRun.Success && JsonNodeHelpers.ReadInt32(dryRun.StructuredContent, "acceptedCellCount") == 4)
                {
                    adjacentRect = candidate;
                    break;
                }
            }

            var secondZoneRect = adjacentRect ?? throw new InvalidOperationException($"No 2x2 rectangle next to the stockpile at ({firstZoneRect.X}, {firstZoneRect.Z}) accepts the stockpile designator.");
            zoneRects = (firstZoneRect, secondZoneRect);

            var expandZonePlacement = await context.CallGameToolAsync("architect_state.expand_existing_zone", "rimworld/apply_architect_designator", new
            {
                designatorId = stockpileDesignatorId,
                x = secondZoneRect.X,
                z = secondZoneRect.Z,
                width = 2,
                height = 2,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(expandZonePlacement, "Expanding the existing stockpile zone through an explicit zone target");

            var secondZoneCellInfo = await context.CallGameToolAsync("architect_state.get_second_zone_cell_info", "rimworld/get_cell_info", new
            {
                x = secondZoneRect.X,
                z = secondZoneRect.Z
            }, cancellationToken);
            context.EnsureSucceeded(secondZoneCellInfo, $"Reading cell info for expanded stockpile zone cell ({secondZoneRect.X}, {secondZoneRect.Z})");

            var reusedZoneId = JsonNodeHelpers.ReadString(secondZoneCellInfo.StructuredContent, "cell", "zone", "id");
            if (!string.Equals(reusedZoneId, createdZoneId, StringComparison.Ordinal))
                throw new InvalidOperationException("Expected explicit zone targeting to reuse the existing stockpile zone instead of creating a new zone.");

            var zonesAfterExpand = await context.CallGameToolAsync("architect_state.list_zones_after_expand", "rimworld/list_zones", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(zonesAfterExpand, "Listing zones after expanding the targeted stockpile zone");
            var zoneCountAfterExpand = JsonNodeHelpers.ReadInt32(zonesAfterExpand.StructuredContent, "count").GetValueOrDefault();
            if (zoneCountAfterExpand != zoneCountAfterCreate)
                throw new InvalidOperationException("Expected expanding an explicitly targeted zone to keep the visible zone count unchanged.");

            var zonesAfterExpandArray = JsonNodeHelpers.ReadArray(zonesAfterExpand.StructuredContent, "zones");
            var createdZoneAfterExpand = ResolveZoneById(zonesAfterExpandArray, createdZoneId);
            var createdZoneCellCountAfterExpand = JsonNodeHelpers.ReadInt32(createdZoneAfterExpand, "cellCount").GetValueOrDefault();
            if (createdZoneCellCountAfterExpand < createdZoneCellCountBeforeExpand + 4)
                throw new InvalidOperationException("Expected the targeted stockpile zone to grow by at least the 2x2 expansion rectangle.");

            if (context.HumanVerificationEnabled)
            {
                var jumpAllowedArea = await context.CallGameToolAsync("architect_state.jump_camera_to_allowed_area", "rimworld/jump_camera_to_cell", new
                {
                    x = allowedAreaRect.Value.X,
                    z = allowedAreaRect.Value.Z
                }, cancellationToken);
                context.EnsureSucceeded(jumpAllowedArea, $"Jumping camera to allowed-area cell ({allowedAreaRect.Value.X}, {allowedAreaRect.Value.Z})");

                await context.CaptureHumanVerificationScreenshotAsync(
                    "human_verify.architect_allowed_area",
                    "architect_allowed_area",
                    "A custom allowed area should be visible after selecting it explicitly and applying the allowed-area expand designator.",
                    [
                        "A small colored allowed-area overlay should be visible near the center of the map.",
                        "This area should come from a newly created custom allowed area, not the built-in Home area."
                    ],
                    cancellationToken);

                var jumpExpandedZone = await context.CallGameToolAsync("architect_state.jump_camera_to_expanded_zone", "rimworld/jump_camera_to_cell", new
                {
                    x = secondZoneRect.X,
                    z = secondZoneRect.Z
                }, cancellationToken);
                context.EnsureSucceeded(jumpExpandedZone, $"Jumping camera to expanded stockpile zone cell ({secondZoneRect.X}, {secondZoneRect.Z})");

                await context.CaptureHumanVerificationScreenshotAsync(
                    "human_verify.architect_existing_zone_expand",
                    "architect_existing_zone_expand",
                    "A stockpile zone overlay should be visible after explicitly targeting an existing zone and expanding it into a second rectangle.",
                    [
                        "A stockpile overlay should be visible near the center of the map at the second rectangle.",
                        "This second patch should belong to the same stockpile zone id created earlier rather than creating a new stockpile."
                    ],
                    cancellationToken);
            }

            context.SetSummaryValue("zoneCategoryId", zoneCategoryId);
            context.SetSummaryValue("allowedAreaExpandDesignatorId", allowedAreaExpandDesignatorId);
            context.SetSummaryValue("stockpileDesignatorId", stockpileDesignatorId);
            context.SetSummaryValue("createdAllowedAreaId", createdAllowedAreaId);
            context.SetSummaryValue("createdZoneId", createdZoneId);
            context.SetSummaryValue("allowedAreaRect", $"{allowedAreaRect.Value.X},{allowedAreaRect.Value.Z} 2x2");
            context.SetSummaryValue("firstZoneRect", $"{firstZoneRect.X},{firstZoneRect.Z} 3x2");
            context.SetSummaryValue("secondZoneRect", $"{secondZoneRect.X},{secondZoneRect.Z} 2x2");
            context.SetScenarioData("architectCategories", new JsonArray(categoryArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("zoneDesignators", new JsonArray(designatorArray.Select(JsonNodeHelpers.CloneNode).ToArray()));
            context.SetScenarioData("areasBefore", areasBefore.StructuredContent);
            context.SetScenarioData("createAllowedArea", createAllowedArea.StructuredContent);
            context.SetScenarioData("selectAllowedArea", selectAllowedArea.StructuredContent);
            context.SetScenarioData("allowedAreaPlacement", allowedAreaPlacement.StructuredContent);
            context.SetScenarioData("allowedAreaCellInfo", allowedAreaCellInfo.StructuredContent);
            context.SetScenarioData("areasAfterPlacement", areasAfterPlacement.StructuredContent);
            context.SetScenarioData("zonesBefore", zonesBefore.StructuredContent);
            context.SetScenarioData("firstZonePlacement", firstZonePlacement.StructuredContent);
            context.SetScenarioData("setZoneTarget", setZoneTarget.StructuredContent);
            context.SetScenarioData("expandZonePlacement", expandZonePlacement.StructuredContent);
            context.SetScenarioData("zonesAfterExpand", zonesAfterExpand.StructuredContent);
            context.SetScenarioData("secondZoneCellInfo", secondZoneCellInfo.StructuredContent);
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(createdZoneId) && !string.IsNullOrWhiteSpace(stockpileDesignatorId))
            {
                try
                {
                    var clearZoneTarget = await context.CallGameToolAsync("architect_state.clear_zone_target", "rimworld/set_zone_target", new
                    {
                        designatorId = stockpileDesignatorId
                    }, cancellationToken);
                    context.EnsureSucceeded(clearZoneTarget, "Clearing the explicit stockpile zone target during cleanup");
                }
                catch (Exception cleanupError)
                {
                    if (scenarioError is null)
                        throw;

                    context.Note($"Failed to clear the explicit zone target during cleanup: {cleanupError.Message}");
                }

                try
                {
                    var deleteZone = await context.CallGameToolAsync("architect_state.delete_zone", "rimworld/delete_zone", new
                    {
                        zoneId = createdZoneId
                    }, cancellationToken);
                    context.EnsureSucceeded(deleteZone, $"Deleting stockpile zone '{createdZoneId}' during cleanup");
                    context.SetScenarioData("deleteZone", deleteZone.StructuredContent);
                }
                catch (Exception cleanupError)
                {
                    if (scenarioError is null)
                        throw;

                    context.Note($"Failed to delete stockpile zone '{createdZoneId}' during cleanup: {cleanupError.Message}");
                }
            }

            if (!string.IsNullOrWhiteSpace(createdAllowedAreaId))
            {
                try
                {
                    var clearArea = await context.CallGameToolAsync("architect_state.clear_area", "rimworld/clear_area", new
                    {
                        areaId = createdAllowedAreaId
                    }, cancellationToken);
                    context.EnsureSucceeded(clearArea, $"Clearing allowed area '{createdAllowedAreaId}' during cleanup");
                    context.SetScenarioData("clearArea", clearArea.StructuredContent);
                }
                catch (Exception cleanupError)
                {
                    if (scenarioError is null)
                        throw;

                    context.Note($"Failed to clear allowed area '{createdAllowedAreaId}' during cleanup: {cleanupError.Message}");
                }

                try
                {
                    var deleteArea = await context.CallGameToolAsync("architect_state.delete_area", "rimworld/delete_area", new
                    {
                        areaId = createdAllowedAreaId
                    }, cancellationToken);
                    context.EnsureSucceeded(deleteArea, $"Deleting allowed area '{createdAllowedAreaId}' during cleanup");
                    context.SetScenarioData("deleteArea", deleteArea.StructuredContent);
                }
                catch (Exception cleanupError)
                {
                    if (scenarioError is null)
                        throw;

                    context.Note($"Failed to delete allowed area '{createdAllowedAreaId}' during cleanup: {cleanupError.Message}");
                }
            }
        }

        var areasAfterCleanup = await context.CallGameToolAsync("architect_state.list_areas_after_cleanup", "rimworld/list_areas", new
        {
            includeEmpty = true,
            includeAssignableOnly = false
        }, cancellationToken);
        context.EnsureSucceeded(areasAfterCleanup, "Listing areas after cleanup");
        if (!string.IsNullOrWhiteSpace(createdAllowedAreaId))
        {
            var cleanedAreaArray = JsonNodeHelpers.ReadArray(areasAfterCleanup.StructuredContent, "areas");
            if (cleanedAreaArray.Any(area => string.Equals(JsonNodeHelpers.ReadString(area, "id"), createdAllowedAreaId, StringComparison.Ordinal)))
                throw new InvalidOperationException("Expected the created allowed area to be deleted during cleanup.");
        }

        var zonesAfterCleanup = await context.CallGameToolAsync("architect_state.list_zones_after_cleanup", "rimworld/list_zones", new
        {
            includeHidden = false,
            includeEmpty = false
        }, cancellationToken);
        context.EnsureSucceeded(zonesAfterCleanup, "Listing zones after cleanup");
        if (!string.IsNullOrWhiteSpace(createdZoneId))
        {
            var cleanedZoneArray = JsonNodeHelpers.ReadArray(zonesAfterCleanup.StructuredContent, "zones");
            if (cleanedZoneArray.Any(zone => string.Equals(JsonNodeHelpers.ReadString(zone, "id"), createdZoneId, StringComparison.Ordinal)))
                throw new InvalidOperationException("Expected the targeted stockpile zone to be deleted during cleanup.");
        }

        if (zoneRects.HasValue)
        {
            var postCleanupCellInfo = await context.CallGameToolAsync("architect_state.get_cleanup_zone_cell_info", "rimworld/get_cell_info", new
            {
                x = zoneRects.Value.Second.X,
                z = zoneRects.Value.Second.Z
            }, cancellationToken);
            context.EnsureSucceeded(postCleanupCellInfo, $"Reading post-cleanup zone cell info for ({zoneRects.Value.Second.X}, {zoneRects.Value.Second.Z})");
            if (JsonNodeHelpers.ReadObject(postCleanupCellInfo.StructuredContent, "cell", "zone") != null)
                throw new InvalidOperationException("Expected the expanded zone cell to report no zone after cleanup.");
            context.SetScenarioData("postCleanupZoneCellInfo", postCleanupCellInfo.StructuredContent);
        }

        if (allowedAreaRect.HasValue)
        {
            var postCleanupAllowedAreaCellInfo = await context.CallGameToolAsync("architect_state.get_cleanup_area_cell_info", "rimworld/get_cell_info", new
            {
                x = allowedAreaRect.Value.X,
                z = allowedAreaRect.Value.Z
            }, cancellationToken);
            context.EnsureSucceeded(postCleanupAllowedAreaCellInfo, $"Reading post-cleanup allowed-area cell info for ({allowedAreaRect.Value.X}, {allowedAreaRect.Value.Z})");
            if (!string.IsNullOrWhiteSpace(createdAllowedAreaId) && CellContainsAreaId(postCleanupAllowedAreaCellInfo.StructuredContent, createdAllowedAreaId))
                throw new InvalidOperationException("Expected the created allowed area to no longer cover the cleanup cell.");
            context.SetScenarioData("postCleanupAllowedAreaCellInfo", postCleanupAllowedAreaCellInfo.StructuredContent);
        }

        context.SetScenarioData("areasAfterCleanup", areasAfterCleanup.StructuredContent);
        context.SetScenarioData("zonesAfterCleanup", zonesAfterCleanup.StructuredContent);

        var observation = await observationWindow.CaptureAsync(
            "architect_state.final_bridge_status",
            "architect_state.collect_operation_events",
            "architect_state.collect_logs",
            cancellationToken);
        context.ApplyObservationWindow(observation);
    }

    private static string ResolveFirstColonistName(JsonNode? structuredContent)
    {
        return ReadRequiredString(ResolveFirstColonist(structuredContent), "name");
    }

    private static (int X, int Z) ResolvePawnPosition(JsonNode? structuredContent, string pawnName)
    {
        var colonists = JsonNodeHelpers.ReadArray(structuredContent, "colonists");
        foreach (var colonist in colonists)
        {
            if (!string.Equals(JsonNodeHelpers.ReadString(colonist, "name"), pawnName, StringComparison.OrdinalIgnoreCase))
                continue;

            var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x");
            var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z");
            if (x.HasValue && z.HasValue)
                return (x.Value, z.Value);
        }

        throw new InvalidOperationException($"Could not resolve a current-map position for colonist '{pawnName}'.");
    }

    private static JsonNode? ResolveFirstColonist(JsonNode? structuredContent)
    {
        var colonists = JsonNodeHelpers.ReadArray(structuredContent, "colonists");
        foreach (var colonist in colonists)
        {
            if (!string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(colonist, "pawnId")))
                return colonist;
        }

        throw new InvalidOperationException("The current map did not expose any colonists that could be used for the smoke scenario.");
    }

    private static bool ResolveColonistDrafted(JsonNode? structuredContent, string pawnId)
    {
        var colonists = JsonNodeHelpers.ReadArray(structuredContent, "colonists");
        foreach (var colonist in colonists)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(colonist, "pawnId"), pawnId, StringComparison.Ordinal))
                return JsonNodeHelpers.ReadBoolean(colonist, "drafted") == true;
        }

        throw new InvalidOperationException($"Could not find colonist '{pawnId}' in the colonist list response.");
    }

    private static JsonNode? ResolveDraftGizmo(IReadOnlyList<JsonNode?> gizmos)
    {
        foreach (var gizmo in gizmos)
        {
            if (JsonNodeHelpers.ReadBoolean(gizmo, "disabled") == true)
                continue;

            var label = JsonNodeHelpers.ReadString(gizmo, "label");
            var description = JsonNodeHelpers.ReadString(gizmo, "description");
            if (label.IndexOf("draft", StringComparison.OrdinalIgnoreCase) >= 0
                || description.IndexOf("draft", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gizmo;
            }
        }

        throw new InvalidOperationException("Could not find an enabled draft gizmo for the selected colonist.");
    }

    private static JsonNode? ResolvePreferredActiveNonCoreMod(IReadOnlyList<JsonNode?> mods, string preferredPackageId)
    {
        foreach (var mod in mods)
        {
            if (JsonNodeHelpers.ReadBoolean(mod, "enabled") != true)
                continue;
            if (JsonNodeHelpers.ReadBoolean(mod, "isCoreMod") == true)
                continue;
            if (string.Equals(JsonNodeHelpers.ReadString(mod, "packageId"), preferredPackageId, StringComparison.OrdinalIgnoreCase))
                return mod;
        }

        foreach (var mod in mods)
        {
            if (JsonNodeHelpers.ReadBoolean(mod, "enabled") != true)
                continue;
            if (JsonNodeHelpers.ReadBoolean(mod, "isCoreMod") == true)
                continue;

            return mod;
        }

        throw new InvalidOperationException("Could not find an active non-core mod to use for the mod-configuration roundtrip.");
    }

    private static JsonNode? ResolveModById(IReadOnlyList<JsonNode?> mods, string modId)
    {
        foreach (var mod in mods)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(mod, "modId"), modId, StringComparison.Ordinal))
                return mod;
        }

        throw new InvalidOperationException($"Could not find mod '{modId}' in the returned mod list response.");
    }

    private static HashSet<string> ReadIdSet(ToolInvocationResult result, string arrayPropertyName)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in JsonNodeHelpers.ReadArray(result.StructuredContent, arrayPropertyName))
        {
            var id = JsonNodeHelpers.ReadString(node, "id");
            if (!string.IsNullOrWhiteSpace(id))
                set.Add(id);
        }

        return set;
    }

    private static JsonNode? ResolveNewNodeById(
        JsonNode? structuredContent,
        string arrayPropertyName,
        ISet<string> baselineIds,
        Func<JsonNode?, bool> predicate)
    {
        foreach (var node in JsonNodeHelpers.ReadArray(structuredContent, arrayPropertyName))
        {
            var id = JsonNodeHelpers.ReadString(node, "id");
            if (string.IsNullOrWhiteSpace(id) || baselineIds.Contains(id))
                continue;
            if (predicate(node))
                return node;
        }

        throw new InvalidOperationException($"Could not find a new '{arrayPropertyName}' entry that matched the smoke-test predicate.");
    }

    private static string ReadRequiredString(JsonNode? node, params string[] path)
    {
        var value = JsonNodeHelpers.ReadString(node, path);
        if (string.IsNullOrWhiteSpace(value))
        {
            var location = path.Length == 0 ? "<root>" : string.Join(".", path);
            throw new InvalidOperationException($"Expected a non-empty string at '{location}' in the smoke scenario response payload.");
        }

        return value;
    }

    // RimWorld 1.6 opens map context menus as Verse.FloatMenuMap, a FloatMenu subclass.
    private static bool IsFloatMenuWindowType(string? typeName)
    {
        return typeName is not null && typeName.StartsWith("Verse.FloatMenu", StringComparison.Ordinal);
    }

    private static bool HasCompletedOperationStatus(JsonNode? node, params string[] path)
    {
        return JsonNodeHelpers.ReadInt32(node, path) == 2
            || string.Equals(JsonNodeHelpers.ReadString(node, path), "Completed", StringComparison.Ordinal);
    }

    private static (int X, int Z) ResolveColonistSearchOrigin(JsonNode? structuredContent)
    {
        var colonists = JsonNodeHelpers.ReadArray(structuredContent, "colonists");
        var positions = colonists
            .Select(colonist =>
            {
                var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x");
                var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z");
                return x.HasValue && z.HasValue ? (x.Value, z.Value) : ((int X, int Z)?)null;
            })
            .Where(position => position.HasValue)
            .Select(position => position!.Value)
            .ToList();

        if (positions.Count == 0)
            throw new InvalidOperationException("Could not resolve any colonist positions for architect placement probing.");

        return (
            (int)Math.Round(positions.Average(position => position.X)),
            (int)Math.Round(positions.Average(position => position.Z)));
    }

    private static IEnumerable<(int X, int Z)> BuildNearbyCells(int x, int z)
    {
        yield return (x + 1, z);
        yield return (x - 1, z);
        yield return (x, z + 1);
        yield return (x, z - 1);
        yield return (x + 2, z);
        yield return (x, z + 2);
    }

    private static IEnumerable<(int X, int Z)> BuildArchitectProbeCells((int X, int Z) origin, int minRadius = 6, int maxRadius = 18)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var radius = minRadius; radius <= maxRadius; radius += 2)
        {
            for (var x = origin.X - radius; x <= origin.X + radius; x++)
            {
                if (seen.Add(CellKey(x, origin.Z - radius)))
                    yield return (x, origin.Z - radius);
                if (seen.Add(CellKey(x, origin.Z + radius)))
                    yield return (x, origin.Z + radius);
            }

            for (var z = origin.Z - radius + 1; z <= origin.Z + radius - 1; z++)
            {
                if (seen.Add(CellKey(origin.X - radius, z)))
                    yield return (origin.X - radius, z);
                if (seen.Add(CellKey(origin.X + radius, z)))
                    yield return (origin.X + radius, z);
            }
        }
    }

    private static bool SaveListContains(JsonNode? structuredContent, string saveName)
    {
        var saves = JsonNodeHelpers.ReadArray(structuredContent, "saves");
        return saves.Any(save => string.Equals(JsonNodeHelpers.ReadString(save, "name"), saveName, StringComparison.OrdinalIgnoreCase));
    }

    private static JsonNode? FindSaveEntry(JsonNode? structuredContent, string saveName)
    {
        var saves = JsonNodeHelpers.ReadArray(structuredContent, "saves");
        return saves.FirstOrDefault(save =>
            string.Equals(JsonNodeHelpers.ReadString(save, "name"), saveName, StringComparison.OrdinalIgnoreCase));
    }

    private static void CreateSaveWithInjectedMetadataMod(
        string sourcePath,
        string fixturePath,
        string packageId,
        string modName)
    {
        CreateSaveWithRewrittenMetadataHeader(sourcePath, fixturePath, (headerBuffer, headerLength, metaStartIndex, metaCloseIndex) =>
        {
            var bufferedHeader = headerBuffer.AsSpan(0, headerLength);
            var modIdsOpen = "<modIds>"u8;
            var modIdsClose = "</modIds>"u8;
            var modNamesOpen = "<modNames>"u8;
            var modNamesClose = "</modNames>"u8;

            var modIdsOpenIndex = bufferedHeader[metaStartIndex..metaCloseIndex].IndexOf(modIdsOpen);
            var modIdsCloseIndex = bufferedHeader[metaStartIndex..metaCloseIndex].IndexOf(modIdsClose);
            var modNamesOpenIndex = bufferedHeader[metaStartIndex..metaCloseIndex].IndexOf(modNamesOpen);
            var modNamesCloseIndex = bufferedHeader[metaStartIndex..metaCloseIndex].IndexOf(modNamesClose);
            if (modIdsOpenIndex < 0 || modIdsCloseIndex <= modIdsOpenIndex
                || modNamesOpenIndex < 0 || modNamesCloseIndex <= modNamesOpenIndex)
            {
                throw new InvalidOperationException($"Save '{sourcePath}' did not contain both <meta>/<modIds> and <meta>/<modNames>.");
            }

            modIdsCloseIndex += metaStartIndex;
            modNamesCloseIndex += metaStartIndex;

            // XElement escapes element content without parsing any save-file XML, so DTDs and
            // external entities in an untrusted fixture cannot be expanded by this rewrite.
            var packageIdElement = Encoding.UTF8.GetBytes(new XElement("li", packageId).ToString(SaveOptions.DisableFormatting));
            var modNameElement = Encoding.UTF8.GetBytes(new XElement("li", modName).ToString(SaveOptions.DisableFormatting));
            return RewriteBufferedHeader(
                headerBuffer,
                headerLength,
                (modIdsCloseIndex, 0, packageIdElement),
                (modNamesCloseIndex, 0, modNameElement));
        });
    }

    private static void CreateSaveWithReplacedMetadataPackageId(
        string sourcePath,
        string fixturePath,
        string recordedPackageId,
        string replacementPackageId)
    {
        CreateSaveWithRewrittenMetadataHeader(sourcePath, fixturePath, (headerBuffer, headerLength, metaStartIndex, metaCloseIndex) =>
        {
            var recordedElement = Encoding.UTF8.GetBytes(new XElement("li", recordedPackageId).ToString(SaveOptions.DisableFormatting));
            var replacementElement = Encoding.UTF8.GetBytes(new XElement("li", replacementPackageId).ToString(SaveOptions.DisableFormatting));
            var metadataHeader = headerBuffer.AsSpan(metaStartIndex, metaCloseIndex - metaStartIndex);
            var relativeIndex = metadataHeader.IndexOf(recordedElement);
            if (relativeIndex < 0)
            {
                throw new InvalidOperationException(
                    $"Save '{sourcePath}' did not record expected package id '{recordedPackageId}' inside <meta>.");
            }

            var nextSearchIndex = relativeIndex + recordedElement.Length;
            if (metadataHeader[nextSearchIndex..].IndexOf(recordedElement) >= 0)
            {
                throw new InvalidOperationException(
                    $"Save '{sourcePath}' recorded package id '{recordedPackageId}' more than once inside <meta>; refusing an ambiguous fixture rewrite.");
            }

            return RewriteBufferedHeader(
                headerBuffer,
                headerLength,
                (metaStartIndex + relativeIndex, recordedElement.Length, replacementElement));
        });
    }

    private static void CreateSaveWithRewrittenMetadataHeader(
        string sourcePath,
        string fixturePath,
        Func<byte[], int, int, int, byte[]> rewriteHeader)
    {
        const int maximumMetadataHeaderBytes = 4 * 1024 * 1024;
        const int copyBufferBytes = 1024 * 1024;

        var metaOpen = "<meta>"u8;
        var metaClose = "</meta>"u8;

        using var source = new FileStream(
            sourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            copyBufferBytes,
            FileOptions.SequentialScan);
        using var header = new MemoryStream(capacity: Math.Min(maximumMetadataHeaderBytes, checked((int)Math.Min(source.Length, maximumMetadataHeaderBytes))));

        var readBuffer = new byte[64 * 1024];
        var metaCloseIndex = -1;
        while (header.Length < maximumMetadataHeaderBytes && metaCloseIndex < 0)
        {
            var bytesRemaining = maximumMetadataHeaderBytes - checked((int)header.Length);
            var bytesRead = source.Read(readBuffer, 0, Math.Min(readBuffer.Length, bytesRemaining));
            if (bytesRead == 0)
                break;

            var previousLength = checked((int)header.Length);
            header.Write(readBuffer, 0, bytesRead);
            var headerBytes = header.GetBuffer().AsSpan(0, checked((int)header.Length));
            var searchStart = Math.Max(0, previousLength - metaClose.Length + 1);
            var relativeIndex = headerBytes[searchStart..].IndexOf(metaClose);
            if (relativeIndex >= 0)
                metaCloseIndex = searchStart + relativeIndex;
        }

        if (metaCloseIndex < 0)
        {
            throw new InvalidOperationException(
                $"Save '{sourcePath}' did not contain a UTF-8 <meta> header within the first {maximumMetadataHeaderBytes} bytes.");
        }

        var bufferedHeaderLength = checked((int)header.Length);
        var bufferedHeader = header.GetBuffer().AsSpan(0, bufferedHeaderLength);
        if (bufferedHeader.Length >= 2
            && ((bufferedHeader[0] == 0xff && bufferedHeader[1] == 0xfe)
                || (bufferedHeader[0] == 0xfe && bufferedHeader[1] == 0xff)))
        {
            throw new InvalidOperationException($"Save '{sourcePath}' uses an unsupported UTF-16 encoding; the compatibility fixture requires RimWorld's UTF-8 save format.");
        }

        var metaStartIndex = bufferedHeader.IndexOf(metaOpen);
        if (metaStartIndex < 0 || metaStartIndex >= metaCloseIndex)
            throw new InvalidOperationException($"Save '{sourcePath}' did not contain a valid top-level <meta> header.");

        var rewrittenHeader = rewriteHeader(header.GetBuffer(), bufferedHeaderLength, metaStartIndex, metaCloseIndex);

        using var fixture = new FileStream(
            fixturePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            copyBufferBytes,
            FileOptions.SequentialScan);

        fixture.Write(rewrittenHeader, 0, rewrittenHeader.Length);
        source.CopyTo(fixture, copyBufferBytes);
    }

    private static byte[] RewriteBufferedHeader(
        byte[] headerBuffer,
        int headerLength,
        params (int Index, int Length, byte[] Bytes)[] replacements)
    {
        var orderedReplacements = replacements.OrderBy(replacement => replacement.Index).ToList();
        var rewrittenLength = headerLength + orderedReplacements.Sum(replacement => replacement.Bytes.Length - replacement.Length);
        using var rewritten = new MemoryStream(capacity: rewrittenLength);

        var copyStart = 0;
        foreach (var replacement in orderedReplacements)
        {
            if (replacement.Index < copyStart
                || replacement.Length < 0
                || replacement.Index + replacement.Length > headerLength)
            {
                throw new InvalidOperationException("The requested save metadata header rewrites overlap or exceed the buffered header.");
            }

            rewritten.Write(headerBuffer, copyStart, replacement.Index - copyStart);
            rewritten.Write(replacement.Bytes, 0, replacement.Bytes.Length);
            copyStart = replacement.Index + replacement.Length;
        }

        rewritten.Write(headerBuffer, copyStart, headerLength - copyStart);
        return rewritten.ToArray();
    }

    private static void AssertMissingModCompatibilityFailure(ToolInvocationResult result, string toolName)
    {
        if (result.Success)
            throw new InvalidOperationException($"{toolName} unexpectedly accepted a save whose metadata requires '{SaveModCompatibilityMissingPackageId}'.");

        if (JsonNodeHelpers.ReadBoolean(result.StructuredContent, "success") != false)
            throw new InvalidOperationException($"{toolName} did not return structured success:false for an incompatible save.");

        var code = JsonNodeHelpers.ReadString(result.StructuredContent, "code");
        if (!string.Equals(code, "save.missing_mods", StringComparison.Ordinal))
            throw new InvalidOperationException($"{toolName} returned error code '{code}' instead of 'save.missing_mods'.");

        if (!result.Message.Contains("cannot be loaded", StringComparison.Ordinal))
            throw new InvalidOperationException($"{toolName} did not explain that the incompatible save 'cannot be loaded'. Message: {result.Message}");

        var compatibility = JsonNodeHelpers.GetPath(result.StructuredContent, "compatibility");
        if (!string.Equals(JsonNodeHelpers.ReadString(compatibility, "status"), "missing_mods", StringComparison.Ordinal)
            || JsonNodeHelpers.ReadBoolean(compatibility, "compatible") != false)
        {
            throw new InvalidOperationException($"{toolName} did not return the expected incompatible missing-mod status.");
        }

        var recordedModCount = JsonNodeHelpers.ReadInt32(compatibility, "recordedModCount");
        var missingModCount = JsonNodeHelpers.ReadInt32(compatibility, "missingModCount");
        if (recordedModCount.GetValueOrDefault() <= 0 || missingModCount != 1)
            throw new InvalidOperationException($"{toolName} reported recordedModCount={recordedModCount} and missingModCount={missingModCount}; expected a recorded mod list with exactly one injected missing mod.");

        var missingMods = JsonNodeHelpers.ReadArray(compatibility, "missingMods");
        var injectedMod = missingMods.SingleOrDefault(mod =>
            string.Equals(JsonNodeHelpers.ReadString(mod, "packageId"), SaveModCompatibilityMissingPackageId, StringComparison.Ordinal)
            && string.Equals(JsonNodeHelpers.ReadString(mod, "name"), SaveModCompatibilityMissingModName, StringComparison.Ordinal));
        if (injectedMod is null)
            throw new InvalidOperationException($"{toolName} did not include the injected package id and name in compatibility.missingMods.");

        var canonicalPackageId = JsonNodeHelpers.ReadString(injectedMod, "canonicalPackageId");
        if (!string.Equals(canonicalPackageId, SaveModCompatibilityMissingPackageId, StringComparison.Ordinal))
            throw new InvalidOperationException($"{toolName} returned canonical package id '{canonicalPackageId}' for '{SaveModCompatibilityMissingPackageId}'.");
    }

    private static void AssertInjectedMissingModCompatibility(JsonNode? compatibility, string actionDescription)
    {
        var status = JsonNodeHelpers.ReadString(compatibility, "status");
        var compatible = JsonNodeHelpers.ReadBoolean(compatibility, "compatible");
        var missingModCount = JsonNodeHelpers.ReadInt32(compatibility, "missingModCount");
        if (!string.Equals(status, "missing_mods", StringComparison.Ordinal)
            || compatible != false
            || missingModCount.GetValueOrDefault() <= 0)
        {
            throw new InvalidOperationException(
                $"{actionDescription} returned compatibility status '{status}', compatible={compatible}, and missingModCount={missingModCount}; expected missing_mods with at least one missing mod.");
        }

        var missingMods = JsonNodeHelpers.ReadArray(compatibility, "missingMods");
        var injectedMod = missingMods.SingleOrDefault(mod =>
            string.Equals(JsonNodeHelpers.ReadString(mod, "packageId"), SaveModCompatibilityMissingPackageId, StringComparison.Ordinal)
            && string.Equals(JsonNodeHelpers.ReadString(mod, "name"), SaveModCompatibilityMissingModName, StringComparison.Ordinal));
        if (injectedMod is null)
            throw new InvalidOperationException($"{actionDescription} did not include the injected package id and name in compatibility.missingMods.");

        var canonicalPackageId = JsonNodeHelpers.ReadString(injectedMod, "canonicalPackageId");
        if (!string.Equals(canonicalPackageId, SaveModCompatibilityMissingPackageId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{actionDescription} returned canonical package id '{canonicalPackageId}' for '{SaveModCompatibilityMissingPackageId}'.");
        }
    }

    private static void AssertCompatibleSaveEntry(JsonNode? saveEntry, string actionDescription)
    {
        var compatibility = JsonNodeHelpers.GetPath(saveEntry, "compatibility");
        var status = JsonNodeHelpers.ReadString(compatibility, "status");
        var compatible = JsonNodeHelpers.ReadBoolean(compatibility, "compatible");
        var missingModCount = JsonNodeHelpers.ReadInt32(compatibility, "missingModCount");
        if (!string.Equals(status, "compatible", StringComparison.Ordinal)
            || compatible != true
            || missingModCount != 0)
        {
            throw new InvalidOperationException(
                $"{actionDescription} returned compatibility status '{status}', compatible={compatible}, and missingModCount={missingModCount}; expected an explicitly compatible save.");
        }
    }

    private static void AssertCompatibleSaveLoad(ToolInvocationResult result, string actionDescription)
    {
        if (!result.Success || JsonNodeHelpers.ReadBoolean(result.StructuredContent, "success") != true)
            throw new InvalidOperationException($"{actionDescription} did not load the save successfully. {result.Message}".Trim());

        var compatibility = JsonNodeHelpers.GetPath(result.StructuredContent, "compatibility");
        var compatibilityStatus = JsonNodeHelpers.ReadString(compatibility, "status");
        var compatible = JsonNodeHelpers.ReadBoolean(compatibility, "compatible");
        var missingModCount = JsonNodeHelpers.ReadInt32(compatibility, "missingModCount");
        if (!string.Equals(compatibilityStatus, "compatible", StringComparison.Ordinal)
            || compatible != true
            || missingModCount != 0)
        {
            throw new InvalidOperationException(
                $"{actionDescription} returned compatibility status '{compatibilityStatus}', compatible={compatible}, and missingModCount={missingModCount}; expected an explicitly compatible save with no missing mods.");
        }
    }

    private static string ResolveArchitectCategoryId(IReadOnlyList<JsonNode?> categories, string preferredDefName)
    {
        foreach (var category in categories)
        {
            var defName = JsonNodeHelpers.ReadString(category, "categoryDefName");
            if (string.Equals(defName, preferredDefName, StringComparison.Ordinal))
                return JsonNodeHelpers.ReadString(category, "id");
        }

        throw new InvalidOperationException($"Could not find Architect category '{preferredDefName}'.");
    }

    private static JsonNode? ResolveMainTabNode(IReadOnlyList<JsonNode?> tabs, string preferredDefName, string preferredWindowType)
    {
        foreach (var tab in tabs)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(tab, "defName"), preferredDefName, StringComparison.Ordinal)
                && string.Equals(JsonNodeHelpers.ReadString(tab, "type"), preferredWindowType, StringComparison.Ordinal))
            {
                return tab;
            }
        }

        foreach (var tab in tabs)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(tab, "defName"), preferredDefName, StringComparison.Ordinal))
                return tab;
        }

        foreach (var tab in tabs)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(tab, "type"), preferredWindowType, StringComparison.Ordinal))
                return tab;
        }

        throw new InvalidOperationException($"Could not find the expected main tab '{preferredDefName}' / '{preferredWindowType}'.");
    }

    private static JsonNode? ResolveUiLayoutSurface(JsonNode? structuredContent, string surfaceTargetId)
    {
        var surfaces = JsonNodeHelpers.ReadArray(structuredContent, "surfaces");
        foreach (var surface in surfaces)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(surface, "surfaceTargetId"), surfaceTargetId, StringComparison.Ordinal))
                return surface;
        }

        throw new InvalidOperationException($"Could not find UI layout surface '{surfaceTargetId}'.");
    }

    // The Work tab draws its checkbox last. With the row and column labels of its cells, the layout can need two pages.
    private static async Task<(JsonNode? Surface, JsonNode Checkbox)> CaptureWorkTabCheckboxAsync(SmokeScenarioContext context, string step, string action, CancellationToken cancellationToken)
    {
        JsonNode? firstSurface = null;
        var offset = 0;
        for (var page = 0; page < 10; page++)
        {
            var layout = await context.CallGameToolAsync(page == 0 ? step : $"{step}_page{page}", "rimworld/get_ui_layout", new
            {
                surfaceId = "main-tab:Work",
                timeoutMs = 3000,
                offset
            }, cancellationToken);
            context.EnsureSucceeded(layout, action);

            var surface = ResolveUiLayoutSurface(layout.StructuredContent, "main-tab:Work");
            firstSurface ??= surface;
            var checkbox = JsonNodeHelpers.ReadArray(surface, "elements")
                .FirstOrDefault(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "checkbox", StringComparison.Ordinal));
            if (checkbox != null)
                return (firstSurface, checkbox);

            var next = JsonNodeHelpers.ReadDouble(layout.StructuredContent, "page", "nextOffset");
            if (!next.HasValue)
                break;
            offset = (int)next.Value;
        }

        throw new InvalidOperationException("Could not find a UI layout element of kind 'checkbox' in the Work tab.");
    }

    private static string ResolveArchitectBuildDesignatorId(IReadOnlyList<JsonNode?> designators, string buildableDefName, bool requireDropdownChild = false)
    {
        foreach (var designator in designators)
        {
            var defName = JsonNodeHelpers.ReadString(designator, "buildableDefName");
            var parentId = JsonNodeHelpers.ReadString(designator, "parentId");
            if (string.Equals(defName, buildableDefName, StringComparison.Ordinal))
            {
                if (requireDropdownChild && string.IsNullOrWhiteSpace(parentId))
                    continue;

                return JsonNodeHelpers.ReadString(designator, "id");
            }
        }

        throw new InvalidOperationException($"Could not find Architect build designator '{buildableDefName}'.");
    }

    private static string ResolveArchitectParentId(IReadOnlyList<JsonNode?> designators, string designatorId)
    {
        foreach (var designator in designators)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(designator, "id"), designatorId, StringComparison.Ordinal))
                return JsonNodeHelpers.ReadString(designator, "parentId");
        }

        throw new InvalidOperationException($"Could not find Architect parent id for designator '{designatorId}'.");
    }

    private static string ResolveArchitectDesignatorIdByClassName(IReadOnlyList<JsonNode?> designators, string className)
    {
        foreach (var designator in designators)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(designator, "className"), className, StringComparison.Ordinal))
                return JsonNodeHelpers.ReadString(designator, "id");
        }

        throw new InvalidOperationException($"Could not find Architect designator with class name '{className}'.");
    }

    private static async Task EnsureGodModeAsync(SmokeScenarioContext context, string stepName, bool enabled, CancellationToken cancellationToken)
    {
        var setGodMode = await context.CallGameToolAsync(stepName, "rimworld/set_god_mode", new
        {
            enabled
        }, cancellationToken);
        context.EnsureSucceeded(setGodMode, $"Setting god mode to '{enabled}'");

        if (JsonNodeHelpers.ReadBoolean(setGodMode.StructuredContent, "godMode") != enabled)
            throw new InvalidOperationException($"God mode did not reach the requested value '{enabled}'.");
    }

    private static JsonObject BuildArchitectApplyArguments(string designatorId, int x, int z, int width, int height)
    {
        return new JsonObject
        {
            ["designatorId"] = designatorId,
            ["x"] = x,
            ["z"] = z,
            ["width"] = width,
            ["height"] = height,
            ["dryRun"] = false,
            ["keepSelected"] = true
        };
    }

    private static string GetLuaFixturePath(string fileName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Lua", fileName));
        if (!File.Exists(fullPath))
            throw new InvalidOperationException($"Lua fixture '{fullPath}' could not be found.");

        return fullPath;
    }

    private static async Task<(int X, int Z)> FindAcceptedArchitectPlacementCellAsync(
        SmokeScenarioContext context,
        string stepPrefix,
        string designatorId,
        JsonNode? colonistsStructuredContent,
        HashSet<string> blockedCells,
        CancellationToken cancellationToken,
        int width = 1,
        int height = 1,
        int minRadius = 6,
        int maxRadius = 18,
        Func<SmokeScenarioContext, int, int, int, int, CancellationToken, Task<bool>>? preflightAsync = null)
    {
        var origin = ResolveColonistSearchOrigin(colonistsStructuredContent);
        var attempt = 0;
        var fastCandidate = await context.CallGameToolAsync($"{stepPrefix}.fast_candidate", "rimworld/find_random_cell_near", new
        {
            x = origin.X,
            z = origin.Z,
            startingSearchRadius = minRadius,
            maxSearchRadius = maxRadius,
            width,
            height,
            footprintAnchor = "top_left",
            designatorId
        }, cancellationToken);
        if (fastCandidate.Success)
        {
            var candidateX = JsonNodeHelpers.ReadInt32(fastCandidate.StructuredContent, "cell", "x");
            var candidateZ = JsonNodeHelpers.ReadInt32(fastCandidate.StructuredContent, "cell", "z");
            if (candidateX.HasValue && candidateZ.HasValue)
            {
                var fastCellKey = CellKey(candidateX.Value, candidateZ.Value);
                if (blockedCells.Add(fastCellKey)
                    && (preflightAsync == null || await preflightAsync(context, candidateX.Value, candidateZ.Value, width, height, cancellationToken)))
                {
                    return (candidateX.Value, candidateZ.Value);
                }
            }
        }

        foreach (var candidateCell in BuildArchitectProbeCells(origin, minRadius, maxRadius))
        {
            if (!blockedCells.Add(CellKey(candidateCell.X, candidateCell.Z)))
                continue;

            if (preflightAsync != null && !await preflightAsync(context, candidateCell.X, candidateCell.Z, width, height, cancellationToken))
                continue;

            attempt++;
            var dryRun = await context.CallGameToolAsync($"{stepPrefix}.dry_run_{attempt}", "rimworld/apply_architect_designator", new
            {
                designatorId,
                x = candidateCell.X,
                z = candidateCell.Z,
                width,
                height,
                dryRun = true,
                keepSelected = false
            }, cancellationToken);
            if (JsonNodeHelpers.ReadBoolean(dryRun.StructuredContent, "operation", "Success") != true)
                throw new InvalidOperationException($"Architect placement probe failed for cell ({candidateCell.X}, {candidateCell.Z}). {dryRun.Message}".Trim());

            if (JsonNodeHelpers.ReadInt32(dryRun.StructuredContent, "acceptedCellCount").GetValueOrDefault() < width * height)
                continue;

            return candidateCell;
        }

        throw new InvalidOperationException("Could not find an accepted architect placement cell for the wall designator.");
    }

    private static async Task<IReadOnlyList<ToolInvocationResult>> ReadRectangleCellInfosAsync(
        SmokeScenarioContext context,
        string stepPrefix,
        int x,
        int z,
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        var responses = new List<ToolInvocationResult>(width * height);
        foreach (var cell in EnumerateRectangleCells(x, z, width, height))
        {
            var response = await context.CallGameToolAsync($"{stepPrefix}_{cell.X}_{cell.Z}", "rimworld/get_cell_info", new
            {
                x = cell.X,
                z = cell.Z
            }, cancellationToken);
            context.EnsureSucceeded(response, $"Reading cell info for rectangle cell ({cell.X}, {cell.Z})");
            responses.Add(response);
        }

        return responses;
    }

    private static async Task<bool> RectangleHasNoZoneAsync(
        SmokeScenarioContext context,
        int x,
        int z,
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        foreach (var cell in EnumerateRectangleCells(x, z, width, height))
        {
            var response = await context.CallGameToolAsync($"architect_zone.preflight_zone_{cell.X}_{cell.Z}", "rimworld/get_cell_info", new
            {
                x = cell.X,
                z = cell.Z
            }, cancellationToken);
            context.EnsureSucceeded(response, $"Reading preflight zone info for cell ({cell.X}, {cell.Z})");

            if (JsonNodeHelpers.ReadObject(response.StructuredContent, "cell", "zone") != null)
                return false;
        }

        return true;
    }

    private static async Task<bool> RectangleHasNoHomeAreaAsync(
        SmokeScenarioContext context,
        int x,
        int z,
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        foreach (var cell in EnumerateRectangleCells(x, z, width, height))
        {
            var response = await context.CallGameToolAsync($"architect_zone.preflight_home_{cell.X}_{cell.Z}", "rimworld/get_cell_info", new
            {
                x = cell.X,
                z = cell.Z
            }, cancellationToken);
            context.EnsureSucceeded(response, $"Reading preflight home-area info for cell ({cell.X}, {cell.Z})");

            if (CellContainsArea(response.StructuredContent, "RimWorld.Area_Home"))
                return false;
        }

        return true;
    }

    private static async Task<bool> RectangleHasNoAreaAsync(
        SmokeScenarioContext context,
        int x,
        int z,
        int width,
        int height,
        string areaId,
        CancellationToken cancellationToken)
    {
        foreach (var cell in EnumerateRectangleCells(x, z, width, height))
        {
            var response = await context.CallGameToolAsync($"architect_state.preflight_area_{cell.X}_{cell.Z}", "rimworld/get_cell_info", new
            {
                x = cell.X,
                z = cell.Z
            }, cancellationToken);
            context.EnsureSucceeded(response, $"Reading preflight allowed-area info for cell ({cell.X}, {cell.Z})");

            if (CellContainsAreaId(response.StructuredContent, areaId))
                return false;
        }

        return true;
    }

    private static void AssertCellContainsBuildBlueprint(JsonNode? cellInfo, string buildDefName)
    {
        var blueprints = JsonNodeHelpers.ReadArray(cellInfo, "cell", "blueprintBuildDefs");
        if (!blueprints.Any(item => string.Equals(JsonNodeHelpers.ReadString(item), buildDefName, StringComparison.Ordinal)))
            throw new InvalidOperationException($"Expected blueprint build def '{buildDefName}' was not present in the cell info response.");
    }

    private static void AssertCellDoesNotContainBuildBlueprint(JsonNode? cellInfo, string buildDefName)
    {
        var blueprints = JsonNodeHelpers.ReadArray(cellInfo, "cell", "blueprintBuildDefs");
        if (blueprints.Any(item => string.Equals(JsonNodeHelpers.ReadString(item), buildDefName, StringComparison.Ordinal)))
            throw new InvalidOperationException($"Blueprint build def '{buildDefName}' was still present when the scenario expected a direct build.");
    }

    private static void AssertCellContainsSolidThing(JsonNode? cellInfo, string thingDefName)
    {
        var solidThings = JsonNodeHelpers.ReadArray(cellInfo, "cell", "solidThingDefs");
        if (!solidThings.Any(item => string.Equals(JsonNodeHelpers.ReadString(item), thingDefName, StringComparison.Ordinal)))
            throw new InvalidOperationException($"Expected solid thing def '{thingDefName}' was not present in the cell info response.");
    }

    private static void AssertCellDoesNotContainSolidThing(JsonNode? cellInfo, string thingDefName)
    {
        var solidThings = JsonNodeHelpers.ReadArray(cellInfo, "cell", "solidThingDefs");
        if (solidThings.Any(item => string.Equals(JsonNodeHelpers.ReadString(item), thingDefName, StringComparison.Ordinal)))
            throw new InvalidOperationException($"Solid thing def '{thingDefName}' was present when the scenario expected only a blueprint.");
    }

    private static void AssertCellContainsArea(JsonNode? cellInfo, string className)
    {
        if (!CellContainsArea(cellInfo, className))
            throw new InvalidOperationException($"Expected area '{className}' was not present in the cell info response.");
    }

    private static void AssertCellContainsAreaId(JsonNode? cellInfo, string areaId)
    {
        if (!CellContainsAreaId(cellInfo, areaId))
            throw new InvalidOperationException($"Expected area id '{areaId}' was not present in the cell info response.");
    }

    private static bool CellContainsArea(JsonNode? cellInfo, string className)
    {
        var areas = JsonNodeHelpers.ReadArray(cellInfo, "cell", "areas");
        return areas.Any(area => string.Equals(JsonNodeHelpers.ReadString(area, "className"), className, StringComparison.Ordinal));
    }

    private static bool CellContainsAreaId(JsonNode? cellInfo, string areaId)
    {
        var areas = JsonNodeHelpers.ReadArray(cellInfo, "cell", "areas");
        return areas.Any(area => string.Equals(JsonNodeHelpers.ReadString(area, "id"), areaId, StringComparison.Ordinal));
    }

    private static JsonNode? ResolveZoneById(IReadOnlyList<JsonNode?> zones, string zoneId)
    {
        foreach (var zone in zones)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(zone, "id"), zoneId, StringComparison.Ordinal))
                return zone;
        }

        throw new InvalidOperationException($"Could not find zone '{zoneId}' in the zone list response.");
    }

    private static JsonNode? ResolveAreaByClassName(IReadOnlyList<JsonNode?> areas, string className)
    {
        foreach (var area in areas)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(area, "className"), className, StringComparison.Ordinal))
                return area;
        }

        throw new InvalidOperationException($"Could not find area '{className}' in the area list response.");
    }

    private static JsonNode? ResolveAreaById(IReadOnlyList<JsonNode?> areas, string areaId)
    {
        foreach (var area in areas)
        {
            if (string.Equals(JsonNodeHelpers.ReadString(area, "id"), areaId, StringComparison.Ordinal))
                return area;
        }

        throw new InvalidOperationException($"Could not find area '{areaId}' in the area list response.");
    }

    private static string CellKey(int x, int z)
    {
        return x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + z.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static IEnumerable<(int X, int Z)> EnumerateRectangleCells(int x, int z, int width, int height)
    {
        for (var offsetZ = 0; offsetZ < height; offsetZ++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
                yield return (x + offsetX, z + offsetZ);
        }
    }

    private static string ResolveDebugActionRootPath(IReadOnlyList<JsonNode?> roots, string preferredPath)
    {
        foreach (var root in roots)
        {
            var path = JsonNodeHelpers.ReadString(root, "path");
            if (string.Equals(path, preferredPath, StringComparison.Ordinal))
                return path;
        }

        foreach (var root in roots)
        {
            var childCount = JsonNodeHelpers.ReadInt32(root, "visibleChildCount") ?? JsonNodeHelpers.ReadInt32(root, "childCount");
            var path = JsonNodeHelpers.ReadString(root, "path");
            if (!string.IsNullOrWhiteSpace(path) && childCount.GetValueOrDefault() > 0)
                return path;
        }

        throw new InvalidOperationException("No usable debug-action root path was returned by the bridge.");
    }

    private static string ResolveExecutableDebugActionPath(IReadOnlyList<JsonNode?> children)
    {
        foreach (var child in children)
        {
            var path = JsonNodeHelpers.ReadString(child, "path");
            if (string.Equals(path, @"Outputs\Tick Rates", StringComparison.Ordinal))
                return path;
        }

        foreach (var child in children)
        {
            if (JsonNodeHelpers.ReadBoolean(child, "execution", "supported") != true)
                continue;

            var path = JsonNodeHelpers.ReadString(child, "path");
            if (!string.IsNullOrWhiteSpace(path))
                return path;
        }

        throw new InvalidOperationException("The chosen debug-action root did not expose any directly executable child actions.");
    }

    private static string ResolveDebugActionPath(IReadOnlyList<JsonNode?> children, string preferredPath)
    {
        foreach (var child in children)
        {
            var path = JsonNodeHelpers.ReadString(child, "path");
            if (string.Equals(path, preferredPath, StringComparison.Ordinal))
                return path;
        }

        var preferredLabel = preferredPath[(preferredPath.LastIndexOf('\\') + 1)..];
        foreach (var child in children)
        {
            var label = JsonNodeHelpers.ReadString(child, "label");
            if (string.Equals(label, preferredLabel, StringComparison.Ordinal))
                return JsonNodeHelpers.ReadString(child, "path");
        }

        throw new InvalidOperationException($"Could not resolve debug action '{preferredPath}' from the returned child nodes.");
    }

    private static string ResolveDebugActionSearchPath(IReadOnlyList<JsonNode?> matches, string preferredPath)
    {
        foreach (var match in matches)
        {
            var path = JsonNodeHelpers.ReadString(match, "path");
            if (string.Equals(path, preferredPath, StringComparison.Ordinal))
                return path;
        }

        foreach (var match in matches)
        {
            var nodePath = JsonNodeHelpers.ReadString(match, "node", "path");
            if (string.Equals(nodePath, preferredPath, StringComparison.Ordinal))
                return nodePath;
        }

        foreach (var match in matches)
        {
            var path = JsonNodeHelpers.ReadString(match, "path");
            if (!string.IsNullOrWhiteSpace(path))
                return path;

            var nodePath = JsonNodeHelpers.ReadString(match, "node", "path");
            if (!string.IsNullOrWhiteSpace(nodePath))
                return nodePath;
        }

        throw new InvalidOperationException($"Could not resolve debug action '{preferredPath}' from the returned search matches.");
    }

    private static void AssertMapTargetDebugActionNode(JsonNode? node, string actionPath)
    {
        var executionKind = JsonNodeHelpers.ReadString(node, "execution", "kind");
        if (!string.Equals(executionKind, "MapTarget", StringComparison.Ordinal))
            throw new InvalidOperationException($"Debug action '{actionPath}' reported execution kind '{executionKind}' instead of 'MapTarget'.");

        if (JsonNodeHelpers.ReadBoolean(node, "execution", "supported") != true)
            throw new InvalidOperationException($"Debug action '{actionPath}' was not reported as a supported map-target action.");

        var requiredTargetKind = JsonNodeHelpers.ReadString(node, "execution", "requiredTargetKind");
        if (!string.Equals(requiredTargetKind, "map", StringComparison.Ordinal))
            throw new InvalidOperationException($"Debug action '{actionPath}' reported required target kind '{requiredTargetKind}' instead of 'map'.");
    }

    private static void AssertMapTargetDebugActionExecution(
        ToolInvocationResult result,
        string actionPath,
        string expectedKind,
        int expectedX,
        int expectedZ,
        string? expectedThingId)
    {
        var returnedPath = JsonNodeHelpers.ReadString(result.StructuredContent, "path");
        if (!string.Equals(returnedPath, actionPath, StringComparison.Ordinal))
            throw new InvalidOperationException($"Map-target debug action returned path '{returnedPath}' instead of '{actionPath}'.");

        var mapTarget = JsonNodeHelpers.GetPath(result.StructuredContent, "mapTarget");
        var returnedKind = JsonNodeHelpers.ReadString(mapTarget, "kind");
        var returnedX = JsonNodeHelpers.ReadInt32(mapTarget, "cell", "x");
        var returnedZ = JsonNodeHelpers.ReadInt32(mapTarget, "cell", "z");
        if (!string.Equals(returnedKind, expectedKind, StringComparison.Ordinal)
            || returnedX != expectedX
            || returnedZ != expectedZ)
        {
            throw new InvalidOperationException(
                $"Map-target debug action returned kind '{returnedKind}' at ({returnedX}, {returnedZ}); expected '{expectedKind}' at ({expectedX}, {expectedZ}).");
        }

        var returnedThingId = JsonNodeHelpers.ReadString(mapTarget, "thingId");
        var describedThing = JsonNodeHelpers.GetPath(mapTarget, "thing");
        if (expectedThingId is null)
        {
            if (!string.IsNullOrWhiteSpace(returnedThingId) || describedThing is not null)
                throw new InvalidOperationException("Cell-target debug-action execution unexpectedly returned a thing target.");
        }
        else
        {
            var describedThingId = JsonNodeHelpers.ReadString(describedThing, "thingId");
            if (!string.Equals(returnedThingId, expectedThingId, StringComparison.Ordinal)
                || !string.Equals(describedThingId, expectedThingId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Thing-target debug-action execution returned thing ids '{returnedThingId}' and '{describedThingId}' instead of '{expectedThingId}'.");
            }
        }

        var logs = JsonNodeHelpers.ReadArray(result.StructuredContent, "effects", "logs");
        if (!logs.Any(log => JsonNodeHelpers.ReadString(log, "message").Contains("Lights affecting", StringComparison.Ordinal)))
            throw new InvalidOperationException($"Map-target debug action '{actionPath}' did not capture a 'Lights affecting' log entry.");
    }

    private static string ResolveSafeDebugSettingPath(IReadOnlyList<JsonNode?> children)
    {
        foreach (var child in children)
        {
            var path = JsonNodeHelpers.ReadString(child, "path");
            if (string.Equals(path, @"Settings\Show Architect Menu Order", StringComparison.Ordinal))
                return path;
        }

        foreach (var child in children)
        {
            var path = JsonNodeHelpers.ReadString(child, "path");
            if (string.IsNullOrWhiteSpace(path))
                continue;
            if (JsonNodeHelpers.ReadBoolean(child, "hasSettingsToggle") != true)
                continue;
            if (path.StartsWith(@"Settings\Show ", StringComparison.Ordinal))
                return path;
        }

        throw new InvalidOperationException("The Settings tab did not expose a safe toggle suitable for the debug-action smoke scenario.");
    }

    private static async Task<(ToolInvocationResult OpenContextMenu, (int X, int Z) Cell, int DirectOptionIndex)> OpenVanillaContextMenuNearPawnAsync(
        SmokeScenarioContext context,
        string stepPrefix,
        string pawnName,
        (int X, int Z) pawnPosition,
        CancellationToken cancellationToken,
        bool requireDirectExecutableOption = false)
    {
        var attempt = 0;
        async Task<(ToolInvocationResult Result, int DirectOptionIndex)?> TryOpenAsync((int X, int Z) cell)
        {
            attempt++;
            var result = await context.CallGameToolAsync($"{stepPrefix}.open_context_menu_{attempt}", "rimworld/open_context_menu", new
            {
                x = cell.X,
                z = cell.Z,
                mode = "vanilla"
            }, cancellationToken);
            context.EnsureSucceeded(result, $"Opening a vanilla context menu near colonist '{pawnName}'");

            if (JsonNodeHelpers.ReadInt32(result.StructuredContent, "optionCount").GetValueOrDefault() <= 0)
                return null;

            var directOptionIndex = ResolveDirectExecutableOptionIndex(result.StructuredContent);
            return !requireDirectExecutableOption || directOptionIndex > 0 ? (result, directOptionIndex) : null;
        }

        foreach (var candidateCell in BuildNearbyCells(pawnPosition.X, pawnPosition.Z))
        {
            if (await TryOpenAsync(candidateCell) is { } opened)
                return (opened.Result, candidateCell, opened.DirectOptionIndex);
        }

        // A colonist gets a context menu only where something lies next to it, which depends on the colony and on where
        // the colonist has wandered. A packaged survival meal on a walkable cell always offers Consume.
        foreach (var candidateCell in BuildNearbyCells(pawnPosition.X, pawnPosition.Z))
        {
            var cellInfo = await context.CallGameToolAsync($"{stepPrefix}.meal_cell_info_{candidateCell.X}_{candidateCell.Z}", "rimworld/get_cell_info", new
            {
                x = candidateCell.X,
                z = candidateCell.Z
            }, cancellationToken);
            context.EnsureSucceeded(cellInfo, $"Reading cell ({candidateCell.X}, {candidateCell.Z}) for a context-menu meal");
            if (JsonNodeHelpers.ReadBoolean(cellInfo.StructuredContent, "cell", "walkable") != true)
                continue;

            var spawnMeal = await context.CallGameToolAsync($"{stepPrefix}.spawn_meal", "rimworld/spawn_thing", new
            {
                defName = "MealSurvivalPack",
                x = candidateCell.X,
                z = candidateCell.Z,
                stackCount = 1
            }, cancellationToken);
            context.EnsureSucceeded(spawnMeal, $"Spawning a packaged survival meal at ({candidateCell.X}, {candidateCell.Z}) for a context menu");
            context.Note($"No cell next to colonist '{pawnName}' offered a context menu, so the harness placed a packaged survival meal at ({candidateCell.X}, {candidateCell.Z}).");

            if (await TryOpenAsync(candidateCell) is { } opened)
                return (opened.Result, candidateCell, opened.DirectOptionIndex);
            break;
        }

        if (requireDirectExecutableOption)
        {
            throw new InvalidOperationException(
                $"Could not open a context menu near colonist '{pawnName}' with a direct executable option target.");
        }

        throw new InvalidOperationException($"Could not open a context menu with executable options near colonist '{pawnName}'.");
    }

    private static async Task<JsonNode?> EnsureNoDialogWindowsAsync(SmokeScenarioContext context, string stepPrefix, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var uiState = await context.CallGameToolAsync(
                $"{stepPrefix}.get_ui_state_{attempt}",
                "rimworld/get_ui_state",
                new { },
                cancellationToken);
            context.EnsureSucceeded(uiState, "Reading RimWorld UI state before the input smoke scenario");

            if (JsonNodeHelpers.ReadBoolean(uiState.StructuredContent, "nonImmediateDialogWindowOpen") != true)
                return uiState.StructuredContent;

            var topWindowType = JsonNodeHelpers.ReadString(uiState.StructuredContent, "topWindowType");
            if (string.Equals(topWindowType, "LudeonTK.Dialog_DevPalette", StringComparison.OrdinalIgnoreCase)
                || string.Equals(topWindowType, "Dialog_DevPalette", StringComparison.OrdinalIgnoreCase))
            {
                context.Note($"Closing the dev palette before the input roundtrip scenario (attempt {attempt}).");
                var closeWindow = await context.CallGameToolAsync(
                    $"{stepPrefix}.close_window_{attempt}",
                    "rimworld/close_window",
                    new
                    {
                        windowType = "Dialog_DevPalette"
                    },
                    cancellationToken);
                context.EnsureSucceeded(closeWindow, "Closing the pre-existing RimWorld dev palette before the input smoke scenario");
                continue;
            }

            context.Note($"Dismissing a pre-existing dialog window before the input roundtrip scenario (attempt {attempt}).");
            var pressCancel = await context.CallGameToolAsync(
                $"{stepPrefix}.press_cancel_{attempt}",
                "rimworld/press_cancel",
                new { },
                cancellationToken);
            context.EnsureSucceeded(pressCancel, "Closing a pre-existing RimWorld dialog before the input smoke scenario");
        }

        var finalState = await context.CallGameToolAsync(
            $"{stepPrefix}.get_ui_state_final",
            "rimworld/get_ui_state",
            new { },
            cancellationToken);
        context.EnsureSucceeded(finalState, "Reading final RimWorld UI state after dismissing pre-existing dialogs");

        if (JsonNodeHelpers.ReadBoolean(finalState.StructuredContent, "nonImmediateDialogWindowOpen") == true)
            throw new InvalidOperationException("Could not reach a clean UI state before starting the input roundtrip scenario.");

        return finalState.StructuredContent;
    }

    private static int ResolveDirectExecutableOptionIndex(JsonNode? structuredContent)
    {
        var options = JsonNodeHelpers.ReadArray(structuredContent, "options");
        for (var index = 0; index < options.Count; index++)
        {
            var option = options[index];
            if (JsonNodeHelpers.ReadBoolean(option, "disabled") == true)
                continue;
            if (JsonNodeHelpers.ReadBoolean(option, "hasAction") != true)
                continue;

            var label = JsonNodeHelpers.ReadString(option, "label");
            if (string.IsNullOrWhiteSpace(label))
                continue;
            if (label.EndsWith("...", StringComparison.Ordinal))
                continue;

            return index + 1;
        }

        return -1;
    }

    private static string BuildScreenshotFileName(DateTimeOffset startedAtUtc)
    {
        return $"rimbridge_live_smoke_{startedAtUtc:yyyyMMdd_HHmmss}";
    }

    private static (int Width, int Height) ReadPngDimensions(string path)
    {
        var header = File.ReadAllBytes(path).Take(24).ToArray();
        if (header.Length < 24
            || header[0] != 0x89
            || header[1] != 0x50
            || header[2] != 0x4E
            || header[3] != 0x47)
        {
            throw new InvalidOperationException($"File '{path}' is not a valid PNG image.");
        }

        var width = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4));
        return (width, height);
    }

    private static async Task RunCameraStateWithoutMapAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await EnsureDebugGameEntrySceneAsync(context, "camera_without_map.entry", cancellationToken);

        var camera = await context.CallGameToolAsync("camera_without_map.read", "rimworld/get_camera_state", new { }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "camera_without_map.attention", "Reading the camera state at the main menu", cancellationToken);
        if (camera.Success || JsonNodeHelpers.ReadBoolean(camera.StructuredContent, "available") != false)
            throw new InvalidOperationException($"Reading the camera state at the main menu must report an unavailable camera. {camera.Message}".Trim());

        await context.EnsurePlayableGameAsync(cancellationToken);
        var playable = await context.CallGameToolAsync("camera_without_map.read_playable", "rimworld/get_camera_state", new { }, cancellationToken);
        context.EnsureSucceeded(playable, "Reading the camera state in a playable game");
    }

    private static async Task RunMissingMapTargetAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await EnsureDebugGameEntrySceneAsync(context, "missing_map_target.entry", cancellationToken);

        var withoutMap = await context.CallGameToolAsync("missing_map_target.lookup_without_map", "rimworld/get_map_target_info", new
        {
            thingId = "RimBridgeLiveSmokeMissingThing_0"
        }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "missing_map_target.attention_without_map", "Looking up a thing without a current map", cancellationToken);
        if (withoutMap.Success)
            throw new InvalidOperationException("Looking up a thing without a current map must fail.");
        var withoutMapCode = JsonNodeHelpers.ReadString(withoutMap.StructuredContent, "operation", "Error", "Code");
        if (!string.Equals(withoutMapCode, "capability.no_current_map", StringComparison.Ordinal))
            throw new InvalidOperationException($"The lookup without a current map must fail with capability.no_current_map, not '{withoutMapCode}'. {withoutMap.Message}");

        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("missing_map_target.wait_for_long_event_idle", cancellationToken);

        var lookup = await context.CallGameToolAsync("missing_map_target.lookup", "rimworld/get_map_target_info", new
        {
            thingId = "RimBridgeLiveSmokeMissingThing_0"
        }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "missing_map_target.attention", "Looking up a missing current-map thing", cancellationToken);
        if (lookup.Success)
            throw new InvalidOperationException("Looking up a missing current-map thing must fail.");
        if (!lookup.Message.Contains("RimBridgeLiveSmokeMissingThing_0", StringComparison.Ordinal))
            throw new InvalidOperationException($"The missing-thing failure must name the requested id. {lookup.Message}");

        var pause = await context.CallGameToolAsync("missing_map_target.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing after a missing-thing lookup");
    }

    private static async Task RunArchitectSingleCellZoneAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect_single_zone.wait_for_long_event_idle", cancellationToken);

        var categories = await context.CallGameToolAsync("architect_single_zone.list_categories", "rimworld/list_architect_categories", new
        {
            includeHidden = false,
            includeEmpty = false
        }, cancellationToken);
        context.EnsureSucceeded(categories, "Listing architect categories");
        var zoneCategoryId = ResolveArchitectCategoryId(JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories"), "Zone");

        var designators = await context.CallGameToolAsync("architect_single_zone.list_designators", "rimworld/list_architect_designators", new
        {
            categoryId = zoneCategoryId,
            includeHidden = false
        }, cancellationToken);
        context.EnsureSucceeded(designators, "Listing zone designators");
        var stockpileDesignatorId = ResolveArchitectDesignatorIdByClassName(
            JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators"),
            "RimWorld.Designator_ZoneAddStockpile_Resources");

        var colonists = await context.CallGameToolAsync("architect_single_zone.list_colonists", "rimworld/list_colonists", new
        {
            currentMapOnly = true
        }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists for zone placement");

        var cell = await FindAcceptedArchitectPlacementCellAsync(
            context,
            "architect_single_zone.find_cell",
            stockpileDesignatorId,
            colonists.StructuredContent,
            new HashSet<string>(StringComparer.Ordinal),
            cancellationToken,
            minRadius: 20,
            maxRadius: 34,
            preflightAsync: RectangleHasNoZoneAsync);

        var placement = await context.CallGameToolAsync("architect_single_zone.apply", "rimworld/apply_architect_designator", new
        {
            designatorId = stockpileDesignatorId,
            x = cell.X,
            z = cell.Z,
            width = 1,
            height = 1,
            keepSelected = false
        }, cancellationToken);
        context.EnsureSucceeded(placement, $"Applying the stockpile zone designator to cell ({cell.X}, {cell.Z})");

        var zoneId = JsonNodeHelpers.ReadString(placement.StructuredContent, "zone", "id");
        if (string.IsNullOrWhiteSpace(zoneId) || JsonNodeHelpers.ReadBoolean(placement.StructuredContent, "zone", "created") != true)
            throw new InvalidOperationException("A single-cell stockpile placement must report the zone it created.");

        var cellInfo = await context.CallGameToolAsync("architect_single_zone.cell_info", "rimworld/get_cell_info", new
        {
            x = cell.X,
            z = cell.Z
        }, cancellationToken);
        context.EnsureSucceeded(cellInfo, $"Reading cell info for ({cell.X}, {cell.Z})");
        if (!string.Equals(JsonNodeHelpers.ReadString(cellInfo.StructuredContent, "cell", "zone", "id"), zoneId, StringComparison.Ordinal))
            throw new InvalidOperationException("The placed cell must belong to the reported zone.");

        var deleteZone = await context.CallGameToolAsync("architect_single_zone.delete_zone", "rimworld/delete_zone", new { zoneId }, cancellationToken);
        context.EnsureSucceeded(deleteZone, "Deleting the single-cell stockpile zone");
    }

    private static async Task RunMapLeftClickSelectionAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("map_left_click.wait_for_long_event_idle", cancellationToken);

        var pause = await context.CallGameToolAsync("map_left_click.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing before the map click");

        var colonists = await context.CallGameToolAsync("map_left_click.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        // A click selects the first selectable thing of the cell. A pet often stands on its owner's cell at the
        // start, so the scenario clicks a colonist that is alone on its cell.
        var allPawns = await context.CallGameToolAsync("map_left_click.list_pawns", "rimworld/list_pawns", new { }, cancellationToken);
        context.EnsureSucceeded(allPawns, "Listing current-map pawns");
        var pawnsByCell = JsonNodeHelpers.ReadArray(allPawns.StructuredContent, "pawns")
            .GroupBy(row => CellKey(JsonNodeHelpers.ReadInt32(row, "position", "x") ?? -1, JsonNodeHelpers.ReadInt32(row, "position", "z") ?? -1))
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var colonist = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists")
            .FirstOrDefault(candidate => pawnsByCell.GetValueOrDefault(CellKey(JsonNodeHelpers.ReadInt32(candidate, "position", "x") ?? -1, JsonNodeHelpers.ReadInt32(candidate, "position", "z") ?? -1)) == 1)
            ?? throw new InvalidOperationException("The map click scenario needs a current-map colonist that is alone on its cell.");
        var pawnId = JsonNodeHelpers.ReadString(colonist, "pawnId");
        var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x") ?? throw new InvalidOperationException("The colonist has no x position.");
        var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z") ?? throw new InvalidOperationException("The colonist has no z position.");

        var jump = await context.CallGameToolAsync("map_left_click.jump_camera", "rimworld/jump_camera_to_pawn", new { pawnId }, cancellationToken);
        context.EnsureSucceeded(jump, "Centering the camera on the colonist");
        var clear = await context.CallGameToolAsync("map_left_click.clear_selection", "rimworld/clear_selection", new { }, cancellationToken);
        context.EnsureSucceeded(clear, "Clearing the selection before the map click");

        var click = await context.CallGameToolAsync("map_left_click.click", "rimworld/click_cell", new { x, z, button = "left" }, cancellationToken);
        context.EnsureSucceeded(click, $"Left-clicking cell ({x}, {z})");

        var selected = JsonNodeHelpers.ReadArray(click.StructuredContent, "selectionAfter", "selectedObjects")
            .Select(item => JsonNodeHelpers.ReadString(item, "id"))
            .ToList();
        // A selection opens the Inspect pane, which later scenarios do not expect.
        await context.CallGameToolAsync("map_left_click.clear_selection_after", "rimworld/clear_selection", new { }, cancellationToken);
        if (!selected.Contains(pawnId))
            throw new InvalidOperationException($"Left-clicking the cell of colonist {pawnId} must select it. Selected: [{string.Join(", ", selected)}].");
    }

    private static async Task RunMapShiftRightClickQueueAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("map_shift_queue.wait_for_long_event_idle", cancellationToken);

        var pause = await context.CallGameToolAsync("map_shift_queue.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing before the move orders");

        var colonists = await context.CallGameToolAsync("map_shift_queue.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        // The game does not draft a downed colonist.
        var colonist = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists").FirstOrDefault(candidate => JsonNodeHelpers.ReadBoolean(candidate, "downed") != true)
            ?? throw new InvalidOperationException("The queued-order scenario needs a current-map colonist who is not downed.");
        var pawnId = JsonNodeHelpers.ReadString(colonist, "pawnId");
        var x = JsonNodeHelpers.ReadInt32(colonist, "position", "x") ?? throw new InvalidOperationException("The colonist has no x position.");
        var z = JsonNodeHelpers.ReadInt32(colonist, "position", "z") ?? throw new InvalidOperationException("The colonist has no z position.");

        var first = await FindStandableCellAsync(context, "map_shift_queue.find_first", x, z, 6, 12, cancellationToken);
        var second = await FindStandableCellAsync(context, "map_shift_queue.find_second", x, z, 13, 20, cancellationToken);
        if (Math.Abs(first.X - second.X) + Math.Abs(first.Z - second.Z) < 3)
            throw new InvalidOperationException($"The cell searches returned destinations too close together: ({first.X}, {first.Z}) and ({second.X}, {second.Z}).");

        var draft = await context.CallGameToolAsync("map_shift_queue.draft", "rimworld/set_draft", new { pawnId, drafted = true }, cancellationToken);
        context.EnsureSucceeded(draft, "Drafting the colonist");
        try
        {
            var jump = await context.CallGameToolAsync("map_shift_queue.jump_camera", "rimworld/jump_camera_to_pawn", new { pawnId }, cancellationToken);
            context.EnsureSucceeded(jump, "Centering the camera on the colonist");
            var select = await context.CallGameToolAsync("map_shift_queue.select", "rimworld/select_pawn", new { pawnId }, cancellationToken);
            context.EnsureSucceeded(select, "Selecting the drafted colonist");

            var logging = await context.CallGameToolAsync("map_shift_queue.enable_job_logging", "rimworld/set_colonist_job_logging", new { pawnId, enabled = true }, cancellationToken);
            context.EnsureSucceeded(logging, "Enabling job-tracker logging");
            var logCursor = JsonNodeHelpers.ReadInt32(logging.StructuredContent, "logCursor") ?? 0;

            var firstOrder = await context.CallGameToolAsync("map_shift_queue.first_order", "rimworld/right_click_cell", new { x = first.X, z = first.Z }, cancellationToken);
            context.EnsureSucceeded(firstOrder, $"Ordering a move to ({first.X}, {first.Z})");

            var queuedOrder = await context.CallGameToolAsync("map_shift_queue.shift_order", "rimworld/right_click_cell", new
            {
                x = second.X,
                z = second.Z,
                modifiers = "shift"
            }, cancellationToken);
            context.EnsureSucceeded(queuedOrder, $"Shift-ordering a move to ({second.X}, {second.Z})");

            var logs = await context.CallGameToolAsync("map_shift_queue.read_logs", "rimbridge/list_logs", new { afterSequence = logCursor, limit = 100 }, cancellationToken);
            context.EnsureSucceeded(logs, "Reading job-tracker logs");
            var messages = JsonNodeHelpers.ReadArray(logs.StructuredContent, "logs")
                .Select(entry => JsonNodeHelpers.ReadString(entry, "Message") ?? string.Empty)
                .ToList();
            // Job strings name their target as "A = (x, 0, z)".
            var firstTarget = $"({first.X}, 0, {first.Z})";
            var secondTarget = $"({second.X}, 0, {second.Z})";
            if (!messages.Any(message => message.Contains("StartJob [Goto", StringComparison.Ordinal) && message.Contains(firstTarget, StringComparison.Ordinal)))
                throw new InvalidOperationException($"The first right-click did not start a move to {firstTarget}.");
            if (!messages.Any(message => message.Contains("TryTakeOrderedJob", StringComparison.Ordinal) && message.Contains(secondTarget, StringComparison.Ordinal)))
                throw new InvalidOperationException($"The Shift right-click did not order a move to {secondTarget}.");
            if (messages.Any(message => message.Contains("StartJob", StringComparison.Ordinal) && message.Contains(secondTarget, StringComparison.Ordinal)))
                throw new InvalidOperationException("The Shift right-click replaced the active move instead of queueing it.");
        }
        finally
        {
            await context.CallGameToolAsync("map_shift_queue.disable_job_logging", "rimworld/set_colonist_job_logging", new { pawnId, enabled = false }, cancellationToken);
            await context.CallGameToolAsync("map_shift_queue.undraft", "rimworld/set_draft", new { pawnId, drafted = false }, cancellationToken);
            await context.CallGameToolAsync("map_shift_queue.clear_selection", "rimworld/clear_selection", new { }, cancellationToken);
        }
    }

    private static async Task<(int X, int Z)> FindStandableCellAsync(
        SmokeScenarioContext context,
        string stepName,
        int x,
        int z,
        int minRadius,
        int maxRadius,
        CancellationToken cancellationToken)
    {
        var result = await context.CallGameToolAsync(stepName, "rimworld/find_random_cell_near", new
        {
            x,
            z,
            startingSearchRadius = minRadius,
            maxSearchRadius = maxRadius,
            requireStandable = true,
            requireNotFogged = true,
            requireNoImpassableThings = true
        }, cancellationToken);
        context.EnsureSucceeded(result, $"Finding a standable cell {minRadius}-{maxRadius} cells from ({x}, {z})");
        return (
            JsonNodeHelpers.ReadInt32(result.StructuredContent, "cell", "x") ?? throw new InvalidOperationException("The cell search returned no x."),
            JsonNodeHelpers.ReadInt32(result.StructuredContent, "cell", "z") ?? throw new InvalidOperationException("The cell search returned no z."));
    }

    private static async Task RunUltrafastBoostOptInAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        var startedFresh = context.StartedGameByHarness;
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("ultrafast_boost.wait_for_long_event_idle", cancellationToken);

        var startupBoost = await ReadUltraSpeedBoostAsync(context, "ultrafast_boost.read_startup", cancellationToken);
        if (!startedFresh)
            context.Note("Reused a running game, so the startup default of the ultrafast speed boost was not checked.");
        else if (startupBoost)
            throw new InvalidOperationException("A freshly started game must leave TickManager.UltraSpeedBoost off.");

        var disable = await context.CallGameToolAsync("ultrafast_boost.disable", "rimworld/set_time_speed", new { speed = "Paused", ultraSpeedBoost = false }, cancellationToken);
        context.EnsureSucceeded(disable, "Turning the ultrafast speed boost off");

        var play = await context.CallGameToolAsync("ultrafast_boost.play_ultrafast", "rimworld/play_for", new { durationMs = 300, speed = "Ultrafast" }, cancellationToken);
        context.EnsureSucceeded(play, "Playing briefly at Ultrafast");

        if (await ReadUltraSpeedBoostAsync(context, "ultrafast_boost.read_after_play", cancellationToken))
            throw new InvalidOperationException("Ultrafast playback must restore the ultrafast speed boost value it found.");
    }

    private static async Task RunPawnAndPowerDetailsAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("pawn_power.wait_for_long_event_idle", cancellationToken);

        var colonists = await context.CallGameToolAsync("pawn_power.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        var colonistNodes = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists");
        if (colonistNodes.Count == 0)
            throw new InvalidOperationException("The debug game must have at least one colonist.");

        var traitCount = 0;
        var workerCount = 0;
        foreach (var colonist in colonistNodes)
        {
            var pawnId = ReadRequiredString(colonist, "pawnId");
            var details = await context.CallGameToolAsync($"pawn_power.details_{pawnId}", "rimworld/get_pawn_details", new { pawnId }, cancellationToken);
            context.EnsureSucceeded(details, $"Reading the details of pawn '{pawnId}'");
            var skills = JsonNodeHelpers.ReadArray(details.StructuredContent, "skills");
            if (skills.Count == 0 || JsonNodeHelpers.ReadArray(details.StructuredContent, "needs").Count == 0)
                throw new InvalidOperationException($"Colonist '{pawnId}' must report skills and needs.");

            foreach (var skill in skills)
            {
                var levelInt = JsonNodeHelpers.ReadInt32(skill, "levelInt") ?? throw new InvalidOperationException($"A skill of '{pawnId}' has no levelInt.");
                var aptitude = JsonNodeHelpers.ReadInt32(skill, "aptitude") ?? 0;
                var expected = JsonNodeHelpers.ReadBoolean(skill, "totallyDisabled") == true ? 0 : Math.Clamp(levelInt + aptitude, 0, 20);
                if (JsonNodeHelpers.ReadInt32(skill, "level") != expected)
                    throw new InvalidOperationException($"Skill '{JsonNodeHelpers.ReadString(skill, "defName")}' of '{pawnId}' must have level {expected}: {skill?.ToJsonString()}");
            }

            var workPriorities = JsonNodeHelpers.ReadArray(details.StructuredContent, "workPriorities");
            if (workPriorities.Count > 0 != (JsonNodeHelpers.ReadBoolean(details.StructuredContent, "useWorkPriorities") != null))
                throw new InvalidOperationException($"Colonist '{pawnId}' must report both workPriorities and useWorkPriorities, or neither.");
            if (workPriorities.Count > 0)
                workerCount++;

            foreach (var work in workPriorities)
            {
                var priority = JsonNodeHelpers.ReadInt32(work, "priority") ?? throw new InvalidOperationException($"A work type of '{pawnId}' has no priority.");
                if (priority < 0 || JsonNodeHelpers.ReadBoolean(work, "disabled") == true && priority != 0)
                    throw new InvalidOperationException($"Work type '{JsonNodeHelpers.ReadString(work, "defName")}' of '{pawnId}' must have priority 0 or higher, and 0 when disabled: {work?.ToJsonString()}");
                if (JsonNodeHelpers.ReadBoolean(work, "visible") == null)
                    throw new InvalidOperationException($"Work type '{JsonNodeHelpers.ReadString(work, "defName")}' of '{pawnId}' must report visible: {work?.ToJsonString()}");
                var permanentlyDisabled = JsonNodeHelpers.ReadBoolean(work, "permanentlyDisabled");
                if (permanentlyDisabled == null || permanentlyDisabled == true && JsonNodeHelpers.ReadBoolean(work, "disabled") != true)
                    throw new InvalidOperationException($"Work type '{JsonNodeHelpers.ReadString(work, "defName")}' of '{pawnId}' must report permanentlyDisabled, and be disabled when it is permanently disabled: {work?.ToJsonString()}");
            }

            foreach (var trait in JsonNodeHelpers.ReadArray(details.StructuredContent, "traits"))
            {
                if (string.IsNullOrEmpty(JsonNodeHelpers.ReadString(trait, "defName")) || JsonNodeHelpers.ReadInt32(trait, "degree") == null)
                    throw new InvalidOperationException($"A trait of '{pawnId}' must have defName and degree: {trait?.ToJsonString()}");
                traitCount++;
            }
        }

        if (traitCount == 0)
            throw new InvalidOperationException("At least one colonist of the debug game must report a trait.");
        if (workerCount == 0)
            throw new InvalidOperationException("At least one colonist of the debug game must report work priorities.");

        var firstId = ReadRequiredString(colonistNodes[0], "pawnId");
        var byName = await context.CallGameToolAsync("pawn_power.details_by_name", "rimworld/get_pawn_details", new { pawnName = ReadRequiredString(colonistNodes[0], "name") }, cancellationToken);
        context.EnsureSucceeded(byName, "Reading pawn details by name");
        if (!string.Equals(JsonNodeHelpers.ReadString(byName.StructuredContent, "pawn", "pawnId"), firstId, StringComparison.Ordinal))
            throw new InvalidOperationException($"Reading pawn details by name must return pawn '{firstId}'.");

        var missing = await context.CallGameToolAsync("pawn_power.details_missing", "rimworld/get_pawn_details", new { pawnId = "RimBridgeLiveSmokeMissingPawn_0" }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "pawn_power.attention_missing", "Reading an unknown pawn", cancellationToken);
        var missingCode = JsonNodeHelpers.ReadString(missing.StructuredContent, "operation", "Error", "Code");
        if (missing.Success || !string.Equals(missingCode, "capability.target_unresolved", StringComparison.Ordinal))
            throw new InvalidOperationException($"Reading an unknown pawn must fail with capability.target_unresolved, not '{missingCode}'. {missing.Message}");

        var designatorState = await context.CallGameToolAsync("pawn_power.get_designator_state", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(designatorState, "Reading the architect state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(designatorState.StructuredContent, "godMode") == true;
        try
        {
            // The battery needs the Electricity research. The Architect lists only what the game shows, and god mode
            // shows everything.
            await EnsureGodModeAsync(context, "pawn_power.enable_god_mode_for_listing", true, cancellationToken);
            var categories = await context.CallGameToolAsync("pawn_power.list_categories", "rimworld/list_architect_categories", new { includeHidden = false, includeEmpty = false }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories");
            var designators = await context.CallGameToolAsync("pawn_power.list_designators", "rimworld/list_architect_designators", new
            {
                categoryId = ResolveArchitectCategoryId(JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories"), "Power"),
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing power designators");
            var batteryDesignatorId = ResolveArchitectBuildDesignatorId(JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators"), "Battery");

            await EnsureGodModeAsync(context, "pawn_power.enable_god_mode", true, cancellationToken);

            // The second battery goes east of the first. Adjacent batteries transmit power, so both join one net.
            async Task<bool> BothBatteriesFitAsync(SmokeScenarioContext probeContext, int x, int z, int width, int height, CancellationToken token)
            {
                foreach (var dx in new[] { 0, 1 })
                {
                    var dryRun = await probeContext.CallGameToolAsync($"pawn_power.dry_run_{x + dx}_{z}", "rimworld/apply_architect_designator", new
                    {
                        designatorId = batteryDesignatorId,
                        x = x + dx,
                        z,
                        dryRun = true,
                        keepSelected = false
                    }, token);
                    if (!dryRun.Success)
                        return false;
                }

                return true;
            }

            var cell = await FindAcceptedArchitectPlacementCellAsync(context, "pawn_power.find_cell", batteryDesignatorId, colonists.StructuredContent,
                new HashSet<string>(StringComparer.Ordinal), cancellationToken, preflightAsync: BothBatteriesFitAsync);
            foreach (var dx in new[] { 0, 1 })
            {
                var placement = await context.CallGameToolAsync($"pawn_power.place_battery_{dx}", "rimworld/apply_architect_designator", new
                {
                    designatorId = batteryDesignatorId,
                    x = cell.X + dx,
                    z = cell.Z,
                    keepSelected = false
                }, cancellationToken);
                context.EnsureSucceeded(placement, $"Placing a battery at ({cell.X + dx}, {cell.Z}) with god mode");
            }

            var allNets = await context.CallGameToolAsync("pawn_power.list_nets", "rimworld/list_power_nets", new { }, cancellationToken);
            context.EnsureSucceeded(allNets, "Listing power nets");
            var battery = JsonNodeHelpers.ReadArray(allNets.StructuredContent, "nets")
                .SelectMany(net => JsonNodeHelpers.ReadArray(net, "buildings"))
                .FirstOrDefault(building => JsonNodeHelpers.ReadInt32(building, "position", "x") == cell.X
                    && JsonNodeHelpers.ReadInt32(building, "position", "z") == cell.Z
                    && string.Equals(JsonNodeHelpers.ReadString(building, "defName"), "Battery", StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"No power net lists the battery at ({cell.X}, {cell.Z}).");

            var batteryNet = await context.CallGameToolAsync("pawn_power.battery_net", "rimworld/list_power_nets", new { thingId = ReadRequiredString(battery, "thingId") }, cancellationToken);
            context.EnsureSucceeded(batteryNet, "Listing the battery's power net");
            var nets = JsonNodeHelpers.ReadArray(batteryNet.StructuredContent, "nets");
            var batteries = nets.Count == 1
                ? JsonNodeHelpers.ReadArray(nets[0], "buildings").Count(building => string.Equals(JsonNodeHelpers.ReadString(building, "role"), "battery", StringComparison.Ordinal))
                : 0;
            var capacity = nets.Count == 1 ? JsonNodeHelpers.ReadDouble(nets[0], "storedEnergyCapacityWd") : null;
            if (batteries != 2 || capacity is not > 1199d)
                throw new InvalidOperationException($"The battery's net must hold both batteries with a capacity of 1200 Wd: {batteryNet.StructuredContent?.ToJsonString()}");
        }
        finally
        {
            await EnsureGodModeAsync(context, "pawn_power.restore_god_mode", originalGodMode, cancellationToken);
        }
    }

    private static async Task RunSpawnPawnAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("spawn_pawn.wait_for_long_event_idle", cancellationToken);

        var colonists = await context.CallGameToolAsync("spawn_pawn.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        var origin = ResolveColonistSearchOrigin(colonists.StructuredContent);

        async Task<(int X, int Z)> FindStandableCellAsync(string step)
        {
            var found = await context.CallGameToolAsync(step, "rimworld/find_random_cell_near", new
            {
                x = origin.X,
                z = origin.Z,
                startingSearchRadius = 3,
                maxSearchRadius = 15,
                requireStandable = true,
                requireNoImpassableThings = true
            }, cancellationToken);
            context.EnsureSucceeded(found, "Finding a standable cell near the colonists");
            return (JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "x") ?? throw new InvalidOperationException("No cell x."),
                JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "z") ?? throw new InvalidOperationException("No cell z."));
        }

        async Task<JsonNode?> SpawnPawnAsync(string defName, bool expectedAnimal, bool expectedPlayerFaction)
        {
            var cell = await FindStandableCellAsync($"spawn_pawn.find_cell_{defName}");
            var spawn = await context.CallGameToolAsync($"spawn_pawn.spawn_{defName}", "rimworld/spawn_thing", new { defName, x = cell.X, z = cell.Z }, cancellationToken);
            context.EnsureSucceeded(spawn, $"Spawning '{defName}' with rimworld/spawn_thing");
            var thingId = ReadRequiredString(spawn.StructuredContent, "thingId");
            var details = await context.CallGameToolAsync($"spawn_pawn.details_{defName}", "rimworld/get_pawn_details", new { pawnId = thingId }, cancellationToken);
            context.EnsureSucceeded(details, $"Reading the spawned '{defName}' as a pawn");
            if (JsonNodeHelpers.ReadBoolean(details.StructuredContent, "pawn", "animal") != expectedAnimal
                || JsonNodeHelpers.ReadBoolean(details.StructuredContent, "pawn", "factionIsPlayer") != expectedPlayerFaction
                || JsonNodeHelpers.ReadBoolean(details.StructuredContent, "pawn", "spawned") != true)
                throw new InvalidOperationException($"The spawned '{defName}' must be a spawned pawn with animal={expectedAnimal} and factionIsPlayer={expectedPlayerFaction}: {details.StructuredContent?["pawn"]?.ToJsonString()}");
            return spawn.StructuredContent;
        }

        await SpawnPawnAsync("Muffalo", expectedAnimal: true, expectedPlayerFaction: false);
        await SpawnPawnAsync("Colonist", expectedAnimal: false, expectedPlayerFaction: true);

        var humanCell = await FindStandableCellAsync("spawn_pawn.find_cell_Human");
        var human = await context.CallGameToolAsync("spawn_pawn.spawn_Human", "rimworld/spawn_thing", new { defName = "Human", x = humanCell.X, z = humanCell.Z }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "spawn_pawn.attention_Human", "Spawning the ambiguous Human race", cancellationToken);
        var kinds = JsonNodeHelpers.ReadArray(human.StructuredContent, "pawnKinds");
        // The operation completes. The reply's own success field reports that nothing was spawned.
        if (JsonNodeHelpers.ReadBoolean(human.StructuredContent, "success") != false
            || !string.IsNullOrEmpty(JsonNodeHelpers.ReadString(human.StructuredContent, "exception"))
            || !kinds.Any(kind => kind?.GetValue<string>() == "Colonist"))
            throw new InvalidOperationException($"Spawning the Human race must fail without an exception and list its pawn kinds, including Colonist: {human.StructuredContent?.ToJsonString()}");
    }

    private static async Task RunListPawnsAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("list_pawns.wait_for_long_event_idle", cancellationToken);

        var colonists = await context.CallGameToolAsync("list_pawns.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        var colonistNodes = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists");
        if (colonistNodes.Count == 0)
            throw new InvalidOperationException("The debug game must have at least one colonist.");

        async Task<(List<JsonNode?> Rows, int Total)> ListRoleAsync(string step, string role)
        {
            var rows = new List<JsonNode?>();
            int? offset = 0;
            var total = 0;
            while (offset.HasValue)
            {
                var reply = await context.CallGameToolAsync($"{step}_{offset.Value}", "rimworld/list_pawns", new { role, offset = offset.Value }, cancellationToken);
                context.EnsureSucceeded(reply, $"Listing pawns with role '{role}' from offset {offset.Value}");
                rows.AddRange(JsonNodeHelpers.ReadArray(reply.StructuredContent, "pawns"));
                total = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "total") ?? throw new InvalidOperationException("list_pawns must report page.total.");
                offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
            }

            if (rows.Count != total || rows.Any(row => JsonNodeHelpers.ReadString(row, "role") != role))
                throw new InvalidOperationException($"The role filter '{role}' must return only that role and page.total rows: {rows.Count} of {total}.");
            return (rows, total);
        }

        var all = await context.CallGameToolAsync("list_pawns.all", "rimworld/list_pawns", new { }, cancellationToken);
        context.EnsureSucceeded(all, "Listing every current-map pawn");
        if ((JsonNodeHelpers.ReadInt32(all.StructuredContent, "page", "total") ?? 0) < colonistNodes.Count)
            throw new InvalidOperationException($"list_pawns must list at least the {colonistNodes.Count} colonists: {all.StructuredContent?["page"]?.ToJsonString()}");

        // list_colonists lists colony slaves too, and list_pawns reports those as slave.
        var (colonistRows, colonistTotal) = await ListRoleAsync("list_pawns.role_colonist", "colonist");
        var (slaveRows, slaveTotal) = await ListRoleAsync("list_pawns.role_slave", "slave");
        // list_colonists lists spawned pawns. list_pawns also lists a colonist that a building holds, with heldBy.
        var spawnedColonistsAndSlaves = colonistRows.Concat(slaveRows).Count(row => JsonNodeHelpers.GetPath(row, "heldBy") == null);
        if (spawnedColonistsAndSlaves != colonistNodes.Count)
            throw new InvalidOperationException($"The spawned colonists plus slaves must equal the list_colonists count {colonistNodes.Count}: {spawnedColonistsAndSlaves} of {colonistTotal} and {slaveTotal}.");
        foreach (var colonist in colonistNodes)
        {
            var pawnId = ReadRequiredString(colonist, "pawnId");
            var row = colonistRows.Concat(slaveRows).FirstOrDefault(candidate => string.Equals(JsonNodeHelpers.ReadString(candidate, "pawnId"), pawnId, StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"list_pawns must list colonist '{pawnId}' as colonist or slave.");
            if (JsonNodeHelpers.ReadBoolean(row, "factionIsPlayer") != true || JsonNodeHelpers.ReadInt32(row, "position", "x") == null)
                throw new InvalidOperationException($"Colonist '{pawnId}' must have factionIsPlayer true and a position: {row?.ToJsonString()}");
            if (JsonNodeHelpers.ReadBoolean(row, "hostileToPlayer") != false)
                throw new InvalidOperationException($"Colonist '{pawnId}' must report hostileToPlayer false: {row?.ToJsonString()}");
        }

        var rowWithoutHostility = JsonNodeHelpers.ReadArray(all.StructuredContent, "pawns").FirstOrDefault(row => JsonNodeHelpers.ReadBoolean(row, "hostileToPlayer") == null);
        if (rowWithoutHostility != null)
            throw new InvalidOperationException($"Every list_pawns row must report hostileToPlayer: {rowWithoutHostility.ToJsonString()}");

        var mixedCase = await context.CallGameToolAsync("list_pawns.role_colonist_mixed_case", "rimworld/list_pawns", new { role = "Colonist" }, cancellationToken);
        context.EnsureSucceeded(mixedCase, "Listing pawns with role Colonist");
        if (JsonNodeHelpers.ReadInt32(mixedCase.StructuredContent, "page", "total") != colonistTotal)
            throw new InvalidOperationException($"The role filter must ignore case: {mixedCase.StructuredContent?["page"]?.ToJsonString()}");

        await ListRoleAsync("list_pawns.role_prisoner", "prisoner");

        var origin = ResolveColonistSearchOrigin(colonists.StructuredContent);
        var cell = await context.CallGameToolAsync("list_pawns.find_cell", "rimworld/find_random_cell_near", new
        {
            x = origin.X,
            z = origin.Z,
            startingSearchRadius = 3,
            maxSearchRadius = 15,
            requireStandable = true,
            requireNoImpassableThings = true
        }, cancellationToken);
        context.EnsureSucceeded(cell, "Finding a standable cell near the colonists");
        var spawn = await context.CallGameToolAsync("list_pawns.spawn_muffalo", "rimworld/spawn_thing", new
        {
            defName = "Muffalo",
            x = JsonNodeHelpers.ReadInt32(cell.StructuredContent, "cell", "x") ?? throw new InvalidOperationException("No cell x."),
            z = JsonNodeHelpers.ReadInt32(cell.StructuredContent, "cell", "z") ?? throw new InvalidOperationException("No cell z.")
        }, cancellationToken);
        context.EnsureSucceeded(spawn, "Spawning a Muffalo with rimworld/spawn_thing");
        var muffaloId = ReadRequiredString(spawn.StructuredContent, "thingId");

        var (animalRows, _) = await ListRoleAsync("list_pawns.role_animal", "animal");
        var muffalo = animalRows.FirstOrDefault(row => string.Equals(JsonNodeHelpers.ReadString(row, "pawnId"), muffaloId, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"The animal filter must list the spawned Muffalo '{muffaloId}'.");
        if (string.IsNullOrEmpty(JsonNodeHelpers.ReadString(muffalo, "name")) || JsonNodeHelpers.ReadString(muffalo, "kindDef") != "Muffalo")
            throw new InvalidOperationException($"The Muffalo row must have a name and kindDef Muffalo: {muffalo.ToJsonString()}");

        var unknown = await context.CallGameToolAsync("list_pawns.role_unknown", "rimworld/list_pawns", new { role = "wizard" }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "list_pawns.attention_role_unknown", "Listing pawns with an unknown role", cancellationToken);
        if (JsonNodeHelpers.ReadBoolean(unknown.StructuredContent, "success") != false
            || (JsonNodeHelpers.ReadString(unknown.StructuredContent, "message") ?? string.Empty).Contains("colonist, prisoner, slave, animal, mech, hostile or other", StringComparison.Ordinal) == false)
            throw new InvalidOperationException($"An unknown role must fail and name the valid roles: {unknown.StructuredContent?.ToJsonString()}");

        await RunListPawnsHostilityAsync(context, origin, muffaloId, cancellationToken);
    }

    // A prisoner, a prison break, a manhunter and visitors. The game is paused, so the pawns stay where the checks expect them.
    private static async Task RunListPawnsHostilityAsync(SmokeScenarioContext context, (int X, int Z) origin, string muffaloId, CancellationToken cancellationToken)
    {
        var state = await context.CallGameToolAsync("list_pawns.state", "rimworld/list_pawns", new { role = "colonist" }, cancellationToken);
        context.EnsureSucceeded(state, "Reading the pause state");
        var wasPaused = JsonNodeHelpers.ReadBoolean(state.StructuredContent, "state", "paused") == true;
        var pause = await context.CallGameToolAsync("list_pawns.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing the game");

        var spawned = new List<string> { muffaloId };
        var stepIndex = 0;
        string Step(string name) => $"list_pawns.{name}_{++stepIndex}";

        async Task<Dictionary<string, JsonNode?>> RowsAsync()
        {
            var rows = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            int? offset = 0;
            while (offset.HasValue)
            {
                var reply = await context.CallGameToolAsync(Step("rows"), "rimworld/list_pawns", new { offset = offset.Value }, cancellationToken);
                context.EnsureSucceeded(reply, $"Listing current-map pawns from offset {offset.Value}");
                foreach (var row in JsonNodeHelpers.ReadArray(reply.StructuredContent, "pawns"))
                    rows[ReadRequiredString(row, "pawnId")] = row;
                offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
            }

            return rows;
        }

        static void ExpectRow(JsonNode? row, string role, bool hostileToPlayer, string pawn)
        {
            if (JsonNodeHelpers.ReadString(row, "role") != role || JsonNodeHelpers.ReadBoolean(row, "hostileToPlayer") != hostileToPlayer)
                throw new InvalidOperationException($"{pawn} must have role {role} and hostileToPlayer {hostileToPlayer}: {row?.ToJsonString()}");
        }

        async Task<string> SpawnBuildingAsync(string defName, int x, int z)
        {
            var spawn = await context.CallGameToolAsync(Step($"spawn_{defName}"), "rimworld/spawn_thing", new { defName, x, z }, cancellationToken);
            context.EnsureSucceeded(spawn, $"Spawning '{defName}' with rimworld/spawn_thing");
            await AssertNoOpenAttentionAsync(context, Step($"attention_{defName}"), $"Spawning '{defName}'", cancellationToken);
            // The building needs a material and the player's faction. Colonists, prisoners and the debug actions use only player beds.
            if (string.IsNullOrEmpty(JsonNodeHelpers.ReadString(spawn.StructuredContent, "stuff")) || JsonNodeHelpers.ReadBoolean(spawn.StructuredContent, "factionIsPlayer") != true)
                throw new InvalidOperationException($"A spawned {defName} must have a stuff and belong to the player: {spawn.StructuredContent?.ToJsonString()}");
            var thingId = ReadRequiredString(spawn.StructuredContent, "thingId");
            spawned.Add(thingId);
            return thingId;
        }

        async Task PawnActionAsync(string pawnId, string path)
        {
            var execution = await context.CallGameToolAsync(Step("debug_action"), "rimworld/execute_debug_action", new { path, pawnId }, cancellationToken);
            context.EnsureSucceeded(execution, $"Running the debug action '{path}' on pawn '{pawnId}'");
        }

        (int X, int Z)? corner = null;
        try
        {
            // A prison cell needs a closed room. The game refuses prisoner beds outdoors, and a prison break needs a door to an exit.
            var occupied = (await RowsAsync()).Values
                .Select(row => CellKey(JsonNodeHelpers.ReadInt32(row, "position", "x") ?? -1, JsonNodeHelpers.ReadInt32(row, "position", "z") ?? -1))
                .ToHashSet(StringComparer.Ordinal);
            for (var attempt = 0; attempt < 20 && corner == null; attempt++)
            {
                var found = await context.CallGameToolAsync(Step("find_room_cell"), "rimworld/find_random_cell_near", new
                {
                    x = origin.X,
                    z = origin.Z,
                    startingSearchRadius = 6,
                    maxSearchRadius = 30,
                    width = 3,
                    height = 4,
                    requireStandable = true,
                    requireNoImpassableThings = true
                }, cancellationToken);
                context.EnsureSucceeded(found, "Finding a free 3 by 4 footprint near the colonists");
                var cells = JsonNodeHelpers.ReadArray(found.StructuredContent, "footprint", "cells")
                    .Select(cell => CellKey(JsonNodeHelpers.ReadInt32(cell, "x") ?? -1, JsonNodeHelpers.ReadInt32(cell, "z") ?? -1));
                if (cells.Any(occupied.Contains) == false)
                    corner = (JsonNodeHelpers.ReadInt32(found.StructuredContent, "footprint", "origin", "x") ?? throw new InvalidOperationException("No footprint x."),
                        JsonNodeHelpers.ReadInt32(found.StructuredContent, "footprint", "origin", "z") ?? throw new InvalidOperationException("No footprint z."));
            }

            var (left, bottom) = corner ?? throw new InvalidOperationException("Could not find a free 3 by 4 footprint near the colonists.");
            for (var x = left; x < left + 3; x++)
            {
                for (var z = bottom; z < bottom + 4; z++)
                {
                    if (x == left + 1 && z == bottom)
                        await SpawnBuildingAsync("Door", x, z);
                    else if (x == left || x == left + 2 || z == bottom || z == bottom + 3)
                        await SpawnBuildingAsync("Wall", x, z);
                }
            }

            // The Dead Calm gene stops a prisoner from ever breaking out, so a random prisoner can need a replacement.
            string? prisonerId = null;
            for (var attempt = 0; attempt < 4 && prisonerId == null; attempt++)
            {
                var bedId = await SpawnBuildingAsync("Bed", left + 1, bottom + 1);
                var click = await context.CallGameToolAsync(Step("select_bed"), "rimworld/click_cell", new { x = left + 1, z = bottom + 1 }, cancellationToken);
                context.EnsureSucceeded(click, "Selecting the bed");
                var gizmos = await context.CallGameToolAsync(Step("bed_gizmos"), "rimworld/list_selected_gizmos", new { }, cancellationToken);
                context.EnsureSucceeded(gizmos, "Listing the bed gizmos");
                // With Ideology, the bed has a menu for colonists, prisoners and slaves. Without it, a For prisoners toggle.
                var bedGizmos = JsonNodeHelpers.ReadArray(gizmos.StructuredContent, "gizmos");
                var ownerType = bedGizmos.FirstOrDefault(gizmo => JsonNodeHelpers.ReadString(gizmo, "gizmoType") == "Verse.Command_SetBedOwnerType");
                var prisonerToggle = bedGizmos.FirstOrDefault(gizmo => JsonNodeHelpers.ReadString(gizmo, "gizmoType") == "Verse.Command_Toggle" && JsonNodeHelpers.ReadString(gizmo, "label") == "For prisoners");
                var bedGizmo = ownerType ?? prisonerToggle
                    ?? throw new InvalidOperationException($"The selected bed '{bedId}' must have a bed owner type gizmo or a For prisoners toggle: {gizmos.StructuredContent?.ToJsonString()}");
                var open = await context.CallGameToolAsync(Step("bed_owner_type"), "rimworld/execute_gizmo", new { gizmoId = ReadRequiredString(bedGizmo, "id") }, cancellationToken);
                context.EnsureSucceeded(open, "Setting the bed for prisoners with its gizmo");
                if (ownerType != null)
                {
                    var choose = await context.CallGameToolAsync(Step("for_prisoners"), "rimworld/execute_context_menu_option", new { label = "For prisoners" }, cancellationToken);
                    context.EnsureSucceeded(choose, "Choosing For prisoners in the bed owner type menu");
                }

                var before = (await RowsAsync()).Keys.ToHashSet(StringComparer.Ordinal);
                var add = await context.CallGameToolAsync(Step("add_prisoner"), "rimworld/execute_debug_action", new { path = "Actions\\Add Prisoner" }, cancellationToken);
                context.EnsureSucceeded(add, "Adding a prisoner with the Add Prisoner debug action");
                var newRows = (await RowsAsync()).Where(pair => before.Contains(pair.Key) == false).ToList();
                if (newRows.Count != 1)
                    throw new InvalidOperationException($"The Add Prisoner debug action must add exactly one pawn to the prison bed, not {newRows.Count}.");
                var candidateId = newRows[0].Key;
                spawned.Add(candidateId);
                ExpectRow(newRows[0].Value, "prisoner", false, "The new prisoner");
                if (JsonNodeHelpers.ReadBoolean(newRows[0].Value, "factionIsPlayer") != false)
                    throw new InvalidOperationException($"A prisoner must not belong to the player: {newRows[0].Value?.ToJsonString()}");

                var details = await context.CallGameToolAsync(Step("prisoner_details"), "rimworld/get_pawn_details", new { pawnId = candidateId }, cancellationToken);
                context.EnsureSucceeded(details, "Reading the prisoner details");
                if (JsonNodeHelpers.ReadArray(details.StructuredContent, "workPriorities").Count == 0)
                    throw new InvalidOperationException($"A prisoner has work settings, so get_pawn_details must list its work priorities: {details.StructuredContent?.ToJsonString()}");

                var summary = await context.CallGameToolAsync(Step("map_summary"), "rimworld/get_map_summary", new { }, cancellationToken);
                context.EnsureSucceeded(summary, "Reading the map summary");
                var prisoners = (await RowsAsync()).Values.Count(row => JsonNodeHelpers.ReadString(row, "role") == "prisoner");
                if (JsonNodeHelpers.ReadInt32(summary.StructuredContent, "pawnCounts", "prisoners") != prisoners)
                    throw new InvalidOperationException($"pawnCounts.prisoners must equal the {prisoners} prisoners of list_pawns: {summary.StructuredContent?["pawnCounts"]?.ToJsonString()}");

                await PawnActionAsync(candidateId, "Actions\\T: Start Prison Break");
                var row = (await RowsAsync()).TryGetValue(candidateId, out var found) ? found : throw new InvalidOperationException($"list_pawns must list the prisoner '{candidateId}'.");
                if (JsonNodeHelpers.ReadBoolean(row, "hostileToPlayer") == true)
                {
                    ExpectRow(row, "prisoner", true, "The prisoner in a prison break");
                    prisonerId = candidateId;
                    continue;
                }

                // The cell also holds the bed, so destroying the prisoner destroys the bed too.
                context.Note($"The prisoner '{candidateId}' did not start a prison break. A gene can prevent it. Trying another prisoner.");
                var destroy = await context.CallGameToolAsync(Step("destroy_prisoner"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId = candidateId }, cancellationToken);
                context.EnsureSucceeded(destroy, "Destroying the prisoner and the bed");
                spawned.Remove(candidateId);
                spawned.Remove(bedId);
            }

            if (prisonerId == null)
                throw new InvalidOperationException("None of four prisoners started a prison break.");

            // A manhunter animal is hostile.
            await PawnActionAsync(muffaloId, "Actions\\Mental state...\\Manhunter");
            ExpectRow((await RowsAsync()).TryGetValue(muffaloId, out var muffalo) ? muffalo : null, "hostile", true, "The manhunter Muffalo");

            // Visitors have role other.
            var beforeVisit = (await RowsAsync()).Keys.ToHashSet(StringComparer.Ordinal);
            var visit = await context.CallGameToolAsync(Step("visitors"), "rimworld/execute_debug_action", new { path = "Actions\\Do incident\\VisitorGroup" }, cancellationToken);
            context.EnsureSucceeded(visit, "Running the VisitorGroup incident");
            var visitors = (await RowsAsync()).Where(pair => beforeVisit.Contains(pair.Key) == false).ToList();
            // Destroying a faction leader skips the game's leader succession, and the next load of a save then logs
            // an error. So a visiting leader stays and leaves with the group.
            foreach (var (visitorId, _) in visitors)
            {
                var visitorDetails = await context.CallGameToolAsync(Step("visitor_details"), "rimworld/get_pawn_details", new { pawnId = visitorId }, cancellationToken);
                if (JsonNodeHelpers.ReadBoolean(visitorDetails.StructuredContent, "identity", "factionLeader") == true)
                    context.Note($"The visitor '{visitorId}' leads its faction, so the cleanup leaves it.");
                else
                    spawned.Add(visitorId);
            }
            var humanVisitors = visitors.Where(pair => JsonNodeHelpers.ReadString(pair.Value, "role") != "animal").ToList();
            if (humanVisitors.Count == 0)
                throw new InvalidOperationException("The VisitorGroup incident must bring at least one visitor.");
            foreach (var (_, visitor) in humanVisitors)
            {
                ExpectRow(visitor, "other", false, "A visitor");
                if (JsonNodeHelpers.ReadBoolean(visitor, "factionIsPlayer") != false)
                    throw new InvalidOperationException($"A visitor must not belong to the player: {visitor?.ToJsonString()}");
            }
        }
        finally
        {
            try
            {
                // T: Destroy destroys every thing on the target cell, so a thing can already be gone with an earlier one.
                foreach (var thingId in spawned)
                    await context.CallGameToolAsync(Step("destroy"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId }, cancellationToken);

                var leftPawns = (await RowsAsync()).Keys.Where(spawned.Contains).ToList();
                if (leftPawns.Count > 0)
                    context.Note($"Spawned pawns are still on the map: {string.Join(", ", leftPawns)}");
                if (corner.HasValue)
                {
                    var (left, bottom) = corner.Value;
                    var cells = await context.CallGameToolAsync(Step("room_cells"), "rimworld/get_cells_info", new { x = left, z = bottom, width = 3, height = 4 }, cancellationToken);
                    var leftThings = JsonNodeHelpers.ReadArray(cells.StructuredContent, "cells")
                        .SelectMany(cell => JsonNodeHelpers.ReadArray(cell, "things"))
                        .Select(thing => JsonNodeHelpers.ReadString(thing, "defName"))
                        .Where(defName => defName is "Wall" or "Door" or "Bed")
                        .ToList();
                    if (leftThings.Count > 0)
                        context.Note($"Spawned buildings are still on the map: {string.Join(", ", leftThings)}");
                }

                await context.CallGameToolAsync("list_pawns.restore_pause", "rimworld/pause_game", new { pause = wasPaused }, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                context.Note($"The cleanup failed: {exception.Message}");
            }
        }
    }

    private static async Task RunListBuildingsAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("list_buildings.wait_for_long_event_idle", cancellationToken);

        var designatorState = await context.CallGameToolAsync("list_buildings.get_designator_state", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(designatorState, "Reading the architect state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(designatorState.StructuredContent, "godMode") == true;
        try
        {
            var categories = await context.CallGameToolAsync("list_buildings.list_categories", "rimworld/list_architect_categories", new { includeHidden = false, includeEmpty = false }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories");
            var structureCategoryId = ResolveArchitectCategoryId(JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories"), "Structure");
            var designators = await context.CallGameToolAsync("list_buildings.list_designators", "rimworld/list_architect_designators", new { categoryId = structureCategoryId, includeHidden = false }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing structure designators");
            var wallDesignatorId = ResolveArchitectBuildDesignatorId(JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators"), "Wall");
            var colonists = await context.CallGameToolAsync("list_buildings.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists");

            async Task<int> CountBuildingsAsync(string step, object arguments)
            {
                var reply = await context.CallGameToolAsync(step, "rimworld/list_buildings", arguments, cancellationToken);
                context.EnsureSucceeded(reply, $"Listing buildings for step {step}");
                return JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "total") ?? throw new InvalidOperationException($"list_buildings must report page.total: {reply.StructuredContent?.ToJsonString()}");
            }

            async Task<JsonNode?> FindBuildingRowAsync(string step, string defName, int x, int z)
            {
                int? offset = 0;
                while (offset.HasValue)
                {
                    var reply = await context.CallGameToolAsync($"{step}_{offset.Value}", "rimworld/list_buildings", new { defName, offset = offset.Value }, cancellationToken);
                    context.EnsureSucceeded(reply, $"Listing {defName} buildings from offset {offset.Value}");
                    var row = JsonNodeHelpers.ReadArray(reply.StructuredContent, "buildings").FirstOrDefault(candidate => IsBuildingAt(candidate, x, z));
                    if (row != null)
                        return row;
                    offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
                }

                return null;
            }

            var blockedCells = new HashSet<string>(StringComparer.Ordinal);
            await EnsureGodModeAsync(context, "list_buildings.disable_god_mode", false, cancellationToken);
            var blueprintCell = await FindAcceptedArchitectPlacementCellAsync(context, "list_buildings.find_blueprint_cell", wallDesignatorId, colonists.StructuredContent, blockedCells, cancellationToken);
            blockedCells.Add(CellKey(blueprintCell.X, blueprintCell.Z));
            var blueprint = await context.CallGameToolAsync("list_buildings.place_blueprint", "rimworld/apply_architect_designator", new { designatorId = wallDesignatorId, x = blueprintCell.X, z = blueprintCell.Z, keepSelected = false }, cancellationToken);
            context.EnsureSucceeded(blueprint, "Placing a wall blueprint with god mode off");

            // A wall blueprint is the Blueprint_Wall thing. It is not a building, so the list must not have it.
            if (await CountBuildingsAsync("list_buildings.blueprints", new { defName = "Blueprint_Wall" }) != 0)
                throw new InvalidOperationException("A wall blueprint must not be listed as a building.");
            var before = await CountBuildingsAsync("list_buildings.walls_before", new { defName = "Wall" });

            await EnsureGodModeAsync(context, "list_buildings.enable_god_mode", true, cancellationToken);
            var wallCell = await FindAcceptedArchitectPlacementCellAsync(context, "list_buildings.find_wall_cell", wallDesignatorId, colonists.StructuredContent, blockedCells, cancellationToken);
            var wall = await context.CallGameToolAsync("list_buildings.place_wall", "rimworld/apply_architect_designator", new { designatorId = wallDesignatorId, x = wallCell.X, z = wallCell.Z, keepSelected = false }, cancellationToken);
            context.EnsureSucceeded(wall, "Placing a wall with god mode");

            var after = await CountBuildingsAsync("list_buildings.walls_after", new { defName = "Wall" });
            if (after != before + 1)
                throw new InvalidOperationException($"The wall count must grow from {before} to {before + 1}: {after}");
            var row = await FindBuildingRowAsync("list_buildings.find_wall_row", "Wall", wallCell.X, wallCell.Z)
                ?? throw new InvalidOperationException($"list_buildings must list the wall at ({wallCell.X}, {wallCell.Z}).");
            var hitPoints = JsonNodeHelpers.ReadInt32(row, "hitPoints") ?? 0;
            if (JsonNodeHelpers.ReadString(row, "defName") != "Wall"
                || JsonNodeHelpers.ReadBoolean(row, "factionIsPlayer") != true
                || hitPoints <= 0
                || (JsonNodeHelpers.ReadInt32(row, "maxHitPoints") ?? 0) < hitPoints
                || JsonNodeHelpers.ReadInt32(row, "occupiedRect", "x") != wallCell.X
                || JsonNodeHelpers.ReadInt32(row, "occupiedRect", "z") != wallCell.Z
                || JsonNodeHelpers.ReadInt32(row, "occupiedRect", "width") != 1
                || JsonNodeHelpers.ReadInt32(row, "occupiedRect", "height") != 1)
                throw new InvalidOperationException($"The wall row must have defName Wall, factionIsPlayer true, hit points and a 1x1 occupiedRect at its cell: {row.ToJsonString()}");

            // A bed is 1x2. Rotated east, it covers two cells along x, so occupiedRect must follow the rotation.
            var furniture = await context.CallGameToolAsync("list_buildings.list_furniture", "rimworld/list_architect_designators", new { categoryId = ResolveArchitectCategoryId(JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories"), "Furniture"), includeHidden = false }, cancellationToken);
            context.EnsureSucceeded(furniture, "Listing furniture designators");
            var bedDesignatorId = ResolveArchitectBuildDesignatorId(JsonNodeHelpers.ReadArray(furniture.StructuredContent, "designators"), "Bed");
            var bedArea = await FindAcceptedArchitectPlacementCellAsync(context, "list_buildings.find_bed_area", bedDesignatorId, colonists.StructuredContent, blockedCells, cancellationToken, width: 3, height: 3);
            var bedCell = (X: bedArea.X + 1, Z: bedArea.Z + 1);
            var bed = await context.CallGameToolAsync("list_buildings.place_bed", "rimworld/apply_architect_designator", new { designatorId = bedDesignatorId, x = bedCell.X, z = bedCell.Z, rotation = "east", keepSelected = false }, cancellationToken);
            context.EnsureSucceeded(bed, "Placing a bed rotated east with god mode");
            var bedRow = await FindBuildingRowAsync("list_buildings.find_bed_row", "Bed", bedCell.X, bedCell.Z)
                ?? throw new InvalidOperationException($"list_buildings must list the bed at ({bedCell.X}, {bedCell.Z}).");
            var bedRectX = JsonNodeHelpers.ReadInt32(bedRow, "occupiedRect", "x") ?? int.MinValue;
            var bedRectZ = JsonNodeHelpers.ReadInt32(bedRow, "occupiedRect", "z") ?? int.MinValue;
            if (JsonNodeHelpers.ReadString(bedRow, "rotation") != "east"
                || JsonNodeHelpers.ReadInt32(bedRow, "occupiedRect", "width") != 2
                || JsonNodeHelpers.ReadInt32(bedRow, "occupiedRect", "height") != 1
                || bedCell.X < bedRectX || bedCell.X > bedRectX + 1 || bedCell.Z != bedRectZ)
                throw new InvalidOperationException($"The bed rotated east must have a 2x1 occupiedRect that holds its position: {bedRow.ToJsonString()}");

            var structureCount = await CountBuildingsAsync("list_buildings.category_structure", new { category = "Structure" });
            var structureIdCount = await CountBuildingsAsync("list_buildings.category_structure_id", new { category = structureCategoryId });
            if (structureCount < after || structureCount != structureIdCount)
                throw new InvalidOperationException($"The Structure category must hold at least the {after} walls and accept the category id: {structureCount} and {structureIdCount}.");

            var total = await CountBuildingsAsync("list_buildings.all", new { });
            var playerOnly = await context.CallGameToolAsync("list_buildings.player_only", "rimworld/list_buildings", new { playerOnly = true }, cancellationToken);
            context.EnsureSucceeded(playerOnly, "Listing the player's buildings");
            if ((JsonNodeHelpers.ReadInt32(playerOnly.StructuredContent, "page", "total") ?? -1) > total
                || JsonNodeHelpers.ReadArray(playerOnly.StructuredContent, "buildings").Any(candidate => JsonNodeHelpers.ReadBoolean(candidate, "factionIsPlayer") != true))
                throw new InvalidOperationException("playerOnly must list only the player's buildings and no more than every building.");

            var pastEnd = await context.CallGameToolAsync("list_buildings.offset_past_end", "rimworld/list_buildings", new { offset = 100000 }, cancellationToken);
            context.EnsureSucceeded(pastEnd, "Listing buildings with an offset past the end");
            if (JsonNodeHelpers.ReadInt32(pastEnd.StructuredContent, "page", "returned") != 0
                || JsonNodeHelpers.ReadInt32(pastEnd.StructuredContent, "page", "total") != total
                || JsonNodeHelpers.ReadInt32(pastEnd.StructuredContent, "page", "nextOffset") != null)
                throw new InvalidOperationException($"An offset past the end must return no rows, the total and no nextOffset: {pastEnd.StructuredContent?["page"]?.ToJsonString()}");

            // A typo must not look like an empty map.
            foreach (var (step, arguments) in new (string, object)[] { ("unknown_category", new { category = "NoSuchCategory" }), ("unknown_def", new { defName = "NoSuchThingDef" }) })
            {
                var unknown = await context.CallGameToolAsync($"list_buildings.{step}", "rimworld/list_buildings", arguments, cancellationToken);
                await AssertNoOpenAttentionAsync(context, $"list_buildings.attention_{step}", $"Listing buildings for {step}", cancellationToken);
                if (JsonNodeHelpers.ReadBoolean(unknown.StructuredContent, "success") != false || string.IsNullOrEmpty(JsonNodeHelpers.ReadString(unknown.StructuredContent, "message")))
                    throw new InvalidOperationException($"list_buildings must fail with a message for {step}: {unknown.StructuredContent?.ToJsonString()}");
            }
        }
        finally
        {
            await EnsureGodModeAsync(context, "list_buildings.restore_god_mode", originalGodMode, cancellationToken);
        }
    }

    private static bool IsBuildingAt(JsonNode? row, int x, int z)
    {
        return JsonNodeHelpers.ReadInt32(row, "position", "x") == x && JsonNodeHelpers.ReadInt32(row, "position", "z") == z;
    }

    private static async Task RunDoorStateAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("door_state.wait_for_long_event_idle", cancellationToken);

        var state = await context.CallGameToolAsync("door_state.state", "rimworld/list_pawns", new { role = "colonist" }, cancellationToken);
        context.EnsureSucceeded(state, "Reading the pause state");
        var wasPaused = JsonNodeHelpers.ReadBoolean(state.StructuredContent, "state", "paused") == true;
        var colonists = await context.CallGameToolAsync("door_state.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        var colonistNodes = JsonNodeHelpers.ReadArray(colonists.StructuredContent, "colonists");
        // The game does not draft a downed colonist.
        var colonist = colonistNodes.FirstOrDefault(candidate => JsonNodeHelpers.ReadBoolean(candidate, "downed") != true)
            ?? throw new InvalidOperationException("The door scenario needs a current-map colonist who is not downed.");
        var colonistId = ReadRequiredString(colonist, "pawnId");
        var colonistName = ReadRequiredString(colonist, "name");
        var home = (X: JsonNodeHelpers.ReadInt32(colonist, "position", "x") ?? throw new InvalidOperationException("The colonist has no x position."),
            Z: JsonNodeHelpers.ReadInt32(colonist, "position", "z") ?? throw new InvalidOperationException("The colonist has no z position."));

        var stepIndex = 0;
        string Step(string name) => $"door_state.{name}_{++stepIndex}";
        var spawned = new List<string>();
        string? doorId = null;
        (int X, int Z) doorCell = default;
        var drafted = false;

        async Task<bool> AnyPawnAtAsync((int X, int Z) cell)
        {
            int? offset = 0;
            while (offset.HasValue)
            {
                var reply = await context.CallGameToolAsync(Step("pawn_cells"), "rimworld/list_pawns", new { offset = offset.Value }, cancellationToken);
                context.EnsureSucceeded(reply, $"Listing current-map pawns from offset {offset.Value}");
                if (JsonNodeHelpers.ReadArray(reply.StructuredContent, "pawns").Any(row => JsonNodeHelpers.ReadInt32(row, "position", "x") == cell.X && JsonNodeHelpers.ReadInt32(row, "position", "z") == cell.Z))
                    return true;
                offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
            }

            return false;
        }

        async Task<(int X, int Z)> ColonistCellAsync()
        {
            var reply = await context.CallGameToolAsync(Step("colonist_cell"), "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
            context.EnsureSucceeded(reply, "Reading the colonist position");
            var row = JsonNodeHelpers.ReadArray(reply.StructuredContent, "colonists").FirstOrDefault(candidate => JsonNodeHelpers.ReadString(candidate, "pawnId") == colonistId)
                ?? throw new InvalidOperationException($"list_colonists must still list colonist '{colonistId}'.");
            return (JsonNodeHelpers.ReadInt32(row, "position", "x") ?? int.MinValue, JsonNodeHelpers.ReadInt32(row, "position", "z") ?? int.MinValue);
        }

        try
        {
            var pause = await context.CallGameToolAsync("door_state.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
            context.EnsureSucceeded(pause, "Pausing the game");

            // The spawned things must not share a cell with a pawn or with each other.
            var taken = colonistNodes
                .Select(node => CellKey(JsonNodeHelpers.ReadInt32(node, "position", "x") ?? int.MinValue, JsonNodeHelpers.ReadInt32(node, "position", "z") ?? int.MinValue))
                .ToHashSet(StringComparer.Ordinal);
            async Task<(int X, int Z)> FreeCellAsync(string name)
            {
                for (var attempt = 0; attempt < 20; attempt++)
                {
                    var found = await context.CallGameToolAsync(Step(name), "rimworld/find_random_cell_near", new
                    {
                        x = home.X,
                        z = home.Z,
                        startingSearchRadius = 3,
                        maxSearchRadius = 12,
                        requireStandable = true,
                        requireNotFogged = true,
                        requireNoImpassableThings = true,
                        reachablePawnId = colonistId
                    }, cancellationToken);
                    context.EnsureSucceeded(found, $"Finding a standable cell for the {name}");
                    var cell = (X: JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "x") ?? throw new InvalidOperationException("The cell search returned no x."),
                        Z: JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "z") ?? throw new InvalidOperationException("The cell search returned no z."));
                    // An item, a pawn or a corpse in the cell holds a new door open, so the cell may hold only plants and filth.
                    var clear = JsonNodeHelpers.ReadArray(found.StructuredContent, "cellInfo", "things")
                        .All(thing => JsonNodeHelpers.ReadString(thing, "className") is "RimWorld.Plant" or "RimWorld.Filth");
                    if (clear && taken.Add(CellKey(cell.X, cell.Z)))
                        return cell;
                }

                throw new InvalidOperationException($"Could not find a free standable cell for the {name}.");
            }

            async Task<string> SpawnAsync(string defName, (int X, int Z) cell)
            {
                var spawn = await context.CallGameToolAsync(Step($"spawn_{defName}"), "rimworld/spawn_thing", new { defName, x = cell.X, z = cell.Z }, cancellationToken);
                context.EnsureSucceeded(spawn, $"Spawning '{defName}' with rimworld/spawn_thing");
                await AssertNoOpenAttentionAsync(context, Step($"attention_{defName}"), $"Spawning '{defName}'", cancellationToken);
                var thingId = ReadRequiredString(spawn.StructuredContent, "thingId");
                spawned.Add(thingId);
                return thingId;
            }

            doorCell = await FreeCellAsync("door_cell");
            var wallCell = await FreeCellAsync("wall_cell");
            var muffaloCell = await FreeCellAsync("muffalo_cell");
            var itemCell = await FreeCellAsync("item_cell");
            await SpawnAsync("Steel", itemCell);
            doorId = await SpawnAsync("Door", doorCell);
            await SpawnAsync("Wall", wallCell);
            // A Muffalo is a roaming animal. Of the vanilla doors, only an animal flap opens for a roaming animal.
            var muffaloId = await SpawnAsync("Muffalo", muffaloCell);

            async Task<JsonNode> RowAsync(string name, string defName, (int X, int Z) cell, string? pawnId = null, string? pawnName = null)
            {
                int? offset = 0;
                while (offset.HasValue)
                {
                    // The harness sends a null argument as JSON null, so the request names only the pawn parameter in use.
                    var arguments = new Dictionary<string, object> { ["defName"] = defName, ["offset"] = offset.Value };
                    if (pawnId != null)
                        arguments["pawnId"] = pawnId;
                    if (pawnName != null)
                        arguments["pawnName"] = pawnName;
                    var reply = await context.CallGameToolAsync(Step(name), "rimworld/list_buildings", arguments, cancellationToken);
                    context.EnsureSucceeded(reply, $"Listing {defName} buildings for {name}");
                    var row = JsonNodeHelpers.ReadArray(reply.StructuredContent, "buildings").FirstOrDefault(candidate => IsBuildingAt(candidate, cell.X, cell.Z));
                    if (row != null)
                        return row;
                    offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
                }

                throw new InvalidOperationException($"list_buildings must list the {defName} at ({cell.X}, {cell.Z}) for {name}.");
            }

            static void ExpectDoor(JsonNode row, bool open, bool holdOpen, bool freePassage, bool forbidden, bool? pawnCanOpen, string when)
            {
                if (JsonNodeHelpers.ReadBoolean(row, "door", "open") != open
                    || JsonNodeHelpers.ReadBoolean(row, "door", "holdOpen") != holdOpen
                    || JsonNodeHelpers.ReadBoolean(row, "door", "freePassage") != freePassage
                    || JsonNodeHelpers.ReadBoolean(row, "forbidden") != forbidden
                    || JsonNodeHelpers.ReadBoolean(row, "door", "pawnCanOpen") != pawnCanOpen
                    || (pawnCanOpen == null && JsonNodeHelpers.GetPath(row, "door", "pawnCanOpen") != null))
                    throw new InvalidOperationException($"{when}, the door must have open {open}, holdOpen {holdOpen}, freePassage {freePassage}, forbidden {forbidden} and pawnCanOpen {pawnCanOpen?.ToString() ?? "omitted"}: {row.ToJsonString()}");
            }

            ExpectDoor(await RowAsync("door_spawned", "Door", doorCell), false, false, false, false, null, "After the spawn");
            var wallRow = await RowAsync("wall_row", "Wall", wallCell);
            if (JsonNodeHelpers.GetPath(wallRow, "door") != null || JsonNodeHelpers.GetPath(wallRow, "forbidden") != null)
                throw new InvalidOperationException($"A wall is not a door and cannot be forbidden, so its row must not have door or forbidden: {wallRow.ToJsonString()}");

            ExpectDoor(await RowAsync("door_colonist_id", "Door", doorCell, pawnId: colonistId), false, false, false, false, true, "For the colonist by id");
            ExpectDoor(await RowAsync("door_colonist_name", "Door", doorCell, pawnName: colonistName), false, false, false, false, true, "For the colonist by name");
            ExpectDoor(await RowAsync("door_muffalo", "Door", doorCell, pawnId: muffaloId), false, false, false, false, false, "For the Muffalo");
            // No tick has run since the spawn, so the Muffalo is still alone in its cell. T: Destroy clears the whole cell.
            var destroyMuffalo = await context.CallGameToolAsync(Step("destroy_muffalo"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId = muffaloId }, cancellationToken);
            context.EnsureSucceeded(destroyMuffalo, "Destroying the Muffalo");
            spawned.Remove(muffaloId);

            // An unknown pawn must not look like a pawn that cannot open the door.
            var unknown = await context.CallGameToolAsync(Step("unknown_pawn"), "rimworld/list_buildings", new { defName = "Door", pawnId = "NoSuchPawn" }, cancellationToken);
            await AssertNoOpenAttentionAsync(context, Step("attention_unknown_pawn"), "Listing doors for an unknown pawn", cancellationToken);
            if (JsonNodeHelpers.ReadBoolean(unknown.StructuredContent, "success") != false || string.IsNullOrEmpty(JsonNodeHelpers.ReadString(unknown.StructuredContent, "message")))
                throw new InvalidOperationException($"list_buildings must fail with a message for an unknown pawn: {unknown.StructuredContent?.ToJsonString()}");

            async Task JumpCameraAsync((int X, int Z) cell)
            {
                var jump = await context.CallGameToolAsync(Step("jump_camera"), "rimworld/jump_camera_to_cell", new { x = cell.X, z = cell.Z }, cancellationToken);
                context.EnsureSucceeded(jump, $"Centering the camera on ({cell.X}, {cell.Z})");
            }

            async Task ToggleDoorAsync(string label)
            {
                await JumpCameraAsync(doorCell);
                // A click on a selected thing selects the next object in the cell, such as a zone. So the click starts from no selection.
                var clearSelection = await context.CallGameToolAsync(Step("clear_selection"), "rimworld/clear_selection", new { }, cancellationToken);
                context.EnsureSucceeded(clearSelection, "Clearing the selection before the door click");
                var click = await context.CallGameToolAsync(Step("select_door"), "rimworld/click_cell", new { x = doorCell.X, z = doorCell.Z }, cancellationToken);
                context.EnsureSucceeded(click, "Selecting the door");
                var selected = JsonNodeHelpers.ReadArray(click.StructuredContent, "selectionAfter", "selectedObjects").Select(item => JsonNodeHelpers.ReadString(item, "id")).ToList();
                if (selected.Contains(doorId) == false)
                    throw new InvalidOperationException($"Clicking the door cell must select door '{doorId}'. Selected: [{string.Join(", ", selected)}].");
                var gizmos = await context.CallGameToolAsync(Step("door_gizmos"), "rimworld/list_selected_gizmos", new { }, cancellationToken);
                context.EnsureSucceeded(gizmos, "Listing the door gizmos");
                var gizmo = JsonNodeHelpers.ReadArray(gizmos.StructuredContent, "gizmos")
                    .FirstOrDefault(candidate => JsonNodeHelpers.ReadString(candidate, "gizmoType") == "Verse.Command_Toggle" && JsonNodeHelpers.ReadString(candidate, "label") == label)
                    ?? throw new InvalidOperationException($"The selected door must have a {label} toggle: {gizmos.StructuredContent?.ToJsonString()}");
                var execute = await context.CallGameToolAsync(Step("execute_toggle"), "rimworld/execute_gizmo", new { gizmoId = ReadRequiredString(gizmo, "id") }, cancellationToken);
                context.EnsureSucceeded(execute, $"Clicking the {label} toggle of the door");
            }

            // Hold open keeps an open door open. It does not open a shut door.
            await ToggleDoorAsync("Hold open");
            ExpectDoor(await RowAsync("door_hold_open", "Door", doorCell), false, true, false, false, null, "After Hold open");

            // The game's door check does not read the forbidden state, so pawnCanOpen stays true.
            await ToggleDoorAsync("Allow");
            ExpectDoor(await RowAsync("door_forbidden", "Door", doorCell, pawnId: colonistId), false, true, false, true, true, "After Forbid");
            var singleCell = await context.CallGameToolAsync(Step("door_single_cell"), "rimworld/get_cell_info", new { x = doorCell.X, z = doorCell.Z }, cancellationToken);
            context.EnsureSucceeded(singleCell, "Inspecting the forbidden door cell");
            var singleDoor = JsonNodeHelpers.ReadArray(singleCell.StructuredContent, "cell", "things").Single(row => JsonNodeHelpers.ReadString(row, "defName") == "Door");
            ExpectDoor(singleDoor!, false, true, false, true, null, "In the single-cell reply");

            var cellRange = await context.CallGameToolAsync(Step("door_cell_range"), "rimworld/get_cells_info", new { x = doorCell.X, z = doorCell.Z }, cancellationToken);
            context.EnsureSucceeded(cellRange, "Inspecting the forbidden door in a cell range");
            var compactDoor = JsonNodeHelpers.ReadArray(JsonNodeHelpers.ReadArray(cellRange.StructuredContent, "cells").Single(), "things").Single(row => JsonNodeHelpers.ReadString(row, "defName") == "Door");
            ExpectDoor(compactDoor!, false, true, false, true, null, "In the cell range reply");

            var item = await context.CallGameToolAsync(Step("item_single_cell"), "rimworld/get_cell_info", new { x = itemCell.X, z = itemCell.Z }, cancellationToken);
            context.EnsureSucceeded(item, "Inspecting the steel cell");
            var steel = JsonNodeHelpers.ReadArray(item.StructuredContent, "cell", "things").Single(row => JsonNodeHelpers.ReadString(row, "defName") == "Steel");
            if (JsonNodeHelpers.ReadBoolean(steel, "forbidden") == null || JsonNodeHelpers.GetPath(steel, "door") != null)
                throw new InvalidOperationException($"Steel must report forbidden state and omit door state: {steel?.ToJsonString()}");

            await ToggleDoorAsync("Allow");
            ExpectDoor(await RowAsync("door_allowed", "Door", doorCell), false, true, false, false, null, "After Allow");

            var clear = await context.CallGameToolAsync(Step("clear_selection"), "rimworld/clear_selection", new { }, cancellationToken);
            context.EnsureSucceeded(clear, "Clearing the door selection");
            var draft = await context.CallGameToolAsync(Step("draft"), "rimworld/set_draft", new { pawnId = colonistId, drafted = true }, cancellationToken);
            context.EnsureSucceeded(draft, "Drafting the colonist");
            drafted = true;
            var select = await context.CallGameToolAsync(Step("select_colonist"), "rimworld/select_pawn", new { pawnId = colonistId }, cancellationToken);
            context.EnsureSucceeded(select, "Selecting the drafted colonist");

            async Task WalkAsync(string name, (int X, int Z) target, Func<Task<bool>> arrived)
            {
                await JumpCameraAsync(target);
                var order = await context.CallGameToolAsync(Step($"order_{name}"), "rimworld/right_click_cell", new { x = target.X, z = target.Z }, cancellationToken);
                context.EnsureSucceeded(order, $"Ordering the colonist to {name}");
                // With an item in the target cell, the right-click opens a menu that also offers to use the item.
                if (JsonNodeHelpers.ReadString(order.StructuredContent, "actionKind") == "menu_opened")
                {
                    var goHere = await context.CallGameToolAsync(Step($"go_here_{name}"), "rimworld/execute_context_menu_option", new { label = "Go here" }, cancellationToken);
                    context.EnsureSucceeded(goHere, $"Choosing Go here in the menu of the right-click on {name}");
                }
                for (var attempt = 0; attempt < 40; attempt++)
                {
                    if (await arrived())
                        return;
                    var step = await context.CallGameToolAsync(Step($"step_{name}"), "rimworld/step_game_ticks", new { ticks = 60 }, cancellationToken);
                    context.EnsureSucceeded(step, $"Stepping the game while the colonist goes to {name}");
                }

                throw new InvalidOperationException($"The colonist did not reach {name} within 2400 ticks.");
            }

            await WalkAsync("door", doorCell, async () => await ColonistCellAsync() == doorCell);
            ExpectDoor(await RowAsync("door_colonist_inside", "Door", doorCell), true, true, true, false, null, "With the colonist in the door");
            await WalkAsync("start", home, async () => await ColonistCellAsync() != doorCell);
            // A door that is not held closes 110 ticks after the last pawn. Wait longer, so that only Hold open keeps it open.
            var wait = await context.CallGameToolAsync(Step("step_after_leave"), "rimworld/step_game_ticks", new { ticks = 300 }, cancellationToken);
            context.EnsureSucceeded(wait, "Stepping the game after the colonist left the door");
            ExpectDoor(await RowAsync("door_colonist_gone", "Door", doorCell), true, true, true, false, null, "After the colonist left the held door");
        }
        finally
        {
            try
            {
                if (drafted)
                    await context.CallGameToolAsync(Step("undraft"), "rimworld/set_draft", new { pawnId = colonistId, drafted = false }, cancellationToken);
                await context.CallGameToolAsync(Step("clear_selection"), "rimworld/clear_selection", new { }, cancellationToken);
                // T: Destroy destroys every thing on the target cell. A pawn in the door would die with it.
                var keepDoor = doorId != null && await AnyPawnAtAsync(doorCell);
                if (keepDoor)
                    context.Note($"A pawn is in the door at ({doorCell.X}, {doorCell.Z}), so the door stays on the map.");
                foreach (var thingId in spawned.Where(thingId => keepDoor == false || thingId != doorId))
                    await context.CallGameToolAsync(Step("destroy"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId }, cancellationToken);
                await context.CallGameToolAsync(Step("restore_pause"), "rimworld/pause_game", new { pause = wasPaused }, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                context.Note($"The cleanup failed: {exception.Message}");
            }
        }
    }

    private static async Task RunMapSummaryAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("map_summary.wait_for_long_event_idle", cancellationToken);
        var pause = await context.CallGameToolAsync("map_summary.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing the game so the tick does not move between reads");

        var summary = await context.CallGameToolAsync("map_summary.read", "rimworld/get_map_summary", new { }, cancellationToken);
        context.EnsureSucceeded(summary, "Reading the map summary");
        var payload = summary.StructuredContent;
        var gameInfo = await context.CallGameToolAsync("map_summary.game_info", "rimworld/get_game_info", new { }, cancellationToken);
        context.EnsureSucceeded(gameInfo, "Reading the game info");
        var colonists = await context.CallGameToolAsync("map_summary.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");

        if (JsonNodeHelpers.ReadInt64(payload, "tick") != JsonNodeHelpers.ReadInt64(gameInfo.StructuredContent, "ticksGame"))
            throw new InvalidOperationException($"tick must equal get_game_info.ticksGame while the game is paused: {payload?["tick"]} and {gameInfo.StructuredContent?["ticksGame"]}.");
        if ((JsonNodeHelpers.ReadInt32(payload, "size", "x") ?? 0) <= 0 || (JsonNodeHelpers.ReadInt32(payload, "size", "z") ?? 0) <= 0)
            throw new InvalidOperationException($"size must be positive: {payload?["size"]?.ToJsonString()}");
        if (string.IsNullOrEmpty(JsonNodeHelpers.ReadString(payload, "biome")) || string.IsNullOrEmpty(JsonNodeHelpers.ReadString(payload, "weather")))
            throw new InvalidOperationException($"biome and weather must be present: {payload?.ToJsonString()}");
        if (JsonNodeHelpers.ReadBoolean(payload, "isPlayerHome") != true)
            throw new InvalidOperationException("The debug colony map must be the player home.");

        var day = JsonNodeHelpers.ReadInt32(payload, "date", "dayOfQuadrum") ?? -1;
        var hour = JsonNodeHelpers.ReadInt32(payload, "date", "hour") ?? -1;
        var quadrum = JsonNodeHelpers.ReadString(payload, "date", "quadrum");
        if (day < 1 || day > 15 || hour < 0 || hour > 23
            || new[] { "Aprimay", "Jugust", "Septober", "Decembary" }.Contains(quadrum) == false
            || string.IsNullOrEmpty(JsonNodeHelpers.ReadString(payload, "date", "season"))
            || (JsonNodeHelpers.ReadInt32(payload, "date", "year") ?? 0) < 5500)
            throw new InvalidOperationException($"date must have dayOfQuadrum 1 to 15, hour 0 to 23, a quadrum, a season and a year: {payload?["date"]?.ToJsonString()}");
        if (JsonNodeHelpers.ReadDouble(payload, "outdoorTemperatureC") == null)
            throw new InvalidOperationException("outdoorTemperatureC must be a number.");

        var total = JsonNodeHelpers.ReadDouble(payload, "wealth", "total") ?? -1;
        var items = JsonNodeHelpers.ReadDouble(payload, "wealth", "items") ?? -1;
        var buildings = JsonNodeHelpers.ReadDouble(payload, "wealth", "buildings") ?? -1;
        var pawns = JsonNodeHelpers.ReadDouble(payload, "wealth", "pawns") ?? -1;
        if (items < 0 || buildings < 0 || pawns < 0 || Math.Abs(total - (items + buildings + pawns)) > 1)
            throw new InvalidOperationException($"wealth.total must equal items plus buildings plus pawns: {payload?["wealth"]?.ToJsonString()}");

        var counts = JsonNodeHelpers.GetPath(payload, "pawnCounts");
        var colonistCount = JsonNodeHelpers.ReadInt32(counts, "colonists") ?? -1;
        var slaveCount = JsonNodeHelpers.ReadInt32(counts, "slaves") ?? -1;
        // list_colonists counts the colony's slaves too, but only spawned pawns. pawnCounts counts the pawns of
        // list_pawns, which also lists pawns that a building holds.
        var heldColonistsAndSlaves = 0;
        foreach (var role in new[] { "colonist", "slave" })
        {
            var roleRows = await context.CallGameToolAsync($"map_summary.list_pawns_{role}", "rimworld/list_pawns", new { role }, cancellationToken);
            context.EnsureSucceeded(roleRows, $"Listing the pawns with role {role}");
            heldColonistsAndSlaves += JsonNodeHelpers.ReadArray(roleRows.StructuredContent, "pawns").Count(row => JsonNodeHelpers.GetPath(row, "heldBy") != null);
        }

        if (colonistCount + slaveCount - heldColonistsAndSlaves != JsonNodeHelpers.ReadInt32(colonists.StructuredContent, "count"))
            throw new InvalidOperationException($"pawnCounts.colonists plus pawnCounts.slaves without the {heldColonistsAndSlaves} held ones must equal the list_colonists count: {colonistCount}, {slaveCount} and {colonists.StructuredContent?["count"]}.");
        var sum = 0;
        foreach (var (role, field) in new[] { ("colonist", "colonists"), ("prisoner", "prisoners"), ("slave", "slaves"), ("animal", "animals"), ("mech", "mechs"), ("hostile", "hostiles"), ("other", "others") })
        {
            var count = JsonNodeHelpers.ReadInt32(counts, field) ?? throw new InvalidOperationException($"pawnCounts.{field} must be present: {counts?.ToJsonString()}");
            var listed = await context.CallGameToolAsync($"map_summary.list_pawns_{role}", "rimworld/list_pawns", new { role }, cancellationToken);
            context.EnsureSucceeded(listed, $"Listing pawns with role {role}");
            if (JsonNodeHelpers.ReadInt32(listed.StructuredContent, "page", "total") != count)
                throw new InvalidOperationException($"pawnCounts.{field} must equal the list_pawns total for role {role}: {count} and {listed.StructuredContent?["page"]?.ToJsonString()}");
            sum += count;
        }

        if (sum != JsonNodeHelpers.ReadInt32(counts, "total") || (JsonNodeHelpers.ReadInt32(counts, "colonyAnimals") ?? -1) < 0)
            throw new InvalidOperationException($"The role counts must add up to pawnCounts.total, and colonyAnimals must be present: {counts?.ToJsonString()}");
    }

    private static async Task RunDlcPawnStatesAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("dlc_pawns.wait_for_long_event_idle", cancellationToken);

        var mods = await context.CallGameToolAsync("dlc_pawns.list_mods", "rimworld/list_mods", new { includeInactive = false }, cancellationToken);
        context.EnsureSucceeded(mods, "Listing the active mods");
        var activePackageIds = JsonNodeHelpers.ReadArray(mods.StructuredContent, "mods")
            .Select(mod => JsonNodeHelpers.ReadString(mod, "packageId")?.ToLowerInvariant())
            .ToHashSet();
        var missingDlc = new[] { "Royalty", "Ideology", "Biotech", "Anomaly" }
            .Where(dlc => activePackageIds.Contains("ludeon.rimworld." + dlc.ToLowerInvariant()) == false)
            .ToList();
        if (missingDlc.Count > 0)
            throw new InvalidOperationException($"This scenario needs {string.Join(", ", missingDlc)}. Run it in a game with Royalty, Ideology, Biotech and Anomaly active.");

        var colonists = await context.CallGameToolAsync("dlc_pawns.list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
        context.EnsureSucceeded(colonists, "Listing current-map colonists");
        var origin = ResolveColonistSearchOrigin(colonists.StructuredContent);
        var wasPaused = JsonNodeHelpers.ReadBoolean(colonists.StructuredContent, "state", "paused") == true;
        // The pawns must stay on their cells, because the cleanup destroys the things on each pawn's cell.
        var pause = await context.CallGameToolAsync("dlc_pawns.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing the game");

        var spawned = new List<string>();
        var stepIndex = 0;
        string Step(string name) => $"dlc_pawns.{name}_{++stepIndex}";

        async Task<Dictionary<string, JsonNode?>> RowsAsync()
        {
            var rows = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            int? offset = 0;
            while (offset.HasValue)
            {
                var reply = await context.CallGameToolAsync(Step("list_pawns"), "rimworld/list_pawns", new { offset = offset.Value }, cancellationToken);
                context.EnsureSucceeded(reply, $"Listing current-map pawns from offset {offset.Value}");
                foreach (var row in JsonNodeHelpers.ReadArray(reply.StructuredContent, "pawns"))
                    rows[ReadRequiredString(row, "pawnId")] = row;
                offset = JsonNodeHelpers.ReadInt32(reply.StructuredContent, "page", "nextOffset");
            }

            return rows;
        }

        async Task<JsonNode?> RowAsync(string pawnId)
        {
            return (await RowsAsync()).TryGetValue(pawnId, out var row) ? row : throw new InvalidOperationException($"list_pawns must list pawn '{pawnId}'.");
        }

        static void ExpectRow(JsonNode? row, string role, bool hostileToPlayer, bool factionIsPlayer, string pawn)
        {
            if (JsonNodeHelpers.ReadString(row, "role") != role
                || JsonNodeHelpers.ReadBoolean(row, "hostileToPlayer") != hostileToPlayer
                || JsonNodeHelpers.ReadBoolean(row, "factionIsPlayer") != factionIsPlayer)
                throw new InvalidOperationException($"{pawn} must have role {role}, hostileToPlayer {hostileToPlayer} and factionIsPlayer {factionIsPlayer}: {row?.ToJsonString()}");
        }

        async Task<(int X, int Z)> FindFreeCellAsync()
        {
            var occupied = (await RowsAsync()).Values
                .Select(row => CellKey(JsonNodeHelpers.ReadInt32(row, "position", "x") ?? -1, JsonNodeHelpers.ReadInt32(row, "position", "z") ?? -1))
                .ToHashSet(StringComparer.Ordinal);
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var found = await context.CallGameToolAsync(Step("find_cell"), "rimworld/find_random_cell_near", new
                {
                    x = origin.X,
                    z = origin.Z,
                    startingSearchRadius = 4,
                    maxSearchRadius = 25,
                    requireStandable = true,
                    requireNoImpassableThings = true
                }, cancellationToken);
                context.EnsureSucceeded(found, "Finding a standable cell near the colonists");
                var x = JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "x") ?? throw new InvalidOperationException("No cell x.");
                var z = JsonNodeHelpers.ReadInt32(found.StructuredContent, "cell", "z") ?? throw new InvalidOperationException("No cell z.");
                if (occupied.Contains(CellKey(x, z)) == false)
                    return (x, z);
            }

            throw new InvalidOperationException("Could not find a standable cell without a pawn near the colonists.");
        }

        async Task<string> SpawnAsync(string defName)
        {
            var cell = await FindFreeCellAsync();
            var spawn = await context.CallGameToolAsync(Step($"spawn_{defName}"), "rimworld/spawn_thing", new { defName, x = cell.X, z = cell.Z }, cancellationToken);
            context.EnsureSucceeded(spawn, $"Spawning '{defName}' with rimworld/spawn_thing");
            var thingId = ReadRequiredString(spawn.StructuredContent, "thingId");
            spawned.Add(thingId);
            return thingId;
        }

        async Task PawnActionAsync(string pawnId, string path)
        {
            var execution = await context.CallGameToolAsync(Step("debug_action"), "rimworld/execute_debug_action", new { path, pawnId }, cancellationToken);
            context.EnsureSucceeded(execution, $"Running the debug action '{path}' on pawn '{pawnId}'");
        }

        async Task<JsonNode?> DetailsAsync(string pawnId)
        {
            var details = await context.CallGameToolAsync(Step("details"), "rimworld/get_pawn_details", new { pawnId }, cancellationToken);
            context.EnsureSucceeded(details, $"Reading the details of pawn '{pawnId}'");
            return details.StructuredContent;
        }

        static JsonNode? Entry(JsonNode? details, string list, string defName)
        {
            return JsonNodeHelpers.ReadArray(details, list).FirstOrDefault(node => JsonNodeHelpers.ReadString(node, "defName") == defName);
        }

        static bool? Disabled(JsonNode? details, string workType) => JsonNodeHelpers.ReadBoolean(Entry(details, "workPriorities", workType), "disabled");
        static bool? Permanent(JsonNode? details, string workType) => JsonNodeHelpers.ReadBoolean(Entry(details, "workPriorities", workType), "permanentlyDisabled");

        // Some debug actions open a Dialog_DebugOptionListLister. Each option is a label and a button with the same rect.
        async Task<(List<JsonNode?> Labels, List<JsonNode?> Elements)> DebugOptionsAsync()
        {
            var layout = await context.CallGameToolAsync(Step("debug_options"), "rimworld/get_ui_layout", new { }, cancellationToken);
            context.EnsureSucceeded(layout, "Reading the debug option dialog");
            var surface = JsonNodeHelpers.ReadArray(layout.StructuredContent, "surfaces")
                .FirstOrDefault(candidate => JsonNodeHelpers.ReadString(candidate, "type") == "LudeonTK.Dialog_DebugOptionListLister")
                ?? throw new InvalidOperationException("The debug action must open a Dialog_DebugOptionListLister.");
            var elements = JsonNodeHelpers.ReadArray(surface, "elements");
            return (elements.Where(element => JsonNodeHelpers.ReadString(element, "kind") == "label").ToList(), elements);
        }

        async Task ChooseDebugOptionAsync(string label)
        {
            var (labels, elements) = await DebugOptionsAsync();
            var option = labels.FirstOrDefault(candidate => JsonNodeHelpers.ReadString(candidate, "label") == label)
                ?? throw new InvalidOperationException($"The debug option dialog must offer '{label}': {string.Join(", ", labels.Select(candidate => JsonNodeHelpers.ReadString(candidate, "label")))}");
            var rect = JsonNodeHelpers.GetPath(option, "screenRect")?.ToJsonString();
            var button = elements.FirstOrDefault(element => JsonNodeHelpers.ReadBoolean(element, "actionable") == true && JsonNodeHelpers.GetPath(element, "screenRect")?.ToJsonString() == rect)
                ?? throw new InvalidOperationException($"The debug option '{label}' must have a button.");
            var click = await context.CallGameToolAsync(Step("debug_option"), "rimworld/click_ui_target", new { targetId = ReadRequiredString(button, "targetId") }, cancellationToken);
            context.EnsureSucceeded(click, $"Choosing the debug option '{label}'");
            if (JsonNodeHelpers.ReadArray(click.StructuredContent, "closedWindowTypes").All(type => type?.GetValue<string>() != "LudeonTK.Dialog_DebugOptionListLister"))
                throw new InvalidOperationException($"Choosing the debug option '{label}' must close the dialog: {click.StructuredContent?.ToJsonString()}");
        }

        // Work types and skills that are disabled in after but not in before.
        static List<JsonNode?> NewlyDisabled(JsonNode? before, JsonNode? after, string list, string field)
        {
            return JsonNodeHelpers.ReadArray(after, list)
                .Where(entry => JsonNodeHelpers.ReadBoolean(entry, field) == true
                    && JsonNodeHelpers.ReadBoolean(Entry(before, list, JsonNodeHelpers.ReadString(entry, "defName") ?? string.Empty), field) == false)
                .ToList();
        }

        async Task CheckCountsAsync(string when, string slaveId, string ghoulId)
        {
            var summary = await context.CallGameToolAsync(Step("map_summary"), "rimworld/get_map_summary", new { }, cancellationToken);
            context.EnsureSucceeded(summary, "Reading the map summary");
            var counts = JsonNodeHelpers.GetPath(summary.StructuredContent, "pawnCounts");
            var rows = await RowsAsync();
            var sum = 0;
            foreach (var (role, field) in new[] { ("colonist", "colonists"), ("prisoner", "prisoners"), ("slave", "slaves"), ("animal", "animals"), ("mech", "mechs"), ("hostile", "hostiles"), ("other", "others") })
            {
                var count = JsonNodeHelpers.ReadInt32(counts, field) ?? throw new InvalidOperationException($"pawnCounts.{field} must be present {when}: {counts?.ToJsonString()}");
                var listed = rows.Values.Count(row => JsonNodeHelpers.ReadString(row, "role") == role);
                if (count != listed)
                    throw new InvalidOperationException($"pawnCounts.{field} must equal the {listed} list_pawns rows with role {role} {when}: {counts?.ToJsonString()}");
                sum += count;
            }

            if (sum != JsonNodeHelpers.ReadInt32(counts, "total") || sum != rows.Count)
                throw new InvalidOperationException($"The role counts must add up to pawnCounts.total and to the {rows.Count} list_pawns rows {when}: {counts?.ToJsonString()}");
            if ((JsonNodeHelpers.ReadInt32(counts, "slaves") ?? 0) < 1 || (JsonNodeHelpers.ReadInt32(counts, "mechs") ?? 0) < 1
                || (JsonNodeHelpers.ReadInt32(counts, "others") ?? 0) < 1 || (JsonNodeHelpers.ReadInt32(counts, "hostiles") ?? 0) < 2)
                throw new InvalidOperationException($"pawnCounts must count the slave, the colony mech, the ghoul, the hostile mech and the shambler {when}: {counts?.ToJsonString()}");

            var listedColonists = await context.CallGameToolAsync(Step("list_colonists"), "rimworld/list_colonists", new { currentMapOnly = true }, cancellationToken);
            context.EnsureSucceeded(listedColonists, "Listing current-map colonists");
            var colonistIds = JsonNodeHelpers.ReadArray(listedColonists.StructuredContent, "colonists").Select(colonist => JsonNodeHelpers.ReadString(colonist, "pawnId")).ToHashSet();
            if (colonistIds.Contains(slaveId) == false || colonistIds.Contains(ghoulId))
                throw new InvalidOperationException($"list_colonists must list the slave '{slaveId}' and not the ghoul '{ghoulId}' {when}.");
            if ((JsonNodeHelpers.ReadInt32(counts, "colonists") ?? 0) + (JsonNodeHelpers.ReadInt32(counts, "slaves") ?? 0) != colonistIds.Count)
                throw new InvalidOperationException($"pawnCounts.colonists plus pawnCounts.slaves must equal the {colonistIds.Count} pawns of list_colonists {when}: {counts?.ToJsonString()}");
        }

        try
        {
            // Biotech gene. A backstory or a trait can already disable hunting, so the gene needs a colonist that can hunt.
            string? pacifistId = null;
            for (var attempt = 0; attempt < 5 && pacifistId == null; attempt++)
            {
                var candidate = await SpawnAsync("Colonist");
                if (Disabled(await DetailsAsync(candidate), "Hunting") == false)
                    pacifistId = candidate;
            }

            if (pacifistId == null)
                throw new InvalidOperationException("None of five spawned colonists could hunt.");
            await PawnActionAsync(pacifistId, "Actions\\Add Gene...\\Xenogene\\ViolenceDisabled");
            var pacifist = await DetailsAsync(pacifistId);
            if (Disabled(pacifist, "Hunting") != true || Permanent(pacifist, "Hunting") != false)
                throw new InvalidOperationException($"The ViolenceDisabled gene must disable Hunting, but not permanently: {Entry(pacifist, "workPriorities", "Hunting")?.ToJsonString()}");
            foreach (var skill in new[] { "Shooting", "Melee" })
            {
                if (JsonNodeHelpers.ReadBoolean(Entry(pacifist, "skills", skill), "permanentlyDisabled") != true)
                    throw new InvalidOperationException($"The ViolenceDisabled gene must permanently disable the {skill} skill: {Entry(pacifist, "skills", skill)?.ToJsonString()}");
            }

            var pacifistGene = JsonNodeHelpers.ReadArray(pacifist, "identity", "genes").FirstOrDefault(gene => JsonNodeHelpers.ReadString(gene, "defName") == "ViolenceDisabled");
            if (JsonNodeHelpers.ReadBoolean(pacifistGene, "xenogene") != true || JsonNodeHelpers.ReadBoolean(pacifistGene, "active") != true
                || string.IsNullOrEmpty(JsonNodeHelpers.ReadString(pacifist, "identity", "xenotype")))
                throw new InvalidOperationException($"identity must list the added ViolenceDisabled xenogene as active, and the xenotype: {pacifist?["identity"]?.ToJsonString()}");

            // A gene resource bar is a gizmo, but not a command. It reacts to the mouse in its own drawing.
            await PawnActionAsync(pacifistId, "Actions\\Add Gene...\\Xenogene\\Hemogenic");
            var selectPacifist = await context.CallGameToolAsync(Step("select_hemogenic"), "rimworld/select_pawn", new { pawnId = pacifistId }, cancellationToken);
            context.EnsureSucceeded(selectPacifist, "Selecting the hemogenic colonist");
            var hemogenGizmos = await context.CallGameToolAsync(Step("hemogen_gizmos"), "rimworld/list_selected_gizmos", new { }, cancellationToken);
            context.EnsureSucceeded(hemogenGizmos, "Listing the gizmos of the hemogenic colonist");
            var resourceGizmo = JsonNodeHelpers.ReadArray(hemogenGizmos.StructuredContent, "gizmos").FirstOrDefault(gizmo => JsonNodeHelpers.ReadBoolean(gizmo, "executable") == false)
                ?? throw new InvalidOperationException($"The hemogenic colonist must have a gizmo that is not a command: {hemogenGizmos.StructuredContent?.ToJsonString()}");
            var executeResource = await context.CallGameToolAsync(Step("execute_resource_gizmo"), "rimworld/execute_gizmo", new { gizmoId = ReadRequiredString(resourceGizmo, "id") }, cancellationToken);
            if (executeResource.Success && JsonNodeHelpers.ReadBoolean(executeResource.StructuredContent, "success") != false)
                throw new InvalidOperationException($"rimworld/execute_gizmo must refuse a gizmo that is not a command: {executeResource.StructuredContent?.ToJsonString()}");
            await context.CallGameToolAsync(Step("clear_selection"), "rimworld/clear_selection", new { }, cancellationToken);

            // Royalty title. The Knight title disables ManualDumb, that is Hauling and Cleaning, for a conceited noble.
            // A backstory can disable both permanently. Then the title's effect is hidden, so spawn another Knight.
            string? knightId = null;
            for (var attempt = 0; attempt < 4 && knightId == null; attempt++)
            {
                var candidate = await SpawnAsync("Empire_Royal_Knight");
                await PawnActionAsync(candidate, "Actions\\T: Recruit");
                var knight = await DetailsAsync(candidate);
                if (Disabled(knight, "Hauling") != true || Disabled(knight, "Cleaning") != true)
                    throw new InvalidOperationException($"The recruited Knight must not haul or clean: {Entry(knight, "workPriorities", "Hauling")?.ToJsonString()} {Entry(knight, "workPriorities", "Cleaning")?.ToJsonString()}");
                if (Permanent(knight, "Hauling") == false || Permanent(knight, "Cleaning") == false)
                    knightId = candidate;
            }

            if (knightId == null)
                throw new InvalidOperationException("Each of four recruited Knights had Hauling and Cleaning permanently disabled.");
            ExpectRow(await RowAsync(knightId), "colonist", false, true, "The recruited Knight");
            var knightIdentity = (await DetailsAsync(knightId))?["identity"];
            if (JsonNodeHelpers.ReadArray(knightIdentity, "royalTitles").All(title => JsonNodeHelpers.ReadString(title, "title") != "Knight"))
                throw new InvalidOperationException($"identity must list the Knight title: {knightIdentity?.ToJsonString()}");

            // Ideology slave. Slavery disables some work types. The game skips a slave's backstory and traits.
            var slaveId = await SpawnAsync("Villager");
            await PawnActionAsync(slaveId, "Actions\\T: Enslave");
            ExpectRow(await RowAsync(slaveId), "slave", false, true, "The enslaved villager");
            var slave = await DetailsAsync(slaveId);
            if (JsonNodeHelpers.ReadString(slave, "identity", "guestStatus") != "Slave")
                throw new InvalidOperationException($"identity must report the guest status Slave: {slave?["identity"]?.ToJsonString()}");
            foreach (var workType in new[] { "Warden", "Hunting", "Art", "Research" })
            {
                if (Disabled(slave, workType) != true)
                    throw new InvalidOperationException($"A slave must not do {workType}: {Entry(slave, "workPriorities", workType)?.ToJsonString()}");
            }

            var permanentSlaveWork = JsonNodeHelpers.ReadArray(slave, "workPriorities").FirstOrDefault(work => JsonNodeHelpers.ReadBoolean(work, "permanentlyDisabled") != false);
            if (permanentSlaveWork != null)
                throw new InvalidOperationException($"No work type of a slave may be permanently disabled: {permanentSlaveWork.ToJsonString()}");

            // Biotech child. Smithing and Research need age 13. A childhood backstory can disable one of them permanently, but not both.
            var before = (await RowsAsync()).Keys.ToHashSet(StringComparer.Ordinal);
            var childCell = await FindFreeCellAsync();
            var childSpawn = await context.CallGameToolAsync(Step("spawn_child"), "rimworld/execute_debug_action", new { path = "Actions\\Spawn Child...\\Colonist", x = childCell.X, z = childCell.Z }, cancellationToken);
            context.EnsureSucceeded(childSpawn, "Spawning a colonist child with the Spawn Child debug action");
            var newRows = (await RowsAsync()).Where(pair => before.Contains(pair.Key) == false).ToList();
            if (newRows.Count != 1)
                throw new InvalidOperationException($"The Spawn Child debug action must add exactly one pawn, not {newRows.Count}.");
            var childId = newRows[0].Key;
            spawned.Add(childId);
            ExpectRow(newRows[0].Value, "colonist", false, true, "The spawned child");
            var child = await DetailsAsync(childId);
            if (Disabled(child, "Smithing") != true || Disabled(child, "Research") != true || Permanent(child, "Smithing") != false && Permanent(child, "Research") != false)
                throw new InvalidOperationException($"A child must not do Smithing or Research, and age must not disable them permanently: {Entry(child, "workPriorities", "Smithing")?.ToJsonString()} {Entry(child, "workPriorities", "Research")?.ToJsonString()}");
            if (JsonNodeHelpers.ReadString(child, "identity", "developmentalStage") != "Child")
                throw new InvalidOperationException($"identity must report the developmental stage Child: {child?["identity"]?.ToJsonString()}");

            // A growth moment letter is not a ChoiceLetter. Its text and choices must still come through. A child has
            // a growth moment on the birthdays 7, 10 and 13.
            JsonNode? growthLetter = null;
            for (var birthday = 0; birthday < 13 && growthLetter == null; birthday++)
            {
                await PawnActionAsync(childId, "Actions\\T: Force Birthday");
                var letters = await context.CallGameToolAsync(Step("letters"), "rimworld/list_letters", new { limit = 40 }, cancellationToken);
                context.EnsureSucceeded(letters, "Listing letters after a birthday");
                growthLetter = JsonNodeHelpers.ReadArray(letters.StructuredContent, "letters").FirstOrDefault(letter => JsonNodeHelpers.ReadString(letter, "growthMoment", "pawnId") == childId);
            }

            var growthText = JsonNodeHelpers.ReadString(growthLetter, "text") ?? string.Empty;
            if (growthLetter == null || growthText.Length == 0 || growthText.Contains("(*", StringComparison.Ordinal) || JsonNodeHelpers.ReadBoolean(growthLetter, "growthMoment", "choiceMade") != false)
                throw new InvalidOperationException($"A growth moment of the child must have a letter with plain text and growthMoment: {growthLetter?.ToJsonString()}");

            // Anomaly ghoul. A colony ghoul is not a colonist. Its mutation disables the AllWork tag permanently.
            // Patient and PatientBedRest have no work tags, so a ghoul can still be a patient.
            var ghoulId = await SpawnAsync("Colonist");
            await PawnActionAsync(ghoulId, "Actions\\Set mutant...\\Ghoul");
            ExpectRow(await RowAsync(ghoulId), "other", false, true, "The colony ghoul");
            var ghoul = await DetailsAsync(ghoulId);
            if (JsonNodeHelpers.ReadString(ghoul, "identity", "mutant") != "Ghoul")
                throw new InvalidOperationException($"identity must report the mutant Ghoul: {ghoul?["identity"]?.ToJsonString()}");
            var ghoulDraft = await context.CallGameToolAsync(Step("draft_ghoul"), "rimworld/set_draft", new { pawnId = ghoulId, drafted = true }, cancellationToken);
            context.EnsureSucceeded(ghoulDraft, "Drafting the colony ghoul");
            if (JsonNodeHelpers.ReadBoolean(ghoulDraft.StructuredContent, "success") != true || JsonNodeHelpers.ReadBoolean(ghoulDraft.StructuredContent, "drafted") != true)
                throw new InvalidOperationException($"A colony ghoul must be draftable: {ghoulDraft.StructuredContent?.ToJsonString()}");
            await context.CallGameToolAsync(Step("undraft_ghoul"), "rimworld/set_draft", new { pawnId = ghoulId, drafted = false }, cancellationToken);
            var ghoulWork = JsonNodeHelpers.ReadArray(ghoul, "workPriorities");
            if (ghoulWork.Count == 0)
                throw new InvalidOperationException($"The colony ghoul must report work priorities: {ghoul?.ToJsonString()}");
            foreach (var work in ghoulWork)
            {
                var patient = JsonNodeHelpers.ReadString(work, "defName") is "Patient" or "PatientBedRest";
                if (JsonNodeHelpers.ReadBoolean(work, "disabled") != !patient || JsonNodeHelpers.ReadBoolean(work, "permanentlyDisabled") != !patient)
                    throw new InvalidOperationException($"The ghoul must be able to be a patient and have every other work type permanently disabled: {work?.ToJsonString()}");
            }

            // Anomaly shambler.
            var shamblerId = await SpawnAsync("Villager");
            await PawnActionAsync(shamblerId, "Actions\\Set mutant...\\Shambler");
            ExpectRow(await RowAsync(shamblerId), "hostile", true, false, "The shambler");

            // Biotech mechs. A lifter can only haul, so a colony lifter has every other work type permanently disabled.
            var hostileMechId = await SpawnAsync("Mech_Lifter");
            ExpectRow(await RowAsync(hostileMechId), "hostile", true, false, "The mechanoid lifter");
            var colonyMechId = await SpawnAsync("Mech_Lifter");
            await PawnActionAsync(colonyMechId, "Actions\\T: Recruit");
            ExpectRow(await RowAsync(colonyMechId), "mech", false, true, "The recruited lifter");
            var mech = await DetailsAsync(colonyMechId);
            // The game drafts a colony mech only near its mechanitor. The recruited lifter may have none, and then the
            // draft toggle is disabled with a reason. Either way the bridge must find the mech.
            // A recruited mech without a mechanitor has no mech control group, and the game shows no draft toggle then.
            var mechDraft = await context.CallGameToolAsync(Step("draft_mech"), "rimworld/set_draft", new { pawnId = colonyMechId, drafted = true }, cancellationToken);
            var mechDraftMessage = JsonNodeHelpers.ReadString(mechDraft.StructuredContent, "message") ?? mechDraft.Message ?? string.Empty;
            if (mechDraft.Success && JsonNodeHelpers.ReadBoolean(mechDraft.StructuredContent, "drafted") == true)
                await context.CallGameToolAsync(Step("undraft_mech"), "rimworld/set_draft", new { pawnId = colonyMechId, drafted = false }, cancellationToken);
            else if (string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(mechDraft.StructuredContent, "pawnInfo", "pawnId")) || mechDraftMessage.Contains("mechanitor", StringComparison.Ordinal) == false)
                throw new InvalidOperationException($"Drafting a colony mech must find the mech and draft it or name the missing mechanitor: {mechDraftMessage}");
            var mechWork = JsonNodeHelpers.ReadArray(mech, "workPriorities");
            if (mechWork.Count == 0)
                throw new InvalidOperationException($"The colony lifter must report work priorities: {mech?.ToJsonString()}");
            foreach (var work in mechWork)
            {
                var hauling = JsonNodeHelpers.ReadString(work, "defName") == "Hauling";
                if (JsonNodeHelpers.ReadBoolean(work, "disabled") != !hauling || JsonNodeHelpers.ReadBoolean(work, "permanentlyDisabled") != !hauling)
                    throw new InvalidOperationException($"The colony lifter must haul and have every other work type permanently disabled: {work?.ToJsonString()}");
            }

            // Ideology roles. A specialist role disables work types, but not permanently. Only Shooting and Melee name a
            // disabling work tag, Violent. A role that disables Violent, such as the medical specialist, disables them
            // permanently. A skill that a role disables through its work types is not permanently disabled.
            // The debug action skips the role requirements. A single role, such as the leader, then logs an error when the
            // pawn has the wrong gender for the ideoligion. The scenario acknowledges only that error.
            async Task AcknowledgeRoleRequirementErrorAsync(string role)
            {
                var attention = await context.CallServerToolAsync(Step("role_attention"), "games.get_attention", new { gameId = context.GameId }, cancellationToken);
                var item = JsonNodeHelpers.GetPath(attention.StructuredContent, "attention");
                var attentionId = JsonNodeHelpers.ReadString(item, "attentionId");
                if (string.IsNullOrWhiteSpace(attentionId))
                    return;

                var summary = JsonNodeHelpers.ReadString(item, "summary") ?? string.Empty;
                await context.CallServerToolAsync(Step("role_attention_ack"), "games.ack_attention", new { gameId = context.GameId, attentionId }, cancellationToken);
                if (summary.Contains("Invalid pawn assigned to", StringComparison.Ordinal) == false)
                    throw new InvalidOperationException($"Assigning the role '{role}' opened attention: {summary}");
                context.Note($"The spawned colonist does not meet the requirements of the role '{role}', so the game logged: {summary}");
            }

            // The None option of the debug action does not remove a specialist role. It adds an empty role slot, and the
            // game later throws on that slot. So each role gets a new colonist, and the cleanup destroys the holders.
            // The player faction can have more than one ideoligion, so a new colonist can offer other roles.
            var roleProbeId = await SpawnAsync("Colonist");
            await PawnActionAsync(roleProbeId, "Actions\\T: Set ideo role...");
            var roles = (await DebugOptionsAsync()).Labels.Select(label => JsonNodeHelpers.ReadString(label, "label")).OfType<string>().ToList();
            if (roles.Count == 0)
                throw new InvalidOperationException("The Set ideo role debug action must offer the roles of the colonist's ideoligion.");
            var roleWithWork = false;
            for (var index = 0; index < roles.Count; index++)
            {
                string? holderId = index == 0 ? roleProbeId : null;
                for (var attempt = 0; attempt < 6 && holderId == null; attempt++)
                {
                    var candidate = await SpawnAsync("Colonist");
                    await PawnActionAsync(candidate, "Actions\\T: Set ideo role...");
                    if ((await DebugOptionsAsync()).Labels.Any(label => JsonNodeHelpers.ReadString(label, "label") == roles[index]))
                    {
                        holderId = candidate;
                        continue;
                    }

                    var close = await context.CallGameToolAsync(Step("close_debug_options"), "rimworld/close_window", new { windowType = "Dialog_DebugOptionListLister" }, cancellationToken);
                    context.EnsureSucceeded(close, "Closing the debug option dialog");
                }

                if (holderId == null)
                {
                    context.Note($"None of six spawned colonists offered the role '{roles[index]}', so the scenario skipped it.");
                    continue;
                }

                var roleBaseline = await DetailsAsync(holderId);
                await ChooseDebugOptionAsync(roles[index]);
                await AcknowledgeRoleRequirementErrorAsync(roles[index]);
                var holder = await DetailsAsync(holderId);
                var roleWork = NewlyDisabled(roleBaseline, holder, "workPriorities", "disabled");
                var roleSkills = NewlyDisabled(roleBaseline, holder, "skills", "totallyDisabled");
                foreach (var entry in roleWork)
                {
                    if (JsonNodeHelpers.ReadBoolean(entry, "permanentlyDisabled") != false)
                        throw new InvalidOperationException($"The role '{roles[index]}' must not disable the work type '{JsonNodeHelpers.ReadString(entry, "defName")}' permanently: {entry?.ToJsonString()}");
                }

                foreach (var entry in roleSkills)
                {
                    var violent = JsonNodeHelpers.ReadString(entry, "defName") is "Shooting" or "Melee";
                    if (JsonNodeHelpers.ReadBoolean(entry, "permanentlyDisabled") != violent)
                        throw new InvalidOperationException($"The role '{roles[index]}' must disable the skill '{JsonNodeHelpers.ReadString(entry, "defName")}' permanently only through the Violent tag: {entry?.ToJsonString()}");
                }

                if (roleWork.Count > 0 && roleSkills.Count == 0)
                    throw new InvalidOperationException($"The role '{roles[index]}' disables {roleWork.Count} work types, so it must also disable the skills of those work types.");
                roleWithWork |= roleWork.Count > 0;
            }

            if (roleWithWork == false)
                context.Note($"No role of the ideoligion disables work, so the role check covered no disabled work type: {string.Join(", ", roles)}");

            // Anomaly hediff. Bliss lobotomy disables the Intellectual and ManualSkilled work tags, but not permanently.
            string? lobotomyId = null;
            JsonNode? lobotomyBaseline = null;
            for (var attempt = 0; attempt < 5 && lobotomyId == null; attempt++)
            {
                var candidate = await SpawnAsync("Colonist");
                var details = await DetailsAsync(candidate);
                if (Disabled(details, "Research") == false && JsonNodeHelpers.ReadBoolean(Entry(details, "skills", "Intellectual"), "totallyDisabled") == false)
                    (lobotomyId, lobotomyBaseline) = (candidate, details);
            }

            if (lobotomyId == null)
                throw new InvalidOperationException("None of five spawned colonists could do research.");
            await PawnActionAsync(lobotomyId, "Actions\\Add Hediff...\\Bliss lobotomy");
            await ChooseDebugOptionAsync("(no body part)");
            var lobotomized = await DetailsAsync(lobotomyId);
            if (Entry(lobotomized, "hediffs", "BlissLobotomy") == null)
                throw new InvalidOperationException($"The pawn must have the BlissLobotomy hediff: {JsonNodeHelpers.GetPath(lobotomized, "hediffs")?.ToJsonString()}");
            if (Disabled(lobotomized, "Research") != true || Permanent(lobotomized, "Research") != false)
                throw new InvalidOperationException($"Bliss lobotomy must disable Research, but not permanently: {Entry(lobotomized, "workPriorities", "Research")?.ToJsonString()}");
            var intellectual = Entry(lobotomized, "skills", "Intellectual");
            if (JsonNodeHelpers.ReadBoolean(intellectual, "totallyDisabled") != true || JsonNodeHelpers.ReadBoolean(intellectual, "permanentlyDisabled") != false)
                throw new InvalidOperationException($"Bliss lobotomy must disable the Intellectual skill, but not permanently: {intellectual?.ToJsonString()}");
            var lobotomyPermanent = NewlyDisabled(lobotomyBaseline, lobotomized, "workPriorities", "permanentlyDisabled");
            if (lobotomyPermanent.Count > 0)
                throw new InvalidOperationException($"A hediff must not disable work types permanently: {string.Join(", ", lobotomyPermanent.Select(entry => entry?.ToJsonString()))}");

            // Biotech newborn. A baby is downed, and the human life stage settings disable most work by age.
            var beforeBirth = (await RowsAsync()).Keys.ToHashSet(StringComparer.Ordinal);
            var birthCell = await FindFreeCellAsync();
            var birth = await context.CallGameToolAsync(Step("spawn_newborn"), "rimworld/execute_debug_action", new { path = "Actions\\Spawn Newborn...\\Colonist", x = birthCell.X, z = birthCell.Z }, cancellationToken);
            context.EnsureSucceeded(birth, "Spawning a colonist newborn with the Spawn Newborn debug action");
            var babyRows = (await RowsAsync()).Where(pair => beforeBirth.Contains(pair.Key) == false).ToList();
            if (babyRows.Count != 1)
                throw new InvalidOperationException($"The Spawn Newborn debug action must add exactly one pawn, not {babyRows.Count}.");
            var babyId = babyRows[0].Key;
            spawned.Add(babyId);
            ExpectRow(babyRows[0].Value, "colonist", false, true, "The newborn");
            if (JsonNodeHelpers.ReadBoolean(babyRows[0].Value, "downed") != true)
                throw new InvalidOperationException($"A newborn is downed: {babyRows[0].Value?.ToJsonString()}");
            var baby = await DetailsAsync(babyId);
            foreach (var workType in new[] { "BasicWorker", "Hauling", "Cleaning", "Research" })
            {
                if (Disabled(baby, workType) != true || Permanent(baby, workType) != false)
                    throw new InvalidOperationException($"Age must disable {workType} for a newborn, but not permanently: {Entry(baby, "workPriorities", workType)?.ToJsonString()}");
            }

            if (Disabled(baby, "Patient") != false)
                throw new InvalidOperationException($"A newborn can be a patient: {Entry(baby, "workPriorities", "Patient")?.ToJsonString()}");

            // Biotech gene that suppresses a trait. FireTerror suppresses Pyromaniac, and a suppressed trait disables no work.
            string? pyromaniacId = null;
            for (var attempt = 0; attempt < 5 && pyromaniacId == null; attempt++)
            {
                var candidate = await SpawnAsync("Colonist");
                var details = await DetailsAsync(candidate);
                if (Entry(details, "traits", "Pyromaniac") == null && Disabled(details, "Firefighter") == false)
                    pyromaniacId = candidate;
            }

            if (pyromaniacId == null)
                throw new InvalidOperationException("None of five spawned colonists could fight fires without the Pyromaniac trait.");
            await PawnActionAsync(pyromaniacId, "Actions\\Give Trait...\\pyromaniac (0)");
            var pyromaniac = await DetailsAsync(pyromaniacId);
            if (JsonNodeHelpers.ReadBoolean(Entry(pyromaniac, "traits", "Pyromaniac"), "suppressed") != false
                || Disabled(pyromaniac, "Firefighter") != true || Permanent(pyromaniac, "Firefighter") != true)
                throw new InvalidOperationException($"The Pyromaniac trait must disable Firefighter permanently: {Entry(pyromaniac, "traits", "Pyromaniac")?.ToJsonString()} {Entry(pyromaniac, "workPriorities", "Firefighter")?.ToJsonString()}");
            await PawnActionAsync(pyromaniacId, "Actions\\Add Gene...\\Xenogene\\FireTerror");
            var suppressed = await DetailsAsync(pyromaniacId);
            if (JsonNodeHelpers.ReadBoolean(Entry(suppressed, "traits", "Pyromaniac"), "suppressed") != true || Disabled(suppressed, "Firefighter") != false)
                throw new InvalidOperationException($"The FireTerror gene must suppress the Pyromaniac trait, and Firefighter must be enabled again: {Entry(suppressed, "traits", "Pyromaniac")?.ToJsonString()} {Entry(suppressed, "workPriorities", "Firefighter")?.ToJsonString()}");

            // A berserk colonist keeps its role and is hostile to the player.
            var berserkId = await SpawnAsync("Colonist");
            await PawnActionAsync(berserkId, "Actions\\Mental state...\\Berserk");
            ExpectRow(await RowAsync(berserkId), "colonist", true, true, "The berserk colonist");

            await CheckCountsAsync("before the slave rebellion", slaveId, ghoulId);

            await PawnActionAsync(slaveId, "Actions\\T: Start slave rebellion (aggressive)");
            ExpectRow(await RowAsync(slaveId), "slave", true, true, "The rebelling slave");
            await CheckCountsAsync("during the slave rebellion", slaveId, ghoulId);
        }
        finally
        {
            try
            {
                foreach (var pawnId in spawned)
                {
                    var destroy = await context.CallGameToolAsync(Step("destroy"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId = pawnId }, cancellationToken);
                    if (destroy.Success == false)
                        context.Note($"Could not destroy the spawned pawn '{pawnId}': {destroy.Message}");
                }

                var left = (await RowsAsync()).Keys.Where(spawned.Contains).ToList();
                if (left.Count > 0)
                    context.Note($"Spawned pawns are still on the map: {string.Join(", ", left)}");
                await context.CallGameToolAsync("dlc_pawns.restore_pause", "rimworld/pause_game", new { pause = wasPaused }, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                context.Note($"The cleanup failed: {exception.Message}");
            }
        }
    }

    private static async Task RunRepeatedRowClickAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("repeated_row.wait_for_long_event_idle", cancellationToken);

        var designatorState = await context.CallGameToolAsync("repeated_row.get_designator_state", "rimworld/get_designator_state", new { }, cancellationToken);
        context.EnsureSucceeded(designatorState, "Reading the architect state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(designatorState.StructuredContent, "godMode") == true;

        Exception? scenarioError = null;
        try
        {
            var categories = await context.CallGameToolAsync("repeated_row.list_categories", "rimworld/list_architect_categories", new
            {
                includeHidden = false,
                includeEmpty = false
            }, cancellationToken);
            context.EnsureSucceeded(categories, "Listing architect categories");
            var productionCategoryId = ResolveArchitectCategoryId(JsonNodeHelpers.ReadArray(categories.StructuredContent, "categories"), "Production");

            var designators = await context.CallGameToolAsync("repeated_row.list_designators", "rimworld/list_architect_designators", new
            {
                categoryId = productionCategoryId,
                includeHidden = false
            }, cancellationToken);
            context.EnsureSucceeded(designators, "Listing production designators");
            var spotDesignatorId = ResolveArchitectBuildDesignatorId(JsonNodeHelpers.ReadArray(designators.StructuredContent, "designators"), "CraftingSpot");

            var colonists = await context.CallGameToolAsync("repeated_row.list_colonists", "rimworld/list_colonists", new
            {
                currentMapOnly = true
            }, cancellationToken);
            context.EnsureSucceeded(colonists, "Listing current-map colonists for the crafting spot placement");

            await EnsureGodModeAsync(context, "repeated_row.enable_god_mode", true, cancellationToken);
            var cell = await FindAcceptedArchitectPlacementCellAsync(
                context,
                "repeated_row.find_cell",
                spotDesignatorId,
                colonists.StructuredContent,
                new HashSet<string>(StringComparer.Ordinal),
                cancellationToken);
            var placement = await context.CallGameToolAsync("repeated_row.place_spot", "rimworld/apply_architect_designator", new
            {
                designatorId = spotDesignatorId,
                x = cell.X,
                z = cell.Z,
                keepSelected = false
            }, cancellationToken);
            context.EnsureSucceeded(placement, "Placing a crafting spot with god mode");

            // Repeated clicks on a cell cycle through its things, as for a player. An item can share the cell.
            var spotSelected = false;
            for (var attempt = 1; attempt <= 4 && !spotSelected; attempt++)
            {
                var select = await context.CallGameToolAsync($"repeated_row.select_spot_{attempt}", "rimworld/click_cell", new { x = cell.X, z = cell.Z, button = "left" }, cancellationToken);
                context.EnsureSucceeded(select, "Selecting the crafting spot");
                spotSelected = JsonNodeHelpers.ReadArray(select.StructuredContent, "selectionAfter", "selectedObjects")
                    .Any(selected => string.Equals(JsonNodeHelpers.ReadString(selected, "details", "defName"), "CraftingSpot", StringComparison.Ordinal));
            }

            if (!spotSelected)
                throw new InvalidOperationException($"Clicking cell ({cell.X}, {cell.Z}) did not select the crafting spot.");
            var openBills = await context.CallGameToolAsync("repeated_row.open_bills", "rimworld/open_inspect_tab", new { inspectTabId = "Bills" }, cancellationToken);
            context.EnsureSucceeded(openBills, "Opening the crafting spot's Bills tab");

            for (var bill = 0; bill < 2; bill++)
            {
                var layout = await CaptureBillsLayoutAsync(context, $"repeated_row.layout_before_bill_{bill + 1}", cancellationToken);
                var addBill = await context.CallGameToolAsync($"repeated_row.click_add_bill_{bill + 1}", "rimworld/click_ui_target", new
                {
                    targetId = ReadRequiredString(FindUiElementByLabel(layout.Surface, "Add bill"), "targetId")
                }, cancellationToken);
                context.EnsureSucceeded(addBill, "Opening the Add bill menu");

                var menu = await context.CallGameToolAsync($"repeated_row.read_bill_menu_{bill + 1}", "rimworld/get_context_menu_options", new { }, cancellationToken);
                context.EnsureSucceeded(menu, "Reading the Add bill menu");
                var recipes = JsonNodeHelpers.ReadArray(menu.StructuredContent, "options")
                    .Where(option => JsonNodeHelpers.ReadBoolean(option, "disabled") != true)
                    .ToList();
                if (recipes.Count < 2)
                    throw new InvalidOperationException("The crafting spot must offer at least two enabled recipes.");

                var execute = await context.CallGameToolAsync($"repeated_row.add_bill_{bill + 1}", "rimworld/execute_context_menu_option", new
                {
                    optionIndex = JsonNodeHelpers.ReadInt32(recipes[bill], "index")
                }, cancellationToken);
                context.EnsureSucceeded(execute, "Adding a bill from the Add bill menu");
            }

            var withTwoBills = await CaptureBillsLayoutAsync(context, "repeated_row.layout_two_bills", cancellationToken);
            if (withTwoBills.Rows.Count != 2)
                throw new InvalidOperationException($"The Bills tab must show two bills, but it shows {withTwoBills.Rows.Count}.");
            var first = withTwoBills.Rows[0];
            var second = withTwoBills.Rows[1];
            if (string.Equals(first.Label, second.Label, StringComparison.Ordinal))
                throw new InvalidOperationException($"The two bills must have different labels, but both are '{first.Label}'.");

            var deleteSecond = await context.CallGameToolAsync("repeated_row.delete_second_bill", "rimworld/click_ui_target", new
            {
                targetId = second.DeleteTargetId
            }, cancellationToken);
            context.EnsureSucceeded(deleteSecond, $"Clicking the delete button of bill '{second.Label}'");

            var afterDelete = await CaptureBillsLayoutAsync(context, "repeated_row.layout_after_delete", cancellationToken);
            var remaining = afterDelete.Rows.Select(row => row.Label).ToList();
            if (remaining.Count != 1 || !string.Equals(remaining[0], first.Label, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Deleting bill '{second.Label}' must leave only '{first.Label}', but the Bills tab shows [{string.Join(", ", remaining)}].");

            var deleteFirst = await context.CallGameToolAsync("repeated_row.delete_first_bill", "rimworld/click_ui_target", new
            {
                targetId = afterDelete.Rows[0].DeleteTargetId
            }, cancellationToken);
            context.EnsureSucceeded(deleteFirst, $"Deleting the remaining bill '{first.Label}'");

            context.SetSummaryValue("craftingSpotCell", $"{cell.X},{cell.Z}");
            context.SetSummaryValue("bills", $"{first.Label}; {second.Label}");
        }
        catch (Exception ex)
        {
            scenarioError = ex;
            throw;
        }
        finally
        {
            try
            {
                var clear = await context.CallGameToolAsync("repeated_row.clear_selection", "rimworld/clear_selection", new { }, cancellationToken);
                context.EnsureSucceeded(clear, "Clearing the selection after the repeated-row check");
                await EnsureGodModeAsync(context, "repeated_row.restore_god_mode", originalGodMode, cancellationToken);
            }
            catch (Exception restoreError)
            {
                if (scenarioError is null)
                    throw;

                context.Note($"Failed to clean up after the repeated-row scenario: {restoreError.Message}");
            }
        }
    }

    private sealed record BillRow(string Label, string DeleteTargetId);

    private sealed record BillsLayout(JsonNode? Surface, List<BillRow> Rows);

    // Reads the open Bills tab: the surface that holds the Add bill button, and one row per bill group with the bill
    // label and its delete button, the rightmost icon button on the group's top line.
    private static async Task<BillsLayout> CaptureBillsLayoutAsync(SmokeScenarioContext context, string stepName, CancellationToken cancellationToken)
    {
        var layout = await context.CallGameToolAsync(stepName, "rimworld/get_ui_layout", new { timeoutMs = 3000 }, cancellationToken);
        context.EnsureSucceeded(layout, "Capturing the Bills tab layout");

        var surface = JsonNodeHelpers.ReadArray(layout.StructuredContent, "surfaces")
            .FirstOrDefault(candidate => JsonNodeHelpers.ReadArray(candidate, "elements")
                .Any(element => string.Equals(JsonNodeHelpers.ReadString(element, "label"), "Add bill", StringComparison.Ordinal)))
            ?? throw new InvalidOperationException("No UI surface shows the Add bill button.");

        var rows = new List<BillRow>();
        var elements = JsonNodeHelpers.ReadArray(surface, "elements");
        var scrollIndex = elements.FindIndex(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "scroll_view", StringComparison.Ordinal));
        if (scrollIndex < 0)
            throw new InvalidOperationException("The Bills tab layout has no bill list scroll view.");

        for (var i = scrollIndex + 1; i < elements.Count; i++)
        {
            if (!string.Equals(JsonNodeHelpers.ReadString(elements[i], "kind"), "group", StringComparison.Ordinal))
                continue;

            var top = JsonNodeHelpers.ReadDouble(elements[i], "screenRect", "y");
            var end = elements.FindIndex(i + 1, element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "group", StringComparison.Ordinal));
            var members = elements.Skip(i + 1).Take((end < 0 ? elements.Count : end) - i - 1).ToList();
            var label = members.FirstOrDefault(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "label", StringComparison.Ordinal));
            var delete = members
                .Where(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "icon_button", StringComparison.Ordinal)
                    && Math.Abs((JsonNodeHelpers.ReadDouble(element, "screenRect", "y") ?? double.NaN) - (top ?? double.NaN)) < 0.5)
                .OrderByDescending(element => JsonNodeHelpers.ReadDouble(element, "screenRect", "x"))
                .FirstOrDefault();
            if (label == null || delete == null)
                throw new InvalidOperationException("A bill row in the Bills tab layout has no label or no delete button.");

            rows.Add(new BillRow(ReadRequiredString(label, "label"), ReadRequiredString(delete, "targetId")));
        }

        return new BillsLayout(surface, rows);
    }

    private static JsonNode? FindUiElementByLabel(JsonNode? surface, string label)
    {
        return JsonNodeHelpers.ReadArray(surface, "elements")
            .FirstOrDefault(element => string.Equals(JsonNodeHelpers.ReadString(element, "label"), label, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Could not find a UI layout element labelled '{label}'.");
    }

    private static async Task RunWorldMainTabAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("world_tab.wait_for_long_event_idle", cancellationToken);

        var open = await context.CallGameToolAsync("world_tab.open", "rimworld/open_main_tab", new { mainTabId = "main-tab:World" }, cancellationToken);
        await AssertNoOpenAttentionAsync(context, "world_tab.attention", "Opening the World main tab", cancellationToken);
        context.EnsureSucceeded(open, "Opening the World main tab");
        if (JsonNodeHelpers.ReadBoolean(open.StructuredContent, "after", "worldViewOpen") != true)
            throw new InvalidOperationException("Opening the World main tab must open the world view.");

        var close = await context.CallGameToolAsync("world_tab.close", "rimworld/close_main_tab", new { mainTabId = "main-tab:World" }, cancellationToken);
        context.EnsureSucceeded(close, "Closing the World main tab");
        if (JsonNodeHelpers.ReadBoolean(close.StructuredContent, "after", "worldViewOpen") != false)
            throw new InvalidOperationException("Closing the World main tab must return to the map.");
    }

    private static async Task<bool> ReadUltraSpeedBoostAsync(SmokeScenarioContext context, string stepName, CancellationToken cancellationToken)
    {
        var probe = await context.CallGameToolAsync(stepName, "rimworld/set_time_speed", new { speed = "Paused", ultraSpeedBoost = (bool?)null }, cancellationToken);
        context.EnsureSucceeded(probe, "Reading the ultrafast speed boost");
        return JsonNodeHelpers.ReadBoolean(probe.StructuredContent, "currentUltraSpeedBoost")
            ?? throw new InvalidOperationException("The time-speed response did not report currentUltraSpeedBoost.");
    }

    private static async Task AssertNoOpenAttentionAsync(SmokeScenarioContext context, string stepName, string actionDescription, CancellationToken cancellationToken)
    {
        var attention = await context.CallServerToolAsync(stepName, "games.get_attention", new { gameId = context.GameId }, cancellationToken);
        var item = JsonNodeHelpers.GetPath(attention.StructuredContent, "attention");
        var attentionId = JsonNodeHelpers.ReadString(item, "attentionId");
        if (string.IsNullOrWhiteSpace(attentionId))
            return;

        await context.CallServerToolAsync($"{stepName}.ack", "games.ack_attention", new { gameId = context.GameId, attentionId }, cancellationToken);
        throw new InvalidOperationException($"{actionDescription} opened blocking attention: {JsonNodeHelpers.ReadString(item, "summary")}");
    }

    // Widgets.Label(Rect, TaggedString) calls the string overload, so one draw registers one label.
    private static void AssertNoDuplicateLabels(JsonNode? surface)
    {
        var duplicate = JsonNodeHelpers.ReadArray(surface, "elements")
            .Where(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "label", StringComparison.Ordinal))
            .Where(element => string.IsNullOrEmpty(JsonNodeHelpers.ReadString(element, "label")) == false)
            .GroupBy(element => string.Join("|",
                JsonNodeHelpers.ReadString(element, "label"),
                JsonNodeHelpers.ReadDouble(element, "screenRect", "x"),
                JsonNodeHelpers.ReadDouble(element, "screenRect", "y"),
                JsonNodeHelpers.ReadDouble(element, "screenRect", "width"),
                JsonNodeHelpers.ReadDouble(element, "screenRect", "height")))
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate != null)
            throw new InvalidOperationException($"The layout lists the label '{JsonNodeHelpers.ReadString(duplicate.First(), "label")}' {duplicate.Count()} times at the same screen rectangle.");
    }

    // A listing draws inside a group at its own rect, so a control rect that adds the listing origin again lies to the
    // right of the window.
    private static void AssertElementsInsideSurface(JsonNode? surface)
    {
        var left = JsonNodeHelpers.ReadDouble(surface, "screenRect", "x") ?? throw new InvalidOperationException("The surface has no screen rectangle.");
        var right = left + (JsonNodeHelpers.ReadDouble(surface, "screenRect", "width") ?? 0);
        var outside = JsonNodeHelpers.ReadArray(surface, "elements").FirstOrDefault(element =>
        {
            var x = JsonNodeHelpers.ReadDouble(element, "screenRect", "x");
            var width = JsonNodeHelpers.ReadDouble(element, "screenRect", "width");
            return x == null || width == null || x < left - 1 || x + width > right + 1;
        });
        if (outside != null)
            throw new InvalidOperationException($"The element must lie inside its window from x {left} to {right}: {outside.ToJsonString()}");
    }

    private static async Task RunUiLayoutListingAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("ui_listing.wait_for_long_event_idle", cancellationToken);
        const string NameDialog = "RimWorld.Dialog_AddPreferredName";
        const string OptionsDialog = "RimWorld.Dialog_Options";

        async Task<JsonNode?> OpenAndCaptureAsync(string step, string windowType)
        {
            var open = await context.CallGameToolAsync($"{step}.open", "rimworld/open_window_by_type", new { windowType }, cancellationToken);
            context.EnsureSucceeded(open, $"Opening {windowType}");
            var layout = await context.CallGameToolAsync($"{step}.layout", "rimworld/get_ui_layout", new { }, cancellationToken);
            context.EnsureSucceeded(layout, $"Capturing the layout of {windowType}");
            return JsonNodeHelpers.ReadArray(layout.StructuredContent, "surfaces")
                .FirstOrDefault(surface => string.Equals(JsonNodeHelpers.ReadString(surface, "type"), windowType, StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"The layout must have a surface for {windowType}.");
        }

        try
        {
            // The dialog draws its only label with Listing_Standard.Label, which calls Widgets.Label.
            var nameSurface = await OpenAndCaptureAsync("ui_listing.name_dialog", NameDialog);
            var labels = JsonNodeHelpers.ReadArray(nameSurface, "elements")
                .Where(element => string.Equals(JsonNodeHelpers.ReadString(element, "kind"), "label", StringComparison.Ordinal))
                .Where(element => string.IsNullOrEmpty(JsonNodeHelpers.ReadString(element, "label")) == false)
                .ToList();
            if (labels.Count != 1)
                throw new InvalidOperationException($"{NameDialog} must list its label exactly once: {string.Join(", ", labels.Select(label => label?.ToJsonString()))}");
            await context.CallGameToolAsync("ui_listing.close_name_dialog", "rimworld/close_window", new { windowType = NameDialog }, cancellationToken);

            // The options dialog begins its listing at a nonzero x inside a scroll view.
            var optionsSurface = await OpenAndCaptureAsync("ui_listing.options", OptionsDialog);
            AssertNoDuplicateLabels(optionsSurface);
            AssertElementsInsideSurface(optionsSurface);
        }
        finally
        {
            await context.CallGameToolAsync("ui_listing.cleanup_name_dialog", "rimworld/close_window", new { windowType = NameDialog }, cancellationToken);
            await context.CallGameToolAsync("ui_listing.cleanup_options", "rimworld/close_window", new { windowType = OptionsDialog }, cancellationToken);
        }
    }
}
