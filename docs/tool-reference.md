# Tool Reference

> Generated from [Source/RimBridgeTools.cs](../Source/RimBridgeTools.cs) by [`scripts/generate-tool-reference.sh`](../scripts/generate-tool-reference.sh). Do not edit by hand.

This is the full annotation-driven tool reference. The main README stays beginner-friendly; this page is meant to be the authoritative per-tool summary for harnesses, skills, and humans who need the exact surface.

## Summary

- `136` tools total
- `18` `rimbridge/*` tools
- `118` `rimworld/*` tools

## `rimbridge/*`

### `rimbridge/ping`

Connectivity test. Returns 'pong'.

Parameters: none.

### `rimbridge/get_operation`

Get the latest retained journal snapshot for a specific operation id, including any bounded retained result payload

Parameters:
- `operationId` (`string`, `required`): Operation id returned in tool metadata

### `rimbridge/get_bridge_status`

Get the current bridge and RimWorld state snapshot without mutating game state

Parameters: none.

### `rimbridge/list_capabilities`

List registered bridge capabilities so an agent can discover the live bridge surface instead of relying on hardcoded tool knowledge

Parameters:
- `limit` (`int`, `optional`, default `200`): Maximum number of capabilities to return
- `providerId` (`string`, `optional`, default `null`): Optional exact provider id filter
- `category` (`string`, `optional`, default `null`): Optional category filter
- `source` (`string`, `optional`, default `null`): Optional source filter: core, optional, or extension
- `query` (`string`, `optional`, default `null`): Optional case-insensitive free-text query across ids, aliases, titles, summaries, and parameter names
- `includeParameters` (`bool`, `optional`, default `false`): Include parameter descriptors for each capability; rimbridge/get_capability returns them for one capability
- `offset` (`int`, `optional`, default `0`): Zero-based capability offset for paging; long results return page.nextOffset when the response size budget is reached

### `rimbridge/get_capability`

Get one registered bridge capability descriptor by capability id or alias

Parameters:
- `capabilityIdOrAlias` (`string`, `required`): Capability id or alias such as rimworld/select_pawn

### `rimbridge/list_operations`

List recent bridge operations from the in-memory operation journal, optionally expanding retained result payloads

Parameters:
- `limit` (`int`, `optional`, default `20`): Maximum number of operations to return
- `includeResults` (`bool`, `optional`, default `false`): Include bounded retained result payloads instead of summary-only operation envelopes

### `rimbridge/list_operation_events`

List recent bridge operation lifecycle events from the in-memory event journal

Parameters:
- `limit` (`int`, `optional`, default `50`): Maximum number of events to return
- `eventType` (`string`, `optional`, default `null`): Optional event type filter, such as operation.failed
- `afterSequence` (`long`, `optional`, default `0`): Only include events with a sequence greater than this cursor
- `operationId` (`string`, `optional`, default `null`): Optional exact operation id filter
- `includeDiagnostics` (`bool`, `optional`, default `false`): Include diagnostic bridge operations such as status and journal reads

### `rimbridge/list_logs`

List recent captured RimWorld and bridge log entries from the in-memory log journal, including operation correlation when available

Parameters:
- `limit` (`int`, `optional`, default `50`): Maximum number of log entries to return
- `minimumLevel` (`string`, `optional`, default `"info"`): Minimum level to include: info, warning, error, or fatal
- `afterSequence` (`long`, `optional`, default `0`): Only include log entries with a sequence greater than this cursor
- `operationId` (`string`, `optional`, default `null`): Optional direct operation id filter
- `rootOperationId` (`string`, `optional`, default `null`): Optional root operation id filter for grouped script runs or nested flows
- `capabilityId` (`string`, `optional`, default `null`): Optional exact capability id filter

### `rimbridge/wait_for_operation`

Wait for an operation in the journal to reach a terminal status

Parameters:
- `operationId` (`string`, `required`): Operation id returned in tool metadata
- `timeoutMs` (`int`, `optional`, default `10000`): Maximum time to wait in milliseconds
- `pollIntervalMs` (`int`, `optional`, default `50`): Polling interval in milliseconds

### `rimbridge/wait_for_game_loaded`

Wait until RimWorld reaches the requested loaded-game readiness level

Parameters:
- `timeoutMs` (`int`, `optional`, default `30000`): Maximum time to wait in milliseconds
- `pollIntervalMs` (`int`, `optional`, default `50`): Polling interval in milliseconds
- `readiness` (`string`, `optional`, default `AutomationReadiness.DefaultTargetName`): Readiness target: gameData, mapData, currentMap, playable, or visual
- `pauseIfNeeded` (`bool`, `optional`, default `false`): Pause the game before returning success if it is still running
- `targetReadiness` (`string`, `optional`, default `null`): Alias for readiness; useful when callers naturally name the requested readiness target explicitly
- `waitForVisualReady` (`bool`, `optional`, default `false`): Convenience alias that forces readiness to visual when true

### `rimbridge/wait_for_long_event_idle`

Wait until RimWorld reports no long events in progress

Parameters:
- `timeoutMs` (`int`, `optional`, default `30000`): Maximum time to wait in milliseconds
- `pollIntervalMs` (`int`, `optional`, default `100`): Polling interval in milliseconds

### `rimbridge/get_script_reference`

Get a machine-readable authoring reference for rimbridge/run_script, including statement types, expressions, conditions, limits, and examples

Parameters: none.

### `rimbridge/get_lua_reference`

Get a machine-readable authoring reference for the lowered rimbridge/run_lua subset, including quick-start rules, common pitfalls, params binding, compile errors, limits, and examples

Parameters: none.

### `rimbridge/run_script`

Execute a JSON script containing ordered capability calls and generic control statements; call rimbridge/get_script_reference for the machine-readable language reference

Parameters:
- `scriptJson` (`string`, `required`): Structured JSON script. Call rimbridge/get_script_reference for the full machine-readable language reference. Example: {"name":"setup","continueOnError":false,"steps":[{"id":"pause","call":"rimworld/pause_game","arguments":{"pause":true}}]}
- `includeStepResults` (`bool`, `optional`, default `true`): Include each step's result payload in the returned script report

### `rimbridge/run_lua`

Compile a small lowered Lua subset, not general-purpose Lua, into the shared script runner and execute it through the normal capability registry; start with rimbridge/get_lua_reference or rimbridge/compile_lua

Parameters:
- `luaSource` (`string`, `required`): Lua source using the supported rimbridge/run_lua subset. Start with local bindings, rb.call/rb.poll, static field access, and static one-based indexes such as names[1]. Call rimbridge/get_lua_reference for the full machine-readable language reference and rimbridge/compile_lua to inspect the lowered JSON script.
- `parameters` (`Dictionary<string, object>`, `optional`, default `null`): Optional object-style parameters exposed to the script as a read-only global params table. Example: {"screenshotFileName":"demo_capture","maxPlanningAttempts":8}
- `includeStepResults` (`bool`, `optional`, default `true`): Include each successful call step's result payload in the returned script report

### `rimbridge/run_lua_file`

Load a .lua file, treat it as the same lowered Lua subset used by rimbridge/run_lua, and execute it through the shared script runner

Parameters:
- `scriptPath` (`string`, `required`): Absolute path or current-working-directory-relative path to a .lua file
- `parameters` (`Dictionary<string, object>`, `optional`, default `null`): Optional object-style parameters exposed to the script as a read-only global params table
- `includeStepResults` (`bool`, `optional`, default `true`): Include each successful call step's result payload in the returned script report

### `rimbridge/compile_lua`

Compile the supported lowered Lua subset, not general-purpose Lua, into the JSON script model without executing capability calls; use this first for new script shapes

Parameters:
- `luaSource` (`string`, `required`): Lua source using the supported rimbridge/run_lua subset. Prefer local bindings, rb.call/rb.poll, static field access, and static one-based indexes. Call rimbridge/get_lua_reference for the full machine-readable language reference.
- `parameters` (`Dictionary<string, object>`, `optional`, default `null`): Optional object-style parameters exposed to the script as a read-only global params table

### `rimbridge/compile_lua_file`

Load a .lua file and compile it as the same lowered Lua subset used by rimbridge/run_lua without executing capability calls

Parameters:
- `scriptPath` (`string`, `required`): Absolute path or current-working-directory-relative path to a .lua file
- `parameters` (`Dictionary<string, object>`, `optional`, default `null`): Optional object-style parameters exposed to the script as a read-only global params table

## `rimworld/*`

### `rimworld/get_game_info`

Get basic information about the current RimWorld game

Parameters: none.

### `rimworld/dpa_status`

Read Dubs Performance Analyzer availability and bridge integration state without mutating DPA

Parameters:
- `includePresets` (`bool`, `optional`, default `true`): Include built-in DPA target presets in the response

### `rimworld/dpa_patch_methods`

Patch explicit methods or a built-in preset into Dubs Performance Analyzer for repeatable Tick or Update profiling

Parameters:
- `category` (`string`, `optional`, default `"Tick"`): DPA category for patching: Tick or Update
- `inputMode` (`string`, `optional`, default `"Method"`): DPA input mode: Method or Type. Method accepts targets like Verse.Pawn:Tick; Type accepts targets like Verse.Pawn
- `preset` (`string`, `optional`, default `"none"`): Built-in target preset: general_tick, general_update, general_pawn_ai_methods, or none
- `targets` (`string`, `optional`, default `""`): Optional newline, semicolon, pipe, or comma separated method or type targets for the selected input mode
- `initialize` (`bool`, `optional`, default `true`): Initialize DPA profiling state before patching
- `resetAfterPatch` (`bool`, `optional`, default `true`): Reset DPA profiler buffers after patching
- `previewLimit` (`int`, `optional`, default `8`): Maximum number of resolved method signatures to preview per target

### `rimworld/dpa_snapshot`

Snapshot current Dubs Performance Analyzer profiler rows sorted by average, max, total, calls, calls per entry, or label

Parameters:
- `sortBy` (`string`, `optional`, default `"average"`): Snapshot sort: average, max, total, calls, callsPerEntry, or label
- `limit` (`int`, `optional`, default `30`): Maximum profiler rows to return

### `rimworld/dpa_reset`

Reset Dubs Performance Analyzer profiler buffers without changing the active patch set

Parameters: none.

### `rimworld/dpa_stop`

Stop Dubs Performance Analyzer profiling and reset its UI state without running cleanup

Parameters: none.

### `rimworld/dpa_cleanup`

Request Dubs Performance Analyzer cleanup after a profiling run

Parameters: none.

### `rimworld/pause_game`

Pause or unpause the game by its time speed. In a multiplayer session, the tool uses the synchronized clock of the session

Returns:
- timeSpeed is the time speed after the call. paused is true when the game does not run, also while a window, a long event or a cutscene forces a pause. forcePaused is true during such a forced pause. A forced pause does not change the time speed. So after an unpause the game runs when the forced pause ends.

Parameters:
- `pause` (`bool`, `optional`, default `true`): True to pause, false to unpause

### `rimworld/set_time_speed`

Set RimWorld's current time speed directly; the boost for speed 4 (Ultrafast) is off by default, and this tool can turn it on or off. In a multiplayer session, the tool requests the speed from the synchronized clock of the session. Under lowest-wins voting, the slowest vote wins

Parameters:
- `speed` (`string`, `optional`, default `"Normal"`): Desired time speed: Paused, Normal, Fast, Superfast, or Ultrafast
- `ultraSpeedBoost` (`bool?`, `optional`, default `null`): When set, change RimWorld's private TickManager.UltraSpeedBoost flag. It is off by default and process-wide, so it also affects normal play until turned off; leave null to preserve the current value.

### `rimworld/play_for`

Unpause the current game at a requested time speed for a bounded real-time duration, then pause it again; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run. In a multiplayer session, the tool uses the synchronized clock of the session

Parameters:
- `durationMs` (`int`, `required`): Real-time duration in milliseconds to keep the game unpaused before pausing it again
- `speed` (`string`, `optional`, default `"Normal"`): Desired play speed while the game is running: Normal, Fast, Superfast, or Ultrafast
- `pollIntervalMs` (`int`, `optional`, default `25`): How often to poll playback state while waiting to repause
- `forceRequestedSpeed` (`bool`, `optional`, default `false`): When true, temporarily suppress RimWorld's forced-normal-speed slowdown and ensure TickManager.UltraSpeedBoost is enabled while preserving the normal TickManager update path, then restore both prior values. Ultrafast runs enable the boost for the run even without this flag.

### `rimworld/play_until_letter`

Unpause the current game at a requested time speed until a new right-side letter appears, then pause and return the new letter payload; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run. In a multiplayer session, the tool uses the synchronized clock of the session

Parameters:
- `timeoutMs` (`int`, `optional`, default `1800000`): Maximum real-time wait in milliseconds before pausing and timing out
- `speed` (`string`, `optional`, default `"Normal"`): Desired play speed while waiting: Normal, Fast, Superfast, or Ultrafast
- `pollIntervalMs` (`int`, `optional`, default `250`): How often to poll the letter stack while waiting
- `forceRequestedSpeed` (`bool`, `optional`, default `false`): When true, temporarily suppress RimWorld's forced-normal-speed slowdown and ensure TickManager.UltraSpeedBoost is enabled while preserving the normal TickManager update path, then restore both prior values. Ultrafast runs enable the boost for the run even without this flag.
- `includeExistingLetters` (`bool`, `optional`, default `false`): When false, letters already present when the wait starts are ignored and only newly added letters complete the wait

### `rimworld/step_game_ticks`

Advance the paused game by an exact number of ticks, one tick per Unity update frame, mirroring RimWorld's Dev_TickOnce path while preserving render-frame boundaries. The tool refuses in a multiplayer session, because the server of the session runs the clock. Use rimworld/play_for there

Parameters:
- `ticks` (`int`, `optional`, default `1`): Number of game ticks to advance. Each requested tick is executed on a separate Unity update frame.
- `timeoutMs` (`int`, `optional`, default `10000`): Maximum time to wait in milliseconds before cancelling the step request
- `pollIntervalMs` (`int`, `optional`, default `10`): How often to poll step completion while waiting
- `pauseFirst` (`bool`, `optional`, default `true`): Set time speed to Paused before stepping. If false, the game must already be paused.
- `playSound` (`bool`, `optional`, default `false`): Play RimWorld's dev tick-once clock sound for each stepped tick

### `rimworld/list_debug_action_roots`

List top-level RimWorld debug action roots using stable internal debug-action paths

Parameters:
- `includeHidden` (`bool`, `optional`, default `false`): Include roots that are currently hidden in the active game state

### `rimworld/list_debug_action_children`

List direct children of a RimWorld debug action path. Naming a generated submenu such as Spawn thing... runs its generator, as opening it in the debug menu does; generated submenus among the children are returned with expandable=true and left unopened

Parameters:
- `path` (`string`, `required`): Stable debug action path returned by the discovery tools
- `includeHidden` (`bool`, `optional`, default `false`): Include child nodes that are currently hidden in the active game state
- `offset` (`int`, `optional`, default `0`): Zero-based child offset for paging. The reply includes page.nextOffset when more children remain

### `rimworld/search_debug_actions`

Search the RimWorld debug-action tree by path, label, category, and source metadata. Generated submenus such as Spawn thing... and Generate quest... are returned with expandable=true until something opens them, and their entries are not searched, because running every generator at once blocks the main thread for minutes on a large mod list. Open one with list_debug_action_children and later searches include its entries

Parameters:
- `query` (`string`, `required`): Case-insensitive search text such as Toggle Job Logging or Log Job Details
- `limit` (`int`, `optional`, default `50`): Maximum number of matches to return
- `includeHidden` (`bool`, `optional`, default `false`): Include nodes that are currently hidden in the active game state
- `supportedOnly` (`bool`, `optional`, default `false`): Only return nodes whose execution metadata reports supported=true
- `requiredTargetKind` (`string`, `optional`, default `null`): Optional required target kind filter such as pawn or map
- `offset` (`int`, `optional`, default `0`): Zero-based match offset for paging; long results return page.nextOffset when the response size budget is reached

### `rimworld/get_debug_action`

Get metadata for one RimWorld debug action path and, optionally, its immediate children

Parameters:
- `path` (`string`, `required`): Stable debug action path returned by the discovery tools
- `includeChildren` (`bool`, `optional`, default `true`): Include immediate child nodes in the response
- `includeHiddenChildren` (`bool`, `optional`, default `false`): Include hidden child nodes when includeChildren is true
- `offset` (`int`, `optional`, default `0`): Zero-based child offset for paging when includeChildren is true. The reply includes page.nextOffset when more children remain

### `rimworld/execute_debug_action`

Execute a supported RimWorld debug action leaf by stable path, including ToolMap actions targeted by cell or current-map thing. A pawn target can also be a pawn that a building of the current map holds, as with the debug tool of the game. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session

Parameters:
- `path` (`string`, `required`): Stable debug action path returned by the discovery tools
- `pawnName` (`string`, `optional`, default `null`): Optional current-map pawn name for ToolMapForPawns debug actions
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_colonists for ToolMapForPawns debug actions
- `x` (`int?`, `optional`, default `null`): Target cell x coordinate for ToolMap actions; provide together with z and without thingId
- `z` (`int?`, `optional`, default `null`): Target cell z coordinate for ToolMap actions; provide together with x and without thingId
- `thingId` (`string`, `optional`, default `null`): Stable current-map thing id for ToolMap actions; targets that thing's cell, where vanilla may also affect other things in the same cell

### `rimworld/set_debug_setting`

Set a RimWorld debug setting toggle by stable path to a deterministic on/off state. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session

Parameters:
- `path` (`string`, `required`): Stable debug setting path returned by the discovery tools
- `enabled` (`bool`, `required`): Desired enabled state

### `rimworld/set_colonist_job_logging`

Deterministically enable or disable job-tracker logging for one current-map colonist and return a log cursor plus recommended rimbridge/list_logs arguments for consuming future job lines

Returns:
- The resolved colonist, final logging state, and a log cursor plus ready-to-use rimbridge/list_logs arguments for consuming subsequent job-tracker lines.

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional current-map colonist name, short name, or full name
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map colonist pawn id from rimworld/list_colonists
- `enabled` (`bool`, `optional`, default `true`): Desired job-logging state

### `rimworld/list_mods`

List installed RimWorld mods, whether each one is enabled in the current configuration, and whether it matches the currently loaded session

Parameters:
- `includeInactive` (`bool`, `optional`, default `true`): Include inactive installed mods as well as the active load order
- `includeDetails` (`bool`, `optional`, default `false`): Return full metadata per mod (authors, alternative package ids, load-order rules); the default compact entries list problems only when present
- `offset` (`int`, `optional`, default `0`): Zero-based mod offset for paging; long mod lists return page.nextOffset when the response size budget is reached

### `rimworld/get_mod_configuration_status`

Read semantic mod-configuration status for the current active load order, including warnings, ordering issues, and whether a restart is required to match the loaded session

Returns:
- modListFromCommandLine is true when RimWorld started with a -mod command-line mod list. RimWorld then does not write ModsConfig.xml, so set_mod_enabled and reorder_mod change the list only until the game exits.

Parameters: none.

### `rimworld/set_mod_enabled`

Enable or disable one installed mod by stable mod id, package id, name, or folder name, optionally persisting the updated ModsConfig.xml immediately

Returns:
- saved is false and notSavedReason tells why when RimWorld does not write ModsConfig.xml. This happens when the game started with a -mod command-line mod list.

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mods, or an exact package id / package id (player-facing) / name / folder name match
- `enabled` (`bool`, `required`): True to enable the mod in the current configuration, false to disable it
- `save` (`bool`, `optional`, default `true`): True to persist the updated active-mod list to ModsConfig.xml immediately
- `allowDisableCore` (`bool`, `optional`, default `false`): Allow disabling the core RimWorld mod. Defaults to false as a safety guard.

### `rimworld/reorder_mod`

Move one currently enabled mod to a new zero-based active load-order index, optionally persisting the updated ModsConfig.xml immediately

Returns:
- currentIndex is the index of the mod after the move. saved is false and notSavedReason tells why when RimWorld does not write ModsConfig.xml. This happens when the game started with a -mod command-line mod list.

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mods, or an exact package id / package id (player-facing) / name / folder name match
- `targetIndex` (`int`, `required`): Desired zero-based index within the current active mod load order
- `save` (`bool`, `optional`, default `true`): True to persist the updated active-mod order to ModsConfig.xml immediately

### `rimworld/list_mod_settings_surfaces`

List loaded mod handles that expose a settings dialog, a persistent ModSettings state object, or both

Parameters:
- `includeWithoutSettings` (`bool`, `optional`, default `false`): Include loaded mod handles even when they expose neither a settings window nor a ModSettings object

### `rimworld/get_mod_settings`

Read one loaded mod's semantic ModSettings object by stable mod id, package id, settings category, or handle type name

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match
- `maxDepth` (`int`, `optional`, default `4`): Maximum object depth to traverse when describing nested settings
- `maxCollectionEntries` (`int`, `optional`, default `32`): Maximum number of children to return for any one list or dictionary node

### `rimworld/update_mod_settings`

Apply one or more field-path updates to a loaded mod's ModSettings object, with optional immediate persistence through Mod.WriteSettings()

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match
- `values` (`Dictionary<string, object>`, `required`): Object mapping field paths such as SomeSetting or Nested.List[0] to desired values
- `write` (`bool`, `optional`, default `true`): True to persist through Mod.WriteSettings() after applying the updates
- `maxDepth` (`int`, `optional`, default `4`): Maximum object depth to traverse when returning the updated settings snapshot
- `maxCollectionEntries` (`int`, `optional`, default `32`): Maximum number of children to return for any one list or dictionary node in the updated snapshot

### `rimworld/reload_mod_settings`

Reload a loaded mod's ModSettings object from disk, discarding unsaved in-memory changes

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match
- `maxDepth` (`int`, `optional`, default `4`): Maximum object depth to traverse when returning the reloaded settings snapshot
- `maxCollectionEntries` (`int`, `optional`, default `32`): Maximum number of children to return for any one list or dictionary node in the reloaded snapshot

### `rimworld/open_mod_settings`

Open RimWorld's native Dialog_ModSettings window for one loaded mod without foreground-dependent input

Parameters:
- `modId` (`string`, `required`): Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match
- `replaceExisting` (`bool`, `optional`, default `true`): Close any currently open mod-settings dialogs before opening the requested one

### `rimworld/get_designator_state`

Get the current Architect/designator selection state, including god mode and the selected designator

Parameters: none.

### `rimworld/set_god_mode`

Enable or disable RimWorld god mode deterministically. In a multiplayer session, the tool also tells the session, which keeps god mode for each player. The player must have dev mode in the session

Parameters:
- `enabled` (`bool`, `optional`, default `true`): True to enable god mode, false to disable it

### `rimworld/list_architect_categories`

List RimWorld Architect categories using stable category ids

Parameters:
- `includeHidden` (`bool`, `optional`, default `false`): Include categories that are currently hidden
- `includeEmpty` (`bool`, `optional`, default `false`): Include categories even if they currently expose no designators

### `rimworld/list_architect_designators`

List Architect designators for one category, flattening dropdown widgets into actionable child designators. visible is false for a designator that the Architect menu hides, for example because its research is not finished. Designator ids do not depend on the game language or on the active child of a dropdown

Parameters:
- `categoryId` (`string`, `required`): Stable category id from rimworld/list_architect_categories or the raw category defName
- `includeHidden` (`bool`, `optional`, default `false`): Include designators that are currently hidden
- `includeDetails` (`bool`, `optional`, default `false`): Return full designator metadata and the designator selection state; the default compact entries carry id, label, buildable, footprint size, rotation and material support
- `offset` (`int`, `optional`, default `0`): Zero-based designator offset for paging; large categories return page.nextOffset when the response size budget is reached

### `rimworld/select_architect_designator`

Select an Architect designator by stable id without relying on foreground UI interaction. For a dropdown child, the child becomes the active and selected designator, as in the game. A designator that the Architect menu hides is refused unless god mode is on

Parameters:
- `designatorId` (`string`, `required`): Stable designator id returned by rimworld/list_architect_designators

### `rimworld/apply_architect_designator`

Apply an Architect designator to one cell or a rectangle, with optional dry-run validation, material and rotation. Zone designators create a new zone unless rimworld/set_zone_target chose an existing one. A designator that the Architect menu hides, for example because its research is not finished, is refused unless god mode is on

Returns:
- acceptedCellCount counts the cells that the designator accepts. For a zone, appliedCellCount counts the cells that this call put into a zone, and zone is the zone that got them. A target zone from rimworld/set_zone_target only grows. It takes unzoned cells that connect to it, as the game does. Cells of another zone and cells that do not connect are in rejectedCells with a reason. A fishing zone takes only cells of its own water type. In a multiplayer session, the counts come from the game state after the designator command ran. If the command did not run in time, pending is true.

Parameters:
- `designatorId` (`string`, `required`): Stable designator id returned by rimworld/list_architect_designators
- `x` (`int`, `required`): Target cell x coordinate
- `z` (`int`, `required`): Target cell z coordinate
- `width` (`int`, `optional`, default `1`): Rectangle width in cells starting at x/z
- `height` (`int`, `optional`, default `1`): Rectangle height in cells starting at x/z
- `dryRun` (`bool`, `optional`, default `false`): Validate placement without mutating the map
- `keepSelected` (`bool`, `optional`, default `true`): Keep the designator selected after the call completes
- `stuffDefName` (`string`, `optional`, default `null`): Optional material defName for build designators of things made from stuff, such as BlocksGranite, Steel or WoodLog; the error lists allowed materials
- `rotation` (`string`, `optional`, default `null`): Optional placement rotation for build designators: north, east, south or west

### `rimworld/list_zones`

List current-map zones such as stockpiles and growing zones

Parameters:
- `includeHidden` (`bool`, `optional`, default `false`): Include hidden zones
- `includeEmpty` (`bool`, `optional`, default `false`): Include zones with zero cells

### `rimworld/list_areas`

List current-map areas such as home, roof, snow-clear, and allowed areas

Parameters:
- `includeEmpty` (`bool`, `optional`, default `false`): Include areas with zero cells
- `includeAssignableOnly` (`bool`, `optional`, default `false`): Include only areas that can be assigned as allowed areas

### `rimworld/create_allowed_area`

Create a new allowed area and optionally make it the selected allowed-area target

Parameters:
- `label` (`string`, `optional`, default `null`): Optional label for the new allowed area
- `select` (`bool`, `optional`, default `true`): Select the new area as the current allowed-area target

### `rimworld/select_allowed_area`

Select an allowed area by id for area-designator flows, or clear the selection when areaId is omitted

Parameters:
- `areaId` (`string`, `optional`, default `null`): Area id from rimworld/list_areas, or omit to clear the selected allowed area

### `rimworld/set_zone_target`

Set or clear the explicit existing-zone target on a zone-add designator

Parameters:
- `designatorId` (`string`, `required`): Stable zone-add designator id returned by rimworld/list_architect_designators
- `zoneId` (`string`, `optional`, default `null`): Zone id from rimworld/list_zones, or omit to clear the explicit zone target

### `rimworld/clear_area`

Clear all cells from a mutable area such as a custom allowed area

Parameters:
- `areaId` (`string`, `required`): Area id from rimworld/list_areas

### `rimworld/delete_area`

Delete a mutable area such as a custom allowed area

Parameters:
- `areaId` (`string`, `required`): Area id from rimworld/list_areas

### `rimworld/delete_zone`

Delete an existing zone by id

Parameters:
- `zoneId` (`string`, `required`): Zone id from rimworld/list_zones

### `rimworld/list_plans`

List current-map plans (the planning marks players draw to outline intended building areas) with id, label, color, cell count, bounding rectangle and shape

Parameters:
- `includeCells` (`bool`, `optional`, default `false`): Include every plan cell; bounds and shape are usually enough

### `rimworld/get_map_summary`

Read the current map in one call: date, weather, temperature, active game conditions, wealth and pawn counts

Returns:
- The map summary. date.dayOfQuadrum is 1 to 15, as the game shows it. date.hour is 0 to 23 in local map time. outdoorTemperatureC is the current outdoor temperature in degrees Celsius. activeConditions lists the game conditions that affect the map, world conditions included, and is omitted when none is active. wealth comes from the game's wealth count. The game counts again when the last count is more than 5000 ticks old, so wealth can be up to 5000 ticks old. pawnCounts counts the pawns of rimworld/list_pawns, so it includes pawns that a building holds. held counts these held pawns. colonists, prisoners, slaves, animals, mechs, hostiles and others count the roles of rimworld/list_pawns, so they add up to total. colonyAnimals counts spawned colony animals. colonists does not count the colony's slaves, and rimworld/list_colonists counts both. colonyAnimals counts the player's animals in any role.

Parameters: none.

### `rimworld/get_cell_info`

Inspect one map cell, including terrain layers, things, blueprints, frames, designations, zones, and areas

Returns:
- terrainDefName is the top terrain. underTerrainDefName is the terrain under a floor. foundationDefName is a foundation such as a bridge or the Odyssey substructure. polluted is reported with Biotech. vacuum is reported with Odyssey when the cell is in vacuum, from 0 to 1. Thing rows include forbidden if the thing can be forbidden. Door rows also include open, holdOpen and freePassage in door.

Parameters:
- `x` (`int`, `required`): Target cell x coordinate
- `z` (`int`, `required`): Target cell z coordinate

### `rimworld/list_power_nets`

List the current map's power nets with produced and consumed watts, stored energy, battery capacity and connected buildings

Returns:
- The power nets. producedWatts and consumedWatts count only powered traders. Stored energy and capacity are in watt-days. buildings[].role is producer, consumer, battery or transmitter. powerOutputWatts is the wanted output and is negative for consumers. Fields that do not apply to a building are omitted. netIndex is valid only until the nets change.

Parameters:
- `thingId` (`string`, `optional`, default `null`): Optional stable current-map thing id of a building. Return only the power net that contains it
- `includeTransmitters` (`bool`, `optional`, default `false`): True to also list plain transmitters such as conduits and power switches

### `rimworld/list_buildings`

List the current map's buildings with position, covered cells, rotation, faction, hit points, power state, forbidden state and door state, filtered by def, architect category or player ownership

Returns:
- The buildings, paged. Frames of buildings under construction are included. Blueprints, natural rock and plants are not. The def name of a frame starts with Frame_, and frameBuildDefName is the def that the frame builds. A frame has no architect category, so a category filter does not list it. An unknown defName or category fails. position is the cell where the game places the building. It lies inside occupiedRect but is not always its center. occupiedRect is the rectangle of cells that the building covers after rotation. Its x and z are the south-west cell, as for rimworld/get_cells_info. rotation is north, east, south or west and is omitted when the def does not rotate. hitPoints and maxHitPoints are omitted when the def has no hit points. powerOn is omitted when the building has no power trader. Use rimworld/list_power_nets for watts and stored energy. forbidden is omitted when the building cannot be forbidden. door is omitted when the building is not a door. The frame of a door under construction is not a door. door.open is true while the door is open. door.holdOpen is true when the Hold open toggle is on. The toggle does not open a shut door. door.freePassage is true when the door is open and will not close soon. Then a pawn that cannot open the door can also go through. door.pawnCanOpen is the result of the game's door check for the pawn that pawnName or pawnId gives. It is true when that pawn can open the door while it is shut. It does not include the forbidden state. door.pawnCanOpen is omitted when you do not give a pawn. An unknown pawn fails. page.total is the number of buildings after the filters. The reply includes page.nextOffset when more buildings remain.

Parameters:
- `defName` (`string`, `optional`, default `null`): Optional def name such as Wall or Battery. The filter ignores case
- `category` (`string`, `optional`, default `null`): Optional architect category. Give the architect-category id from rimworld/list_architect_categories or the DesignationCategoryDef name, for example Structure
- `playerOnly` (`bool`, `optional`, default `false`): True to list only the player's buildings
- `offset` (`int`, `optional`, default `0`): Zero-based building offset for paging. The reply includes page.nextOffset when more buildings remain
- `pawnName` (`string`, `optional`, default `null`): Optional current-map pawn name. When you give a pawn, each door row includes door.pawnCanOpen for that pawn
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_pawns. When you give a pawn, each door row includes door.pawnCanOpen for that pawn

### `rimworld/get_cells_info`

Inspect every map cell in a rectangle up to 1024 cells, including terrain layers, things, blueprints, frames, designations, zones, and areas

Returns:
- terrain is the top terrain. underTerrain is the terrain under a floor. foundation is a foundation such as a bridge or the Odyssey substructure. polluted is true for a polluted cell with Biotech. vacuum is the vacuum of the cell with Odyssey, from 0 to 1. A null field does not apply to the cell. Thing rows include forbidden if the thing can be forbidden. Door rows also include open, holdOpen and freePassage in door.

Parameters:
- `x` (`int`, `required`): South-west cell x coordinate. This is the cell with the lowest x and the lowest z in the rectangle
- `z` (`int`, `required`): South-west cell z coordinate. z grows north
- `width` (`int`, `optional`, default `1`): Rectangle width in cells; width * height must not exceed 1024
- `height` (`int`, `optional`, default `1`): Rectangle height in cells; width * height must not exceed 1024
- `offset` (`int`, `optional`, default `0`): Zero-based row-major cell offset for paging; large rectangles return page.nextOffset when the response size budget is reached

### `rimworld/find_random_cell_near`

Use RimWorld's expanding-radius random cell search to find a nearby cell or footprint that satisfies generic map criteria

Parameters:
- `x` (`int`, `required`): Origin cell x coordinate
- `z` (`int`, `required`): Origin cell z coordinate
- `startingSearchRadius` (`int`, `optional`, default `5`): Initial search radius in cells
- `maxSearchRadius` (`int`, `optional`, default `60`): Maximum search radius in cells
- `width` (`int`, `optional`, default `1`): Footprint width to validate at each candidate cell
- `height` (`int`, `optional`, default `1`): Footprint height to validate at each candidate cell
- `footprintAnchor` (`string`, `optional`, default `"top_left"`): Interpret the candidate cell as the footprint's top_left or center anchor. top_left is the south-west cell of the footprint
- `requireWalkable` (`bool`, `optional`, default `false`): Require every footprint cell to be walkable
- `requireStandable` (`bool`, `optional`, default `false`): Require every footprint cell to be standable
- `requireNotFogged` (`bool`, `optional`, default `false`): Require every footprint cell to be unfogged
- `requireNoImpassableThings` (`bool`, `optional`, default `false`): Reject footprint cells containing impassable things such as walls or solid rocks
- `reachablePawnName` (`string`, `optional`, default `null`): Optional current-map pawn name; when provided, the returned anchor cell must be reachable by that pawn
- `reachablePawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_colonists; when provided, the returned anchor cell must be reachable by that pawn
- `designatorId` (`string`, `optional`, default `null`): Optional architect designator id; when provided, every footprint cell must pass that designator's CanDesignateCell validation

### `rimworld/flood_fill_cells`

Analyze a contiguous area from one root cell using RimWorld's generic cell flood-fill algorithm and the same reusable footprint criteria as find_random_cell_near

Parameters:
- `x` (`int`, `required`): Root cell x coordinate
- `z` (`int`, `required`): Root cell z coordinate
- `maxCellsToProcess` (`int`, `optional`, default `256`): Maximum number of cells to process before stopping
- `minimumCellCount` (`int`, `optional`, default `0`): Optional minimum contiguous cell count to satisfy before stopping early
- `maxReturnedCells` (`int`, `optional`, default `64`): Maximum number of matching cells to include in the returned sample list
- `width` (`int`, `optional`, default `1`): Footprint width to validate at each visited cell
- `height` (`int`, `optional`, default `1`): Footprint height to validate at each visited cell
- `footprintAnchor` (`string`, `optional`, default `"top_left"`): Interpret each visited cell as the footprint's top_left or center anchor. top_left is the south-west cell of the footprint
- `requireWalkable` (`bool`, `optional`, default `false`): Require every footprint cell to be walkable
- `requireStandable` (`bool`, `optional`, default `false`): Require every footprint cell to be standable
- `requireNotFogged` (`bool`, `optional`, default `false`): Require every footprint cell to be unfogged
- `requireNoImpassableThings` (`bool`, `optional`, default `false`): Reject footprint cells containing impassable things such as walls or solid rocks
- `reachablePawnName` (`string`, `optional`, default `null`): Optional current-map pawn name; when provided, each visited anchor cell must be reachable by that pawn
- `reachablePawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_colonists; when provided, each visited anchor cell must be reachable by that pawn
- `designatorId` (`string`, `optional`, default `null`): Optional architect designator id; when provided, every footprint cell must pass that designator's CanDesignateCell validation

### `rimworld/get_ui_state`

Get the current RimWorld window stack and input state for background-safe UI automation

Parameters: none.

### `rimworld/list_main_tabs`

List RimWorld main tabs such as Work, Assign, Research, and mod-provided tabs with stable main-tab target ids

Parameters:
- `includeHidden` (`bool`, `optional`, default `false`): Include tabs whose worker currently reports them as hidden or unavailable

### `rimworld/open_main_tab`

Open one RimWorld main tab by stable target id, defName, label, or tab window type

Parameters:
- `mainTabId` (`string`, `required`): Stable main-tab target id from rimworld/list_main_tabs, or an exact defName / label / tab window type match

### `rimworld/close_main_tab`

Close the currently open RimWorld main tab, optionally asserting which tab is open first

Parameters:
- `mainTabId` (`string`, `optional`, default `null`): Optional stable main-tab target id or exact defName / label / tab window type expected to be open

### `rimworld/list_inspect_tabs`

List the current selection's dynamic RimWorld inspect tabs such as Health, Needs, Gear, and mod-provided tabs with stable selection-scoped inspect-tab ids

Parameters:
- `includeHidden` (`bool`, `optional`, default `false`): Include inspect tabs whose current tab instance reports hidden or not visible

### `rimworld/open_inspect_tab`

Open one current RimWorld inspect tab by inspect-tab id, translated label, label key, tutor tag, or .NET type name

Parameters:
- `inspectTabId` (`string`, `required`): Current inspect-tab id from rimworld/list_inspect_tabs, or a dynamic match such as Health, ITab_Pawn_Health, RimWorld.ITab_Pawn_Health, or the tab's tutor tag

### `rimworld/get_ui_layout`

Capture a generic structured layout snapshot of the current dialogs, windows, main tabs, dynamic inspect tab strip, or selected gizmo grid, including actionable controls, crop-ready screen rects, and scroll-view metadata

Returns:
- A structured layout snapshot for the requested surface, including ui-surface and ui-element target ids that can be passed to rimworld/take_screenshot, rimworld/click_ui_target, rimworld/scroll_ui_target, or rimworld/set_hover_target. An unlabelled control takes the text of a label inside it and reports labelInferred. A table cell without a label reports rowLabel and columnLabel. An icon button reports its texture as icon, and a slider reports its range. unlabelledActionableElementCount counts the actionable elements that have none of these labels and no icon.

Parameters:
- `surfaceId` (`string`, `optional`, default `null`): Optional surface target id such as a window target from rimworld/get_screen_targets, a main-tab target from rimworld/list_main_tabs, or selection-gizmos for the selected-pawn gizmo grid
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the requested UI surface to draw on screen
- `includeOffscreen` (`bool`, `optional`, default `false`): Include elements scrolled outside their scroll view's visible viewport; by default they are counted but omitted
- `offset` (`int`, `optional`, default `0`): Zero-based element offset for paging; large layouts return page.nextOffset when the response size budget is reached

### `rimworld/click_ui_target`

Activate an actionable UI control target returned by rimworld/get_ui_layout on the next real draw frame

Returns:
- The click result. changed reports only window and main-tab changes. A control that changes a value in place, such as a quantity arrow, reports changed=false; read a fresh layout to see the new value.

Parameters:
- `targetId` (`string`, `required`): Actionable ui-element target id returned by rimworld/get_ui_layout
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the target control to be redrawn so the click can be injected
- `button` (`string`, `optional`, default `"left"`): Mouse button: left, right or middle. The control and the code after it see this button, for example a right click that opens a menu
- `modifiers` (`string`, `optional`, default `null`): Modifier keys to hold, for example shift, ctrl or shift+ctrl. With the default key bindings, the game reads ctrl as 10x and shift as 100x quantity steps

### `rimworld/set_text_field`

Write text into a text_field ui-element target returned by rimworld/get_ui_layout, either instantly or typed character by character through the live widget path. The tool drives elements from widgets.text_field, gui.text_field and gui.text_area. A single-line labelled entry also reports its input box as a widgets.text_field element. Target that element

Parameters:
- `targetId` (`string`, `required`): text_field ui-element target id returned by rimworld/get_ui_layout
- `text` (`string`, `required`): The text to enter
- `mode` (`string`, `optional`, default `"typed"`): Entry mode: typed focuses the field and delivers one character per interval like a human typist; instant replaces the value the field is drawn with on the next frame, which does not stick on fields that rewrite their own text
- `charsPerSecond` (`float`, `optional`, default `9f`): Approximate typing speed in characters per second for typed mode
- `jitterPercent` (`int`, `optional`, default `35`): Random per-character timing variation in percent for typed mode, so the cadence reads as human
- `clearFirst` (`bool`, `optional`, default `true`): Select the field's existing content before the first character in typed mode so the new text replaces it; false appends at the end of the existing text
- `controlName` (`string`, `optional`, default `null`): Optional GUI control name of the field. The tool focuses the target field when it draws. On Waylith, fields can share a name and the target id selects the field.
- `timeoutMs` (`int`, `optional`, default `0`): Maximum time to wait for completion. Zero derives a timeout from the text length and typing speed.

### `rimworld/press_key`

Dispatch a synthetic key press (KeyDown, then KeyUp). Without surfaceId, the key goes through RimWorld's root OnGUI pass. The time controls, gizmo hotkeys and the window stack's Return and Escape handling see it there. Code inside a window's contents does not see it there. With surfaceId, the key goes to the contents of that window or main tab, and a focused text field there gets it. Success means that the event was dispatched, not that anything handled it

Parameters:
- `key` (`string`, `required`): UnityEngine.KeyCode name such as Return, Escape, A, or Alpha1; common aliases like enter and esc are accepted
- `character` (`string`, `optional`, default `null`): Optional single character to deliver with the KeyDown event, for handlers that read Event.character
- `modifiers` (`string`, `optional`, default `null`): Optional comma-, space-, or plus-separated event modifiers such as shift, ctrl, alt, or command
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the key press to be processed
- `surfaceId` (`string`, `optional`, default `null`): Optional window or main-tab surface: a surfaceTargetId or a ui-surface target id from rimworld/get_ui_layout. The key then goes to that window's contents

### `rimworld/scroll_ui_target`

Scroll a scroll_view ui-element target returned by rimworld/get_ui_layout on the next real draw frame

Parameters:
- `targetId` (`string`, `required`): Scroll-view ui-element target id returned by rimworld/get_ui_layout
- `deltaY` (`float`, `optional`, default `0f`): Vertical logical-pixel delta to add to the current scroll offset; positive values scroll down
- `deltaX` (`float`, `optional`, default `0f`): Horizontal logical-pixel delta to add to the current scroll offset; positive values scroll right
- `targetY` (`float?`, `optional`, default `null`): Optional absolute vertical scroll offset; when provided it overrides deltaY
- `targetX` (`float?`, `optional`, default `null`): Optional absolute horizontal scroll offset; when provided it overrides deltaX
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the target scroll view to be redrawn so the scroll can be applied

### `rimworld/set_slider_value`

Set a slider ui-element target returned by rimworld/get_ui_layout to a value. The slider returns the value to the game's code on the next draw, as if the player dragged it. The game clamps the value to the slider range and rounds it to the slider step

Returns:
- The value before the change and the value that the slider returned.

Parameters:
- `targetId` (`string`, `required`): Slider ui-element target id from rimworld/get_ui_layout. Its range field gives the minimum and maximum
- `value` (`float`, `required`): The new slider value
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the slider to be redrawn

### `rimworld/click_ui_point`

Click a point inside a window or main tab. The window contents get a real mouse down and mouse up at the point, so a mod's own controls react too. Use it for controls that rimworld/get_ui_layout does not list as actionable. Use rimworld/click_ui_target for listed controls, because it reports which control reacted

Returns:
- The click result. The tool cannot tell which control reacted. changed reports only window and main-tab changes.

Parameters:
- `targetId` (`string`, `required`): A ui-element or ui-surface target id from rimworld/get_ui_layout, or a window or main-tab surfaceTargetId. Without x and y, the tool clicks the center of the ui-element
- `x` (`float?`, `optional`, default `null`): Screen x of the point, in the coordinates of the screenRect fields of rimworld/get_ui_layout
- `y` (`float?`, `optional`, default `null`): Screen y of the point, in the coordinates of the screenRect fields of rimworld/get_ui_layout
- `button` (`string`, `optional`, default `"left"`): Mouse button: left, right or middle
- `modifiers` (`string`, `optional`, default `null`): Modifier keys to hold, for example shift, ctrl or shift+ctrl
- `timeoutMs` (`int`, `optional`, default `2000`): Maximum time to wait for the window to draw the mouse down and the mouse up

### `rimworld/set_hover_target`

Set a bounded virtual cursor/hover target for UI review and screenshots, using a ui-element or screen target id, explicit screen coordinates, or a current-map cell, pawn, or thing

Parameters:
- `targetId` (`string`, `optional`, default `null`): Optional ui-element target id returned by rimworld/get_ui_layout, or a screen target id from rimworld/get_screen_targets
- `x` (`int?`, `optional`, default `null`): Current-map cell x coordinate when hovering a map cell
- `z` (`int?`, `optional`, default `null`): Current-map cell z coordinate when hovering a map cell
- `thingId` (`string`, `optional`, default `null`): Stable current-map thing id when hovering a spawned thing
- `pawnName` (`string`, `optional`, default `null`): Optional current-map pawn name when hovering a pawn
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id when hovering a pawn
- `anchor` (`string`, `optional`, default `"center"`): Anchor inside target rectangles for targetId: center, top, bottom, left, right, topLeft, topRight, bottomLeft, or bottomRight
- `offsetX` (`float`, `optional`, default `0f`): Logical-pixel horizontal offset added after resolving the target point or map point
- `offsetY` (`float`, `optional`, default `0f`): Logical-pixel vertical offset added after resolving the target point or map point
- `screenX` (`float?`, `optional`, default `null`): Explicit screen-space x coordinate, in RimWorld UI logical pixels, when no targetId or map target is supplied
- `screenY` (`float?`, `optional`, default `null`): Explicit screen-space y coordinate, in RimWorld UI logical pixels from the top edge, when no targetId or map target is supplied
- `durationMs` (`int?`, `optional`, default `null`): Optional lifetime for the virtual cursor in milliseconds. Values are clamped to a safe bounded range and real mouse input clears it immediately.
- `settleMs` (`int`, `optional`, default `600`): Optional post-hover wait in milliseconds so repaint-driven hover effects and RimWorld's normal tooltip delay can become visible before follow-up screenshots. Values are clamped to a safe bounded range.

### `rimworld/clear_hover_target`

Clear the current virtual cursor/hover target so screenshots, mouseover-driven UI, and map clicks return to the real cursor state

Parameters: none.

### `rimworld/press_accept`

Send semantic accept input to the active RimWorld window stack without requiring OS focus

Parameters: none.

### `rimworld/list_languages`

List installed RimWorld languages, including a recommended ASCII-safe switch query for each language and the currently active language

Returns:
- The active language plus installed language entries, each with a recommendedQuery string that is safe to pass to rimworld/switch_language.

Parameters: none.

### `rimworld/press_cancel`

Send semantic cancel input as the Escape key does, without requiring OS focus. It ends an active debug tool first. Then the open windows get it. With no window that closes on cancel, it deselects the selected Architect designator

Parameters: none.

### `rimworld/close_window`

Close an open RimWorld window by type name or, if omitted, the topmost window. Without a type, the tool skips ImmediateWindow helpers such as tooltips

Parameters:
- `windowType` (`string`, `optional`, default `null`): Optional short or full .NET type name of the target window

### `rimworld/open_window_by_type`

Open a RimWorld window by short or full .NET type name when the window exposes a public parameterless constructor

Parameters:
- `windowType` (`string`, `required`): Short or full .NET type name for a Verse.Window subtype, such as AchtungMod.SettingsToggles
- `replaceExisting` (`bool`, `optional`, default `true`): Close already-open windows of the same type before opening a fresh instance

### `rimworld/click_screen_target`

Semantically click a known actionable target id returned by rimworld/get_screen_targets without requiring OS focus

Parameters:
- `targetId` (`string`, `required`): Actionable target id such as a context-menu option target or window dismiss target

### `rimworld/switch_language`

Switch RimWorld to an installed language by the recommendedQuery from rimworld/list_languages or another exact language name match, mirroring the main-menu language picker and saving prefs. This works only at the main menu, because a switch reloads all game data

Parameters:
- `language` (`string`, `required`): Prefer the recommendedQuery from rimworld/list_languages; exact language ids and exact display/native/English names also work

### `rimworld/start_debug_game`

Start RimWorld's built-in quick test colony from the main menu while honoring RimWorld's Pause on load preference. The tool refuses in a multiplayer session

Parameters: none.

### `rimworld/start_debug_game_ready`

Start RimWorld's built-in quick test colony from the main menu, honor RimWorld's Pause on load preference, and wait for the requested readiness level. The tool refuses in a multiplayer session

Parameters:
- `timeoutMs` (`int`, `optional`, default `120000`): Maximum time to wait in milliseconds
- `pollIntervalMs` (`int`, `optional`, default `50`): Polling interval in milliseconds
- `readiness` (`string`, `optional`, default `AutomationReadiness.DefaultTargetName`): Readiness target: gameData, mapData, currentMap, playable, or visual
- `pauseIfNeeded` (`bool`, `optional`, default `false`): Additionally pause the game before returning success if it is still running, independently of RimWorld's Pause on load preference
- `targetReadiness` (`string`, `optional`, default `null`): Alias for readiness; useful when callers naturally name the requested readiness target explicitly
- `waitForVisualReady` (`bool`, `optional`, default `false`): Convenience alias that forces readiness to visual when true

### `rimworld/go_to_main_menu`

Return to the RimWorld main menu entry scene, or no-op if already there. In a multiplayer session, the tool leaves the session through the cleanup of the multiplayer mod

Parameters: none.

### `rimworld/list_colonists`

List player-controlled colonists available for selection and drafting, including stable pawn ids

Parameters:
- `currentMapOnly` (`bool`, `optional`, default `false`): True to only include the current map

### `rimworld/list_pawns`

List every living pawn on the current map with its role, faction, position and job. This includes pawns that a building holds, such as an entity on a holding platform or a colonist in a cryptosleep casket

Returns:
- The pawns, paged. role is colonist, prisoner, slave, animal, mech, hostile or other. Every pawn has exactly one role. A prisoner or a slave of the colony has that role. rimworld/list_colonists also lists slaves. Any other pawn that is hostile to the player has role hostile, so a manhunter animal is hostile. A colony mech has role mech. other includes visitors, traders and colony ghouls. hostileToPlayer is true while the pawn is hostile to the player, also during a prison break, a slave rebellion or a berserk mental state. factionIsPlayer is true for the player's pawns, including colony animals and mechs. A held pawn has heldBy, which is the thing that holds it, and position is the cell of that thing. A carried baby has the carrying pawn as heldBy. Use pawnId with rimworld/get_pawn_details for skills, needs, hediffs, traits and work priorities. page.total is the number of pawns after the role filter. The reply includes page.nextOffset when more pawns remain.

Parameters:
- `role` (`string`, `optional`, default `null`): Optional role filter: colonist, prisoner, slave, animal, mech, hostile or other. Leave it empty to list every pawn
- `offset` (`int`, `optional`, default `0`): Zero-based pawn offset for paging. The reply includes page.nextOffset when more pawns remain

### `rimworld/clear_selection`

Clear the current map selection

Parameters: none.

### `rimworld/select_pawn`

Select one spawned pawn of the current map by name or stable pawn id, as a click in the game does. The pawn can be a colonist, an animal, a mech, a visitor or an enemy

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional colonist name, short name, or full name
- `pawnId` (`string`, `optional`, default `null`): Optional stable colonist pawn id from rimworld/list_colonists
- `append` (`bool`, `optional`, default `false`): True to append to the current selection instead of replacing it

### `rimworld/deselect_pawn`

Deselect a single selected pawn by name or stable pawn id

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional selected pawn name
- `pawnId` (`string`, `optional`, default `null`): Optional stable selected pawn id from rimworld/list_colonists

### `rimworld/set_draft`

Draft or undraft a spawned player pawn by name or stable pawn id: a colonist, a slave, a colony mech or a colony ghoul. The tool uses the draft toggle of the game, so the rules of the game apply

Returns:
- success is false when the game shows no draft toggle or disables it. disabledReason then gives the reason of the game, for example a downed pawn, a mech outside the range of its mechanitor or a ritual that does not allow drafting. changed is false when the pawn already had the requested state.

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional colonist name
- `pawnId` (`string`, `optional`, default `null`): Optional stable colonist pawn id from rimworld/list_colonists
- `drafted` (`bool`, `optional`, default `true`): True to draft, false to undraft

### `rimworld/get_pawn_details`

Read one pawn of any faction by name or stable pawn id: identity, skills with base level, aptitude and disabled state, current job, job queue, needs, hediffs, traits and work priorities

Returns:
- The pawn details. pawn.heldBy is the thing that holds an unspawned pawn, and pawn.position is then the cell of that thing. identity has the role from rimworld/list_pawns, factionLeader for the leader of a faction, the gender, the ages, the life stage and the developmental stage. It also has the guest status of a prisoner or a slave, the xenotype and the genes, the ideoligion, its certainty and the role in it, the royal titles, the psylink level, the abilities, the mutant def and the overseer of a mech. A field is omitted when it does not apply, for example without the DLC that adds it. genes[].xenogene is false for an endogene. genes[].active is false when another gene overrides the gene. skills[].level is the level with aptitudes and is 0 when totallyDisabled is true. skills[].levelInt is the base level. passion is None, Minor or Major. jobQueue lists the queued jobs without reports. traits[].degree is the trait degree. traits[].suppressed is true when a gene or another trait suppresses the trait, or when another gene overrides the gene that gives it. workPriorities lists all work types with the highest natural priority first. The Work tab shows the visible work types in this order. visible is true for the work types that the Work tab shows. disabled is true when the game disables the work type for the pawn now. permanentlyDisabled uses the game's permanent list. It is true when a backstory or a trait disables the work type, or when a colony mech or a turned mutant cannot do it. Other causes, such as genes, health, a role, a royal title, a quest, slavery or age, set only disabled. A slave's backstory and traits do not disable its work types, but its skills can still be permanently disabled. skills[].permanentlyDisabled is also true when a disabled work tag is a disabling work tag of the skill. In the base game and the DLCs, only Shooting and Melee have such a tag, which is Violent. So a disabled Violent tag, for example from a pacifist gene or the medical specialist role, permanently disables these two skills, but not their work types. Other skills are disabled only when all of their work types are disabled. If a role or a health condition disables those work types, totallyDisabled is true and permanentlyDisabled is false. priority 1 is the highest. Vanilla uses priorities 1 to 4, and mods can add more. priority 0 means that the work type is not assigned. If a mod sets priorities by the hour or for each work giver, priority is the value that the game reports at the time of the call. For a humanlike pawn, priority is 3 for each assigned work type when useWorkPriorities is false. useWorkPriorities is the game-wide manual priorities setting. The reply omits useWorkPriorities and workPriorities when the pawn has no work settings. A prisoner has work settings but does not work. The reply omits job when the pawn has no current job. The reply omits skills, needs, hediffs and traits when they do not apply to the pawn. An empty list means that the pawn has none.

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional pawn name, short name, or full name. It matches living pawns of any faction on all maps, in caravans and in travelling transporters
- `pawnId` (`string`, `optional`, default `null`): Optional stable pawn id, the same value as the pawn's thing id, for example from rimworld/list_colonists

### `rimworld/get_selected_pawn_inventory_state`

Read the selected pawn's carried thing and inventory contents, including Pick Up And Haul tracked items when available

Parameters: none.

### `rimworld/get_selection_semantics`

Get structured details for the current selection, including inspect strings, inspect-tab types, and the current selection fingerprint

Parameters: none.

### `rimworld/list_selected_gizmos`

List the current selection's actionable grouped gizmos using deterministic selection-scoped gizmo ids

Returns:
- executable is true for a command. rimworld/execute_gizmo runs only commands. A gizmo that is not a command, such as the psyfocus bar or the hemogen slider, reacts to the mouse inside its own drawing. Use rimworld/get_ui_layout and rimworld/click_ui_target for it. owners lists at most five owners of a gizmo group. ownerCount counts all of them, and ownersOmitted counts the owners that are left out. The reply includes page.nextOffset when more gizmos remain.

Parameters:
- `offset` (`int`, `optional`, default `0`): Zero-based gizmo offset for paging

### `rimworld/execute_gizmo`

Execute one grouped gizmo for the current selection by gizmo id returned from rimworld/list_selected_gizmos

Parameters:
- `gizmoId` (`string`, `required`): Selection-scoped gizmo id returned by rimworld/list_selected_gizmos

### `rimworld/list_messages`

List live RimWorld messages with native message ids and structured look-target metadata

Parameters:
- `limit` (`int`, `optional`, default `12`): Maximum number of live messages to return

### `rimworld/list_letters`

List current letter-stack entries with native letter ids, semantic letter content, and structured look-target metadata

Returns:
- text is the letter text. For a letter that is not a choice letter, text is the mouseover text of the letter stack. choices lists the options of a choice letter. A Biotech growth moment has growthMoment instead. It lists passionChoices and traitChoices, which the player chooses in its own dialog, and choiceMade is true after the choice.

Parameters:
- `limit` (`int`, `optional`, default `40`): Maximum number of letters to return

### `rimworld/open_letter`

Open a specific letter by native letter id, mirroring a normal left-click on the letter stack entry

Parameters:
- `letterId` (`string`, `required`): Letter id returned by rimworld/list_letters

### `rimworld/dismiss_letter`

Dismiss a specific dismissible letter by native letter id, mirroring a normal right-click on the letter stack entry

Parameters:
- `letterId` (`string`, `required`): Letter id returned by rimworld/list_letters

### `rimworld/list_alerts`

List active RimWorld alerts with structured culprit targets and alert-snapshot-scoped alert ids

Parameters:
- `limit` (`int`, `optional`, default `40`): Maximum number of active alerts to return

### `rimworld/activate_alert`

Activate one alert by alert id returned from rimworld/list_alerts, mirroring a normal left-click on the alert readout

Parameters:
- `alertId` (`string`, `required`): Alert id returned by rimworld/list_alerts

### `rimworld/get_camera_state`

Get the current map camera position, zoom, configured size range, extension opt-in state, and visible rect

Parameters: none.

### `rimworld/set_camera_zoom_extension`

Enable or disable RimBridgeServer's session-only extended camera zoom range; disabled by default

Parameters:
- `enabled` (`bool`, `required`): True to extend the active camera size range to 0..100 for this session; false to restore the exact range captured when enabled

### `rimworld/get_screen_targets`

Get current screen-space targets such as open windows and active context-menu geometry

Parameters: none.

### `rimworld/get_map_target_info`

Resolve a current-map pawn or thing to its map position and occupied cell rectangle

Parameters:
- `thingId` (`string`, `optional`, default `null`): Optional stable current-map thing id
- `pawnName` (`string`, `optional`, default `null`): Optional pawn name on the current map
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_colonists

### `rimworld/jump_camera_to_pawn`

Jump the camera to a pawn by name or stable pawn id

Parameters:
- `pawnName` (`string`, `optional`, default `null`): Optional pawn name on the current map
- `pawnId` (`string`, `optional`, default `null`): Optional stable current-map pawn id from rimworld/list_colonists

### `rimworld/select_world_tile`

Open the world view and select a world tile, as a click on the world map does. Without a tile, select the tile of the current map. A tile picker, such as the Odyssey gravship destination, then confirms the tile with its Next button on the tile_picker surface of rimworld/get_ui_layout

Returns:
- tile is the selected tile. objectsAtTile lists the world objects on the tile, such as a settlement. selectedObject is set when selectObject selected one of them. selection has the selected tile and objects, currentMapTile and tilePickerActive. rimworld/list_inspect_tabs then lists the world inspect tabs of the selection.

Parameters:
- `tile` (`string`, `optional`, default `null`): Optional tile as the game writes it, for example selection.currentMapTile of an earlier reply. Leave it empty for the tile of the current map
- `selectObject` (`bool`, `optional`, default `false`): True to select the first selectable world object on the tile, such as a settlement or a caravan, instead of the tile

### `rimworld/jump_camera_to_cell`

Jump the camera to a map cell

Parameters:
- `x` (`int`, `required`): Cell x coordinate
- `z` (`int`, `required`): Cell z coordinate

### `rimworld/move_camera`

Move the camera by a cell offset

Parameters:
- `deltaX` (`float`, `required`): Delta x in map cells
- `deltaZ` (`float`, `required`): Delta z in map cells

### `rimworld/zoom_camera`

Adjust the current camera zoom/root size

Parameters:
- `delta` (`float`, `required`): Positive values zoom out, negative values zoom in

### `rimworld/set_camera_zoom`

Set the current camera root size directly

Parameters:
- `rootSize` (`float`, `required`): Desired camera root size

### `rimworld/frame_pawns`

Frame a comma-separated list of pawns by name and/or stable pawn id so they fit in view

Parameters:
- `pawnNamesCsv` (`string`, `optional`, default `null`): Comma-separated pawn names. If omitted together with pawnIdsCsv, uses the current selection.
- `pawnIdsCsv` (`string`, `optional`, default `null`): Comma-separated stable pawn ids from rimworld/list_colonists. If omitted together with pawnNamesCsv, uses the current selection.

### `rimworld/frame_cell_rect`

Frame a requested map-cell rectangle plus optional margin cells at the current camera zoom, or at an explicit root size when provided

Parameters:
- `x` (`int`, `required`): South-west cell x coordinate of the requested rectangle. This is the cell with the lowest x and the lowest z
- `z` (`int`, `required`): South-west cell z coordinate of the requested rectangle. z grows north
- `width` (`int`, `optional`, default `1`): Requested rectangle width in map cells
- `height` (`int`, `optional`, default `1`): Requested rectangle height in map cells
- `paddingCells` (`int`, `optional`, default `4`): Extra margin cells to add around the requested rectangle before framing and cropping
- `rootSize` (`float`, `optional`, default `0f`): Optional camera root size to use; omit or pass 0 to preserve the current camera zoom

### `rimworld/screenshot_cell_rect`

Center a requested map-cell rectangle plus optional margin cells at the current camera zoom, capture it, crop to the cell bounds, and restore the prior camera immediately after by default

Parameters:
- `x` (`int`, `required`): South-west cell x coordinate of the requested rectangle. This is the cell with the lowest x and the lowest z
- `z` (`int`, `required`): South-west cell z coordinate of the requested rectangle. z grows north
- `width` (`int`, `optional`, default `1`): Requested rectangle width in map cells
- `height` (`int`, `optional`, default `1`): Requested rectangle height in map cells
- `paddingCells` (`int`, `optional`, default `4`): Extra margin cells to add around the requested rectangle before framing and cropping
- `fileName` (`string`, `optional`, default `null`): Optional screenshot file name without extension
- `includeTargets` (`bool`, `optional`, default `true`): Include current screen target metadata such as windows and context menus
- `suppressMessage` (`bool`, `optional`, default `true`): Suppress RimWorld's screenshot-taken message during this automated capture
- `doNotResetCamera` (`bool`, `optional`, default `false`): True to leave the camera at the framed view after capture instead of restoring it
- `rootSize` (`float`, `optional`, default `0f`): Optional camera root size to use; omit or pass 0 to preserve the current camera zoom
- `outputDirectory` (`string`, `optional`, default `null`)

### `rimworld/take_screenshot`

Take an in-game screenshot and optionally crop it to a screen target, UI surface, UI element, or scroll-view region

Returns:
- The saved screenshot path and, when requested, current target metadata describing visible windows, menus, and other screen targets.

Parameters:
- `fileName` (`string`, `optional`, default `null`): Optional screenshot file name without extension
- `includeTargets` (`bool`, `optional`, default `true`): Include current screen target metadata such as windows and context menus
- `suppressMessage` (`bool`, `optional`, default `true`): Suppress RimWorld's screenshot-taken message during this automated capture
- `clipTargetId` (`string`, `optional`, default `null`): Optional target id from rimworld/get_screen_targets or rimworld/get_ui_layout to crop around, including windows, ui-surface ids, ui-element ids, and scroll_view elements
- `clipPadding` (`int`, `optional`, default `8`): Logical screen-pixel padding to include around the clip target
- `outputDirectory` (`string`, `optional`, default `null`)
- `clipX` (`float?`, `optional`, default `null`): Optional crop left in logical UI coordinates, origin top-left. Relative to clipTargetId when supplied; otherwise relative to the screen. Supply all four clip coordinates together.
- `clipY` (`float?`, `optional`, default `null`): Optional crop top in logical UI coordinates, relative to clipTargetId or the screen.
- `clipWidth` (`float?`, `optional`, default `null`): Optional crop width in logical UI coordinates; must be positive.
- `clipHeight` (`float?`, `optional`, default `null`): Optional crop height in logical UI coordinates; must be positive.

### `rimworld/list_saves`

List saved RimWorld games with mod-compatibility details and optionally return only saves whose recorded mods are all currently active

Parameters:
- `compatibleOnly` (`bool`, `optional`, default `false`): Return only saves whose recorded mods are all currently active; extra currently active mods are allowed
- `offset` (`int`, `optional`, default `0`): Zero-based save (newest first) offset for paging; long results return page.nextOffset when the response size budget is reached

### `rimworld/spawn_thing`

Spawn a thing or a generated pawn on the current map at a target cell. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session

Returns:
- The spawned thing. A thing made from stuff uses the default stuff of its def, and stuff reports it. A thing that can have a faction, such as a building, belongs to the player, as with the game's own debug spawner. An insect cocoon belongs to the insects. A thing that is larger than one cell must fit in the map, and the target cell is its center cell. A pawn also reports pawnKindDef, faction and factionIsPlayer. If a pawn race does not have exactly one pawn kind, the call fails. pawnKinds then lists the kinds of that race.

Parameters:
- `defName` (`string`, `required`): ThingDef defName to spawn. A pawn race ThingDef or a PawnKindDef defName spawns a generated pawn with the kind's default faction.
- `x` (`int`, `required`): Target cell x coordinate
- `z` (`int`, `required`): Target cell z coordinate
- `stackCount` (`int`, `optional`, default `1`): Optional stack count. Clamped to the thing's stack limit.

### `rimworld/save_game`

Save the current game to a named save. In a multiplayer session, the tool saves through the save of the multiplayer mod

Parameters:
- `saveName` (`string`, `required`): Save name without extension

### `rimworld/load_game`

Load a named RimWorld save after verifying every recorded mod is active unless ignoreModCompatibility is true. The tool refuses in a multiplayer session

Parameters:
- `saveName` (`string`, `required`): Save name without extension
- `ignoreModCompatibility` (`bool`, `optional`, default `false`): Load even when recorded mods are missing or compatibility metadata cannot be read

### `rimworld/load_game_ready`

Load a named RimWorld save after verifying every recorded mod is active unless ignoreModCompatibility is true, then wait until the requested readiness level. The tool refuses in a multiplayer session

Parameters:
- `saveName` (`string`, `required`): Save name without extension
- `timeoutMs` (`int`, `optional`, default `120000`): Maximum time to wait in milliseconds
- `pollIntervalMs` (`int`, `optional`, default `50`): Polling interval in milliseconds
- `readiness` (`string`, `optional`, default `AutomationReadiness.DefaultTargetName`): Readiness target: gameData, mapData, currentMap, playable, or visual
- `pauseIfNeeded` (`bool`, `optional`, default `false`): Pause the game before returning success if it is still running
- `targetReadiness` (`string`, `optional`, default `null`): Alias for readiness; useful when callers naturally name the requested readiness target explicitly
- `waitForVisualReady` (`bool`, `optional`, default `false`): Convenience alias that forces readiness to visual when true
- `ignoreModCompatibility` (`bool`, `optional`, default `false`): Load even when recorded mods are missing or compatibility metadata cannot be read

### `rimworld/open_context_menu`

Dispatch a live map click at a target pawn or cell and capture the resulting context menu when one remains open. The tool refuses while the world view is open, because the game would send the input to the world map

Parameters:
- `targetPawnName` (`string`, `optional`, default `null`): Optional target pawn name on the current map.
- `targetPawnId` (`string`, `optional`, default `null`): Optional stable target pawn id from rimworld/list_colonists.
- `x` (`int`, `optional`, default `0`): Target cell x coordinate when no pawn name or id is given
- `z` (`int`, `optional`, default `0`): Target cell z coordinate when no pawn name or id is given
- `mode` (`string`, `optional`, default `"vanilla"`): Compatibility hint. 'vanilla', 'auto', and 'live' are accepted; the tool always routes through the live play-UI click path.
- `button` (`string`, `optional`, default `"right"`): Mouse button to inject. Supported values are 'left', 'right', and 'middle'.
- `holdDurationMs` (`int`, `optional`, default `0`): How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.
- `modifiers` (`string`, `optional`, default `null`): Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.

### `rimworld/right_click_cell`

Dispatch a live map click interaction for the current pawn selection so vanilla and modded handlers see the same input path as a real click. The tool refuses while the world view is open, because the game would send the input to the world map

Parameters:
- `targetPawnName` (`string`, `optional`, default `null`): Optional target pawn name on the current map.
- `targetPawnId` (`string`, `optional`, default `null`): Optional stable target pawn id from rimworld/list_colonists.
- `x` (`int`, `optional`, default `0`): Target cell x coordinate when no pawn name or id is given
- `z` (`int`, `optional`, default `0`): Target cell z coordinate when no pawn name or id is given
- `button` (`string`, `optional`, default `"right"`): Mouse button to inject. Supported values are 'left', 'right', and 'middle'.
- `holdDurationMs` (`int`, `optional`, default `0`): How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.
- `modifiers` (`string`, `optional`, default `null`): Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.

### `rimworld/click_cell`

Dispatch a live map click at a current-map cell without requiring OS focus, using left, right, or middle mouse button and reporting before/after selection. The tool refuses while the world view is open, because the game would send the input to the world map

Parameters:
- `x` (`int`, `optional`, default `0`): Target cell x coordinate
- `z` (`int`, `optional`, default `0`): Target cell z coordinate
- `button` (`string`, `optional`, default `"left"`): Mouse button to inject. Supported values are 'left', 'right', and 'middle'.
- `holdDurationMs` (`int`, `optional`, default `0`): How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.
- `modifiers` (`string`, `optional`, default `null`): Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.

### `rimworld/drag_cell`

Dispatch a literal live map mouse drag from one current-map cell to another without requiring OS focus, publishing mouse position plus held/down/up button state so vanilla and modded input handlers see the gesture. Left drag can select, right drag can drive drafted formation targets, and middle drag can pan the camera. The tool refuses while the world view is open, because the game would send the input to the world map

Parameters:
- `fromX` (`int`, `optional`, default `0`): Start cell x coordinate
- `fromZ` (`int`, `optional`, default `0`): Start cell z coordinate
- `toX` (`int`, `optional`, default `0`): End cell x coordinate
- `toZ` (`int`, `optional`, default `0`): End cell z coordinate
- `button` (`string`, `optional`, default `"left"`): Mouse button to inject. Supported values are 'left', 'right', and 'middle'. The gesture is not translated into a fake action; RimWorld and mods receive the real synthetic mouse button state.
- `holdDurationMs` (`int`, `optional`, default `0`): How long to hold the drag at the end cell before releasing it. Use this for mods that distinguish tap from hold on map drags.
- `modifiers` (`string`, `optional`, default `null`): Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.

### `rimworld/get_context_menu_options`

Get the options of the open context menu: one opened by a bridge map click, or any pop-up option menu RimWorld itself opened, such as gizmo, crop or material pickers

Parameters: none.

### `rimworld/execute_context_menu_option`

Execute an option of the open context menu or pop-up option menu by index or label

Parameters:
- `optionIndex` (`int`, `optional`, default `-1`): 1-based option index. Use -1 to resolve by label instead.
- `label` (`string`, `optional`, default `null`): Exact or partial menu label to execute when optionIndex is -1

### `rimworld/close_context_menu`

Close the currently opened debug context menu

Parameters: none.
