# RimBridgeServer

RimBridgeServer is a RimWorld mod that turns the running game into a bridge an external tool can use.

In practice, that means a test harness, developer tool, or AI agent can start RimWorld, inspect live game state, drive built-in UI, manage mods and mod settings, execute debug actions, take targeted screenshots, and verify behavior against the real game instead of a simulation.

This project is aimed at automated mod development and testing:

- integration testing against a real RimWorld session
- UI and UX verification through semantic dialogs, targets, and screenshots
- faster repro loops for debug actions, saves, settings, and load-order changes
- AI-assisted mod development through GABS or direct bridge connections

Architecture and design notes live in [docs/architecture.md](docs/architecture.md), [docs/lua-frontend-design.md](docs/lua-frontend-design.md), [docs/semantic-state-design.md](docs/semantic-state-design.md), and [docs/attention-policy.md](docs/attention-policy.md).

## What It Does

RimBridgeServer runs inside RimWorld and exposes a tool surface for:

- reading game, map, camera, selection, notification, and UI state
- driving high-level game actions such as debug actions, main tabs, Architect designators, and selection changes
- changing mod settings and mod load order
- capturing screenshots, including clipped screenshots for known UI or screen targets
- running small automation scripts through JSON or Lua front-ends
- driving Dubs Performance Analyzer profiling when DPA is installed and active

It is designed to stay as close as possible to RimWorld's own logical seams instead of reimplementing gameplay logic outside the game.

RimWorld keeps running while its window is in the background, so agents can drive it without OS focus; the bridge restores this after RimWorld re-applies its preferences, without changing the saved preference.

## Installation

### Recommended: Use GABS

GABS is the best way to use RimBridgeServer from an AI or automation harness.

Why this is the recommended mode:

- GABS can start and stop RimWorld for you
- GABS can discover the live bridge tool surface after the game connects
- you do not need to manage ports or tokens manually
- this is the cleanest setup for autonomous mod testing

Basic setup:

1. Install RimBridgeServer into your RimWorld `Mods` folder.
2. Enable `RimBridgeServer` in RimWorld's mod list.
3. Install and configure [GABS](https://github.com/pardeike/GABS).
4. Start RimWorld through GABS and connect to the running game.

Once RimWorld is up, GABS exposes the game-management tools (`games.start`, `games.connect`, `games.call_tool`) and then the live RimBridgeServer tool surface behind them.

RimBridgeServer now also publishes blocking attention when severe async failures happen after a call boundary, such as hard log errors or failed bridge operations. In GABS this surfaces through `games.get_attention` and `games.ack_attention`: ordinary game calls pause until the attention item is reviewed and acknowledged, while tagged bridge diagnostics and lifecycle observation tools such as `rimbridge/get_bridge_status`, `rimbridge/list_operation_events`, `rimbridge/list_logs`, `rimbridge/wait_for_game_loaded`, and `rimbridge/wait_for_long_event_idle` remain available for diagnosis and recovery. The current built-in policy is documented in [docs/attention-policy.md](docs/attention-policy.md).

## RimWorld Mod Debugging Stack

If you want the same stack used for real mod repro-and-fix sessions, use:

1. `Harmony` plus the mod you are testing
2. `RimBridgeServer` inside RimWorld for live game inspection and control
3. [GABS](https://github.com/pardeike/GABS) to launch RimWorld and surface the live tools to your AI client
4. [DecompilerServer](https://github.com/pardeike/DecompilerServer) to inspect `Assembly-CSharp.dll` and related managed code while debugging

When [Dubs Performance Analyzer](https://steamcommunity.com/sharedfiles/filedetails/?id=2038874626) is installed and active, RimBridgeServer also exposes generic DPA profiling tools for repeatable method-level Tick and Update measurements.

There is a short setup order here: [docs/rimworld-mod-debugging-stack.md](docs/rimworld-mod-debugging-stack.md).

### Direct Mode

Direct mode still works if you do not want to use GABS.

Basic setup:

1. Install RimBridgeServer into your RimWorld `Mods` folder.
2. Enable `RimBridgeServer` in RimWorld's mod list.
3. Start RimWorld normally.
4. Read the RimWorld log for the bridge startup lines.

In direct mode, RimBridgeServer logs lines like:

```text
[RimBridge] GABP server running standalone on port 5174
[RimBridge] Bridge token: abc123...
```

Your client then connects to:

- address: `127.0.0.1`
- port: the logged bridge port
- token: the logged bridge token

## Published packages

The host and companion projects use the published `RimBridgeServer.Sdk` 2.0.0 package from NuGet.org.
The host uses the public Lib.GAB 1.0.7 package.
They need no local SDK feed or package generation.
The SDK source project and `scripts/pack-sdk.sh` remain available for SDK development and tests.

## Release Assets

Release-facing assets are kept in source control so the in-game metadata, GitHub release packaging, and external post copy stay aligned.

- `About/ModIcon.png` is the small in-game mod icon
- `About/Preview.png` is the preview/banner image
- `Source/Originals/Steam-Post.txt` and `Source/Originals/Ludean-Post.txt` hold the maintained workshop/forum copy
- `scripts/render-mod-icon.swift` regenerates `About/ModIcon.png` from the preview art

## Codex Skills

Install or refresh the local Codex skills maintained by this repo with:

```bash
scripts/install-skills.sh
```

That command refreshes the generated `rimbridge-server` live bridge skill from `README.md` and `docs/tool-reference.md`, then installs repo-owned skills from `skills/`, including `rimbridge-companion-tools` for adding `RimBridgeServer.Sdk` companion DLLs to RimWorld mods and `rimworld-17` for Waylith launch modes, isolated mod lists, engine diagnostics and profiling. The 1.7 skill records its inspected build and evidence limits; read it before choosing hidden-window or headless automation.

## Local Deploy Targets

`RIMWORLD_MOD_DIR` is a parent directory deploy target: builds copy the mod to `$RIMWORLD_MOD_DIR/RimBridgeServer` and write `$RIMWORLD_MOD_DIR/RimBridgeServer.zip`.

When the enabled RimWorld mod is a specific Steam Workshop item folder or another exact active mod root, use `RIMWORLD_MOD_TARGET_DIR` instead. That deploys directly into the named folder and writes a zip beside it unless `RIMWORLD_MOD_ZIP_PATH` is set.

```bash
scripts/deploy-local-mod.sh \
  --target-dir "$HOME/Library/Application Support/Steam/steamapps/workshop/content/294100/3727949765"
```

Before live smoke testing after a redeploy, confirm the active mod root with `rimworld/get_mod_configuration_status`; the game must load the same directory that the build just updated.

For a source-only build that cannot deploy even when RimWorld deploy environment variables are set, use:

```bash
scripts/build-mod.sh --test
```

## Beginner Start

If you only need the shortest possible mental model, use this:

1. Install the mod and enable it in RimWorld.
2. Prefer GABS if you want AI or harness control.
3. Start RimWorld.
4. Wait until the bridge is connected.
5. Use tools like `rimbridge/get_bridge_status`, `rimworld/start_debug_game`, `rimworld/get_ui_layout`, `rimworld/take_screenshot`, `rimworld/list_mods`, and `rimworld/update_mod_settings` to drive and validate the game.

## Agent-Facing Replies

Tool replies are shaped for AI clients, whose tool output is capped (Codex keeps only the head and tail of about 48K characters):

- Large lists are paged under a response budget of about 30K characters. Paged replies carry `page` with `offset`, `returned`, `total` and, when more remains, `nextOffset` plus a hint; pass `offset` to continue. This applies to `rimworld/get_cells_info`, `rimworld/get_ui_layout`, `rimworld/list_mods`, `rimworld/list_saves`, `rimworld/list_architect_designators`, `rimbridge/list_capabilities` and `rimworld/search_debug_actions`.
- Calls made from Lua/JSON scripts or companion tools are not paged; they always receive complete results.
- Every reply carries `operation` (`OperationId`, `Status`, `Success`, `DurationMs`, and `Warnings`/`Error` when present) and a compact `state` including the current game `tick`. Null and empty-string fields are omitted.
- Unknown arguments are ignored but reported as an `arguments.unknown` warning that lists the valid parameters.
- Script reports list compact step rows; with `includeStepResults: false` only failed steps are listed. When results exceed the budget, the largest are replaced by their size so small results such as file paths remain.

## UI Layout Targets And Cropped Screenshots

Use `rimworld/get_ui_layout` when visual verification needs something more precise than a full-frame screenshot. The layout response exposes `ui-surface` ids for open windows/main tabs and `ui-element` ids for controls and natural regions such as `scroll_view` elements. Each surface and element includes a crop-ready `screenRect`. Elements scrolled outside their scroll view's viewport are counted (`offscreenElementCount`) instead of listed, and label-less layout filler is counted as `omittedLayoutFillerCount`; pass `includeOffscreen: true` to list everything.

Pass those ids to `rimworld/take_screenshot` as `clipTargetId` to crop a screenshot around a dialog, a window surface, a button, a label row, or a scroll viewport. For scroll views, use the element's `scroll` payload to read current offsets and limits, then call `rimworld/scroll_ui_target` with a delta or absolute target offset before capturing the next layout or cropped screenshot.

## Multiplayer Sessions

RimBridgeServer works in a live session of the Multiplayer mod. Multiplayer turns many game calls into commands that every player runs a few frames later. A tool waits until the session has run its commands, so the result shows the change. The time tools use the clock of the session. Changes that Multiplayer does not sync, such as a spawn or an area clear, go through sync methods of the bridge and run for every player. Debug tools need dev mode in the session. Tick stepping and loading a save refuse while a session runs.

## Development Companions

`Companions/Multiplayer` is an optional test companion that drives the Multiplayer mod's native local host/join, faction, time-speed, save/replay and loading-diagnostics flows through RimBridgeServer. The main build builds it, and Mods-folder deployment puts its DLL in the sibling `BridgeTools/Multiplayer` folder; it is never part of the player mod ZIP. See [Companions/Multiplayer/README.md](Companions/Multiplayer/README.md).

## Third-Party Extension Tools

Third-party mods can expose bridge tools through companion DLLs that reference the `RimBridgeServer.Sdk` NuGet package. RimBridgeServer starts its bridge services after RimWorld has loaded normal mod assemblies, then loads companion DLLs from explicit `BridgeTools` folders and registers their `[Tool]` methods through the same capability registry and top-level GAB tool surface as built-in tools.

Practical rules:

- use `RimBridgeServer.Sdk` as the only shared bridge dependency
- for normal paired local mod development, deploy the mod into the active RimWorld `Mods` folder and deploy its companion to that same install's sibling global BridgeTools root, for example `$(RIMWORLD_MOD_DIR)/SomeMod/1.6/Assemblies/SomeMod.dll` and `$(RIMWORLD_MOD_DIR)/../BridgeTools/SomeMod/SomeMod.BridgeTools.dll`
- put standalone global tools in `RimWorldRoot/BridgeTools`, either as loose single DLLs or first-level bundle folders
- use a first-level bundle folder when a global companion needs private helper DLLs, for example `BridgeTools/PoseHarness/PoseHarness.dll`
- do not add a separate BridgeTools root or override for normal paired local deployments; derive the companion root from the selected `Mods` folder so the mod DLL and companion DLL are updated as one deployment unit
- treat mod-local companions beside an active load folder's `Assemblies` folder, for example `SomeMod/1.6/BridgeTools`, as a rare packaged-mod edge case only; do not use that layout for ordinary local paired dev deploys unless the packaging model explicitly requires it
- annotate public static methods or public instance methods on a public parameterless tool class
- async tool methods may return `Task<T>`, `ValueTask<T>`, `Task`, or `ValueTask`
- accept `IRimBridgeContext` and/or `CancellationToken` parameters when a tool needs injected SDK access; those parameters are hidden from the public tool schema
- public tool names are global across the bridge surface; collisions are rejected and reported instead of silently choosing one tool
- use `[ToolParameter]` for argument docs, `Tool.ResultDescription` for a short successful-result summary, and `[ToolResponse]` for response field docs when useful
- expect per-mod fault isolation: one broken mod should not block discovery for other mods
- query and call tools dynamically with `ctx.Tools.List(...)`, `ctx.Tools.Get(...)`, `ctx.Tools.CallAsync(...)`, typed `ctx.Tools.CallAsync<T>(...)`, and `ctx.Tools.QueueAsync(...)`
- use `result.Succeeded()`, `result.PayloadSuccess()`, and `result.ReadResult<T>(...)` when a called tool returns dictionary-shaped or anonymous-object payloads
- use `RimBridgeEvidenceManifest` and `RimBridgeEvidence` helpers for repeatable suites that should return screenshots, assertions, errors, and environment details in a stable shape
- let real RimWorld time pass inside structured tools with `ctx.Game.NextFrameAsync()`, `ctx.Game.FramesAsync(...)`, `ctx.Game.StepTicksAsync(...)`, `ctx.Game.RunForTicksAsync(...)`, and `ctx.Game.RunUntilAsync(...)`
- after GABS reports the bridge tool surface, call `rimworld/load_game_ready` for a prepared save or `rimworld/start_debug_game_ready` for a fresh dev colony; those tools queue RimWorld long-event work and wait to the requested readiness target
- if a companion tool is missing or fails with an SDK mismatch, call `rimbridge/get_bridge_status`; the response includes the host SDK version, companion discovery records, local SDK-copy warnings, and companion load/register errors

Minimal example:

```csharp
using RimBridgeServer.Sdk;

public sealed class MyModBridgeTools
{
    [Tool(
        "mymod/ping",
        Description = "Example tool exposed through RimBridgeServer",
        ResultDescription = "A success flag and the resolved label returned to the caller.")]
    public object Ping(
        [ToolParameter(Description = "Optional label")] string label = null)
    {
        return new
        {
            success = true,
            label = label ?? "pong"
        };
    }
}
```

Async orchestration example:

```csharp
using RimBridgeServer.Sdk;

public sealed class MyModHarness
{
    [Tool("mymod/run_particle_test")]
    public async Task<object> RunParticleTest(IRimBridgeContext ctx, string pawnId)
    {
        var spawn = await ctx.Tools.CallAsync("mymod/spawn_test_effect", new { pawnId });
        if (!spawn.Succeeded())
            return new { success = false, stage = "spawn", error = spawn.Error, spawn = spawn.Result };

        await ctx.Game.RunForTicksAsync(120);
        var state = await ctx.Tools.CallAsync("mymod/read_effect_state", new { pawnId });
        return new
        {
            success = state.Succeeded(),
            particleCount = state.TryReadResult<int>(out var count, "particleCount") ? count : 0,
            state = state.Result
        };
    }
}
```

For stable contracts, use a typed DTO instead of a dynamic object payload:

```csharp
var load = await ctx.Tools.CallAsync<LoadGameReadyResult>(
    "rimworld/load_game_ready",
    new { saveName, readiness = "visual", pauseIfNeeded = true });
if (!load.Succeeded())
    return new { success = false, stage = "load", error = load.Error, load = load.Result };
```

Evidence suites can use the SDK's small manifest/assertion helpers without adopting a separate runner:

```csharp
var manifest = RimBridgeEvidence.CreateManifest("mymod/render-sweep", runId);
manifest.saveName = saveName;
manifest.assertions.Add(RimBridgeEvidence.ToolSucceeded("load save", load));
manifest.captures.Add(new RimBridgeEvidenceCapture
{
    label = "north",
    kind = "cell_rect",
    path = shot.TryReadResult<string>(out var path, "path") ? path : string.Empty,
    details = shot.Result
});
RimBridgeEvidence.Complete(manifest);
return manifest;
```

## Tool Surface

The current public tool surface is grouped below by function.
For the generated parameter-level reference pulled straight from the annotated source and kept fresh by CI, see [docs/tool-reference.md](docs/tool-reference.md).

Lua authoring note: `rimbridge/run_lua` is intentionally a lowered Lua subset, not general-purpose Lua. Start with `rimbridge/get_lua_reference` and `rimbridge/compile_lua`; prefer `local` bindings, `rb.call`/`rb.poll`, static field access, and static one-based indexes such as `names[1]`. Dynamic indexing such as `names[i]`, arbitrary global assignment, and most broader Lua features are rejected in v1.

Playback default: RimWorld's private `TickManager.UltraSpeedBoost` is left off, so having the mod installed does not change speed 4 (`Ultrafast`) for normal play. `rimworld/play_for` and `rimworld/play_until_letter` turn the boost on for the duration of an `Ultrafast` run (or a `forceRequestedSpeed` run) and restore the previous value afterwards; `rimworld/set_time_speed` with `ultraSpeedBoost` sets it explicitly for the rest of the session.

<!-- BEGIN GENERATED:tool-surface -->

### Bridge Diagnostics

- `rimbridge/ping` - Connectivity test. Returns 'pong'.
- `rimworld/get_game_info` - Get basic information about the current RimWorld game
- `rimbridge/get_operation` - Get the latest retained journal snapshot for a specific operation id, including any bounded retained result payload
- `rimbridge/get_bridge_status` - Get the current bridge and RimWorld state snapshot without mutating game state
- `rimbridge/list_capabilities` - List registered bridge capabilities so an agent can discover the live bridge surface instead of relying on hardcoded tool knowledge
- `rimbridge/get_capability` - Get one registered bridge capability descriptor by capability id or alias
- `rimbridge/list_operations` - List recent bridge operations from the in-memory operation journal, optionally expanding retained result payloads
- `rimbridge/list_operation_events` - List recent bridge operation lifecycle events from the in-memory event journal
- `rimbridge/list_logs` - List recent captured RimWorld and bridge log entries from the in-memory log journal, including operation correlation when available
- `rimbridge/wait_for_operation` - Wait for an operation in the journal to reach a terminal status
- `rimbridge/wait_for_game_loaded` - Wait until RimWorld reaches the requested loaded-game readiness level
- `rimbridge/wait_for_long_event_idle` - Wait until RimWorld reports no long events in progress

### Performance Profiling

- `rimworld/dpa_status` - Read Dubs Performance Analyzer availability and bridge integration state without mutating DPA
- `rimworld/dpa_patch_methods` - Patch explicit methods or a built-in preset into Dubs Performance Analyzer for repeatable Tick or Update profiling
- `rimworld/dpa_snapshot` - Snapshot current Dubs Performance Analyzer profiler rows sorted by average, max, total, calls, calls per entry, or label
- `rimworld/dpa_reset` - Reset Dubs Performance Analyzer profiler buffers without changing the active patch set
- `rimworld/dpa_stop` - Stop Dubs Performance Analyzer profiling and reset its UI state without running cleanup
- `rimworld/dpa_cleanup` - Request Dubs Performance Analyzer cleanup after a profiling run

### Scripting

- `rimbridge/get_script_reference` - Get a machine-readable authoring reference for `rimbridge/run_script`, including statement types, expressions, conditions, limits, and examples
- `rimbridge/get_lua_reference` - Get a machine-readable authoring reference for the lowered `rimbridge/run_lua` subset, including quick-start rules, common pitfalls, `params` binding, compile errors, limits, and examples
- `rimbridge/run_script` - Execute a JSON script containing ordered capability calls and generic control statements; call `rimbridge/get_script_reference` for the machine-readable language reference
- `rimbridge/run_lua` - Compile a small lowered Lua subset, not general-purpose Lua, into the shared script runner and execute it through the normal capability registry; start with `rimbridge/get_lua_reference` or `rimbridge/compile_lua`
- `rimbridge/run_lua_file` - Load a `.lua` file, treat it as the same lowered Lua subset used by `rimbridge/run_lua`, and execute it through the shared script runner
- `rimbridge/compile_lua` - Compile the supported lowered Lua subset, not general-purpose Lua, into the JSON script model without executing capability calls; use this first for new script shapes
- `rimbridge/compile_lua_file` - Load a `.lua` file and compile it as the same lowered Lua subset used by `rimbridge/run_lua` without executing capability calls

### Debug Actions And Mods

- `rimworld/pause_game` - Pause or unpause the game
- `rimworld/set_time_speed` - Set RimWorld's current time speed directly; the boost for speed 4 (Ultrafast) is off by default, and this tool can turn it on or off
- `rimworld/play_for` - Unpause the current game at a requested time speed for a bounded real-time duration, then pause it again; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run
- `rimworld/play_until_letter` - Unpause the current game at a requested time speed until a new right-side letter appears, then pause and return the new letter payload; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run
- `rimworld/step_game_ticks` - Advance the paused game by an exact number of ticks, one tick per Unity update frame, mirroring RimWorld's Dev_TickOnce path while preserving render-frame boundaries
- `rimworld/list_debug_action_roots` - List top-level RimWorld debug action roots using stable internal debug-action paths
- `rimworld/list_debug_action_children` - List direct children of a RimWorld debug action path
- `rimworld/search_debug_actions` - Search the RimWorld debug-action tree by path, label, category, and source metadata; submenus the game generates on demand are returned with expandable=true until opened, and their entries are not searched
- `rimworld/get_debug_action` - Get metadata for one RimWorld debug action path and, optionally, its immediate children
- `rimworld/execute_debug_action` - Execute direct, pawn-target, or map-target RimWorld debug actions by stable path
- `rimworld/set_debug_setting` - Set a RimWorld debug setting toggle by stable path to a deterministic on/off state
- `rimworld/set_colonist_job_logging` - Deterministically enable or disable job-tracker logging for one current-map colonist and return a log cursor plus recommended `rimbridge/list_logs` arguments for consuming future job lines
- `rimworld/list_mods` - List installed RimWorld mods, whether each one is enabled in the current configuration, and whether it matches the currently loaded session
- `rimworld/get_mod_configuration_status` - Read semantic mod-configuration status for the current active load order, including warnings, ordering issues, and whether a restart is required to match the loaded session
- `rimworld/set_mod_enabled` - Enable or disable one installed mod by stable mod id, package id, name, or folder name, optionally persisting the updated `ModsConfig.xml` immediately
- `rimworld/reorder_mod` - Move one currently enabled mod to a new zero-based active load-order index, optionally persisting the updated `ModsConfig.xml` immediately
- `rimworld/list_mod_settings_surfaces` - List loaded mod handles that expose a settings dialog, a persistent `ModSettings` state object, or both
- `rimworld/get_mod_settings` - Read one loaded mod's semantic `ModSettings` object by stable mod id, package id, settings category, or handle type name
- `rimworld/update_mod_settings` - Apply one or more field-path updates to a loaded mod's `ModSettings` object, with optional immediate persistence through `Mod.WriteSettings()`
- `rimworld/reload_mod_settings` - Reload a loaded mod's `ModSettings` object from disk, discarding unsaved in-memory changes
- `rimworld/open_mod_settings` - Open RimWorld's native `Dialog_ModSettings` window for one loaded mod without foreground-dependent input

### Architect And Map State

- `rimworld/get_designator_state` - Get the current Architect/designator selection state, including god mode and the selected designator
- `rimworld/set_god_mode` - Enable or disable RimWorld god mode deterministically
- `rimworld/list_architect_categories` - List RimWorld Architect categories using stable category ids
- `rimworld/list_architect_designators` - List Architect designators for one category, flattening dropdown widgets into actionable child designators
- `rimworld/select_architect_designator` - Select an Architect designator by stable id without relying on foreground UI interaction
- `rimworld/apply_architect_designator` - Apply an Architect designator to one cell or a rectangle, with optional dry-run validation, material and rotation; zone designators create a new zone unless `rimworld/set_zone_target` chose an existing one
- `rimworld/list_zones` - List current-map zones such as stockpiles and growing zones
- `rimworld/list_areas` - List current-map areas such as home, roof, snow-clear, and allowed areas
- `rimworld/create_allowed_area` - Create a new allowed area and optionally make it the selected allowed-area target
- `rimworld/select_allowed_area` - Select an allowed area by id for area-designator flows, or clear the selection when areaId is omitted
- `rimworld/set_zone_target` - Set or clear the explicit existing-zone target on a zone-add designator
- `rimworld/clear_area` - Clear all cells from a mutable area such as a custom allowed area
- `rimworld/delete_area` - Delete a mutable area such as a custom allowed area
- `rimworld/delete_zone` - Delete an existing zone by id
- `rimworld/list_plans` - List current-map plans (the planning marks players draw to outline intended building areas) with bounds and shape
- `rimworld/get_map_summary` - Read the current map in one call: date, weather, temperature, active game conditions, wealth and pawn counts
- `rimworld/get_cell_info` - Inspect one map cell, including things, blueprints, frames, designations, zones, and areas
- `rimworld/list_power_nets` - List the current map's power nets with produced and consumed watts, stored energy, battery capacity and connected buildings
- `rimworld/list_buildings` - List the current map's buildings with position, covered cells, rotation, faction, hit points, power state, forbidden state and door state, filtered by def, architect category or player ownership
- `rimworld/get_cells_info` - Inspect every map cell in a rectangle up to 1024 cells, including things, blueprints, frames, designations, zones, and areas
- `rimworld/find_random_cell_near` - Use RimWorld's expanding-radius random cell search to find a nearby cell or footprint that satisfies generic map criteria
- `rimworld/flood_fill_cells` - Analyze a contiguous area from one root cell using RimWorld's generic cell flood-fill algorithm and the same reusable footprint criteria as find_random_cell_near

### UI And Input

- `rimworld/get_ui_state` - Get the current RimWorld window stack and input state for background-safe UI automation
- `rimworld/list_main_tabs` - List RimWorld main tabs such as Work, Assign, Research, and mod-provided tabs with stable `main-tab` target ids
- `rimworld/open_main_tab` - Open one RimWorld main tab by stable target id, `defName`, label, or tab window type
- `rimworld/close_main_tab` - Close the currently open RimWorld main tab, optionally asserting which tab is open first
- `rimworld/list_inspect_tabs` - List the current selection's dynamic RimWorld inspect tabs such as Health, Needs, Gear, and mod-provided tabs with stable selection-scoped inspect-tab ids
- `rimworld/open_inspect_tab` - Open one current RimWorld inspect tab by inspect-tab id, translated label, label key, tutor tag, or .NET type name
- `rimworld/get_ui_layout` - Capture a generic structured layout snapshot of the current dialogs, windows, main tabs, dynamic inspect tab strip, or selected gizmo grid, including actionable controls, crop-ready screen rects, and scroll-view metadata
- `rimworld/click_ui_target` - Activate an actionable UI control target returned by `rimworld/get_ui_layout` on the next real draw frame
- `rimworld/set_text_field` - Write text into a text_field `ui-element` target returned by `rimworld/get_ui_layout`, either instantly or typed character by character through the live widget path
- `rimworld/press_key` - Dispatch a synthetic key press through RimWorld's root OnGUI pass, or into the contents of one window
- `rimworld/scroll_ui_target` - Scroll a scroll_view `ui-element` target returned by `rimworld/get_ui_layout` on the next real draw frame
- `rimworld/set_slider_value` - Set a slider `ui-element` target returned by `rimworld/get_ui_layout` to a value on the next real draw frame
- `rimworld/click_ui_point` - Click a point inside a window, for controls that `rimworld/get_ui_layout` does not list as actionable
- `rimworld/set_hover_target` - Set a bounded virtual cursor/hover target for UI review and screenshots, using a `ui-element` or screen target id, explicit screen coordinates, or a current-map cell, pawn, or thing
- `rimworld/clear_hover_target` - Clear the current virtual cursor/hover target so screenshots, mouseover-driven UI, and map clicks return to the real cursor state
- `rimworld/press_accept` - Send semantic accept input to the active RimWorld window stack without requiring OS focus
- `rimworld/list_languages` - List installed RimWorld languages, including a recommended ASCII-safe switch query for each language and the currently active language
- `rimworld/press_cancel` - Send semantic cancel input to the active RimWorld window stack without requiring OS focus
- `rimworld/close_window` - Close an open RimWorld window by type name or, if omitted, the topmost window
- `rimworld/open_window_by_type` - Open a RimWorld window by short or full .NET type name when the window exposes a public parameterless constructor
- `rimworld/click_screen_target` - Semantically click a known actionable target id returned by `rimworld/get_screen_targets` without requiring OS focus
- `rimworld/switch_language` - Switch RimWorld to an installed language by the recommendedQuery from `rimworld/list_languages` or another exact language name match, mirroring the main-menu language picker and saving prefs
- `rimworld/start_debug_game` - Start RimWorld's built-in quick test colony from the main menu while honoring RimWorld's Pause on load preference
- `rimworld/start_debug_game_ready` - Start RimWorld's built-in quick test colony from the main menu, honor RimWorld's Pause on load preference, and wait for the requested readiness level
- `rimworld/go_to_main_menu` - Return to the RimWorld main menu entry scene, or no-op if already there

### Selection And Colony State

- `rimworld/list_colonists` - List player-controlled colonists available for selection and drafting, including stable pawn ids
- `rimworld/list_pawns` - List every spawned pawn on the current map with its role, faction, position and job
- `rimworld/clear_selection` - Clear the current map selection
- `rimworld/select_pawn` - Select a single colonist by name or stable pawn id
- `rimworld/deselect_pawn` - Deselect a single selected pawn by name or stable pawn id
- `rimworld/set_draft` - Draft or undraft a colonist by name or stable pawn id
- `rimworld/get_pawn_details` - Read one pawn of any faction by name or stable pawn id: skills with base level, aptitude and disabled state, current job, job queue, needs, hediffs, traits and work priorities
- `rimworld/get_selected_pawn_inventory_state` - Read the selected pawn's carried thing and inventory contents, including Pick Up And Haul tracked items when available

### Selection Semantics And Notifications

- `rimworld/get_selection_semantics` - Get structured details for the current selection, including inspect strings, inspect-tab types, and the current selection fingerprint
- `rimworld/list_selected_gizmos` - List the current selection's actionable grouped gizmos using deterministic selection-scoped gizmo ids
- `rimworld/execute_gizmo` - Execute one grouped gizmo for the current selection by gizmo id returned from `rimworld/list_selected_gizmos`
- `rimworld/list_messages` - List live RimWorld messages with native message ids and structured look-target metadata
- `rimworld/list_letters` - List current letter-stack entries with native letter ids, semantic letter content, and structured look-target metadata
- `rimworld/open_letter` - Open a specific letter by native letter id, mirroring a normal left-click on the letter stack entry
- `rimworld/dismiss_letter` - Dismiss a specific dismissible letter by native letter id, mirroring a normal right-click on the letter stack entry
- `rimworld/list_alerts` - List active RimWorld alerts with structured culprit targets and alert-snapshot-scoped alert ids
- `rimworld/activate_alert` - Activate one alert by alert id returned from `rimworld/list_alerts`, mirroring a normal left-click on the alert readout

### Camera And Screenshots

- `rimworld/get_camera_state` - Get the current map camera position, zoom, configured size range, extension opt-in state, and visible rect
- `rimworld/set_camera_zoom_extension` - Enable or disable RimBridgeServer's session-only extended camera zoom range; disabled by default
- `rimworld/get_screen_targets` - Get current screen-space targets such as open windows and active context-menu geometry
- `rimworld/get_map_target_info` - Resolve a current-map pawn or thing to its map position and occupied cell rectangle
- `rimworld/jump_camera_to_pawn` - Jump the camera to a pawn by name or stable pawn id
- `rimworld/select_world_tile` - Open the world view and select a world tile or the world object on it, for example to confirm a tile picker
- `rimworld/jump_camera_to_cell` - Jump the camera to a map cell
- `rimworld/move_camera` - Move the camera by a cell offset
- `rimworld/zoom_camera` - Adjust the current camera zoom/root size
- `rimworld/set_camera_zoom` - Set the current camera root size directly
- `rimworld/frame_pawns` - Frame a comma-separated list of pawns by name and/or stable pawn id so they fit in view
- `rimworld/frame_cell_rect` - Frame a requested map-cell rectangle plus optional margin cells at the current camera zoom, or at an explicit root size when provided
- `rimworld/screenshot_cell_rect` - Center a requested map-cell rectangle plus optional margin cells at the current camera zoom, capture it, crop to the cell bounds, and restore the prior camera immediately after by default
- `rimworld/take_screenshot` - Take an in-game screenshot and optionally crop it to a screen target, UI surface, UI element, or scroll-view region

### Save/Load And Spawning

- `rimworld/list_saves` - List saved RimWorld games and optionally return only saves whose recorded mods are all currently active
- `rimworld/spawn_thing` - Spawn a thing or a generated pawn on the current map at a target cell
- `rimworld/save_game` - Save the current game to a named save
- `rimworld/load_game` - Load a named RimWorld save after verifying every recorded mod is active, with an explicit compatibility-check override
- `rimworld/load_game_ready` - Load a named RimWorld save with an explicit compatibility-check override, then wait until the requested readiness level

### Context Menus And Map Interaction

- `rimworld/open_context_menu` - Dispatch a live map click at a target pawn or cell and capture the resulting context menu when one remains open
- `rimworld/right_click_cell` - Dispatch a live map click interaction for the current pawn selection so vanilla and modded handlers see the same input path as a real click
- `rimworld/click_cell` - Dispatch a live map click at a current-map cell without requiring OS focus, using left, right, or middle mouse button and reporting before/after selection
- `rimworld/drag_cell` - Dispatch a literal live map mouse drag from one current-map cell to another without requiring OS focus, using left, right, or middle mouse button
- `rimworld/get_context_menu_options` - Get the options of the open context menu: one opened by a bridge map click, or any pop-up option menu RimWorld itself opened, such as gizmo, crop or material pickers
- `rimworld/execute_context_menu_option` - Execute an option of the open context menu or pop-up option menu by index or label
- `rimworld/close_context_menu` - Close the currently opened debug context menu

<!-- END GENERATED:tool-surface -->

## More Reading

- [docs/architecture.md](docs/architecture.md) - implementation strategy and architectural direction
- [docs/lua-frontend-design.md](docs/lua-frontend-design.md) - Lua front-end design and current execution model
- [docs/semantic-state-design.md](docs/semantic-state-design.md) - rationale for the semantic inspection and notification surfaces
- [docs/tool-reference.md](docs/tool-reference.md) - generated per-tool reference derived from the `[Tool]` and `[ToolParameter]` annotations in source

### RimWorld 1.7 autonomous development

The optional [Waylith development companion](Companions/Waylith/README.md) and existing live-smoke command provide repeatable proofs for added test methods, hidden/headless execution, native profiling, shader watching and asset packs. See the [tested capabilities and limits](skills/rimworld-17/references/autonomous-development.md). These development tools are excluded from normal builds and player mod ZIPs.

### RimWorld 1.7 build and frozen 1.6 payload

The active gameplay bridge and Multiplayer companion target .NET 10 and AnyCPU.
Shared contracts and SDK projects retain their existing target frameworks.
Mod version 2.4.0 adds 1.7 support while retaining the published 1.6 runtime files.
The host ships the published SDK 2.0.0 DLL independently of the server version.
Companions reference `RimBridgeServer.Sdk, Version=2.0.0.0` and do not bundle their own SDK copy.

Run `env -u RIMWORLD_MOD_DIR ./scripts/build-quiet.sh` to build, create the public ZIP, and run local unit and isolated installer tests.
With `RIMWORLD_MOD_DIR` set, the same command deploys.
`scripts/build-mod.sh --test` clears inherited deployment settings.
The verified public ZIP is `artifacts/package/RimBridgeServer.zip`.
Run `scripts/deploy-local-mod.sh --mods-dir /path/to/RimWorld/Mods` for the normal guarded build/install/ZIP workflow.
The existing exact `--target-dir` and `--zip-path` interfaces remain available.
Ordinary MSBuild builds also use the guarded installer when deployment properties are set.

The public ZIP always contains the pinned published 1.6 payload.
Local installation preserves all existing 1.6 DLLs in place, even when their bytes differ from that baseline.
It captures their bytes, inode, and modification time before installation and verifies that they remain unchanged.
The local installation and public ZIP can therefore differ under 1.6 only.
Current 1.7 files and metadata must match the new package exactly.
Missing or extra legacy files, mismatched shared frozen resources, symlinks, a running game, and failed process inspection stop installation.
A global lock serializes installation. Changed current files and ZIPs use atomic replacement.
The installer never starts or stops the game.

Normal Mods-folder installation deploys Multiplayer tools beside Mods under `BridgeTools/Multiplayer`.
The optional existing Waylith build flag also deploys its matching bundle under `BridgeTools/Waylith`.
Both bundles stay outside the public mod ZIP. Exact-target installation keeps its existing public-mod-only behavior.
The host supplies its runtime SDK DLL; companion bundles contain only their own DLLs.
New-game startup and live bridge discovery remain separate runtime checks.
