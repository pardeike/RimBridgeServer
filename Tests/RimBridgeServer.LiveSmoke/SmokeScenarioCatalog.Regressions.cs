using System.Text.Json.Nodes;

namespace RimBridgeServer.LiveSmoke;

// Live checks for defects that a review of the bridge found in specific game states: forced pauses, the world view,
// held pawns, the draft rules, hidden designators, zone targets, the map edge and a load from a running game.
internal static partial class SmokeScenarioCatalog
{
    public const string TimeAndInputGuardsScenarioName = "time-and-input-guards";
    public const string HeldPawnsAndDraftingScenarioName = "held-pawns-and-drafting";
    public const string ArchitectRulesScenarioName = "architect-rules";
    public const string LoadReadinessScenarioName = "load-readiness";
    public const string CompanionFixtureScenarioName = "companion-fixture";
    public const string ModListCommandLineScenarioName = "mod-list-command-line";
    public const string GridMenuScenarioName = "grid-menu";
    public const string LetterWaitScenarioName = "letter-wait";
    public const string WorldViewToolsScenarioName = "world-view-tools";

    private static IEnumerable<KeyValuePair<string, SmokeScenarioDefinition>> RegressionScenarios()
    {
        yield return new(TimeAndInputGuardsScenarioName, new SmokeScenarioDefinition
        {
            Name = TimeAndInputGuardsScenarioName,
            Description = "Verify that rimworld/set_time_speed refuses a number that is not a time speed. Open the force-pausing Dialog_Options and verify that rimworld/pause_game unpauses and pauses by the time speed. Verify that rimworld/close_window without a type closes the dialog and not an ImmediateWindow. Open the World tab and verify that rimworld/click_cell refuses and rimworld/jump_camera_to_cell shows the map. Verify that rimworld/get_ui_layout does not list the rows of a debug option dialog that lie below its bottom edge. Verify that rimworld/switch_language refuses to switch while a game runs.",
            RunAsync = RunTimeAndInputGuardsAsync
        });
        yield return new(HeldPawnsAndDraftingScenarioName, new SmokeScenarioDefinition
        {
            Name = HeldPawnsAndDraftingScenarioName,
            Description = "Order a colonist into a spawned cryptosleep casket. Verify that rimworld/list_pawns and rimworld/get_pawn_details report the held pawn with heldBy, its map and the casket cell, and that a debug action can target it. Verify that rimworld/set_draft drafts through the game's toggle, reports changed, and refuses a downed colonist with the game's reason. Verify that rimworld/select_pawn selects an animal, and that rimworld/list_selected_gizmos lists at most five owners of a gizmo that six colonists share.",
            RunAsync = RunHeldPawnsAndDraftingAsync
        });
        yield return new(ArchitectRulesScenarioName, new SmokeScenarioDefinition
        {
            Name = ArchitectRulesScenarioName,
            Description = "With god mode off, verify that a build designator that the game hides is not listed by default and that applying it fails. Make two stockpiles, target the first with rimworld/set_zone_target, and verify that an apply over the gap and the second stockpile adds only the gap, reports the second stockpile's cells as rejected and leaves them in the second stockpile. Verify that an apply that does not connect to the target fails. Verify that a bed, which the game places one per click, refuses a rectangle. Verify that rimworld/spawn_thing refuses a 4x4 building that does not fit at the map corner without an error log.",
            RunAsync = RunArchitectRulesAsync
        });
        yield return new(CompanionFixtureScenarioName, new SmokeScenarioDefinition
        {
            Name = CompanionFixtureScenarioName,
            Description = "Needs the test fixture from scripts/deploy-live-fixture.sh. Verify that discovery skips the fixture tool whose parameter type cannot load and keeps the others. Call fixture tools with a string array, a list of numbers and a request object, and read list, array and dictionary results. Verify that NextFrameAsync waits for a later frame and that an SDK call with a timeout ends with capability.timed_out. Verify that rimworld/reload_mod_settings loads the saved values into the settings object that the fixture mod holds.",
            RunAsync = RunCompanionFixtureAsync
        });
        yield return new(ModListCommandLineScenarioName, new SmokeScenarioDefinition
        {
            Name = ModListCommandLineScenarioName,
            Description = "Needs a game started with a -mod command-line mod list. Verify that rimworld/get_mod_configuration_status reports modListFromCommandLine, and that rimworld/set_mod_enabled with save reports saved false with the reason, because RimWorld does not write ModsConfig.xml then.",
            RunAsync = RunModListCommandLineAsync
        });
        yield return new(GridMenuScenarioName, new SmokeScenarioDefinition
        {
            Name = GridMenuScenarioName,
            Description = "Open the Architect tab with god mode, choose the Floors category and click the carpet dropdown, which opens a FloatMenuGrid. Verify that rimworld/get_context_menu_options lists its colours by name and that rimworld/execute_context_menu_option selects the blue carpet.",
            RunAsync = RunGridMenuAsync
        });
        yield return new(LetterWaitScenarioName, new SmokeScenarioDefinition
        {
            Name = LetterWaitScenarioName,
            Description = "Needs the test fixture. Queue a fixture letter a few hundred ticks ahead and run rimworld/play_until_letter at Ultrafast. Verify that the game stops within a few ticks of the letter's arrival.",
            RunAsync = RunLetterWaitAsync
        });
        yield return new(WorldViewToolsScenarioName, new SmokeScenarioDefinition
        {
            Name = WorldViewToolsScenarioName,
            Description = "Needs the test fixture. Select the colony's world tile with rimworld/select_world_tile, and verify that rimworld/list_inspect_tabs and rimworld/open_inspect_tab use the world inspect pane. Select the colony's settlement. Start a fixture tile picker, select a tile, and confirm it with the Next button that rimworld/get_ui_layout lists on the tile_picker surface.",
            RunAsync = RunWorldViewToolsAsync
        });
        yield return new(LoadReadinessScenarioName, new SmokeScenarioDefinition
        {
            Name = LoadReadinessScenarioName,
            Description = "Save the game, play on, and load the save with rimworld/load_game_ready and the default mapData readiness. Verify that the reply describes the loaded game and not the game that was running when the load was queued.",
            RunAsync = RunLoadReadinessAsync
        });
    }

    private static bool? ReplySuccess(JsonNode? reply) => JsonNodeHelpers.ReadBoolean(reply, "success");

    // The harness reports a reply with success false as a failed call, so an expected refusal is checked here.
    private static async Task<ToolInvocationResult> ExpectRefusalAsync(SmokeScenarioContext context, string step, string tool, object arguments, string mustContain, CancellationToken cancellationToken)
    {
        var reply = await context.CallGameToolAsync(step, tool, arguments, cancellationToken);
        if (reply.Success)
            throw new InvalidOperationException($"{tool} must refuse here: {reply.StructuredContent?.ToJsonString()}");
        if (ReadReplyMessage(reply).Contains(mustContain, StringComparison.OrdinalIgnoreCase) == false)
            throw new InvalidOperationException($"The refusal of {tool} must say '{mustContain}': {ReadReplyMessage(reply)}");
        return reply;
    }

    private static async Task RunTimeAndInputGuardsAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("guards.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"guards.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        // Enum.TryParse accepts any number, but 5 is not a TimeSpeed.
        await ExpectRefusalAsync(context, Step("bad_speed"), "rimworld/set_time_speed", new { speed = "5" }, "Unknown time speed", cancellationToken);

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        try
        {
            // Dialog_Options forces a pause. TickManager.Paused is then true at every time speed.
            await CallAsync("open_options", "rimworld/open_window_by_type", new { windowType = "Dialog_Options" }, "Opening Dialog_Options");
            var unpause = await CallAsync("unpause_forced", "rimworld/pause_game", new { pause = false }, "Unpausing during a forced pause");
            if (ReplySuccess(unpause) != true || JsonNodeHelpers.ReadString(unpause, "timeSpeed") == "Paused" || JsonNodeHelpers.ReadBoolean(unpause, "forcePaused") != true)
                throw new InvalidOperationException($"Unpausing during a forced pause must set a running time speed and report forcePaused: {unpause?.ToJsonString()}");

            var pause = await CallAsync("pause_forced", "rimworld/pause_game", new { pause = true }, "Pausing during a forced pause");
            if (ReplySuccess(pause) != true || JsonNodeHelpers.ReadString(pause, "timeSpeed") != "Paused")
                throw new InvalidOperationException($"Pausing during a forced pause must set the time speed Paused: {pause?.ToJsonString()}");

            // An ImmediateWindow, such as a tooltip, is often the top window. Without a type, the dialog must close.
            var close = await CallAsync("close_top", "rimworld/close_window", new { }, "Closing the top window");
            if (JsonNodeHelpers.ReadArray(close, "closedWindowTypes").All(type => type?.GetValue<string>() != "RimWorld.Dialog_Options"))
                throw new InvalidOperationException($"rimworld/close_window without a type must close Dialog_Options: {close?.ToJsonString()}");
            if (JsonNodeHelpers.ReadString(close, "state", "timeSpeed") != "Paused")
                throw new InvalidOperationException($"The pause from the forced pause must hold after the dialog closes: {close?["state"]?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_options"), "rimworld/close_window", new { windowType = "Dialog_Options" }, cancellationToken);
            await context.CallGameToolAsync(Step("pause_again"), "rimworld/pause_game", new { pause = true }, cancellationToken);
        }

        // A map click while the world view is open would act on the world map.
        var colonists = await CallAsync("list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, "Listing current-map colonists");
        var origin = ResolveColonistSearchOrigin(colonists);
        var open = await CallAsync("open_world", "rimworld/open_main_tab", new { mainTabId = "main-tab:World" }, "Opening the World tab");
        if (JsonNodeHelpers.ReadBoolean(open, "after", "worldViewOpen") != true)
            throw new InvalidOperationException("Opening the World tab must open the world view.");
        try
        {
            var click = await context.CallGameToolAsync(Step("click_in_world_view"), "rimworld/click_cell", new { x = origin.X, z = origin.Z }, cancellationToken);
            if (click.Success && ReplySuccess(click.StructuredContent) != false)
                throw new InvalidOperationException($"rimworld/click_cell must refuse while the world view is open: {click.StructuredContent?.ToJsonString()}");
            if (ReadReplyMessage(click).Contains("world view", StringComparison.OrdinalIgnoreCase) == false)
                throw new InvalidOperationException($"The refusal must name the world view: {ReadReplyMessage(click)}");

            await CallAsync("jump_to_map", "rimworld/jump_camera_to_cell", new { x = origin.X, z = origin.Z }, "Jumping the camera to a map cell");
            var ui = await CallAsync("ui_state", "rimworld/get_ui_state", new { }, "Reading the UI state");
            if (JsonNodeHelpers.ReadBoolean(ui, "worldViewOpen") != false)
                throw new InvalidOperationException($"A camera jump to a map cell must show the map: {ui?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_world"), "rimworld/close_main_tab", new { mainTabId = "main-tab:World" }, cancellationToken);
        }

        // A debug option dialog starts a new column only after a row passed its bottom edge, so the game clips the
        // last rows of each column. get_ui_layout must not list them as visible.
        var pawnId = ReadRequiredString(JsonNodeHelpers.ReadArray(colonists, "colonists").FirstOrDefault(), "pawnId");
        await CallAsync("open_body_parts", "rimworld/execute_debug_action", new { path = "Actions\\Add Hediff...\\Cut", pawnId }, "Opening the body part dialog of a debug action");
        try
        {
            var layout = await CallAsync("lister_layout", "rimworld/get_ui_layout", new { }, "Reading the layout of the debug option dialog");
            var lister = JsonNodeHelpers.ReadArray(layout, "surfaces").FirstOrDefault(surface => JsonNodeHelpers.ReadString(surface, "type") == "LudeonTK.Dialog_DebugOptionListLister")
                ?? throw new InvalidOperationException("The debug action must open a Dialog_DebugOptionListLister.");
            var bottom = (JsonNodeHelpers.ReadDouble(lister, "screenRect", "y") ?? 0) + (JsonNodeHelpers.ReadDouble(lister, "screenRect", "height") ?? 0);
            var clipped = JsonNodeHelpers.ReadArray(lister, "elements").Where(element => (JsonNodeHelpers.ReadDouble(element, "screenRect", "y") ?? 0) >= bottom).ToList();
            if (clipped.Count > 0)
                throw new InvalidOperationException($"get_ui_layout must not list rows below the bottom edge of the window: {clipped[0]?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_lister"), "rimworld/close_window", new { windowType = "Dialog_DebugOptionListLister" }, cancellationToken);
        }

        // A language switch reloads all defs, which would end the running game.
        var languages = await CallAsync("list_languages", "rimworld/list_languages", new { }, "Listing languages");
        var activeId = JsonNodeHelpers.ReadString(languages, "activeLanguageId");
        var other = JsonNodeHelpers.ReadArray(languages, "languages")
            .FirstOrDefault(language => JsonNodeHelpers.ReadBoolean(language, "isActive") != true && JsonNodeHelpers.ReadBoolean(language, "hasErrors") != true);
        if (other == null)
        {
            context.Note("Only one language is installed, so the in-game language switch check did not run.");
            return;
        }

        var query = ReadRequiredString(other, "recommendedQuery");
        await ExpectRefusalAsync(context, Step("switch_language"), "rimworld/switch_language", new { language = query }, "main menu", cancellationToken);
        var languagesAfter = await CallAsync("list_languages_after", "rimworld/list_languages", new { }, "Listing languages again");
        if (JsonNodeHelpers.ReadString(languagesAfter, "activeLanguageId") != activeId || JsonNodeHelpers.ReadString(languagesAfter, "state", "programState") != "Playing")
            throw new InvalidOperationException($"The refused switch must keep the language and the game: {languagesAfter?.ToJsonString()}");
    }

    private static string ReadReplyMessage(ToolInvocationResult result)
    {
        return JsonNodeHelpers.ReadString(result.StructuredContent, "message") ?? result.Message ?? string.Empty;
    }

    private static async Task RunHeldPawnsAndDraftingAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("held_pawns.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"held_pawns.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        var colonists = await CallAsync("list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, "Listing current-map colonists");
        var mapId = ReadRequiredString(JsonNodeHelpers.ReadArray(colonists, "colonists").FirstOrDefault(), "mapId");
        var origin = ResolveColonistSearchOrigin(colonists);

        // The scenario uses colonists of its own and removes them at the end, so no later scenario finds a colonist
        // in a casket or a downed colonist.
        var spawned = new List<string>();
        async Task<string> SpawnColonistAsync(string step)
        {
            var cell = await CallAsync(step + "_cell", "rimworld/find_random_cell_near", new { x = origin.X, z = origin.Z, startingSearchRadius = 2, maxSearchRadius = 12, requireStandable = true, requireNoImpassableThings = true }, "Finding a cell for a colonist");
            var spawn = await CallAsync(step, "rimworld/spawn_thing", new { defName = "Colonist", x = JsonNodeHelpers.ReadInt32(cell, "cell", "x"), z = JsonNodeHelpers.ReadInt32(cell, "cell", "z") }, "Spawning a colonist");
            var id = ReadRequiredString(spawn, "thingId");
            spawned.Add(id);
            return id;
        }

        var sleeperId = await SpawnColonistAsync("spawn_sleeper");
        var drafteeId = await SpawnColonistAsync("spawn_draftee");
        try
        {
            // A gizmo of a large selection lists at most five owners and counts the rest.
            var group = new List<string> { sleeperId, drafteeId };
            for (var extra = 0; extra < 4; extra++)
                group.Add(await SpawnColonistAsync("spawn_group"));
            await CallAsync("clear_for_group", "rimworld/clear_selection", new { }, "Clearing the selection");
            foreach (var member in group)
                await CallAsync("select_group", "rimworld/select_pawn", new { pawnId = member, append = true }, "Selecting a colonist of the group");
            var groupGizmos = await CallAsync("group_gizmos", "rimworld/list_selected_gizmos", new { }, "Listing the gizmos of six colonists");
            var shared = JsonNodeHelpers.ReadArray(groupGizmos, "gizmos").FirstOrDefault(gizmo => JsonNodeHelpers.ReadInt32(gizmo, "ownerCount") == 6)
                ?? throw new InvalidOperationException($"Six selected colonists must share a gizmo: {groupGizmos?.ToJsonString()}");
            if (JsonNodeHelpers.ReadArray(shared, "owners").Count != 5 || JsonNodeHelpers.ReadInt32(shared, "ownersOmitted") != 1
                || JsonNodeHelpers.ReadInt32(groupGizmos, "page", "total") != JsonNodeHelpers.ReadInt32(groupGizmos, "gizmoCount"))
                throw new InvalidOperationException($"A shared gizmo must list five owners, omit one, and the reply must be paged: {shared.ToJsonString()}");
            await CallAsync("clear_after_group", "rimworld/clear_selection", new { }, "Clearing the selection");


            // A casket is 1x2. The colonist walks to it after the context-menu order.
            var found = await CallAsync("find_casket_cell", "rimworld/find_random_cell_near", new
            {
                x = origin.X,
                z = origin.Z,
                startingSearchRadius = 3,
                maxSearchRadius = 20,
                requireStandable = true,
                requireNoImpassableThings = true,
                width = 1,
                height = 2
            }, "Finding a cell for a cryptosleep casket");
            var casketX = JsonNodeHelpers.ReadInt32(found, "cell", "x") ?? throw new InvalidOperationException("No casket cell x.");
            var casketZ = JsonNodeHelpers.ReadInt32(found, "cell", "z") ?? throw new InvalidOperationException("No casket cell z.");
            var casket = await CallAsync("spawn_casket", "rimworld/spawn_thing", new { defName = "CryptosleepCasket", x = casketX, z = casketZ }, "Spawning a cryptosleep casket");
            var casketId = ReadRequiredString(casket, "thingId");
            spawned.Add(casketId);

            await CallAsync("select_sleeper", "rimworld/select_pawn", new { pawnId = sleeperId }, "Selecting the colonist for the casket");
            var menu = await CallAsync("casket_menu", "rimworld/open_context_menu", new { x = casketX, z = casketZ }, "Opening the context menu on the casket");
            var enter = JsonNodeHelpers.ReadArray(menu, "options")
                .FirstOrDefault(option => (JsonNodeHelpers.ReadString(option, "label") ?? string.Empty).Contains("cryptosleep", StringComparison.OrdinalIgnoreCase)
                    && JsonNodeHelpers.ReadBoolean(option, "disabled") != true)
                ?? throw new InvalidOperationException($"The casket context menu must offer to enter it: {menu?.ToJsonString()}");
            await CallAsync("enter_casket", "rimworld/execute_context_menu_option", new { optionIndex = JsonNodeHelpers.ReadInt32(enter, "index") ?? 1 }, "Ordering the colonist into the casket");

            JsonNode? sleeper = null;
            for (var attempt = 0; attempt < 12; attempt++)
            {
                await CallAsync("play", "rimworld/play_for", new { durationMs = 1000, speed = "Superfast" }, "Letting the colonist walk to the casket");
                sleeper = await CallAsync("sleeper_details", "rimworld/get_pawn_details", new { pawnId = sleeperId }, "Reading the colonist");
                if (JsonNodeHelpers.ReadString(sleeper, "pawn", "heldBy", "thingId") == casketId)
                    break;
            }

            await CallAsync("pause_after_walk", "rimworld/pause_game", new { pause = true }, "Pausing the game");
            if (JsonNodeHelpers.ReadString(sleeper, "pawn", "heldBy", "thingId") != casketId
                || JsonNodeHelpers.ReadBoolean(sleeper, "pawn", "spawned") != false
                || JsonNodeHelpers.ReadString(sleeper, "pawn", "mapId") != mapId
                || JsonNodeHelpers.ReadInt32(sleeper, "pawn", "position", "x") != casketX
                || JsonNodeHelpers.ReadInt32(sleeper, "pawn", "position", "z") != casketZ)
                throw new InvalidOperationException($"A colonist in a casket must report heldBy the casket, the map and the casket cell: {sleeper?["pawn"]?.ToJsonString()}");

            var colonistList = await CallAsync("list_pawns", "rimworld/list_pawns", new { role = "colonist" }, "Listing colonists");
            var sleeperRow = JsonNodeHelpers.ReadArray(colonistList, "pawns").FirstOrDefault(row => JsonNodeHelpers.ReadString(row, "pawnId") == sleeperId)
                ?? throw new InvalidOperationException("rimworld/list_pawns must list the colonist in the casket.");
            if (JsonNodeHelpers.ReadString(sleeperRow, "heldBy", "thingId") != casketId || JsonNodeHelpers.ReadInt32(sleeperRow, "position", "x") != casketX)
                throw new InvalidOperationException($"The list row of the held colonist must have heldBy and the casket cell: {sleeperRow.ToJsonString()}");

            // The game's debug tool targets the pawns at a cell, including held pawns.
            var ageBefore = JsonNodeHelpers.ReadInt32(sleeper, "identity", "ageBiologicalYears") ?? throw new InvalidOperationException("identity must report the biological age.");
            var birthday = await context.CallGameToolAsync(Step("birthday"), "rimworld/execute_debug_action", new { path = "Actions\\T: Force Birthday", pawnId = sleeperId }, cancellationToken);
            if (!birthday.Success || ReplySuccess(birthday.StructuredContent) != true)
                throw new InvalidOperationException($"A debug action must target the colonist in the casket: {ReadReplyMessage(birthday)}");
            var aged = await CallAsync("aged_details", "rimworld/get_pawn_details", new { pawnId = sleeperId }, "Reading the colonist after the birthday");
            if (JsonNodeHelpers.ReadInt32(aged, "identity", "ageBiologicalYears") != ageBefore + 1)
                throw new InvalidOperationException($"The forced birthday must add one year: {aged?["identity"]?.ToJsonString()}");

            // The draft rules come from the game's draft toggle.
            var draft = await CallAsync("draft", "rimworld/set_draft", new { pawnId = drafteeId, drafted = true }, "Drafting a colonist");
            if (ReplySuccess(draft) != true || JsonNodeHelpers.ReadBoolean(draft, "drafted") != true || JsonNodeHelpers.ReadBoolean(draft, "changed") != true)
                throw new InvalidOperationException($"Drafting a colonist must succeed and report changed: {draft?.ToJsonString()}");
            var again = await CallAsync("draft_again", "rimworld/set_draft", new { pawnId = drafteeId, drafted = true }, "Drafting the colonist again");
            if (ReplySuccess(again) != true || JsonNodeHelpers.ReadBoolean(again, "changed") != false)
                throw new InvalidOperationException($"Drafting a drafted colonist must succeed without a change: {again?.ToJsonString()}");
            var undraft = await CallAsync("undraft", "rimworld/set_draft", new { pawnId = drafteeId, drafted = false }, "Undrafting the colonist");
            if (JsonNodeHelpers.ReadBoolean(undraft, "drafted") != false)
                throw new InvalidOperationException($"Undrafting must undraft the colonist: {undraft?.ToJsonString()}");

            await CallAsync("down", "rimworld/execute_debug_action", new { path = "Actions\\T: Damage Until Down", pawnId = drafteeId }, "Downing the colonist");
            var downed = await CallAsync("downed_details", "rimworld/get_pawn_details", new { pawnId = drafteeId }, "Reading the downed colonist");
            if (JsonNodeHelpers.ReadBoolean(downed, "pawn", "downed") != true)
                throw new InvalidOperationException("The debug action must down the colonist.");
            var downedDraft = await ExpectRefusalAsync(context, Step("draft_downed"), "rimworld/set_draft", new { pawnId = drafteeId, drafted = true }, "does not allow drafting", cancellationToken);
            if (string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(downedDraft.StructuredContent, "disabledReason")))
                throw new InvalidOperationException($"Drafting a downed colonist must give the game's reason: {downedDraft.StructuredContent?.ToJsonString()}");

            // As a click in the game, select_pawn selects any spawned pawn of the current map.
            var animals = await CallAsync("list_animals", "rimworld/list_pawns", new { role = "animal" }, "Listing animals");
            var animalId = JsonNodeHelpers.ReadArray(animals, "pawns").Select(row => JsonNodeHelpers.ReadString(row, "pawnId")).FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
            if (animalId == null)
            {
                var cell = await CallAsync("find_animal_cell", "rimworld/find_random_cell_near", new { x = origin.X, z = origin.Z, startingSearchRadius = 3, maxSearchRadius = 15, requireStandable = true, requireNoImpassableThings = true }, "Finding a cell for an animal");
                var muffalo = await CallAsync("spawn_muffalo", "rimworld/spawn_thing", new { defName = "Muffalo", x = JsonNodeHelpers.ReadInt32(cell, "cell", "x"), z = JsonNodeHelpers.ReadInt32(cell, "cell", "z") }, "Spawning a Muffalo");
                animalId = ReadRequiredString(muffalo, "thingId");
            }

            var select = await CallAsync("select_animal", "rimworld/select_pawn", new { pawnId = animalId }, "Selecting an animal");
            if (ReplySuccess(select) != true || JsonNodeHelpers.ReadBoolean(select, "selected", "selected") != true)
                throw new InvalidOperationException($"rimworld/select_pawn must select an animal: {select?.ToJsonString()}");
            await context.CallGameToolAsync(Step("clear_selection"), "rimworld/clear_selection", new { }, cancellationToken);
        }
        finally
        {
            // T: Destroy destroys every thing on the cell of its target. The casket goes with its sleeper.
            foreach (var thingId in spawned.AsEnumerable().Reverse())
                await context.CallGameToolAsync(Step("destroy"), "rimworld/execute_debug_action", new { path = "Actions\\T: Destroy", thingId }, cancellationToken);
            var rows = await context.CallGameToolAsync(Step("list_after"), "rimworld/list_pawns", new { role = "colonist" }, cancellationToken);
            var left = JsonNodeHelpers.ReadArray(rows.StructuredContent, "pawns").Select(row => JsonNodeHelpers.ReadString(row, "pawnId")).Where(spawned.Contains).ToList();
            if (left.Count > 0)
                context.Note($"The cleanup left the spawned colonists {string.Join(", ", left)}.");
        }
    }

    private static async Task RunArchitectRulesAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("architect_rules.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"architect_rules.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        var initialState = await CallAsync("designator_state", "rimworld/get_designator_state", new { }, "Reading the designator state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initialState, "godMode") == true;
        var colonists = await CallAsync("list_colonists", "rimworld/list_colonists", new { currentMapOnly = true }, "Listing current-map colonists");
        var origin = ResolveColonistSearchOrigin(colonists);
        var zoneIds = new List<string>();
        string? stockpileId = null;

        try
        {
            await EnsureGodModeAsync(context, Step("god_mode_off"), false, cancellationToken);

            // A designator that the game hides, for example because its research is not finished.
            var categories = JsonNodeHelpers.ReadArray(await CallAsync("categories", "rimworld/list_architect_categories", new { includeHidden = false, includeEmpty = false }, "Listing categories"), "categories");
            JsonNode? hidden = null;
            string? hiddenCategoryId = null;
            foreach (var category in categories)
            {
                var categoryId = ReadRequiredString(category, "id");
                var all = await CallAsync("designators_all", "rimworld/list_architect_designators", new { categoryId, includeHidden = true }, $"Listing all designators of '{categoryId}'");
                hidden = JsonNodeHelpers.ReadArray(all, "designators").FirstOrDefault(entry => JsonNodeHelpers.ReadBoolean(entry, "visible") == false
                    && JsonNodeHelpers.ReadString(entry, "kind") == "build"
                    && JsonNodeHelpers.ReadBoolean(entry, "actionable") != false);
                if (hidden != null)
                {
                    hiddenCategoryId = categoryId;
                    break;
                }
            }

            if (hidden == null)
            {
                context.Note("Every build designator is available in this game, so the hidden-designator check did not run.");
            }
            else
            {
                var hiddenId = ReadRequiredString(hidden, "id");
                var visibleList = await CallAsync("designators_visible", "rimworld/list_architect_designators", new { categoryId = hiddenCategoryId, includeHidden = false }, "Listing visible designators");
                if (JsonNodeHelpers.ReadArray(visibleList, "designators").Any(entry => JsonNodeHelpers.ReadString(entry, "id") == hiddenId))
                    throw new InvalidOperationException($"The default listing must leave out the hidden designator '{hiddenId}'.");
                await ExpectRefusalAsync(context, Step("apply_hidden"), "rimworld/apply_architect_designator", new { designatorId = hiddenId, x = origin.X, z = origin.Z, dryRun = true }, "not available", cancellationToken);
                context.SetSummaryValue("hiddenDesignatorId", hiddenId);
            }

            // A bed has no draw style category, so the game places it one per click and never drags it.
            var furniture = JsonNodeHelpers.ReadArray(await CallAsync("furniture", "rimworld/list_architect_designators", new { categoryId = ResolveArchitectCategoryId(categories, "Furniture"), includeHidden = true }, "Listing furniture designators"), "designators");
            var bedId = ResolveArchitectBuildDesignatorId(furniture, "Bed");
            var bed = furniture.First(entry => JsonNodeHelpers.ReadString(entry, "id") == bedId);
            if (JsonNodeHelpers.ReadBoolean(bed, "supportsRectangleApplication") != false)
                throw new InvalidOperationException($"The bed designator must not support rectangles: {bed?.ToJsonString()}");
            await ExpectRefusalAsync(context, Step("bed_rectangle"), "rimworld/apply_architect_designator", new { designatorId = bedId, x = origin.X, z = origin.Z, width = 2, height = 2, dryRun = true }, "one thing per click", cancellationToken);

            // Two stockpiles in one row with a two-cell gap, and one row below them that does not touch them.
            var zoneCategoryId = ResolveArchitectCategoryId(categories, "Zone");
            var zoneDesignators = JsonNodeHelpers.ReadArray(await CallAsync("zone_designators", "rimworld/list_architect_designators", new { categoryId = zoneCategoryId }, "Listing zone designators"), "designators");
            stockpileId = ResolveArchitectDesignatorIdByClassName(zoneDesignators, "RimWorld.Designator_ZoneAddStockpile_Resources");
            var row = await FindAcceptedArchitectPlacementCellAsync(context, Step("find_zone_rect"), stockpileId, colonists, new HashSet<string>(StringComparer.Ordinal), cancellationToken, width: 8, height: 3, minRadius: 12, maxRadius: 40);

            async Task<(string ZoneId, JsonNode? Reply)> ApplyStockpileAsync(string step, int x, int z, int width)
            {
                var reply = await CallAsync(step, "rimworld/apply_architect_designator", new { designatorId = stockpileId, x, z, width, height = 1 }, $"Applying a stockpile at ({x}, {z})");
                return (JsonNodeHelpers.ReadString(reply, "zone", "id") ?? string.Empty, reply);
            }

            var (zoneA, _) = await ApplyStockpileAsync("stockpile_a", row.X, row.Z, 3);
            var (zoneB, _) = await ApplyStockpileAsync("stockpile_b", row.X + 5, row.Z, 3);
            zoneIds.AddRange([zoneA, zoneB]);
            if (string.IsNullOrEmpty(zoneA) || string.IsNullOrEmpty(zoneB) || zoneA == zoneB)
                throw new InvalidOperationException($"The two applies must make two stockpiles, not '{zoneA}' and '{zoneB}'.");

            await CallAsync("target_a", "rimworld/set_zone_target", new { designatorId = stockpileId, zoneId = zoneA }, "Targeting the first stockpile");
            var (grownZone, grow) = await ApplyStockpileAsync("grow_a", row.X, row.Z, 8);
            var rejectedReasons = JsonNodeHelpers.ReadArray(grow, "rejectedCells").Select(cell => JsonNodeHelpers.ReadString(cell, "reason") ?? string.Empty).ToList();
            if (grownZone != zoneA || JsonNodeHelpers.ReadInt32(grow, "appliedCellCount") != 2 || rejectedReasons.Count(reason => reason.Contains("belongs to the zone", StringComparison.Ordinal)) != 3)
                throw new InvalidOperationException($"Growing the target over the gap and the second stockpile must add the two gap cells and reject the three cells of the second stockpile: {grow?.ToJsonString()}");

            async Task<string?> ZoneAtAsync(int x, int z) => JsonNodeHelpers.ReadString(await CallAsync("cell_zone", "rimworld/get_cell_info", new { x, z }, $"Reading cell ({x}, {z})"), "cell", "zone", "id");
            if (await ZoneAtAsync(row.X + 4, row.Z) != zoneA || await ZoneAtAsync(row.X + 6, row.Z) != zoneB)
                throw new InvalidOperationException("The gap must be in the first stockpile and the second stockpile must keep its cells.");

            var apart = await context.CallGameToolAsync(Step("grow_apart"), "rimworld/apply_architect_designator", new { designatorId = stockpileId, x = row.X, z = row.Z + 2, width = 3, height = 1 }, cancellationToken);
            if (apart.Success
                || JsonNodeHelpers.ReadArray(apart.StructuredContent, "rejectedCells").Any(cell => (JsonNodeHelpers.ReadString(cell, "reason") ?? string.Empty).Contains("does not connect", StringComparison.Ordinal)) == false
                || !string.IsNullOrEmpty(await ZoneAtAsync(row.X, row.Z + 2)))
                throw new InvalidOperationException($"Cells that do not connect to the target must be rejected and stay unzoned: {apart.StructuredContent?.ToJsonString()}");
        }
        finally
        {
            if (stockpileId != null)
                await context.CallGameToolAsync(Step("clear_target"), "rimworld/set_zone_target", new { designatorId = stockpileId }, cancellationToken);
            foreach (var zoneId in zoneIds.Where(id => !string.IsNullOrEmpty(id)))
                await context.CallGameToolAsync(Step("delete_zone"), "rimworld/delete_zone", new { zoneId }, cancellationToken);
            await context.CallGameToolAsync(Step("cancel"), "rimworld/press_cancel", new { }, cancellationToken);
            await EnsureGodModeAsync(context, Step("restore_god_mode"), originalGodMode, cancellationToken);
        }

        // GenSpawn.Spawn logs an error and returns null for a thing that does not fit in the map.
        await ExpectRefusalAsync(context, Step("spawn_at_corner"), "rimworld/spawn_thing", new { defName = "SolarGenerator", x = 0, z = 0 }, "does not fit", cancellationToken);
        await AssertNoOpenAttentionAsync(context, Step("corner_attention"), "Spawning a building at the map corner", cancellationToken);
    }

    // Called from the floor dropdown scenario with god mode on. The game selects a dropdown child, not the dropdown, and
    // a dropdown id must stay the same when another child becomes active. A floor keeps the terrain under it.
    private static async Task RunDropdownChildChecksAsync(
        SmokeScenarioContext context,
        string floorsCategoryId,
        IReadOnlyList<JsonNode?> designators,
        string dropdownParentId,
        string firstChildId,
        (int X, int Z) usedRect,
        JsonNode? colonists,
        CancellationToken cancellationToken)
    {
        var stepIndex = 0;
        string Step(string name) => $"architect_floor.child_{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        var sibling = designators.FirstOrDefault(entry => JsonNodeHelpers.ReadString(entry, "parentId") == dropdownParentId
                && JsonNodeHelpers.ReadString(entry, "id") != firstChildId
                && !string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(entry, "buildableDefName")))
            ?? throw new InvalidOperationException($"The dropdown '{dropdownParentId}' must have a second floor.");
        var siblingId = ReadRequiredString(sibling, "id");
        var siblingTerrain = ReadRequiredString(sibling, "buildableDefName");

        await CallAsync("select", "rimworld/select_architect_designator", new { designatorId = siblingId }, "Selecting the second floor of the dropdown");
        var state = await CallAsync("state", "rimworld/get_designator_state", new { }, "Reading the designator state");
        if (JsonNodeHelpers.ReadString(state, "designatorState", "selectedDesignatorId") != siblingId
            || JsonNodeHelpers.ReadString(state, "designatorState", "selectedContainerDesignatorId") != dropdownParentId)
            throw new InvalidOperationException($"The selected designator must be the second floor in its dropdown: {state?["designatorState"]?.ToJsonString()}");

        var relisted = await CallAsync("relist", "rimworld/list_architect_designators", new { categoryId = floorsCategoryId }, "Listing the floor designators again");
        var ids = JsonNodeHelpers.ReadArray(relisted, "designators").Select(entry => JsonNodeHelpers.ReadString(entry, "id")).ToHashSet(StringComparer.Ordinal);
        var lost = designators.Select(entry => JsonNodeHelpers.ReadString(entry, "id")).Where(id => id != null && !ids.Contains(id)).ToList();
        if (lost.Count > 0)
            throw new InvalidOperationException($"Designator ids must not change when another dropdown child becomes active: {string.Join(", ", lost)}");

        var blocked = new HashSet<string>(StringComparer.Ordinal);
        for (var dx = 0; dx < 2; dx++)
        {
            for (var dz = 0; dz < 2; dz++)
                blocked.Add(CellKey(usedRect.X + dx, usedRect.Z + dz));
        }

        var cell = await FindAcceptedArchitectPlacementCellAsync(context, Step("find_cell"), siblingId, colonists, blocked, cancellationToken, minRadius: 20, maxRadius: 34);
        var before = await CallAsync("cell_before", "rimworld/get_cell_info", new { x = cell.X, z = cell.Z }, "Reading the cell before the floor");
        // A floor goes over the natural terrain. On a cell that has a floor already, that is the floor's under terrain.
        var underBefore = JsonNodeHelpers.ReadString(before, "cell", "underTerrainDefName");
        var terrainBefore = string.IsNullOrEmpty(underBefore) ? JsonNodeHelpers.ReadString(before, "cell", "terrainDefName") : underBefore;

        // A live map click with the dropdown child selected. A selected dropdown would throw NotImplementedException.
        await CallAsync("reselect", "rimworld/select_architect_designator", new { designatorId = siblingId }, "Selecting the second floor again");
        await CallAsync("click", "rimworld/click_cell", new { x = cell.X, z = cell.Z }, "Clicking the map with the floor selected");
        await AssertNoOpenAttentionAsync(context, Step("click_attention"), "Clicking the map with a dropdown child selected", cancellationToken);
        var after = await CallAsync("cell_after", "rimworld/get_cell_info", new { x = cell.X, z = cell.Z }, "Reading the cell after the floor");
        if (JsonNodeHelpers.ReadString(after, "cell", "terrainDefName") != siblingTerrain)
            throw new InvalidOperationException($"The map click must place '{siblingTerrain}': {after?["cell"]?.ToJsonString()}");
        if (!string.IsNullOrEmpty(terrainBefore) && JsonNodeHelpers.ReadString(after, "cell", "underTerrainDefName") != terrainBefore)
            throw new InvalidOperationException($"The floor must keep '{terrainBefore}' as the terrain under it: {after?["cell"]?.ToJsonString()}");

        // Escape deselects the designator when no window takes it.
        await CallAsync("cancel", "rimworld/press_cancel", new { }, "Pressing cancel with the floor selected");
        var afterCancel = await CallAsync("state_after_cancel", "rimworld/get_designator_state", new { }, "Reading the designator state after cancel");
        if (JsonNodeHelpers.ReadBoolean(afterCancel, "designatorState", "hasSelection") != false)
            throw new InvalidOperationException($"rimworld/press_cancel must deselect the designator: {afterCancel?["designatorState"]?.ToJsonString()}");
    }

    // Called from the mod configuration scenario. ModsConfig.TryReorder inserts before its second argument, so a move
    // down by one changed nothing before the fix.
    private static async Task RunModReorderDownCheckAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        var stepIndex = 0;
        string Step(string name) => $"mod_configuration.down_{name}_{++stepIndex}";
        var status = await context.CallGameToolAsync(Step("status"), "rimworld/get_mod_configuration_status", new { }, cancellationToken);
        context.EnsureSucceeded(status, "Reading the mod configuration status");
        var baselineHash = ReadRequiredString(status.StructuredContent, "currentConfigurationHash");
        var ordered = JsonNodeHelpers.ReadArray(status.StructuredContent, "activeMods")
            .OrderBy(mod => JsonNodeHelpers.ReadInt32(mod, "activeLoadOrder") ?? int.MaxValue)
            .ToList();

        for (var index = 0; index < ordered.Count - 1; index++)
        {
            var modId = ReadRequiredString(ordered[index], "modId");
            var down = await context.CallGameToolAsync(Step("move"), "rimworld/reorder_mod", new { modId, targetIndex = index + 1, save = false }, cancellationToken);
            if (!down.Success || ReplySuccess(down.StructuredContent) != true)
                continue;

            if (JsonNodeHelpers.ReadInt32(down.StructuredContent, "currentIndex") != index + 1)
                throw new InvalidOperationException($"Moving '{modId}' from {index} to {index + 1} must put it at {index + 1}: {down.StructuredContent?.ToJsonString()}");

            var back = await context.CallGameToolAsync(Step("restore"), "rimworld/reorder_mod", new { modId, targetIndex = index, save = false }, cancellationToken);
            context.EnsureSucceeded(back, $"Moving '{modId}' back to {index}");
            if (JsonNodeHelpers.ReadInt32(back.StructuredContent, "currentIndex") != index)
                throw new InvalidOperationException($"Moving '{modId}' back must put it at {index}: {back.StructuredContent?.ToJsonString()}");

            var restored = await context.CallGameToolAsync(Step("status_after"), "rimworld/get_mod_configuration_status", new { }, cancellationToken);
            context.EnsureSucceeded(restored, "Reading the mod configuration status after the move");
            if (ReadRequiredString(restored.StructuredContent, "currentConfigurationHash") != baselineHash)
                throw new InvalidOperationException("Moving a mod down and back must restore the configuration hash.");
            context.SetSummaryValue("movedDownModId", modId);
            return;
        }

        context.Note("No active mod could move down by one without a load-order conflict, so the move-down check did not run.");
    }

    private static async Task RunCompanionFixtureAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        const string fixtureModId = "brrainz.rimbridgefixture";
        await context.WaitForLongEventIdleAsync("fixture.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"fixture.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        // A tool whose parameter type comes from an assembly that is not installed must not stop the companion.
        var status = await CallAsync("bridge_status", "rimbridge/get_bridge_status", new { }, "Reading the bridge status");
        var diagnostic = JsonNodeHelpers.ReadArray(status, "companions", "diagnostics")
            .FirstOrDefault(entry => JsonNodeHelpers.ReadString(entry, "AssemblyName") == "RimBridgeFixture.BridgeTools")
            ?? throw new InvalidOperationException("This scenario needs the test fixture. Run scripts/deploy-live-fixture.sh --mods-dir <test game Mods> and activate brrainz.rimbridgefixture in the test game's mod list.");
        if (JsonNodeHelpers.ReadString(diagnostic, "Status") != "registered"
            || JsonNodeHelpers.ReadInt32(diagnostic, "ToolCount") != 16
            || JsonNodeHelpers.ReadArray(diagnostic, "Warnings").All(warning => (warning?.GetValue<string>() ?? string.Empty).Contains("UsesMissingType", StringComparison.Ordinal) == false))
            throw new InvalidOperationException($"The fixture companion must register its 16 loadable tools and warn about UsesMissingType: {diagnostic.ToJsonString()}");

        // Arrays, typed lists and request classes arrive as JSON lists and objects.
        var names = await CallAsync("echo_names", "fixture/echo_names", new { names = new[] { "a", "b" } }, "Calling a tool with a string array");
        if (JsonNodeHelpers.ReadInt32(names, "count") != 2 || JsonNodeHelpers.ReadString(names, "joined") != "a,b")
            throw new InvalidOperationException($"A string array argument must bind: {names?.ToJsonString()}");
        var sum = await CallAsync("sum_numbers", "fixture/sum_numbers", new { numbers = new[] { 1, 2, 3 } }, "Calling a tool with a list of numbers");
        if (JsonNodeHelpers.ReadInt32(sum, "sum") != 6)
            throw new InvalidOperationException($"A List<int> argument must bind: {sum?.ToJsonString()}");
        var request = await CallAsync("echo_request", "fixture/echo_request", new { request = new { name = "x", count = 2 } }, "Calling a tool with a request object");
        if (JsonNodeHelpers.ReadString(request, "name") != "x" || JsonNodeHelpers.ReadInt32(request, "count") != 2)
            throw new InvalidOperationException($"A request object argument must bind: {request?.ToJsonString()}");

        // A collection result is the result value, and a dictionary keeps its keys.
        var list = await CallAsync("list_result", "fixture/list_result", new { }, "Reading a list result");
        if (string.Join(",", JsonNodeHelpers.ReadArray(list, "result").Select(item => item?.ToJsonString())) != "1,2,3")
            throw new InvalidOperationException($"A List<int> result must come back as result: {list?.ToJsonString()}");
        var array = await CallAsync("array_result", "fixture/array_result", new { }, "Reading an array result");
        if (string.Join(",", JsonNodeHelpers.ReadArray(array, "result").Select(item => item?.GetValue<string>())) != "x,y")
            throw new InvalidOperationException($"A string[] result must come back as result: {array?.ToJsonString()}");
        var map = await CallAsync("dictionary_result", "fixture/dictionary_result", new { }, "Reading a dictionary result");
        if (JsonNodeHelpers.ReadInt32(map, "a") != 1 || JsonNodeHelpers.ReadInt32(map, "b") != 2)
            throw new InvalidOperationException($"A Dictionary<string, int> result must keep its keys: {map?.ToJsonString()}");

        var frames = await CallAsync("frame_gap", "fixture/frame_gap", new { }, "Waiting for the next frame");
        if ((JsonNodeHelpers.ReadInt32(frames, "after") ?? 0) <= (JsonNodeHelpers.ReadInt32(frames, "before") ?? 0))
            throw new InvalidOperationException($"NextFrameAsync must resume in a later frame: {frames?.ToJsonString()}");

        // A mod keeps the object from GetSettings. A reload must fill that object with the saved values.
        await CallAsync("settings_save", "rimworld/update_mod_settings", new { modId = fixtureModId, values = new Dictionary<string, object> { ["counter"] = 5 }, write = true }, "Saving the fixture counter 5");
        try
        {
            await CallAsync("settings_change", "rimworld/update_mod_settings", new { modId = fixtureModId, values = new Dictionary<string, object> { ["counter"] = 9 }, write = false }, "Changing the fixture counter to 9 without saving");
            var changed = await CallAsync("settings_changed", "fixture/settings_state", new { }, "Reading the fixture settings");
            if (JsonNodeHelpers.ReadInt32(changed, "staticCounter") != 9)
                throw new InvalidOperationException($"The fixture mod must see the unsaved counter 9: {changed?.ToJsonString()}");
            await CallAsync("settings_reload", "rimworld/reload_mod_settings", new { modId = fixtureModId }, "Reloading the fixture settings");
            var reloaded = await CallAsync("settings_reloaded", "fixture/settings_state", new { }, "Reading the fixture settings after the reload");
            if (JsonNodeHelpers.ReadInt32(reloaded, "staticCounter") != 5 || JsonNodeHelpers.ReadBoolean(reloaded, "sameObject") != true)
                throw new InvalidOperationException($"The reload must put the saved counter 5 into the settings object that the mod holds: {reloaded?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("settings_restore"), "rimworld/update_mod_settings", new { modId = fixtureModId, values = new Dictionary<string, object> { ["counter"] = 1 }, write = true }, cancellationToken);
        }

        // Listing_Standard.ButtonText draws at GetRect(30f, widthPct). The fixture settings window has a half-width button.
        await CallAsync("open_settings", "rimworld/open_mod_settings", new { modId = fixtureModId }, "Opening the fixture mod settings");
        try
        {
            var layout = await CallAsync("settings_layout", "rimworld/get_ui_layout", new { }, "Reading the settings window layout");
            var elements = JsonNodeHelpers.ReadArray(layout, "surfaces").SelectMany(surface => JsonNodeHelpers.ReadArray(surface, "elements")).ToList();
            var button = elements.FirstOrDefault(element => JsonNodeHelpers.ReadString(element, "label") == "Increase counter" && JsonNodeHelpers.ReadBoolean(element, "actionable") == true)
                ?? throw new InvalidOperationException("The fixture settings window must list its Increase counter button.");
            var counterLabel = elements.FirstOrDefault(element => JsonNodeHelpers.ReadString(element, "label").StartsWith("Counter: ", StringComparison.Ordinal))
                ?? throw new InvalidOperationException("The fixture settings window must list its counter label.");
            var buttonWidth = JsonNodeHelpers.ReadDouble(button, "screenRect", "width") ?? 0;
            var rowWidth = JsonNodeHelpers.ReadDouble(counterLabel, "screenRect", "width") ?? 0;
            if (Math.Abs((JsonNodeHelpers.ReadDouble(button, "screenRect", "height") ?? 0) - 30) > 1 || buttonWidth > rowWidth * 0.6 || buttonWidth < rowWidth * 0.4)
                throw new InvalidOperationException($"The button must have the game's 30-pixel height and half the row width: {button.ToJsonString()} row {rowWidth}");

            // The label field takes at most five characters. A longer instant value must fail, as typing would.
            var field = elements.FirstOrDefault(element => JsonNodeHelpers.ReadString(element, "kind") == "text_field")
                ?? throw new InvalidOperationException("The fixture settings window must list its text field.");
            if (elements.Count(element => JsonNodeHelpers.ReadString(element, "kind") == "text_field") != 1)
                throw new InvalidOperationException("The validated text field must be listed once.");
            var fieldId = ReadRequiredString(field, "targetId");
            await ExpectRefusalAsync(context, Step("text_too_long"), "rimworld/set_text_field", new { targetId = fieldId, text = "toolong", mode = "instant" }, "rejected", cancellationToken);
            await CallAsync("text_short", "rimworld/set_text_field", new { targetId = fieldId, text = "short", mode = "instant" }, "Entering a valid text");
            var label = JsonNodeHelpers.ReadString(await CallAsync("label_after", "fixture/settings_state", new { }, "Reading the label"), "label");
            if (label != "short")
                throw new InvalidOperationException($"The valid text must reach the field, not '{label}'.");

            var before = JsonNodeHelpers.ReadInt32(await CallAsync("counter_before", "fixture/settings_state", new { }, "Reading the counter"), "staticCounter");
            await CallAsync("click_button", "rimworld/click_ui_target", new { targetId = ReadRequiredString(button, "targetId") }, "Clicking Increase counter");
            var after = JsonNodeHelpers.ReadInt32(await CallAsync("counter_after", "fixture/settings_state", new { }, "Reading the counter again"), "staticCounter");
            if (after != before + 1)
                throw new InvalidOperationException($"Clicking the button must increase the counter from {before}, not to {after}.");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_settings"), "rimworld/close_window", new { }, cancellationToken);
            await context.CallGameToolAsync(Step("counter_restore"), "rimworld/update_mod_settings", new { modId = fixtureModId, values = new Dictionary<string, object> { ["counter"] = 1, ["label"] = "default" }, write = true }, cancellationToken);
        }

        // The inner call times out at the minimum companion timeout of one second, not never. The timed-out operation
        // opens an attention item, which the scenario acknowledges.
        var timeout = await CallAsync("call_wait_forever", "fixture/call_wait_forever", new { }, "Calling a tool that never finishes, with a timeout");
        await AcknowledgeAttentionAsync(context, Step("timeout_attention"), "wait-forever", cancellationToken);
        if (JsonNodeHelpers.ReadString(timeout, "innerErrorCode") != "capability.timed_out" || (JsonNodeHelpers.ReadInt32(timeout, "elapsedMs") ?? int.MaxValue) > 10000)
            throw new InvalidOperationException($"An SDK call with a timeout must end with capability.timed_out within seconds: {timeout?.ToJsonString()}");
    }

    private static async Task RunModListCommandLineAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.WaitForLongEventIdleAsync("mod_cmdline.wait_for_long_event_idle", cancellationToken);
        var status = await context.CallGameToolAsync("mod_cmdline.status", "rimworld/get_mod_configuration_status", new { }, cancellationToken);
        context.EnsureSucceeded(status, "Reading the mod configuration status");
        if (JsonNodeHelpers.ReadBoolean(status.StructuredContent, "modListFromCommandLine") != true)
            throw new InvalidOperationException("This scenario needs a game started with a -mod command-line mod list, such as the rbs-cmdline clone profile.");

        var mods = await context.CallGameToolAsync("mod_cmdline.list_mods", "rimworld/list_mods", new { includeInactive = true }, cancellationToken);
        context.EnsureSucceeded(mods, "Listing the installed mods");
        var inactive = JsonNodeHelpers.ReadArray(mods.StructuredContent, "mods")
            .FirstOrDefault(mod => JsonNodeHelpers.ReadBoolean(mod, "enabled") == false && JsonNodeHelpers.ReadString(mod, "packageId").StartsWith("ludeon.", StringComparison.Ordinal) == false)
            ?? throw new InvalidOperationException("The scenario needs an installed mod that is not active.");
        var modId = ReadRequiredString(inactive, "modId");

        var enable = await context.CallGameToolAsync("mod_cmdline.enable", "rimworld/set_mod_enabled", new { modId, enabled = true, save = true }, cancellationToken);
        try
        {
            context.EnsureSucceeded(enable, $"Enabling '{modId}' with save");
            if (JsonNodeHelpers.ReadBoolean(enable.StructuredContent, "changed") != true
                || JsonNodeHelpers.ReadBoolean(enable.StructuredContent, "saved") != false
                || JsonNodeHelpers.ReadString(enable.StructuredContent, "notSavedReason").Contains("-mod", StringComparison.Ordinal) == false)
                throw new InvalidOperationException($"With a -mod list, a saved change must report saved false and the reason: {enable.StructuredContent?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync("mod_cmdline.restore", "rimworld/set_mod_enabled", new { modId, enabled = false, save = false }, cancellationToken);
        }
    }

    private static async Task RunGridMenuAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("grid_menu.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"grid_menu.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        // A label is drawn on an unlabeled invisible button. The button is the actionable element that overlaps the
        // label most. A gizmo draws its label over the bottom edge of its button.
        static string FindButtonUnder(JsonNode? surface, Func<string, bool> labelMatches)
        {
            static (double X, double Y, double W, double H) Rect(JsonNode? element) => (
                JsonNodeHelpers.ReadDouble(element, "screenRect", "x") ?? 0,
                JsonNodeHelpers.ReadDouble(element, "screenRect", "y") ?? 0,
                JsonNodeHelpers.ReadDouble(element, "screenRect", "width") ?? 0,
                JsonNodeHelpers.ReadDouble(element, "screenRect", "height") ?? 0);

            var elements = JsonNodeHelpers.ReadArray(surface, "elements");
            var label = elements.FirstOrDefault(element => labelMatches(JsonNodeHelpers.ReadString(element, "label")))
                ?? throw new InvalidOperationException($"The surface {JsonNodeHelpers.ReadString(surface, "type")} has no matching label.");
            var labelRect = Rect(label);
            var button = elements
                .Where(element => JsonNodeHelpers.ReadBoolean(element, "actionable") == true)
                .Select(element =>
                {
                    var rect = Rect(element);
                    var overlapX = Math.Min(labelRect.X + labelRect.W, rect.X + rect.W) - Math.Max(labelRect.X, rect.X);
                    var overlapY = Math.Min(labelRect.Y + labelRect.H, rect.Y + rect.H) - Math.Max(labelRect.Y, rect.Y);
                    return (Element: element, Overlap: overlapX > 0 && overlapY > 0 ? overlapX * overlapY : 0);
                })
                .Where(candidate => candidate.Overlap > 0)
                .OrderByDescending(candidate => candidate.Overlap)
                .Select(candidate => candidate.Element)
                .FirstOrDefault()
                ?? throw new InvalidOperationException($"No button overlaps the label '{JsonNodeHelpers.ReadString(label, "label")}'.");
            return ReadRequiredString(button, "targetId");
        }

        async Task<JsonNode?> SurfaceAsync(string step, string type)
        {
            var layout = await CallAsync(step, "rimworld/get_ui_layout", new { }, "Reading the UI layout");
            return JsonNodeHelpers.ReadArray(layout, "surfaces").FirstOrDefault(surface => JsonNodeHelpers.ReadString(surface, "type") == type)
                ?? throw new InvalidOperationException($"The UI layout must have a {type} surface.");
        }

        var initial = await CallAsync("designator_state", "rimworld/get_designator_state", new { }, "Reading the designator state");
        var originalGodMode = JsonNodeHelpers.ReadBoolean(initial, "godMode") == true;
        await EnsureGodModeAsync(context, Step("god_mode_on"), true, cancellationToken);
        await CallAsync("open_architect", "rimworld/open_main_tab", new { mainTabId = "main-tab:Architect" }, "Opening the Architect tab");
        try
        {
            var architect = await SurfaceAsync("architect_layout", "RimWorld.MainTabWindow_Architect");
            await CallAsync("floors", "rimworld/click_ui_target", new { targetId = FindButtonUnder(architect, label => label == "Floors") }, "Choosing the Floors category");

            // The dropdown label is the label of its active colour, such as "Carpet (red)...".
            var gizmos = await SurfaceAsync("gizmo_layout", "Verse.GizmoGridDrawer");
            var open = await CallAsync("carpet_dropdown", "rimworld/click_ui_target", new { targetId = FindButtonUnder(gizmos, label => label.StartsWith("Carpet (", StringComparison.Ordinal) && label.EndsWith("...", StringComparison.Ordinal)) }, "Clicking the carpet dropdown");
            if (JsonNodeHelpers.ReadArray(open, "openedWindowTypes").All(type => type?.GetValue<string>() != "Verse.FloatMenuGrid"))
                throw new InvalidOperationException($"The carpet dropdown must open a FloatMenuGrid: {open?.ToJsonString()}");

            var menu = await CallAsync("grid_options", "rimworld/get_context_menu_options", new { }, "Reading the grid options");
            if ((JsonNodeHelpers.ReadInt32(menu, "optionCount") ?? 0) < 2 || JsonNodeHelpers.ReadArray(menu, "options").All(option => JsonNodeHelpers.ReadString(option, "label") != "Carpet (blue)"))
                throw new InvalidOperationException($"The grid options must be listed by name: {menu?.ToJsonString()}");

            await CallAsync("choose_blue", "rimworld/execute_context_menu_option", new { label = "Carpet (blue)" }, "Choosing the blue carpet");
            var state = await CallAsync("designator_after", "rimworld/get_designator_state", new { }, "Reading the designator state");
            if (JsonNodeHelpers.ReadString(state, "designatorState", "selectedDesignatorId").EndsWith(":build-carpetblue", StringComparison.Ordinal) == false)
                throw new InvalidOperationException($"Choosing the blue carpet must select it: {state?["designatorState"]?.ToJsonString()}");
        }
        finally
        {
            // Escape goes to an open window first, so the Architect tab closes before the cancel deselects the carpet.
            await context.CallGameToolAsync(Step("close_menu"), "rimworld/close_context_menu", new { }, cancellationToken);
            await context.CallGameToolAsync(Step("close_architect"), "rimworld/close_main_tab", new { mainTabId = "main-tab:Architect" }, cancellationToken);
            await context.CallGameToolAsync(Step("cancel"), "rimworld/press_cancel", new { }, cancellationToken);
            var cleared = await context.CallGameToolAsync(Step("designator_cleared"), "rimworld/get_designator_state", new { }, cancellationToken);
            if (JsonNodeHelpers.ReadBoolean(cleared.StructuredContent, "designatorState", "hasSelection") == true)
                context.Note($"The cleanup left a designator selected: {cleared.StructuredContent?["designatorState"]?.ToJsonString()}");
            await EnsureGodModeAsync(context, Step("restore_god_mode"), originalGodMode, cancellationToken);
        }
    }

    private static async Task RunLetterWaitAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("letter_wait.wait_for_long_event_idle", cancellationToken);
        var pause = await context.CallGameToolAsync("letter_wait.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing the game");

        var queued = await context.CallGameToolAsync("letter_wait.queue", "fixture/queue_letter", new { delayTicks = 600 }, cancellationToken);
        if (!queued.Success)
            throw new InvalidOperationException($"This scenario needs the test fixture from scripts/deploy-live-fixture.sh: {queued.Message}");
        var arrivalTick = JsonNodeHelpers.ReadInt64(queued.StructuredContent, "arrivalTick") ?? throw new InvalidOperationException("The fixture must report arrivalTick.");

        var wait = await context.CallGameToolAsync("letter_wait.play", "rimworld/play_until_letter", new { speed = "Ultrafast", timeoutMs = 60000 }, cancellationToken);
        context.EnsureSucceeded(wait, "Playing until the fixture letter");
        var endTick = JsonNodeHelpers.ReadInt64(wait.StructuredContent, "endTick") ?? throw new InvalidOperationException("play_until_letter must report endTick.");
        // The game pauses in the tick of the letter. A frame can finish its current tick, so allow a small margin.
        if (endTick < arrivalTick || endTick - arrivalTick > 30)
            throw new InvalidOperationException($"play_until_letter must stop at the letter: it arrived at tick {arrivalTick}, and the game stopped at tick {endTick}.");
        context.SetSummaryValue("ticksAfterLetter", (endTick - arrivalTick).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static async Task RunWorldViewToolsAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("world_view.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"world_view.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        try
        {
            // A selected tile without an object shows the tabs of its planet layer in the world inspect pane.
            var tileSelection = await CallAsync("select_tile", "rimworld/select_world_tile", new { }, "Selecting the colony's world tile");
            var mapTile = ReadRequiredString(tileSelection, "selection", "currentMapTile");
            if (JsonNodeHelpers.ReadString(tileSelection, "tile") != mapTile || JsonNodeHelpers.ReadString(tileSelection, "selection", "selectedTile") != mapTile)
                throw new InvalidOperationException($"Without a tile, rimworld/select_world_tile must select the current map's tile: {tileSelection?.ToJsonString()}");
            var tabs = await CallAsync("tile_tabs", "rimworld/list_inspect_tabs", new { }, "Listing the world inspect tabs of the tile");
            var firstTab = JsonNodeHelpers.ReadArray(tabs, "tabs").FirstOrDefault()
                ?? throw new InvalidOperationException($"A selected world tile must have world inspect tabs: {tabs?.ToJsonString()}");
            var openTab = await CallAsync("open_tab", "rimworld/open_inspect_tab", new { inspectTabId = ReadRequiredString(firstTab, "inspectTabId") }, "Opening a world inspect tab");
            if (JsonNodeHelpers.ReadString(openTab, "openInspectTabType") != JsonNodeHelpers.ReadString(firstTab, "type"))
                throw new InvalidOperationException($"open_inspect_tab must open the world tab {JsonNodeHelpers.ReadString(firstTab, "type")}: {openTab?.ToJsonString()}");

            var settlement = await CallAsync("select_settlement", "rimworld/select_world_tile", new { selectObject = true }, "Selecting the colony's settlement");
            if (JsonNodeHelpers.GetPath(settlement, "selectedObject") == null)
                throw new InvalidOperationException($"selectObject must select the colony's settlement: {settlement?.ToJsonString()}");

            // The tile picker's Next button is drawn over the world view, outside any window.
            var started = await context.CallGameToolAsync(Step("start_picker"), "fixture/start_tile_picker", new { }, cancellationToken);
            if (!started.Success)
            {
                context.Note($"The test fixture is not installed, so the tile picker check did not run: {started.Message}");
                return;
            }

            await CallAsync("select_for_picker", "rimworld/select_world_tile", new { tile = mapTile }, "Selecting a tile for the tile picker");
            var layout = await CallAsync("picker_layout", "rimworld/get_ui_layout", new { }, "Reading the tile picker layout");
            var picker = JsonNodeHelpers.ReadArray(layout, "surfaces").FirstOrDefault(surface => JsonNodeHelpers.ReadString(surface, "type") == "RimWorld.TilePicker")
                ?? throw new InvalidOperationException("rimworld/get_ui_layout must list the tile_picker surface while a tile picker runs.");
            var next = JsonNodeHelpers.ReadArray(picker, "elements").FirstOrDefault(element => JsonNodeHelpers.ReadString(element, "label") == "Next" && JsonNodeHelpers.ReadBoolean(element, "actionable") == true)
                ?? throw new InvalidOperationException($"The tile picker surface must list its Next button: {picker.ToJsonString()}");
            await CallAsync("click_next", "rimworld/click_ui_target", new { targetId = ReadRequiredString(next, "targetId") }, "Clicking Next on the tile picker");
            var result = await CallAsync("picker_result", "fixture/tile_picker_result", new { }, "Reading the chosen tile");
            if (JsonNodeHelpers.ReadString(result, "chosenTile") != mapTile || JsonNodeHelpers.ReadBoolean(result, "active") != false)
                throw new InvalidOperationException($"Next must choose the selected tile {mapTile} and end the tile picker: {result?.ToJsonString()}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_world"), "rimworld/close_main_tab", new { mainTabId = "main-tab:World" }, cancellationToken);
        }
    }

    private static async Task AcknowledgeAttentionAsync(SmokeScenarioContext context, string step, string summaryMustContain, CancellationToken cancellationToken)
    {
        var attention = await context.CallServerToolAsync(step, "games.get_attention", new { gameId = context.GameId }, cancellationToken);
        var item = JsonNodeHelpers.GetPath(attention.StructuredContent, "attention");
        var attentionId = JsonNodeHelpers.ReadString(item, "attentionId");
        if (string.IsNullOrWhiteSpace(attentionId))
            return;
        var summary = JsonNodeHelpers.ReadString(item, "summary");
        if (summary.Contains(summaryMustContain, StringComparison.Ordinal) == false)
            throw new InvalidOperationException($"Unexpected attention: {summary}");
        await context.CallServerToolAsync(step + "_ack", "games.ack_attention", new { gameId = context.GameId, attentionId }, cancellationToken);
    }

    private static async Task RunLoadReadinessAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        const string saveName = "rimbridge_load_readiness";
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("load_readiness.wait_for_long_event_idle", cancellationToken);

        var pause = await context.CallGameToolAsync("load_readiness.pause", "rimworld/pause_game", new { pause = true }, cancellationToken);
        context.EnsureSucceeded(pause, "Pausing the game");
        var save = await context.CallGameToolAsync("load_readiness.save", "rimworld/save_game", new { saveName }, cancellationToken);
        context.EnsureSucceeded(save, "Saving the game");
        if (ReplySuccess(save.StructuredContent) == false)
            throw new InvalidOperationException($"Saving must succeed: {save.StructuredContent?.ToJsonString()}");

        var play = await context.CallGameToolAsync("load_readiness.play", "rimworld/play_for", new { durationMs = 2000, speed = "Superfast" }, cancellationToken);
        context.EnsureSucceeded(play, "Playing on after the save");
        var savedTick = JsonNodeHelpers.ReadInt64(play.StructuredContent, "startTick") ?? throw new InvalidOperationException("play_for must report startTick.");
        var runningTick = JsonNodeHelpers.ReadInt64(play.StructuredContent, "endTick") ?? throw new InvalidOperationException("play_for must report endTick.");
        if (runningTick < savedTick + 100)
            throw new InvalidOperationException($"The game must run on after the save, but went from tick {savedTick} to {runningTick}.");

        // The default readiness is mapData. The game that was running still has its maps until the load starts.
        var load = await context.CallGameToolAsync("load_readiness.load", "rimworld/load_game_ready", new { saveName, timeoutMs = 120000, pollIntervalMs = 50 }, cancellationToken);
        context.EnsureSucceeded(load, "Loading the save with the default readiness");
        var loadedTick = JsonNodeHelpers.ReadInt64(load.StructuredContent, "state", "tick");
        if (ReplySuccess(load.StructuredContent) != true || loadedTick == null || loadedTick >= runningTick)
            throw new InvalidOperationException($"The load reply must describe the loaded game at about tick {savedTick}, not the running game at tick {runningTick}: {load.StructuredContent?["state"]?.ToJsonString()}");

        await context.WaitForGameLoadedAsync("load_readiness.wait_visual", cancellationToken);
        context.SetSummaryValue("savedTick", savedTick.ToString(System.Globalization.CultureInfo.InvariantCulture));
        context.SetSummaryValue("loadedTick", loadedTick.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
