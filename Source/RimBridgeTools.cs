using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Lib.GAB.Tools;
using RimBridgeServer.Core;

namespace RimBridgeServer;

public class RimBridgeTools
{
    [ReadmeTool("Bridge Diagnostics", "Connectivity test. Returns 'pong'.")]
    [Tool("rimbridge/ping", Description = "Connectivity test. Returns 'pong'.", Tags = new string[] { "diagnostic", "read-only" })]
    public object Ping()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Bridge Diagnostics", "Get basic information about the current RimWorld game")]
    [Tool("rimworld/get_game_info", Description = "Get basic information about the current RimWorld game", Tags = new string[] { "diagnostic", "read-only" })]
    public object GetGameInfo()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Bridge Diagnostics", "Get the latest retained journal snapshot for a specific operation id, including any bounded retained result payload")]
    [Tool("rimbridge/get_operation", Description = "Get the latest retained journal snapshot for a specific operation id, including any bounded retained result payload", Tags = new string[] { "diagnostic", "read-only" })]
    public object GetOperation([ToolParameter(Description = "Operation id returned in tool metadata")] string operationId)
    {
        return InvokeAlias(Arguments((nameof(operationId), operationId)));
    }

    [ReadmeTool("Bridge Diagnostics", "Get the current bridge and RimWorld state snapshot without mutating game state")]
    [Tool("rimbridge/get_bridge_status", Description = "Get the current bridge and RimWorld state snapshot without mutating game state", Tags = new string[] { "diagnostic", "status", "read-only" })]
    public object GetBridgeStatus()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Bridge Diagnostics", "List registered bridge capabilities so an agent can discover the live bridge surface instead of relying on hardcoded tool knowledge")]
    [Tool("rimbridge/list_capabilities", Description = "List registered bridge capabilities so an agent can discover the live bridge surface instead of relying on hardcoded tool knowledge", Tags = new string[] { "diagnostic", "read-only" })]
    public object ListCapabilities(
        [ToolParameter(Description = "Maximum number of capabilities to return")] int limit = 200,
        [ToolParameter(Description = "Optional exact provider id filter")] string providerId = null,
        [ToolParameter(Description = "Optional category filter")] string category = null,
        [ToolParameter(Description = "Optional source filter: core, optional, or extension")] string source = null,
        [ToolParameter(Description = "Optional case-insensitive free-text query across ids, aliases, titles, summaries, and parameter names")] string query = null,
        [ToolParameter(Description = "Include parameter descriptors for each capability; rimbridge/get_capability returns them for one capability")] bool includeParameters = false,
        [ToolParameter(Description = "Zero-based capability offset for paging; long results return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(limit), limit), (nameof(providerId), providerId), (nameof(category), category), (nameof(source), source), (nameof(query), query), (nameof(includeParameters), includeParameters), (nameof(offset), offset)));
    }

    [ReadmeTool("Bridge Diagnostics", "Get one registered bridge capability descriptor by capability id or alias")]
    [Tool("rimbridge/get_capability", Description = "Get one registered bridge capability descriptor by capability id or alias", Tags = new string[] { "diagnostic", "read-only" })]
    public object GetCapability([ToolParameter(Description = "Capability id or alias such as rimworld/select_pawn")] string capabilityIdOrAlias)
    {
        return InvokeAlias(Arguments((nameof(capabilityIdOrAlias), capabilityIdOrAlias)));
    }

    [ReadmeTool("Bridge Diagnostics", "List recent bridge operations from the in-memory operation journal, optionally expanding retained result payloads")]
    [Tool("rimbridge/list_operations", Description = "List recent bridge operations from the in-memory operation journal, optionally expanding retained result payloads", Tags = new string[] { "diagnostic", "read-only" })]
    public object ListOperations(
        [ToolParameter(Description = "Maximum number of operations to return")] int limit = 20,
        [ToolParameter(Description = "Include bounded retained result payloads instead of summary-only operation envelopes")] bool includeResults = false)
    {
        return InvokeAlias(Arguments((nameof(limit), limit), (nameof(includeResults), includeResults)));
    }

    [ReadmeTool("Bridge Diagnostics", "List recent bridge operation lifecycle events from the in-memory event journal")]
    [Tool("rimbridge/list_operation_events", Description = "List recent bridge operation lifecycle events from the in-memory event journal", Tags = new string[] { "diagnostic", "lifecycle", "read-only" })]
    public object ListOperationEvents(
        [ToolParameter(Description = "Maximum number of events to return")] int limit = 50,
        [ToolParameter(Description = "Optional event type filter, such as operation.failed")] string eventType = null,
        [ToolParameter(Description = "Only include events with a sequence greater than this cursor")] long afterSequence = 0,
        [ToolParameter(Description = "Optional exact operation id filter")] string operationId = null,
        [ToolParameter(Description = "Include diagnostic bridge operations such as status and journal reads")] bool includeDiagnostics = false)
    {
        return InvokeAlias(Arguments((nameof(limit), limit), (nameof(eventType), eventType), (nameof(afterSequence), afterSequence), (nameof(operationId), operationId), (nameof(includeDiagnostics), includeDiagnostics)));
    }

    [ReadmeTool("Bridge Diagnostics", "List recent captured RimWorld and bridge log entries from the in-memory log journal, including operation correlation when available")]
    [Tool("rimbridge/list_logs", Description = "List recent captured RimWorld and bridge log entries from the in-memory log journal, including operation correlation when available", Tags = new string[] { "diagnostic", "read-only" })]
    public object ListLogs(
        [ToolParameter(Description = "Maximum number of log entries to return")] int limit = 50,
        [ToolParameter(Description = "Minimum level to include: info, warning, error, or fatal")] string minimumLevel = "info",
        [ToolParameter(Description = "Only include log entries with a sequence greater than this cursor")] long afterSequence = 0,
        [ToolParameter(Description = "Optional direct operation id filter")] string operationId = null,
        [ToolParameter(Description = "Optional root operation id filter for grouped script runs or nested flows")] string rootOperationId = null,
        [ToolParameter(Description = "Optional exact capability id filter")] string capabilityId = null)
    {
        return InvokeAlias(Arguments((nameof(limit), limit), (nameof(minimumLevel), minimumLevel), (nameof(afterSequence), afterSequence), (nameof(operationId), operationId), (nameof(rootOperationId), rootOperationId), (nameof(capabilityId), capabilityId)));
    }

    [ReadmeTool("Bridge Diagnostics", "Wait for an operation in the journal to reach a terminal status")]
    [Tool("rimbridge/wait_for_operation", Description = "Wait for an operation in the journal to reach a terminal status", Tags = new string[] { "diagnostic", "lifecycle" })]
    public object WaitForOperation(
        [ToolParameter(Description = "Operation id returned in tool metadata")] string operationId,
        [ToolParameter(Description = "Maximum time to wait in milliseconds")] int timeoutMs = 10000,
        [ToolParameter(Description = "Polling interval in milliseconds")] int pollIntervalMs = 50)
    {
        return InvokeAlias(Arguments((nameof(operationId), operationId), (nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs)));
    }

    [ReadmeTool("Bridge Diagnostics", "Wait until RimWorld reaches the requested loaded-game readiness level")]
    [Tool("rimbridge/wait_for_game_loaded", Description = "Wait until RimWorld reaches the requested loaded-game readiness level", Tags = new string[] { "diagnostic", "lifecycle" })]
    public object WaitForGameLoaded(
        [ToolParameter(Description = "Maximum time to wait in milliseconds")] int timeoutMs = 30000,
        [ToolParameter(Description = "Polling interval in milliseconds")] int pollIntervalMs = 50,
        [ToolParameter(Description = "Readiness target: gameData, mapData, currentMap, playable, or visual")] string readiness = AutomationReadiness.DefaultTargetName,
        [ToolParameter(Description = "Pause the game before returning success if it is still running")] bool pauseIfNeeded = false,
        [ToolParameter(Description = "Alias for readiness; useful when callers naturally name the requested readiness target explicitly")] string targetReadiness = null,
        [ToolParameter(Description = "Convenience alias that forces readiness to visual when true")] bool waitForVisualReady = false)
    {
        return InvokeAlias(Arguments((nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs), (nameof(readiness), readiness), (nameof(pauseIfNeeded), pauseIfNeeded), (nameof(targetReadiness), targetReadiness), (nameof(waitForVisualReady), waitForVisualReady)));
    }

    [ReadmeTool("Bridge Diagnostics", "Wait until RimWorld reports no long events in progress")]
    [Tool("rimbridge/wait_for_long_event_idle", Description = "Wait until RimWorld reports no long events in progress", Tags = new string[] { "diagnostic", "lifecycle", "read-only" })]
    public object WaitForLongEventIdle(
        [ToolParameter(Description = "Maximum time to wait in milliseconds")] int timeoutMs = 30000,
        [ToolParameter(Description = "Polling interval in milliseconds")] int pollIntervalMs = 100)
    {
        return InvokeAlias(Arguments((nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs)));
    }

    [ReadmeTool("Performance Profiling", "Read Dubs Performance Analyzer availability and bridge integration state without mutating DPA")]
    [Tool("rimworld/dpa_status", Description = "Read Dubs Performance Analyzer availability and bridge integration state without mutating DPA")]
    public object DpaStatus(
        [ToolParameter(Description = "Include built-in DPA target presets in the response")] bool includePresets = true)
    {
        return InvokeAlias(Arguments((nameof(includePresets), includePresets)));
    }

    [ReadmeTool("Performance Profiling", "Patch explicit methods or a built-in preset into Dubs Performance Analyzer for repeatable Tick or Update profiling")]
    [Tool("rimworld/dpa_patch_methods", Description = "Patch explicit methods or a built-in preset into Dubs Performance Analyzer for repeatable Tick or Update profiling")]
    public object DpaPatchMethods(
        [ToolParameter(Description = "DPA category for patching: Tick or Update")] string category = "Tick",
        [ToolParameter(Description = "DPA input mode: Method or Type. Method accepts targets like Verse.Pawn:Tick; Type accepts targets like Verse.Pawn")] string inputMode = "Method",
        [ToolParameter(Description = "Built-in target preset: general_tick, general_update, general_pawn_ai_methods, or none")] string preset = "none",
        [ToolParameter(Description = "Optional newline, semicolon, pipe, or comma separated method or type targets for the selected input mode")] string targets = "",
        [ToolParameter(Description = "Initialize DPA profiling state before patching")] bool initialize = true,
        [ToolParameter(Description = "Reset DPA profiler buffers after patching")] bool resetAfterPatch = true,
        [ToolParameter(Description = "Maximum number of resolved method signatures to preview per target")] int previewLimit = 8)
    {
        return InvokeAlias(Arguments(
            (nameof(category), category),
            (nameof(inputMode), inputMode),
            (nameof(preset), preset),
            (nameof(targets), targets),
            (nameof(initialize), initialize),
            (nameof(resetAfterPatch), resetAfterPatch),
            (nameof(previewLimit), previewLimit)));
    }

    [ReadmeTool("Performance Profiling", "Snapshot current Dubs Performance Analyzer profiler rows sorted by average, max, total, calls, calls per entry, or label")]
    [Tool("rimworld/dpa_snapshot", Description = "Snapshot current Dubs Performance Analyzer profiler rows sorted by average, max, total, calls, calls per entry, or label")]
    public object DpaSnapshot(
        [ToolParameter(Description = "Snapshot sort: average, max, total, calls, callsPerEntry, or label")] string sortBy = "average",
        [ToolParameter(Description = "Maximum profiler rows to return")] int limit = 30)
    {
        return InvokeAlias(Arguments((nameof(sortBy), sortBy), (nameof(limit), limit)));
    }

    [ReadmeTool("Performance Profiling", "Reset Dubs Performance Analyzer profiler buffers without changing the active patch set")]
    [Tool("rimworld/dpa_reset", Description = "Reset Dubs Performance Analyzer profiler buffers without changing the active patch set")]
    public object DpaReset()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Performance Profiling", "Stop Dubs Performance Analyzer profiling and reset its UI state without running cleanup")]
    [Tool("rimworld/dpa_stop", Description = "Stop Dubs Performance Analyzer profiling and reset its UI state without running cleanup")]
    public object DpaStop()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Performance Profiling", "Request Dubs Performance Analyzer cleanup after a profiling run")]
    [Tool("rimworld/dpa_cleanup", Description = "Request Dubs Performance Analyzer cleanup after a profiling run")]
    public object DpaCleanup()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Scripting", "Get a machine-readable authoring reference for rimbridge/run_script, including statement types, expressions, conditions, limits, and examples")]
    [Tool("rimbridge/get_script_reference", Description = "Get a machine-readable authoring reference for rimbridge/run_script, including statement types, expressions, conditions, limits, and examples")]
    public object GetScriptReference()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Scripting", "Get a machine-readable authoring reference for the lowered rimbridge/run_lua subset, including quick-start rules, common pitfalls, params binding, compile errors, limits, and examples")]
    [Tool("rimbridge/get_lua_reference", Description = "Get a machine-readable authoring reference for the lowered rimbridge/run_lua subset, including quick-start rules, common pitfalls, params binding, compile errors, limits, and examples")]
    public object GetLuaReference()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Scripting", "Execute a JSON script containing ordered capability calls and generic control statements; call rimbridge/get_script_reference for the machine-readable language reference")]
    [Tool("rimbridge/run_script", Description = "Execute a JSON script containing ordered capability calls and generic control statements; call rimbridge/get_script_reference for the machine-readable language reference")]
    public object RunScript(
        [ToolParameter(Description = "Structured JSON script. Call rimbridge/get_script_reference for the full machine-readable language reference. Example: {\"name\":\"setup\",\"continueOnError\":false,\"steps\":[{\"id\":\"pause\",\"call\":\"rimworld/pause_game\",\"arguments\":{\"pause\":true}}]}")] string scriptJson,
        [ToolParameter(Description = "Include each step's result payload in the returned script report")] bool includeStepResults = true)
    {
        return InvokeAlias(Arguments((nameof(scriptJson), scriptJson), (nameof(includeStepResults), includeStepResults)));
    }

    [ReadmeTool("Scripting", "Compile a small lowered Lua subset, not general-purpose Lua, into the shared script runner and execute it through the normal capability registry; start with rimbridge/get_lua_reference or rimbridge/compile_lua")]
    [Tool("rimbridge/run_lua", Description = "Compile a small lowered Lua subset, not general-purpose Lua, into the shared script runner and execute it through the normal capability registry; start with rimbridge/get_lua_reference or rimbridge/compile_lua")]
    public object RunLua(
        [ToolParameter(Description = "Lua source using the supported rimbridge/run_lua subset. Start with local bindings, rb.call/rb.poll, static field access, and static one-based indexes such as names[1]. Call rimbridge/get_lua_reference for the full machine-readable language reference and rimbridge/compile_lua to inspect the lowered JSON script.")] string luaSource,
        [ToolParameter(Description = "Optional object-style parameters exposed to the script as a read-only global params table. Example: {\"screenshotFileName\":\"demo_capture\",\"maxPlanningAttempts\":8}")] Dictionary<string, object> parameters = null,
        [ToolParameter(Description = "Include each successful call step's result payload in the returned script report")] bool includeStepResults = true)
    {
        return InvokeAlias(Arguments((nameof(luaSource), luaSource), (nameof(parameters), parameters), (nameof(includeStepResults), includeStepResults)));
    }

    [ReadmeTool("Scripting", "Load a .lua file, treat it as the same lowered Lua subset used by rimbridge/run_lua, and execute it through the shared script runner")]
    [Tool("rimbridge/run_lua_file", Description = "Load a .lua file, treat it as the same lowered Lua subset used by rimbridge/run_lua, and execute it through the shared script runner")]
    public object RunLuaFile(
        [ToolParameter(Description = "Absolute path or current-working-directory-relative path to a .lua file")] string scriptPath,
        [ToolParameter(Description = "Optional object-style parameters exposed to the script as a read-only global params table")] Dictionary<string, object> parameters = null,
        [ToolParameter(Description = "Include each successful call step's result payload in the returned script report")] bool includeStepResults = true)
    {
        return InvokeAlias(Arguments((nameof(scriptPath), scriptPath), (nameof(parameters), parameters), (nameof(includeStepResults), includeStepResults)));
    }

    [ReadmeTool("Scripting", "Compile the supported lowered Lua subset, not general-purpose Lua, into the JSON script model without executing capability calls; use this first for new script shapes")]
    [Tool("rimbridge/compile_lua", Description = "Compile the supported lowered Lua subset, not general-purpose Lua, into the JSON script model without executing capability calls; use this first for new script shapes")]
    public object CompileLua(
        [ToolParameter(Description = "Lua source using the supported rimbridge/run_lua subset. Prefer local bindings, rb.call/rb.poll, static field access, and static one-based indexes. Call rimbridge/get_lua_reference for the full machine-readable language reference.")] string luaSource,
        [ToolParameter(Description = "Optional object-style parameters exposed to the script as a read-only global params table")] Dictionary<string, object> parameters = null)
    {
        return InvokeAlias(Arguments((nameof(luaSource), luaSource), (nameof(parameters), parameters)));
    }

    [ReadmeTool("Scripting", "Load a .lua file and compile it as the same lowered Lua subset used by rimbridge/run_lua without executing capability calls")]
    [Tool("rimbridge/compile_lua_file", Description = "Load a .lua file and compile it as the same lowered Lua subset used by rimbridge/run_lua without executing capability calls")]
    public object CompileLuaFile(
        [ToolParameter(Description = "Absolute path or current-working-directory-relative path to a .lua file")] string scriptPath,
        [ToolParameter(Description = "Optional object-style parameters exposed to the script as a read-only global params table")] Dictionary<string, object> parameters = null)
    {
        return InvokeAlias(Arguments((nameof(scriptPath), scriptPath), (nameof(parameters), parameters)));
    }

    [ReadmeTool("Debug Actions And Mods", "Pause or unpause the game")]
    [Tool("rimworld/pause_game", Description = "Pause or unpause the game by its time speed. In a multiplayer session, the tool uses the synchronized clock of the session",
        ResultDescription = "timeSpeed is the time speed after the call. paused is true when the game does not run, also while a window, a long event or a cutscene forces a pause. forcePaused is true during such a forced pause. A forced pause does not change the time speed. So after an unpause the game runs when the forced pause ends.")]
    public object PauseGame([ToolParameter(Description = "True to pause, false to unpause")] bool pause = true)
    {
        return InvokeAlias(Arguments((nameof(pause), pause)));
    }

    [ReadmeTool("Debug Actions And Mods", "Set RimWorld's current time speed directly; the boost for speed 4 (Ultrafast) is off by default, and this tool can turn it on or off")]
    [Tool("rimworld/set_time_speed", Description = "Set RimWorld's current time speed directly; the boost for speed 4 (Ultrafast) is off by default, and this tool can turn it on or off. In a multiplayer session, the tool requests the speed from the synchronized clock of the session. Under lowest-wins voting, the slowest vote wins")]
    public object SetTimeSpeed(
        [ToolParameter(Description = "Desired time speed: Paused, Normal, Fast, Superfast, or Ultrafast")] string speed = "Normal",
        [ToolParameter(Description = "When set, change RimWorld's private TickManager.UltraSpeedBoost flag. It is off by default and process-wide, so it also affects normal play until turned off; leave null to preserve the current value.")] bool? ultraSpeedBoost = null)
    {
        return InvokeAlias(Arguments((nameof(speed), speed), (nameof(ultraSpeedBoost), ultraSpeedBoost)));
    }

    [ReadmeTool("Debug Actions And Mods", "Unpause the current game at a requested time speed for a bounded real-time duration, then pause it again; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run")]
    [Tool("rimworld/play_for", Description = "Unpause the current game at a requested time speed for a bounded real-time duration, then pause it again; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run. In a multiplayer session, the tool uses the synchronized clock of the session")]
    public object PlayFor(
        [ToolParameter(Description = "Real-time duration in milliseconds to keep the game unpaused before pausing it again")] int durationMs,
        [ToolParameter(Description = "Desired play speed while the game is running: Normal, Fast, Superfast, or Ultrafast")] string speed = "Normal",
        [ToolParameter(Description = "How often to poll playback state while waiting to repause")] int pollIntervalMs = 25,
        [ToolParameter(Description = "When true, temporarily suppress RimWorld's forced-normal-speed slowdown and ensure TickManager.UltraSpeedBoost is enabled while preserving the normal TickManager update path, then restore both prior values. Ultrafast runs enable the boost for the run even without this flag.")] bool forceRequestedSpeed = false)
    {
        return InvokeAlias(Arguments((nameof(durationMs), durationMs), (nameof(speed), speed), (nameof(pollIntervalMs), pollIntervalMs), (nameof(forceRequestedSpeed), forceRequestedSpeed)));
    }

    [ReadmeTool("Debug Actions And Mods", "Unpause the current game at a requested time speed until a new right-side letter appears, then pause and return the new letter payload; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run")]
    [Tool("rimworld/play_until_letter", Description = "Unpause the current game at a requested time speed until a new right-side letter appears, then pause and return the new letter payload; speed 4 (Ultrafast) is boosted for the duration of the run, and forced-normal-speed slowdown can optionally be suppressed during the run. In a multiplayer session, the tool uses the synchronized clock of the session")]
    public object PlayUntilLetter(
        [ToolParameter(Description = "Maximum real-time wait in milliseconds before pausing and timing out")] int timeoutMs = 1800000,
        [ToolParameter(Description = "Desired play speed while waiting: Normal, Fast, Superfast, or Ultrafast")] string speed = "Normal",
        [ToolParameter(Description = "How often to poll the letter stack while waiting")] int pollIntervalMs = 250,
        [ToolParameter(Description = "When true, temporarily suppress RimWorld's forced-normal-speed slowdown and ensure TickManager.UltraSpeedBoost is enabled while preserving the normal TickManager update path, then restore both prior values. Ultrafast runs enable the boost for the run even without this flag.")] bool forceRequestedSpeed = false,
        [ToolParameter(Description = "When false, letters already present when the wait starts are ignored and only newly added letters complete the wait")] bool includeExistingLetters = false)
    {
        return InvokeAlias(Arguments((nameof(timeoutMs), timeoutMs), (nameof(speed), speed), (nameof(pollIntervalMs), pollIntervalMs), (nameof(forceRequestedSpeed), forceRequestedSpeed), (nameof(includeExistingLetters), includeExistingLetters)));
    }

    [ReadmeTool("Debug Actions And Mods", "Advance the paused game by an exact number of ticks, one tick per Unity update frame, mirroring RimWorld's Dev_TickOnce path while preserving render-frame boundaries")]
    [Tool("rimworld/step_game_ticks", Description = "Advance the paused game by an exact number of ticks, one tick per Unity update frame, mirroring RimWorld's Dev_TickOnce path while preserving render-frame boundaries. The tool refuses in a multiplayer session, because the server of the session runs the clock. Use rimworld/play_for there")]
    public object StepGameTicks(
        [ToolParameter(Description = "Number of game ticks to advance. Each requested tick is executed on a separate Unity update frame.")] int ticks = 1,
        [ToolParameter(Description = "Maximum time to wait in milliseconds before cancelling the step request")] int timeoutMs = 10000,
        [ToolParameter(Description = "How often to poll step completion while waiting")] int pollIntervalMs = 10,
        [ToolParameter(Description = "Set time speed to Paused before stepping. If false, the game must already be paused.")] bool pauseFirst = true,
        [ToolParameter(Description = "Play RimWorld's dev tick-once clock sound for each stepped tick")] bool playSound = false)
    {
        return InvokeAlias(Arguments((nameof(ticks), ticks), (nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs), (nameof(pauseFirst), pauseFirst), (nameof(playSound), playSound)));
    }

    [ReadmeTool("Debug Actions And Mods", "List top-level RimWorld debug action roots using stable internal debug-action paths")]
    [Tool("rimworld/list_debug_action_roots", Description = "List top-level RimWorld debug action roots using stable internal debug-action paths")]
    public object ListDebugActionRoots([ToolParameter(Description = "Include roots that are currently hidden in the active game state")] bool includeHidden = false)
    {
        return InvokeAlias(Arguments((nameof(includeHidden), includeHidden)));
    }

    [ReadmeTool("Debug Actions And Mods", "List direct children of a RimWorld debug action path")]
    [Tool("rimworld/list_debug_action_children", Description = "List direct children of a RimWorld debug action path. Naming a generated submenu such as Spawn thing... runs its generator, as opening it in the debug menu does; generated submenus among the children are returned with expandable=true and left unopened")]
    public object ListDebugActionChildren(
        [ToolParameter(Description = "Stable debug action path returned by the discovery tools")] string path,
        [ToolParameter(Description = "Include child nodes that are currently hidden in the active game state")] bool includeHidden = false,
        [ToolParameter(Description = "Zero-based child offset for paging. The reply includes page.nextOffset when more children remain")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(path), path), (nameof(includeHidden), includeHidden), (nameof(offset), offset)));
    }

    [ReadmeTool("Debug Actions And Mods", "Search the RimWorld debug-action tree by path, label, category, and source metadata; submenus the game generates on demand are returned with expandable=true until opened, and their entries are not searched")]
    [Tool("rimworld/search_debug_actions", Description = "Search the RimWorld debug-action tree by path, label, category, and source metadata. Generated submenus such as Spawn thing... and Generate quest... are returned with expandable=true until something opens them, and their entries are not searched, because running every generator at once blocks the main thread for minutes on a large mod list. Open one with list_debug_action_children and later searches include its entries")]
    public object SearchDebugActions(
        [ToolParameter(Description = "Case-insensitive search text such as Toggle Job Logging or Log Job Details")] string query,
        [ToolParameter(Description = "Maximum number of matches to return")] int limit = 50,
        [ToolParameter(Description = "Include nodes that are currently hidden in the active game state")] bool includeHidden = false,
        [ToolParameter(Description = "Only return nodes whose execution metadata reports supported=true")] bool supportedOnly = false,
        [ToolParameter(Description = "Optional required target kind filter such as pawn or map")] string requiredTargetKind = null,
        [ToolParameter(Description = "Zero-based match offset for paging; long results return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(query), query), (nameof(limit), limit), (nameof(includeHidden), includeHidden), (nameof(supportedOnly), supportedOnly), (nameof(requiredTargetKind), requiredTargetKind), (nameof(offset), offset)));
    }

    [ReadmeTool("Debug Actions And Mods", "Get metadata for one RimWorld debug action path and, optionally, its immediate children")]
    [Tool("rimworld/get_debug_action", Description = "Get metadata for one RimWorld debug action path and, optionally, its immediate children")]
    public object GetDebugAction(
        [ToolParameter(Description = "Stable debug action path returned by the discovery tools")] string path,
        [ToolParameter(Description = "Include immediate child nodes in the response")] bool includeChildren = true,
        [ToolParameter(Description = "Include hidden child nodes when includeChildren is true")] bool includeHiddenChildren = false,
        [ToolParameter(Description = "Zero-based child offset for paging when includeChildren is true. The reply includes page.nextOffset when more children remain")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(path), path), (nameof(includeChildren), includeChildren), (nameof(includeHiddenChildren), includeHiddenChildren), (nameof(offset), offset)));
    }

    [ReadmeTool("Debug Actions And Mods", "Execute direct, pawn-target, or map-target RimWorld debug actions by stable path")]
    [Tool("rimworld/execute_debug_action", Description = "Execute a supported RimWorld debug action leaf by stable path, including ToolMap actions targeted by cell or current-map thing. A pawn target can also be a pawn that a building of the current map holds, as with the debug tool of the game. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session")]
    public object ExecuteDebugAction(
        [ToolParameter(Description = "Stable debug action path returned by the discovery tools")] string path,
        [ToolParameter(Description = "Optional current-map pawn name for ToolMapForPawns debug actions")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_colonists for ToolMapForPawns debug actions")] string pawnId = null,
        [ToolParameter(Description = "Target cell x coordinate for ToolMap actions; provide together with z and without thingId")] int? x = null,
        [ToolParameter(Description = "Target cell z coordinate for ToolMap actions; provide together with x and without thingId")] int? z = null,
        [ToolParameter(Description = "Stable current-map thing id for ToolMap actions; targets that thing's cell, where vanilla may also affect other things in the same cell")] string thingId = null)
    {
        return InvokeAlias(Arguments((nameof(path), path), (nameof(pawnName), pawnName), (nameof(pawnId), pawnId), (nameof(x), x), (nameof(z), z), (nameof(thingId), thingId)));
    }

    [ReadmeTool("Debug Actions And Mods", "Set a RimWorld debug setting toggle by stable path to a deterministic on/off state")]
    [Tool("rimworld/set_debug_setting", Description = "Set a RimWorld debug setting toggle by stable path to a deterministic on/off state. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session")]
    public object SetDebugSetting(
        [ToolParameter(Description = "Stable debug setting path returned by the discovery tools")] string path,
        [ToolParameter(Description = "Desired enabled state")] bool enabled)
    {
        return InvokeAlias(Arguments((nameof(path), path), (nameof(enabled), enabled)));
    }

    [ReadmeTool("Debug Actions And Mods", "Deterministically enable or disable job-tracker logging for one current-map colonist and return a log cursor plus recommended rimbridge/list_logs arguments for consuming future job lines")]
    [Tool("rimworld/set_colonist_job_logging", Description = "Deterministically enable or disable job-tracker logging for one current-map colonist and return a log cursor plus recommended rimbridge/list_logs arguments for consuming future job lines", ResultDescription = "The resolved colonist, final logging state, and a log cursor plus ready-to-use rimbridge/list_logs arguments for consuming subsequent job-tracker lines.")]
    public object SetColonistJobLogging(
        [ToolParameter(Description = "Optional current-map colonist name, short name, or full name")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map colonist pawn id from rimworld/list_colonists")] string pawnId = null,
        [ToolParameter(Description = "Desired job-logging state")] bool enabled = true)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId), (nameof(enabled), enabled)));
    }

    [ReadmeTool("Debug Actions And Mods", "List installed RimWorld mods, whether each one is enabled in the current configuration, and whether it matches the currently loaded session")]
    [Tool("rimworld/list_mods", Description = "List installed RimWorld mods, whether each one is enabled in the current configuration, and whether it matches the currently loaded session")]
    public object ListMods(
        [ToolParameter(Description = "Include inactive installed mods as well as the active load order")] bool includeInactive = true,
        [ToolParameter(Description = "Return full metadata per mod (authors, alternative package ids, load-order rules); the default compact entries list problems only when present")] bool includeDetails = false,
        [ToolParameter(Description = "Zero-based mod offset for paging; long mod lists return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(includeInactive), includeInactive), (nameof(includeDetails), includeDetails), (nameof(offset), offset)));
    }

    [ReadmeTool("Debug Actions And Mods", "Read semantic mod-configuration status for the current active load order, including warnings, ordering issues, and whether a restart is required to match the loaded session")]
    [Tool("rimworld/get_mod_configuration_status", Description = "Read semantic mod-configuration status for the current active load order, including warnings, ordering issues, and whether a restart is required to match the loaded session",
        ResultDescription = "modListFromCommandLine is true when RimWorld started with a -mod command-line mod list. RimWorld then does not write ModsConfig.xml, so set_mod_enabled and reorder_mod change the list only until the game exits.")]
    public object GetModConfigurationStatus()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Debug Actions And Mods", "Enable or disable one installed mod by stable mod id, package id, name, or folder name, optionally persisting the updated ModsConfig.xml immediately")]
    [Tool("rimworld/set_mod_enabled", Description = "Enable or disable one installed mod by stable mod id, package id, name, or folder name, optionally persisting the updated ModsConfig.xml immediately",
        ResultDescription = "saved is false and notSavedReason tells why when RimWorld does not write ModsConfig.xml. This happens when the game started with a -mod command-line mod list.")]
    public object SetModEnabled(
        [ToolParameter(Description = "Stable modId from rimworld/list_mods, or an exact package id / package id (player-facing) / name / folder name match")] string modId,
        [ToolParameter(Description = "True to enable the mod in the current configuration, false to disable it")] bool enabled,
        [ToolParameter(Description = "True to persist the updated active-mod list to ModsConfig.xml immediately")] bool save = true,
        [ToolParameter(Description = "Allow disabling the core RimWorld mod. Defaults to false as a safety guard.")] bool allowDisableCore = false)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(enabled), enabled), (nameof(save), save), (nameof(allowDisableCore), allowDisableCore)));
    }

    [ReadmeTool("Debug Actions And Mods", "Move one currently enabled mod to a new zero-based active load-order index, optionally persisting the updated ModsConfig.xml immediately")]
    [Tool("rimworld/reorder_mod", Description = "Move one currently enabled mod to a new zero-based active load-order index, optionally persisting the updated ModsConfig.xml immediately",
        ResultDescription = "currentIndex is the index of the mod after the move. saved is false and notSavedReason tells why when RimWorld does not write ModsConfig.xml. This happens when the game started with a -mod command-line mod list.")]
    public object ReorderMod(
        [ToolParameter(Description = "Stable modId from rimworld/list_mods, or an exact package id / package id (player-facing) / name / folder name match")] string modId,
        [ToolParameter(Description = "Desired zero-based index within the current active mod load order")] int targetIndex,
        [ToolParameter(Description = "True to persist the updated active-mod order to ModsConfig.xml immediately")] bool save = true)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(targetIndex), targetIndex), (nameof(save), save)));
    }

    [ReadmeTool("Debug Actions And Mods", "List loaded mod handles that expose a settings dialog, a persistent ModSettings state object, or both")]
    [Tool("rimworld/list_mod_settings_surfaces", Description = "List loaded mod handles that expose a settings dialog, a persistent ModSettings state object, or both")]
    public object ListModSettingsSurfaces([ToolParameter(Description = "Include loaded mod handles even when they expose neither a settings window nor a ModSettings object")] bool includeWithoutSettings = false)
    {
        return InvokeAlias(Arguments((nameof(includeWithoutSettings), includeWithoutSettings)));
    }

    [ReadmeTool("Debug Actions And Mods", "Read one loaded mod's semantic ModSettings object by stable mod id, package id, settings category, or handle type name")]
    [Tool("rimworld/get_mod_settings", Description = "Read one loaded mod's semantic ModSettings object by stable mod id, package id, settings category, or handle type name")]
    public object GetModSettings(
        [ToolParameter(Description = "Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match")] string modId,
        [ToolParameter(Description = "Maximum object depth to traverse when describing nested settings")] int maxDepth = 4,
        [ToolParameter(Description = "Maximum number of children to return for any one list or dictionary node")] int maxCollectionEntries = 32)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(maxDepth), maxDepth), (nameof(maxCollectionEntries), maxCollectionEntries)));
    }

    [ReadmeTool("Debug Actions And Mods", "Apply one or more field-path updates to a loaded mod's ModSettings object, with optional immediate persistence through Mod.WriteSettings()")]
    [Tool("rimworld/update_mod_settings", Description = "Apply one or more field-path updates to a loaded mod's ModSettings object, with optional immediate persistence through Mod.WriteSettings()")]
    public object UpdateModSettings(
        [ToolParameter(Description = "Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match")] string modId,
        [ToolParameter(Description = "Object mapping field paths such as SomeSetting or Nested.List[0] to desired values")] Dictionary<string, object> values,
        [ToolParameter(Description = "True to persist through Mod.WriteSettings() after applying the updates")] bool write = true,
        [ToolParameter(Description = "Maximum object depth to traverse when returning the updated settings snapshot")] int maxDepth = 4,
        [ToolParameter(Description = "Maximum number of children to return for any one list or dictionary node in the updated snapshot")] int maxCollectionEntries = 32)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(values), values), (nameof(write), write), (nameof(maxDepth), maxDepth), (nameof(maxCollectionEntries), maxCollectionEntries)));
    }

    [ReadmeTool("Debug Actions And Mods", "Reload a loaded mod's ModSettings object from disk, discarding unsaved in-memory changes")]
    [Tool("rimworld/reload_mod_settings", Description = "Reload a loaded mod's ModSettings object from disk, discarding unsaved in-memory changes")]
    public object ReloadModSettings(
        [ToolParameter(Description = "Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match")] string modId,
        [ToolParameter(Description = "Maximum object depth to traverse when returning the reloaded settings snapshot")] int maxDepth = 4,
        [ToolParameter(Description = "Maximum number of children to return for any one list or dictionary node in the reloaded snapshot")] int maxCollectionEntries = 32)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(maxDepth), maxDepth), (nameof(maxCollectionEntries), maxCollectionEntries)));
    }

    [ReadmeTool("Debug Actions And Mods", "Open RimWorld's native Dialog_ModSettings window for one loaded mod without foreground-dependent input")]
    [Tool("rimworld/open_mod_settings", Description = "Open RimWorld's native Dialog_ModSettings window for one loaded mod without foreground-dependent input")]
    public object OpenModSettings(
        [ToolParameter(Description = "Stable modId from rimworld/list_mod_settings_surfaces, or an exact package id / settings category / handle type match")] string modId,
        [ToolParameter(Description = "Close any currently open mod-settings dialogs before opening the requested one")] bool replaceExisting = true)
    {
        return InvokeAlias(Arguments((nameof(modId), modId), (nameof(replaceExisting), replaceExisting)));
    }

    [ReadmeTool("Architect And Map State", "Get the current Architect/designator selection state, including god mode and the selected designator")]
    [Tool("rimworld/get_designator_state", Description = "Get the current Architect/designator selection state, including god mode and the selected designator")]
    public object GetDesignatorState()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Architect And Map State", "Enable or disable RimWorld god mode deterministically")]
    [Tool("rimworld/set_god_mode", Description = "Enable or disable RimWorld god mode deterministically. In a multiplayer session, the tool also tells the session, which keeps god mode for each player. The player must have dev mode in the session")]
    public object SetGodMode([ToolParameter(Description = "True to enable god mode, false to disable it")] bool enabled = true)
    {
        return InvokeAlias(Arguments((nameof(enabled), enabled)));
    }

    [ReadmeTool("Architect And Map State", "List RimWorld Architect categories using stable category ids")]
    [Tool("rimworld/list_architect_categories", Description = "List RimWorld Architect categories using stable category ids")]
    public object ListArchitectCategories(
        [ToolParameter(Description = "Include categories that are currently hidden")] bool includeHidden = false,
        [ToolParameter(Description = "Include categories even if they currently expose no designators")] bool includeEmpty = false)
    {
        return InvokeAlias(Arguments((nameof(includeHidden), includeHidden), (nameof(includeEmpty), includeEmpty)));
    }

    [ReadmeTool("Architect And Map State", "List Architect designators for one category, flattening dropdown widgets into actionable child designators")]
    [Tool("rimworld/list_architect_designators", Description = "List Architect designators for one category, flattening dropdown widgets into actionable child designators. visible is false for a designator that the Architect menu hides, for example because its research is not finished. Designator ids do not depend on the game language or on the active child of a dropdown")]
    public object ListArchitectDesignators(
        [ToolParameter(Description = "Stable category id from rimworld/list_architect_categories or the raw category defName")] string categoryId,
        [ToolParameter(Description = "Include designators that are currently hidden")] bool includeHidden = false,
        [ToolParameter(Description = "Return full designator metadata and the designator selection state; the default compact entries carry id, label, buildable, footprint size, rotation and material support")] bool includeDetails = false,
        [ToolParameter(Description = "Zero-based designator offset for paging; large categories return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(categoryId), categoryId), (nameof(includeHidden), includeHidden), (nameof(includeDetails), includeDetails), (nameof(offset), offset)));
    }

    [ReadmeTool("Architect And Map State", "Select an Architect designator by stable id without relying on foreground UI interaction")]
    [Tool("rimworld/select_architect_designator", Description = "Select an Architect designator by stable id without relying on foreground UI interaction. For a dropdown child, the child becomes the active and selected designator, as in the game. A designator that the Architect menu hides is refused unless god mode is on")]
    public object SelectArchitectDesignator([ToolParameter(Description = "Stable designator id returned by rimworld/list_architect_designators")] string designatorId)
    {
        return InvokeAlias(Arguments((nameof(designatorId), designatorId)));
    }

    [ReadmeTool("Architect And Map State", "Apply an Architect designator to one cell or a rectangle, with optional dry-run validation, material and rotation; zone designators create a new zone unless rimworld/set_zone_target chose an existing one")]
    [Tool("rimworld/apply_architect_designator", Description = "Apply an Architect designator to one cell or a rectangle, with optional dry-run validation, material and rotation. Zone designators create a new zone unless rimworld/set_zone_target chose an existing one. A designator that the Architect menu hides, for example because its research is not finished, is refused unless god mode is on",
        ResultDescription = "acceptedCellCount counts the cells that the designator accepts. For a zone, appliedCellCount counts the cells that this call put into a zone, and zone is the zone that got them. A target zone from rimworld/set_zone_target only grows. It takes unzoned cells that connect to it, as the game does. Cells of another zone and cells that do not connect are in rejectedCells with a reason. A fishing zone takes only cells of its own water type. In a multiplayer session, the counts come from the game state after the designator command ran. If the command did not run in time, pending is true.")]
    public object ApplyArchitectDesignator(
        [ToolParameter(Description = "Stable designator id returned by rimworld/list_architect_designators")] string designatorId,
        [ToolParameter(Description = "Target cell x coordinate")] int x,
        [ToolParameter(Description = "Target cell z coordinate")] int z,
        [ToolParameter(Description = "Rectangle width in cells starting at x/z")] int width = 1,
        [ToolParameter(Description = "Rectangle height in cells starting at x/z")] int height = 1,
        [ToolParameter(Description = "Validate placement without mutating the map")] bool dryRun = false,
        [ToolParameter(Description = "Keep the designator selected after the call completes")] bool keepSelected = true,
        [ToolParameter(Description = "Optional material defName for build designators of things made from stuff, such as BlocksGranite, Steel or WoodLog; the error lists allowed materials")] string stuffDefName = null,
        [ToolParameter(Description = "Optional placement rotation for build designators: north, east, south or west")] string rotation = null)
    {
        return InvokeAlias(Arguments((nameof(designatorId), designatorId), (nameof(x), x), (nameof(z), z), (nameof(width), width), (nameof(height), height), (nameof(dryRun), dryRun), (nameof(keepSelected), keepSelected), (nameof(stuffDefName), stuffDefName), (nameof(rotation), rotation)));
    }

    [ReadmeTool("Architect And Map State", "List current-map zones such as stockpiles and growing zones")]
    [Tool("rimworld/list_zones", Description = "List current-map zones such as stockpiles and growing zones")]
    public object ListZones(
        [ToolParameter(Description = "Include hidden zones")] bool includeHidden = false,
        [ToolParameter(Description = "Include zones with zero cells")] bool includeEmpty = false)
    {
        return InvokeAlias(Arguments((nameof(includeHidden), includeHidden), (nameof(includeEmpty), includeEmpty)));
    }

    [ReadmeTool("Architect And Map State", "List current-map areas such as home, roof, snow-clear, and allowed areas")]
    [Tool("rimworld/list_areas", Description = "List current-map areas such as home, roof, snow-clear, and allowed areas")]
    public object ListAreas(
        [ToolParameter(Description = "Include areas with zero cells")] bool includeEmpty = false,
        [ToolParameter(Description = "Include only areas that can be assigned as allowed areas")] bool includeAssignableOnly = false)
    {
        return InvokeAlias(Arguments((nameof(includeEmpty), includeEmpty), (nameof(includeAssignableOnly), includeAssignableOnly)));
    }

    [ReadmeTool("Architect And Map State", "Create a new allowed area and optionally make it the selected allowed-area target")]
    [Tool("rimworld/create_allowed_area", Description = "Create a new allowed area and optionally make it the selected allowed-area target")]
    public object CreateAllowedArea(
        [ToolParameter(Description = "Optional label for the new allowed area")] string label = null,
        [ToolParameter(Description = "Select the new area as the current allowed-area target")] bool select = true)
    {
        return InvokeAlias(Arguments((nameof(label), label), (nameof(select), select)));
    }

    [ReadmeTool("Architect And Map State", "Select an allowed area by id for area-designator flows, or clear the selection when areaId is omitted")]
    [Tool("rimworld/select_allowed_area", Description = "Select an allowed area by id for area-designator flows, or clear the selection when areaId is omitted")]
    public object SelectAllowedArea([ToolParameter(Description = "Area id from rimworld/list_areas, or omit to clear the selected allowed area")] string areaId = null)
    {
        return InvokeAlias(Arguments((nameof(areaId), areaId)));
    }

    [ReadmeTool("Architect And Map State", "Set or clear the explicit existing-zone target on a zone-add designator")]
    [Tool("rimworld/set_zone_target", Description = "Set or clear the explicit existing-zone target on a zone-add designator")]
    public object SetZoneTarget(
        [ToolParameter(Description = "Stable zone-add designator id returned by rimworld/list_architect_designators")] string designatorId,
        [ToolParameter(Description = "Zone id from rimworld/list_zones, or omit to clear the explicit zone target")] string zoneId = null)
    {
        return InvokeAlias(Arguments((nameof(designatorId), designatorId), (nameof(zoneId), zoneId)));
    }

    [ReadmeTool("Architect And Map State", "Clear all cells from a mutable area such as a custom allowed area")]
    [Tool("rimworld/clear_area", Description = "Clear all cells from a mutable area such as a custom allowed area")]
    public object ClearArea([ToolParameter(Description = "Area id from rimworld/list_areas")] string areaId)
    {
        return InvokeAlias(Arguments((nameof(areaId), areaId)));
    }

    [ReadmeTool("Architect And Map State", "Delete a mutable area such as a custom allowed area")]
    [Tool("rimworld/delete_area", Description = "Delete a mutable area such as a custom allowed area")]
    public object DeleteArea([ToolParameter(Description = "Area id from rimworld/list_areas")] string areaId)
    {
        return InvokeAlias(Arguments((nameof(areaId), areaId)));
    }

    [ReadmeTool("Architect And Map State", "Delete an existing zone by id")]
    [Tool("rimworld/delete_zone", Description = "Delete an existing zone by id")]
    public object DeleteZone([ToolParameter(Description = "Zone id from rimworld/list_zones")] string zoneId)
    {
        return InvokeAlias(Arguments((nameof(zoneId), zoneId)));
    }

    [ReadmeTool("Architect And Map State", "List current-map plans (the planning marks players draw to outline intended building areas) with bounds and shape")]
    [Tool("rimworld/list_plans", Description = "List current-map plans (the planning marks players draw to outline intended building areas) with id, label, color, cell count, bounding rectangle and shape")]
    public object ListPlans(
        [ToolParameter(Description = "Include every plan cell; bounds and shape are usually enough")] bool includeCells = false)
    {
        return InvokeAlias(Arguments((nameof(includeCells), includeCells)));
    }

    [ReadmeTool("Architect And Map State", "Read the current map in one call: date, weather, temperature, active game conditions, wealth and pawn counts")]
    [Tool("rimworld/get_map_summary", Description = "Read the current map in one call: date, weather, temperature, active game conditions, wealth and pawn counts",
        ResultDescription = "The map summary. date.dayOfQuadrum is 1 to 15, as the game shows it. date.hour is 0 to 23 in local map time. outdoorTemperatureC is the current outdoor temperature in degrees Celsius. activeConditions lists the game conditions that affect the map, world conditions included, and is omitted when none is active. wealth comes from the game's wealth count. The game counts again when the last count is more than 5000 ticks old, so wealth can be up to 5000 ticks old. pawnCounts counts the pawns of rimworld/list_pawns, so it includes pawns that a building holds. held counts these held pawns. colonists, prisoners, slaves, animals, mechs, hostiles and others count the roles of rimworld/list_pawns, so they add up to total. colonyAnimals counts spawned colony animals. colonists does not count the colony's slaves, and rimworld/list_colonists counts both. colonyAnimals counts the player's animals in any role.")]
    public object GetMapSummary()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Architect And Map State", "Inspect one map cell, including things, blueprints, frames, designations, zones, and areas")]
    [Tool("rimworld/get_cell_info", Description = "Inspect one map cell, including terrain layers, things, blueprints, frames, designations, zones, and areas",
        ResultDescription = "terrainDefName is the top terrain. underTerrainDefName is the terrain under a floor. foundationDefName is a foundation such as a bridge or the Odyssey substructure. polluted is reported with Biotech. vacuum is reported with Odyssey when the cell is in vacuum, from 0 to 1. Thing rows include forbidden if the thing can be forbidden. Door rows also include open, holdOpen and freePassage in door.")]
    public object GetCellInfo(
        [ToolParameter(Description = "Target cell x coordinate")] int x,
        [ToolParameter(Description = "Target cell z coordinate")] int z)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z)));
    }

    [ReadmeTool("Architect And Map State", "List the current map's power nets with produced and consumed watts, stored energy, battery capacity and connected buildings")]
    [Tool("rimworld/list_power_nets", Description = "List the current map's power nets with produced and consumed watts, stored energy, battery capacity and connected buildings",
        ResultDescription = "The power nets. producedWatts and consumedWatts count only powered traders. Stored energy and capacity are in watt-days. buildings[].role is producer, consumer, battery or transmitter. powerOutputWatts is the wanted output and is negative for consumers. Fields that do not apply to a building are omitted. netIndex is valid only until the nets change.")]
    public object ListPowerNets(
        [ToolParameter(Description = "Optional stable current-map thing id of a building. Return only the power net that contains it")] string thingId = null,
        [ToolParameter(Description = "True to also list plain transmitters such as conduits and power switches")] bool includeTransmitters = false)
    {
        return InvokeAlias(Arguments((nameof(thingId), thingId), (nameof(includeTransmitters), includeTransmitters)));
    }

    [ReadmeTool("Architect And Map State", "List the current map's buildings with position, covered cells, rotation, faction, hit points, power state, forbidden state and door state, filtered by def, architect category or player ownership")]
    [Tool("rimworld/list_buildings", Description = "List the current map's buildings with position, covered cells, rotation, faction, hit points, power state, forbidden state and door state, filtered by def, architect category or player ownership",
        ResultDescription = "The buildings, paged. Frames of buildings under construction are included. Blueprints, natural rock and plants are not. The def name of a frame starts with Frame_, and frameBuildDefName is the def that the frame builds. A frame has no architect category, so a category filter does not list it. An unknown defName or category fails. position is the cell where the game places the building. It lies inside occupiedRect but is not always its center. occupiedRect is the rectangle of cells that the building covers after rotation. Its x and z are the south-west cell, as for rimworld/get_cells_info. rotation is north, east, south or west and is omitted when the def does not rotate. hitPoints and maxHitPoints are omitted when the def has no hit points. powerOn is omitted when the building has no power trader. Use rimworld/list_power_nets for watts and stored energy. forbidden is omitted when the building cannot be forbidden. door is omitted when the building is not a door. The frame of a door under construction is not a door. door.open is true while the door is open. door.holdOpen is true when the Hold open toggle is on. The toggle does not open a shut door. door.freePassage is true when the door is open and will not close soon. Then a pawn that cannot open the door can also go through. door.pawnCanOpen is the result of the game's door check for the pawn that pawnName or pawnId gives. It is true when that pawn can open the door while it is shut. It does not include the forbidden state. door.pawnCanOpen is omitted when you do not give a pawn. An unknown pawn fails. page.total is the number of buildings after the filters. The reply includes page.nextOffset when more buildings remain.")]
    public object ListBuildings(
        [ToolParameter(Description = "Optional def name such as Wall or Battery. The filter ignores case")] string defName = null,
        [ToolParameter(Description = "Optional architect category. Give the architect-category id from rimworld/list_architect_categories or the DesignationCategoryDef name, for example Structure")] string category = null,
        [ToolParameter(Description = "True to list only the player's buildings")] bool playerOnly = false,
        [ToolParameter(Description = "Zero-based building offset for paging. The reply includes page.nextOffset when more buildings remain")] int offset = 0,
        [ToolParameter(Description = "Optional current-map pawn name. When you give a pawn, each door row includes door.pawnCanOpen for that pawn")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_pawns. When you give a pawn, each door row includes door.pawnCanOpen for that pawn")] string pawnId = null)
    {
        return InvokeAlias(Arguments((nameof(defName), defName), (nameof(category), category), (nameof(playerOnly), playerOnly), (nameof(offset), offset), (nameof(pawnName), pawnName), (nameof(pawnId), pawnId)));
    }

    [ReadmeTool("Architect And Map State", "Inspect every map cell in a rectangle up to 1024 cells, including things, blueprints, frames, designations, zones, and areas")]
    [Tool("rimworld/get_cells_info", Description = "Inspect every map cell in a rectangle up to 1024 cells, including terrain layers, things, blueprints, frames, designations, zones, and areas",
        ResultDescription = "terrain is the top terrain. underTerrain is the terrain under a floor. foundation is a foundation such as a bridge or the Odyssey substructure. polluted is true for a polluted cell with Biotech. vacuum is the vacuum of the cell with Odyssey, from 0 to 1. A null field does not apply to the cell. Thing rows include forbidden if the thing can be forbidden. Door rows also include open, holdOpen and freePassage in door.")]
    public object GetCellsInfo(
        [ToolParameter(Description = "South-west cell x coordinate. This is the cell with the lowest x and the lowest z in the rectangle")] int x,
        [ToolParameter(Description = "South-west cell z coordinate. z grows north")] int z,
        [ToolParameter(Description = "Rectangle width in cells; width * height must not exceed 1024")] int width = 1,
        [ToolParameter(Description = "Rectangle height in cells; width * height must not exceed 1024")] int height = 1,
        [ToolParameter(Description = "Zero-based row-major cell offset for paging; large rectangles return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z), (nameof(width), width), (nameof(height), height), (nameof(offset), offset)));
    }

    [ReadmeTool("Architect And Map State", "Use RimWorld's expanding-radius random cell search to find a nearby cell or footprint that satisfies generic map criteria")]
    [Tool("rimworld/find_random_cell_near", Description = "Use RimWorld's expanding-radius random cell search to find a nearby cell or footprint that satisfies generic map criteria")]
    public object FindRandomCellNear(
        [ToolParameter(Description = "Origin cell x coordinate")] int x,
        [ToolParameter(Description = "Origin cell z coordinate")] int z,
        [ToolParameter(Description = "Initial search radius in cells")] int startingSearchRadius = 5,
        [ToolParameter(Description = "Maximum search radius in cells")] int maxSearchRadius = 60,
        [ToolParameter(Description = "Footprint width to validate at each candidate cell")] int width = 1,
        [ToolParameter(Description = "Footprint height to validate at each candidate cell")] int height = 1,
        [ToolParameter(Description = "Interpret the candidate cell as the footprint's top_left or center anchor. top_left is the south-west cell of the footprint")] string footprintAnchor = "top_left",
        [ToolParameter(Description = "Require every footprint cell to be walkable")] bool requireWalkable = false,
        [ToolParameter(Description = "Require every footprint cell to be standable")] bool requireStandable = false,
        [ToolParameter(Description = "Require every footprint cell to be unfogged")] bool requireNotFogged = false,
        [ToolParameter(Description = "Reject footprint cells containing impassable things such as walls or solid rocks")] bool requireNoImpassableThings = false,
        [ToolParameter(Description = "Optional current-map pawn name; when provided, the returned anchor cell must be reachable by that pawn")] string reachablePawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_colonists; when provided, the returned anchor cell must be reachable by that pawn")] string reachablePawnId = null,
        [ToolParameter(Description = "Optional architect designator id; when provided, every footprint cell must pass that designator's CanDesignateCell validation")] string designatorId = null)
    {
        return InvokeAlias(Arguments(
            (nameof(x), x),
            (nameof(z), z),
            (nameof(startingSearchRadius), startingSearchRadius),
            (nameof(maxSearchRadius), maxSearchRadius),
            (nameof(width), width),
            (nameof(height), height),
            (nameof(footprintAnchor), footprintAnchor),
            (nameof(requireWalkable), requireWalkable),
            (nameof(requireStandable), requireStandable),
            (nameof(requireNotFogged), requireNotFogged),
            (nameof(requireNoImpassableThings), requireNoImpassableThings),
            (nameof(reachablePawnName), reachablePawnName),
            (nameof(reachablePawnId), reachablePawnId),
            (nameof(designatorId), designatorId)));
    }

    [ReadmeTool("Architect And Map State", "Analyze a contiguous area from one root cell using RimWorld's generic cell flood-fill algorithm and the same reusable footprint criteria as find_random_cell_near")]
    [Tool("rimworld/flood_fill_cells", Description = "Analyze a contiguous area from one root cell using RimWorld's generic cell flood-fill algorithm and the same reusable footprint criteria as find_random_cell_near")]
    public object FloodFillCells(
        [ToolParameter(Description = "Root cell x coordinate")] int x,
        [ToolParameter(Description = "Root cell z coordinate")] int z,
        [ToolParameter(Description = "Maximum number of cells to process before stopping")] int maxCellsToProcess = 256,
        [ToolParameter(Description = "Optional minimum contiguous cell count to satisfy before stopping early")] int minimumCellCount = 0,
        [ToolParameter(Description = "Maximum number of matching cells to include in the returned sample list")] int maxReturnedCells = 64,
        [ToolParameter(Description = "Footprint width to validate at each visited cell")] int width = 1,
        [ToolParameter(Description = "Footprint height to validate at each visited cell")] int height = 1,
        [ToolParameter(Description = "Interpret each visited cell as the footprint's top_left or center anchor. top_left is the south-west cell of the footprint")] string footprintAnchor = "top_left",
        [ToolParameter(Description = "Require every footprint cell to be walkable")] bool requireWalkable = false,
        [ToolParameter(Description = "Require every footprint cell to be standable")] bool requireStandable = false,
        [ToolParameter(Description = "Require every footprint cell to be unfogged")] bool requireNotFogged = false,
        [ToolParameter(Description = "Reject footprint cells containing impassable things such as walls or solid rocks")] bool requireNoImpassableThings = false,
        [ToolParameter(Description = "Optional current-map pawn name; when provided, each visited anchor cell must be reachable by that pawn")] string reachablePawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_colonists; when provided, each visited anchor cell must be reachable by that pawn")] string reachablePawnId = null,
        [ToolParameter(Description = "Optional architect designator id; when provided, every footprint cell must pass that designator's CanDesignateCell validation")] string designatorId = null)
    {
        return InvokeAlias(Arguments(
            (nameof(x), x),
            (nameof(z), z),
            (nameof(maxCellsToProcess), maxCellsToProcess),
            (nameof(minimumCellCount), minimumCellCount),
            (nameof(maxReturnedCells), maxReturnedCells),
            (nameof(width), width),
            (nameof(height), height),
            (nameof(footprintAnchor), footprintAnchor),
            (nameof(requireWalkable), requireWalkable),
            (nameof(requireStandable), requireStandable),
            (nameof(requireNotFogged), requireNotFogged),
            (nameof(requireNoImpassableThings), requireNoImpassableThings),
            (nameof(reachablePawnName), reachablePawnName),
            (nameof(reachablePawnId), reachablePawnId),
            (nameof(designatorId), designatorId)));
    }

    [ReadmeTool("UI And Input", "Get the current RimWorld window stack and input state for background-safe UI automation")]
    [Tool("rimworld/get_ui_state", Description = "Get the current RimWorld window stack and input state for background-safe UI automation")]
    public object GetUiState()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "List RimWorld main tabs such as Work, Assign, Research, and mod-provided tabs with stable main-tab target ids")]
    [Tool("rimworld/list_main_tabs", Description = "List RimWorld main tabs such as Work, Assign, Research, and mod-provided tabs with stable main-tab target ids")]
    public object ListMainTabs([ToolParameter(Description = "Include tabs whose worker currently reports them as hidden or unavailable")] bool includeHidden = false)
    {
        return InvokeAlias(Arguments((nameof(includeHidden), includeHidden)));
    }

    [ReadmeTool("UI And Input", "Open one RimWorld main tab by stable target id, defName, label, or tab window type")]
    [Tool("rimworld/open_main_tab", Description = "Open one RimWorld main tab by stable target id, defName, label, or tab window type")]
    public object OpenMainTab([ToolParameter(Description = "Stable main-tab target id from rimworld/list_main_tabs, or an exact defName / label / tab window type match")] string mainTabId)
    {
        return InvokeAlias(Arguments((nameof(mainTabId), mainTabId)));
    }

    [ReadmeTool("UI And Input", "Close the currently open RimWorld main tab, optionally asserting which tab is open first")]
    [Tool("rimworld/close_main_tab", Description = "Close the currently open RimWorld main tab, optionally asserting which tab is open first")]
    public object CloseMainTab([ToolParameter(Description = "Optional stable main-tab target id or exact defName / label / tab window type expected to be open")] string mainTabId = null)
    {
        return InvokeAlias(Arguments((nameof(mainTabId), mainTabId)));
    }

    [ReadmeTool("UI And Input", "List the current selection's dynamic RimWorld inspect tabs such as Health, Needs, Gear, and mod-provided tabs with stable selection-scoped inspect-tab ids")]
    [Tool("rimworld/list_inspect_tabs", Description = "List the current selection's dynamic RimWorld inspect tabs such as Health, Needs, Gear, and mod-provided tabs with stable selection-scoped inspect-tab ids")]
    public object ListInspectTabs([ToolParameter(Description = "Include inspect tabs whose current tab instance reports hidden or not visible")] bool includeHidden = false)
    {
        return InvokeAlias(Arguments((nameof(includeHidden), includeHidden)));
    }

    [ReadmeTool("UI And Input", "Open one current RimWorld inspect tab by inspect-tab id, translated label, label key, tutor tag, or .NET type name")]
    [Tool("rimworld/open_inspect_tab", Description = "Open one current RimWorld inspect tab by inspect-tab id, translated label, label key, tutor tag, or .NET type name")]
    public object OpenInspectTab([ToolParameter(Description = "Current inspect-tab id from rimworld/list_inspect_tabs, or a dynamic match such as Health, ITab_Pawn_Health, RimWorld.ITab_Pawn_Health, or the tab's tutor tag")] string inspectTabId)
    {
        return InvokeAlias(Arguments((nameof(inspectTabId), inspectTabId)));
    }

    [ReadmeTool("UI And Input", "Capture a generic structured layout snapshot of the current dialogs, windows, main tabs, dynamic inspect tab strip, or selected gizmo grid, including actionable controls, crop-ready screen rects, and scroll-view metadata")]
    [Tool("rimworld/get_ui_layout", Description = "Capture a generic structured layout snapshot of the current dialogs, windows, main tabs, dynamic inspect tab strip, or selected gizmo grid, including actionable controls, crop-ready screen rects, and scroll-view metadata", ResultDescription = "A structured layout snapshot for the requested surface, including ui-surface and ui-element target ids that can be passed to rimworld/take_screenshot, rimworld/click_ui_target, rimworld/scroll_ui_target, or rimworld/set_hover_target. An unlabelled control takes the text of a label inside it and reports labelInferred. A table cell without a label reports rowLabel and columnLabel. An icon button reports its texture as icon, and a slider reports its range. unlabelledActionableElementCount counts the actionable elements that have none of these labels and no icon.")]
    public object GetUiLayout(
        [ToolParameter(Description = "Optional surface target id such as a window target from rimworld/get_screen_targets, a main-tab target from rimworld/list_main_tabs, or selection-gizmos for the selected-pawn gizmo grid")] string surfaceId = null,
        [ToolParameter(Description = "Maximum time to wait for the requested UI surface to draw on screen")] int timeoutMs = 2000,
        [ToolParameter(Description = "Include elements scrolled outside their scroll view's visible viewport; by default they are counted but omitted")] bool includeOffscreen = false,
        [ToolParameter(Description = "Zero-based element offset for paging; large layouts return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(surfaceId), surfaceId), (nameof(timeoutMs), timeoutMs), (nameof(includeOffscreen), includeOffscreen), (nameof(offset), offset)));
    }

    [ReadmeTool("UI And Input", "Activate an actionable UI control target returned by rimworld/get_ui_layout on the next real draw frame")]
    [Tool("rimworld/click_ui_target", Description = "Activate an actionable UI control target returned by rimworld/get_ui_layout on the next real draw frame", ResultDescription = "The click result. changed reports only window and main-tab changes. A control that changes a value in place, such as a quantity arrow, reports changed=false; read a fresh layout to see the new value.")]
    public object ClickUiTarget(
        [ToolParameter(Description = "Actionable ui-element target id returned by rimworld/get_ui_layout")] string targetId,
        [ToolParameter(Description = "Maximum time to wait for the target control to be redrawn so the click can be injected")] int timeoutMs = 2000,
        [ToolParameter(Description = "Mouse button: left, right or middle. The control and the code after it see this button, for example a right click that opens a menu")] string button = "left",
        [ToolParameter(Description = "Modifier keys to hold, for example shift, ctrl or shift+ctrl. With the default key bindings, the game reads ctrl as 10x and shift as 100x quantity steps")] string modifiers = null)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId), (nameof(timeoutMs), timeoutMs), (nameof(button), button), (nameof(modifiers), modifiers)));
    }

    [ReadmeTool("UI And Input", "Write text into a text_field ui-element target returned by rimworld/get_ui_layout, either instantly or typed character by character through the live widget path")]
    [Tool("rimworld/set_text_field", Description = "Write text into a text_field ui-element target returned by rimworld/get_ui_layout, either instantly or typed character by character through the live widget path. The tool drives elements from widgets.text_field, gui.text_field and gui.text_area. A single-line labelled entry also reports its input box as a widgets.text_field element. Target that element")]
    public object SetTextField(
        [ToolParameter(Description = "text_field ui-element target id returned by rimworld/get_ui_layout")] string targetId,
        [ToolParameter(Description = "The text to enter")] string text,
        [ToolParameter(Description = "Entry mode: typed focuses the field and delivers one character per interval like a human typist; instant replaces the value the field is drawn with on the next frame, which does not stick on fields that rewrite their own text")] string mode = "typed",
        [ToolParameter(Description = "Approximate typing speed in characters per second for typed mode")] float charsPerSecond = 9f,
        [ToolParameter(Description = "Random per-character timing variation in percent for typed mode, so the cadence reads as human")] int jitterPercent = 35,
        [ToolParameter(Description = "Select the field's existing content before the first character in typed mode so the new text replaces it; false appends at the end of the existing text")] bool clearFirst = true,
        [ToolParameter(Description = "Optional GUI control name of the field. The tool focuses the target field when it draws. On Waylith, fields can share a name and the target id selects the field.")] string controlName = null,
        [ToolParameter(Description = "Maximum time to wait for completion. Zero derives a timeout from the text length and typing speed.")] int timeoutMs = 0)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId), (nameof(text), text), (nameof(mode), mode), (nameof(charsPerSecond), charsPerSecond), (nameof(jitterPercent), jitterPercent), (nameof(clearFirst), clearFirst), (nameof(controlName), controlName), (nameof(timeoutMs), timeoutMs)));
    }

    [ReadmeTool("UI And Input", "Dispatch a synthetic key press through RimWorld's root OnGUI pass, or into the contents of one window")]
    [Tool("rimworld/press_key", Description = "Dispatch a synthetic key press (KeyDown, then KeyUp). Without surfaceId, the key goes through RimWorld's root OnGUI pass. The time controls, gizmo hotkeys and the window stack's Return and Escape handling see it there. Code inside a window's contents does not see it there. With surfaceId, the key goes to the contents of that window or main tab, and a focused text field there gets it. Success means that the event was dispatched, not that anything handled it")]
    public object PressKey(
        [ToolParameter(Description = "UnityEngine.KeyCode name such as Return, Escape, A, or Alpha1; common aliases like enter and esc are accepted")] string key,
        [ToolParameter(Description = "Optional single character to deliver with the KeyDown event, for handlers that read Event.character")] string character = null,
        [ToolParameter(Description = "Optional comma-, space-, or plus-separated event modifiers such as shift, ctrl, alt, or command")] string modifiers = null,
        [ToolParameter(Description = "Maximum time to wait for the key press to be processed")] int timeoutMs = 2000,
        [ToolParameter(Description = "Optional window or main-tab surface: a surfaceTargetId or a ui-surface target id from rimworld/get_ui_layout. The key then goes to that window's contents")] string surfaceId = null)
    {
        return InvokeAlias(Arguments((nameof(key), key), (nameof(character), character), (nameof(modifiers), modifiers), (nameof(timeoutMs), timeoutMs), (nameof(surfaceId), surfaceId)));
    }

    [ReadmeTool("UI And Input", "Scroll a scroll_view ui-element target returned by rimworld/get_ui_layout on the next real draw frame")]
    [Tool("rimworld/scroll_ui_target", Description = "Scroll a scroll_view ui-element target returned by rimworld/get_ui_layout on the next real draw frame")]
    public object ScrollUiTarget(
        [ToolParameter(Description = "Scroll-view ui-element target id returned by rimworld/get_ui_layout")] string targetId,
        [ToolParameter(Description = "Vertical logical-pixel delta to add to the current scroll offset; positive values scroll down")] float deltaY = 0f,
        [ToolParameter(Description = "Horizontal logical-pixel delta to add to the current scroll offset; positive values scroll right")] float deltaX = 0f,
        [ToolParameter(Description = "Optional absolute vertical scroll offset; when provided it overrides deltaY")] float? targetY = null,
        [ToolParameter(Description = "Optional absolute horizontal scroll offset; when provided it overrides deltaX")] float? targetX = null,
        [ToolParameter(Description = "Maximum time to wait for the target scroll view to be redrawn so the scroll can be applied")] int timeoutMs = 2000)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId), (nameof(deltaY), deltaY), (nameof(deltaX), deltaX), (nameof(targetY), targetY), (nameof(targetX), targetX), (nameof(timeoutMs), timeoutMs)));
    }

    [ReadmeTool("UI And Input", "Set a slider ui-element target returned by rimworld/get_ui_layout to a value on the next real draw frame")]
    [Tool("rimworld/set_slider_value", Description = "Set a slider ui-element target returned by rimworld/get_ui_layout to a value. The slider returns the value to the game's code on the next draw, as if the player dragged it. The game clamps the value to the slider range and rounds it to the slider step", ResultDescription = "The value before the change and the value that the slider returned.")]
    public object SetSliderValue(
        [ToolParameter(Description = "Slider ui-element target id from rimworld/get_ui_layout. Its range field gives the minimum and maximum")] string targetId,
        [ToolParameter(Description = "The new slider value")] float value,
        [ToolParameter(Description = "Maximum time to wait for the slider to be redrawn")] int timeoutMs = 2000)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId), (nameof(value), value), (nameof(timeoutMs), timeoutMs)));
    }

    [ReadmeTool("UI And Input", "Click a point inside a window, for controls that rimworld/get_ui_layout does not list as actionable")]
    [Tool("rimworld/click_ui_point", Description = "Click a point inside a window or main tab. The window contents get a real mouse down and mouse up at the point, so a mod's own controls react too. Use it for controls that rimworld/get_ui_layout does not list as actionable. Use rimworld/click_ui_target for listed controls, because it reports which control reacted", ResultDescription = "The click result. The tool cannot tell which control reacted. changed reports only window and main-tab changes.")]
    public object ClickUiPoint(
        [ToolParameter(Description = "A ui-element or ui-surface target id from rimworld/get_ui_layout, or a window or main-tab surfaceTargetId. Without x and y, the tool clicks the center of the ui-element")] string targetId,
        [ToolParameter(Description = "Screen x of the point, in the coordinates of the screenRect fields of rimworld/get_ui_layout")] float? x = null,
        [ToolParameter(Description = "Screen y of the point, in the coordinates of the screenRect fields of rimworld/get_ui_layout")] float? y = null,
        [ToolParameter(Description = "Mouse button: left, right or middle")] string button = "left",
        [ToolParameter(Description = "Modifier keys to hold, for example shift, ctrl or shift+ctrl")] string modifiers = null,
        [ToolParameter(Description = "Maximum time to wait for the window to draw the mouse down and the mouse up")] int timeoutMs = 2000)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId), (nameof(x), x), (nameof(y), y), (nameof(button), button), (nameof(modifiers), modifiers), (nameof(timeoutMs), timeoutMs)));
    }

    [ReadmeTool("UI And Input", "Set a bounded virtual cursor/hover target for UI review and screenshots, using a ui-element or screen target id, explicit screen coordinates, or a current-map cell, pawn, or thing")]
    [Tool("rimworld/set_hover_target", Description = "Set a bounded virtual cursor/hover target for UI review and screenshots, using a ui-element or screen target id, explicit screen coordinates, or a current-map cell, pawn, or thing")]
    public object SetHoverTarget(
        [ToolParameter(Description = "Optional ui-element target id returned by rimworld/get_ui_layout, or a screen target id from rimworld/get_screen_targets")] string targetId = null,
        [ToolParameter(Description = "Current-map cell x coordinate when hovering a map cell")] int? x = null,
        [ToolParameter(Description = "Current-map cell z coordinate when hovering a map cell")] int? z = null,
        [ToolParameter(Description = "Stable current-map thing id when hovering a spawned thing")] string thingId = null,
        [ToolParameter(Description = "Optional current-map pawn name when hovering a pawn")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id when hovering a pawn")] string pawnId = null,
        [ToolParameter(Description = "Anchor inside target rectangles for targetId: center, top, bottom, left, right, topLeft, topRight, bottomLeft, or bottomRight")] string anchor = "center",
        [ToolParameter(Description = "Logical-pixel horizontal offset added after resolving the target point or map point")] float offsetX = 0f,
        [ToolParameter(Description = "Logical-pixel vertical offset added after resolving the target point or map point")] float offsetY = 0f,
        [ToolParameter(Description = "Explicit screen-space x coordinate, in RimWorld UI logical pixels, when no targetId or map target is supplied")] float? screenX = null,
        [ToolParameter(Description = "Explicit screen-space y coordinate, in RimWorld UI logical pixels from the top edge, when no targetId or map target is supplied")] float? screenY = null,
        [ToolParameter(Description = "Optional lifetime for the virtual cursor in milliseconds. Values are clamped to a safe bounded range and real mouse input clears it immediately.")] int? durationMs = null,
        [ToolParameter(Description = "Optional post-hover wait in milliseconds so repaint-driven hover effects and RimWorld's normal tooltip delay can become visible before follow-up screenshots. Values are clamped to a safe bounded range.")] int settleMs = 600)
    {
        return InvokeAlias(Arguments(
            (nameof(targetId), targetId),
            (nameof(x), x),
            (nameof(z), z),
            (nameof(thingId), thingId),
            (nameof(pawnName), pawnName),
            (nameof(pawnId), pawnId),
            (nameof(anchor), anchor),
            (nameof(offsetX), offsetX),
            (nameof(offsetY), offsetY),
            (nameof(screenX), screenX),
            (nameof(screenY), screenY),
            (nameof(durationMs), durationMs),
            (nameof(settleMs), settleMs)));
    }

    [ReadmeTool("UI And Input", "Clear the current virtual cursor/hover target so screenshots, mouseover-driven UI, and map clicks return to the real cursor state")]
    [Tool("rimworld/clear_hover_target", Description = "Clear the current virtual cursor/hover target so screenshots, mouseover-driven UI, and map clicks return to the real cursor state")]
    public object ClearHoverTarget()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "Send semantic accept input to the active RimWorld window stack without requiring OS focus")]
    [Tool("rimworld/press_accept", Description = "Send semantic accept input to the active RimWorld window stack without requiring OS focus")]
    public object PressAccept()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "List installed RimWorld languages, including a recommended ASCII-safe switch query for each language and the currently active language")]
    [Tool("rimworld/list_languages", Description = "List installed RimWorld languages, including a recommended ASCII-safe switch query for each language and the currently active language", ResultDescription = "The active language plus installed language entries, each with a recommendedQuery string that is safe to pass to rimworld/switch_language.")]
    public object ListLanguages()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "Send semantic cancel input to the active RimWorld window stack without requiring OS focus")]
    [Tool("rimworld/press_cancel", Description = "Send semantic cancel input as the Escape key does, without requiring OS focus. It ends an active debug tool first. Then the open windows get it. With no window that closes on cancel, it deselects the selected Architect designator")]
    public object PressCancel()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "Close an open RimWorld window by type name or, if omitted, the topmost window")]
    [Tool("rimworld/close_window", Description = "Close an open RimWorld window by type name or, if omitted, the topmost window. Without a type, the tool skips ImmediateWindow helpers such as tooltips")]
    public object CloseWindow([ToolParameter(Description = "Optional short or full .NET type name of the target window")] string windowType = null)
    {
        return InvokeAlias(Arguments((nameof(windowType), windowType)));
    }

    [ReadmeTool("UI And Input", "Open a RimWorld window by short or full .NET type name when the window exposes a public parameterless constructor")]
    [Tool("rimworld/open_window_by_type", Description = "Open a RimWorld window by short or full .NET type name when the window exposes a public parameterless constructor")]
    public object OpenWindowByType(
        [ToolParameter(Description = "Short or full .NET type name for a Verse.Window subtype, such as AchtungMod.SettingsToggles")] string windowType,
        [ToolParameter(Description = "Close already-open windows of the same type before opening a fresh instance")] bool replaceExisting = true)
    {
        return InvokeAlias(Arguments((nameof(windowType), windowType), (nameof(replaceExisting), replaceExisting)));
    }

    [ReadmeTool("UI And Input", "Semantically click a known actionable target id returned by rimworld/get_screen_targets without requiring OS focus")]
    [Tool("rimworld/click_screen_target", Description = "Semantically click a known actionable target id returned by rimworld/get_screen_targets without requiring OS focus")]
    public object ClickScreenTarget([ToolParameter(Description = "Actionable target id such as a context-menu option target or window dismiss target")] string targetId)
    {
        return InvokeAlias(Arguments((nameof(targetId), targetId)));
    }

    [ReadmeTool("UI And Input", "Switch RimWorld to an installed language by the recommendedQuery from rimworld/list_languages or another exact language name match, mirroring the main-menu language picker and saving prefs")]
    [Tool("rimworld/switch_language", Description = "Switch RimWorld to an installed language by the recommendedQuery from rimworld/list_languages or another exact language name match, mirroring the main-menu language picker and saving prefs. This works only at the main menu, because a switch reloads all game data")]
    public object SwitchLanguage([ToolParameter(Description = "Prefer the recommendedQuery from rimworld/list_languages; exact language ids and exact display/native/English names also work")] string language)
    {
        return InvokeAlias(Arguments((nameof(language), language)));
    }

    [ReadmeTool("UI And Input", "Start RimWorld's built-in quick test colony from the main menu while honoring RimWorld's Pause on load preference")]
    [Tool("rimworld/start_debug_game", Description = "Start RimWorld's built-in quick test colony from the main menu while honoring RimWorld's Pause on load preference. The tool refuses in a multiplayer session")]
    public object StartDebugGame()
    {
        return InvokeAlias();
    }

    [ReadmeTool("UI And Input", "Start RimWorld's built-in quick test colony from the main menu, honor RimWorld's Pause on load preference, and wait for the requested readiness level")]
    [Tool("rimworld/start_debug_game_ready", Description = "Start RimWorld's built-in quick test colony from the main menu, honor RimWorld's Pause on load preference, and wait for the requested readiness level. The tool refuses in a multiplayer session")]
    public object StartDebugGameReady(
        [ToolParameter(Description = "Maximum time to wait in milliseconds")] int timeoutMs = 120000,
        [ToolParameter(Description = "Polling interval in milliseconds")] int pollIntervalMs = 50,
        [ToolParameter(Description = "Readiness target: gameData, mapData, currentMap, playable, or visual")] string readiness = AutomationReadiness.DefaultTargetName,
        [ToolParameter(Description = "Additionally pause the game before returning success if it is still running, independently of RimWorld's Pause on load preference")] bool pauseIfNeeded = false,
        [ToolParameter(Description = "Alias for readiness; useful when callers naturally name the requested readiness target explicitly")] string targetReadiness = null,
        [ToolParameter(Description = "Convenience alias that forces readiness to visual when true")] bool waitForVisualReady = false)
    {
        return InvokeAlias(Arguments((nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs), (nameof(readiness), readiness), (nameof(pauseIfNeeded), pauseIfNeeded), (nameof(targetReadiness), targetReadiness), (nameof(waitForVisualReady), waitForVisualReady)));
    }

    [ReadmeTool("UI And Input", "Return to the RimWorld main menu entry scene, or no-op if already there")]
    [Tool("rimworld/go_to_main_menu", Description = "Return to the RimWorld main menu entry scene, or no-op if already there. In a multiplayer session, the tool leaves the session through the cleanup of the multiplayer mod")]
    public object GoToMainMenu()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Selection And Colony State", "List player-controlled colonists available for selection and drafting, including stable pawn ids")]
    [Tool("rimworld/list_colonists", Description = "List player-controlled colonists available for selection and drafting, including stable pawn ids")]
    public object ListColonists([ToolParameter(Description = "True to only include the current map")] bool currentMapOnly = false)
    {
        return InvokeAlias(Arguments((nameof(currentMapOnly), currentMapOnly)));
    }

    [ReadmeTool("Selection And Colony State", "List every spawned pawn on the current map with its role, faction, position and job")]
    [Tool("rimworld/list_pawns", Description = "List every living pawn on the current map with its role, faction, position and job. This includes pawns that a building holds, such as an entity on a holding platform or a colonist in a cryptosleep casket",
        ResultDescription = "The pawns, paged. role is colonist, prisoner, slave, animal, mech, hostile or other. Every pawn has exactly one role. A prisoner or a slave of the colony has that role. rimworld/list_colonists also lists slaves. Any other pawn that is hostile to the player has role hostile, so a manhunter animal is hostile. A colony mech has role mech. other includes visitors, traders and colony ghouls. hostileToPlayer is true while the pawn is hostile to the player, also during a prison break, a slave rebellion or a berserk mental state. factionIsPlayer is true for the player's pawns, including colony animals and mechs. A held pawn has heldBy, which is the thing that holds it, and position is the cell of that thing. A carried baby has the carrying pawn as heldBy. Use pawnId with rimworld/get_pawn_details for skills, needs, hediffs, traits and work priorities. page.total is the number of pawns after the role filter. The reply includes page.nextOffset when more pawns remain.")]
    public object ListPawns(
        [ToolParameter(Description = "Optional role filter: colonist, prisoner, slave, animal, mech, hostile or other. Leave it empty to list every pawn")] string role = null,
        [ToolParameter(Description = "Zero-based pawn offset for paging. The reply includes page.nextOffset when more pawns remain")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(role), role), (nameof(offset), offset)));
    }

    [ReadmeTool("Selection And Colony State", "Clear the current map selection")]
    [Tool("rimworld/clear_selection", Description = "Clear the current map selection")]
    public object ClearSelection()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Selection And Colony State", "Select a single colonist by name or stable pawn id")]
    [Tool("rimworld/select_pawn", Description = "Select one spawned pawn of the current map by name or stable pawn id, as a click in the game does. The pawn can be a colonist, an animal, a mech, a visitor or an enemy")]
    public object SelectPawn(
        [ToolParameter(Description = "Optional colonist name, short name, or full name")] string pawnName = null,
        [ToolParameter(Description = "Optional stable colonist pawn id from rimworld/list_colonists")] string pawnId = null,
        [ToolParameter(Description = "True to append to the current selection instead of replacing it")] bool append = false)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId), (nameof(append), append)));
    }

    [ReadmeTool("Selection And Colony State", "Deselect a single selected pawn by name or stable pawn id")]
    [Tool("rimworld/deselect_pawn", Description = "Deselect a single selected pawn by name or stable pawn id")]
    public object DeselectPawn(
        [ToolParameter(Description = "Optional selected pawn name")] string pawnName = null,
        [ToolParameter(Description = "Optional stable selected pawn id from rimworld/list_colonists")] string pawnId = null)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId)));
    }

    [ReadmeTool("Selection And Colony State", "Draft or undraft a colonist by name or stable pawn id")]
    [Tool("rimworld/set_draft", Description = "Draft or undraft a spawned player pawn by name or stable pawn id: a colonist, a slave, a colony mech or a colony ghoul. The tool uses the draft toggle of the game, so the rules of the game apply",
        ResultDescription = "success is false when the game shows no draft toggle or disables it. disabledReason then gives the reason of the game, for example a downed pawn, a mech outside the range of its mechanitor or a ritual that does not allow drafting. changed is false when the pawn already had the requested state.")]
    public object SetDraft(
        [ToolParameter(Description = "Optional colonist name")] string pawnName = null,
        [ToolParameter(Description = "Optional stable colonist pawn id from rimworld/list_colonists")] string pawnId = null,
        [ToolParameter(Description = "True to draft, false to undraft")] bool drafted = true)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId), (nameof(drafted), drafted)));
    }

    [ReadmeTool("Selection And Colony State", "Read one pawn of any faction by name or stable pawn id: skills with base level, aptitude and disabled state, current job, job queue, needs, hediffs, traits and work priorities")]
    [Tool("rimworld/get_pawn_details", Description = "Read one pawn of any faction by name or stable pawn id: identity, skills with base level, aptitude and disabled state, current job, job queue, needs, hediffs, traits and work priorities",
        ResultDescription = "The pawn details. pawn.heldBy is the thing that holds an unspawned pawn, and pawn.position is then the cell of that thing. identity has the role from rimworld/list_pawns, factionLeader for the leader of a faction, the gender, the ages, the life stage and the developmental stage. It also has the guest status of a prisoner or a slave, the xenotype and the genes, the ideoligion, its certainty and the role in it, the royal titles, the psylink level, the abilities, the mutant def and the overseer of a mech. A field is omitted when it does not apply, for example without the DLC that adds it. genes[].xenogene is false for an endogene. genes[].active is false when another gene overrides the gene. skills[].level is the level with aptitudes and is 0 when totallyDisabled is true. skills[].levelInt is the base level. passion is None, Minor or Major. jobQueue lists the queued jobs without reports. traits[].degree is the trait degree. traits[].suppressed is true when a gene or another trait suppresses the trait, or when another gene overrides the gene that gives it. workPriorities lists all work types with the highest natural priority first. The Work tab shows the visible work types in this order. visible is true for the work types that the Work tab shows. disabled is true when the game disables the work type for the pawn now. permanentlyDisabled uses the game's permanent list. It is true when a backstory or a trait disables the work type, or when a colony mech or a turned mutant cannot do it. Other causes, such as genes, health, a role, a royal title, a quest, slavery or age, set only disabled. A slave's backstory and traits do not disable its work types, but its skills can still be permanently disabled. skills[].permanentlyDisabled is also true when a disabled work tag is a disabling work tag of the skill. In the base game and the DLCs, only Shooting and Melee have such a tag, which is Violent. So a disabled Violent tag, for example from a pacifist gene or the medical specialist role, permanently disables these two skills, but not their work types. Other skills are disabled only when all of their work types are disabled. If a role or a health condition disables those work types, totallyDisabled is true and permanentlyDisabled is false. priority 1 is the highest. Vanilla uses priorities 1 to 4, and mods can add more. priority 0 means that the work type is not assigned. If a mod sets priorities by the hour or for each work giver, priority is the value that the game reports at the time of the call. For a humanlike pawn, priority is 3 for each assigned work type when useWorkPriorities is false. useWorkPriorities is the game-wide manual priorities setting. The reply omits useWorkPriorities and workPriorities when the pawn has no work settings. A prisoner has work settings but does not work. The reply omits job when the pawn has no current job. The reply omits skills, needs, hediffs and traits when they do not apply to the pawn. An empty list means that the pawn has none.")]
    public object GetPawnDetails(
        [ToolParameter(Description = "Optional pawn name, short name, or full name. It matches living pawns of any faction on all maps, in caravans and in travelling transporters")] string pawnName = null,
        [ToolParameter(Description = "Optional stable pawn id, the same value as the pawn's thing id, for example from rimworld/list_colonists")] string pawnId = null)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId)));
    }

    [ReadmeTool("Selection And Colony State", "Read the selected pawn's carried thing and inventory contents, including Pick Up And Haul tracked items when available")]
    [Tool("rimworld/get_selected_pawn_inventory_state", Description = "Read the selected pawn's carried thing and inventory contents, including Pick Up And Haul tracked items when available")]
    public object GetSelectedPawnInventoryState()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Selection Semantics And Notifications", "Get structured details for the current selection, including inspect strings, inspect-tab types, and the current selection fingerprint")]
    [Tool("rimworld/get_selection_semantics", Description = "Get structured details for the current selection, including inspect strings, inspect-tab types, and the current selection fingerprint")]
    public object GetSelectionSemantics()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Selection Semantics And Notifications", "List the current selection's actionable grouped gizmos using deterministic selection-scoped gizmo ids")]
    [Tool("rimworld/list_selected_gizmos", Description = "List the current selection's actionable grouped gizmos using deterministic selection-scoped gizmo ids",
        ResultDescription = "executable is true for a command. rimworld/execute_gizmo runs only commands. A gizmo that is not a command, such as the psyfocus bar or the hemogen slider, reacts to the mouse inside its own drawing. Use rimworld/get_ui_layout and rimworld/click_ui_target for it. owners lists at most five owners of a gizmo group. ownerCount counts all of them, and ownersOmitted counts the owners that are left out. The reply includes page.nextOffset when more gizmos remain.")]
    public object ListSelectedGizmos([ToolParameter(Description = "Zero-based gizmo offset for paging")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(offset), offset)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "Execute one grouped gizmo for the current selection by gizmo id returned from rimworld/list_selected_gizmos")]
    [Tool("rimworld/execute_gizmo", Description = "Execute one grouped gizmo for the current selection by gizmo id returned from rimworld/list_selected_gizmos")]
    public object ExecuteGizmo([ToolParameter(Description = "Selection-scoped gizmo id returned by rimworld/list_selected_gizmos")] string gizmoId)
    {
        return InvokeAlias(Arguments((nameof(gizmoId), gizmoId)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "List live RimWorld messages with native message ids and structured look-target metadata")]
    [Tool("rimworld/list_messages", Description = "List live RimWorld messages with native message ids and structured look-target metadata")]
    public object ListMessages([ToolParameter(Description = "Maximum number of live messages to return")] int limit = 12)
    {
        return InvokeAlias(Arguments((nameof(limit), limit)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "List current letter-stack entries with native letter ids, semantic letter content, and structured look-target metadata")]
    [Tool("rimworld/list_letters", Description = "List current letter-stack entries with native letter ids, semantic letter content, and structured look-target metadata",
        ResultDescription = "text is the letter text. For a letter that is not a choice letter, text is the mouseover text of the letter stack. choices lists the options of a choice letter. A Biotech growth moment has growthMoment instead. It lists passionChoices and traitChoices, which the player chooses in its own dialog, and choiceMade is true after the choice.")]
    public object ListLetters([ToolParameter(Description = "Maximum number of letters to return")] int limit = 40)
    {
        return InvokeAlias(Arguments((nameof(limit), limit)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "Open a specific letter by native letter id, mirroring a normal left-click on the letter stack entry")]
    [Tool("rimworld/open_letter", Description = "Open a specific letter by native letter id, mirroring a normal left-click on the letter stack entry")]
    public object OpenLetter([ToolParameter(Description = "Letter id returned by rimworld/list_letters")] string letterId)
    {
        return InvokeAlias(Arguments((nameof(letterId), letterId)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "Dismiss a specific dismissible letter by native letter id, mirroring a normal right-click on the letter stack entry")]
    [Tool("rimworld/dismiss_letter", Description = "Dismiss a specific dismissible letter by native letter id, mirroring a normal right-click on the letter stack entry")]
    public object DismissLetter([ToolParameter(Description = "Letter id returned by rimworld/list_letters")] string letterId)
    {
        return InvokeAlias(Arguments((nameof(letterId), letterId)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "List active RimWorld alerts with structured culprit targets and alert-snapshot-scoped alert ids")]
    [Tool("rimworld/list_alerts", Description = "List active RimWorld alerts with structured culprit targets and alert-snapshot-scoped alert ids")]
    public object ListAlerts([ToolParameter(Description = "Maximum number of active alerts to return")] int limit = 40)
    {
        return InvokeAlias(Arguments((nameof(limit), limit)));
    }

    [ReadmeTool("Selection Semantics And Notifications", "Activate one alert by alert id returned from rimworld/list_alerts, mirroring a normal left-click on the alert readout")]
    [Tool("rimworld/activate_alert", Description = "Activate one alert by alert id returned from rimworld/list_alerts, mirroring a normal left-click on the alert readout")]
    public object ActivateAlert([ToolParameter(Description = "Alert id returned by rimworld/list_alerts")] string alertId)
    {
        return InvokeAlias(Arguments((nameof(alertId), alertId)));
    }

    [ReadmeTool("Camera And Screenshots", "Get the current map camera position, zoom, configured size range, extension opt-in state, and visible rect")]
    [Tool("rimworld/get_camera_state", Description = "Get the current map camera position, zoom, configured size range, extension opt-in state, and visible rect")]
    public object GetCameraState()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Camera And Screenshots", "Enable or disable RimBridgeServer's session-only extended camera zoom range; disabled by default")]
    [Tool("rimworld/set_camera_zoom_extension", Description = "Enable or disable RimBridgeServer's session-only extended camera zoom range; disabled by default")]
    public object SetCameraZoomExtension(
        [ToolParameter(Description = "True to extend the active camera size range to 0..100 for this session; false to restore the exact range captured when enabled", Required = true)] bool enabled)
    {
        return InvokeAlias(Arguments((nameof(enabled), enabled)));
    }

    [ReadmeTool("Camera And Screenshots", "Get current screen-space targets such as open windows and active context-menu geometry")]
    [Tool("rimworld/get_screen_targets", Description = "Get current screen-space targets such as open windows and active context-menu geometry")]
    public object GetScreenTargets()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Camera And Screenshots", "Resolve a current-map pawn or thing to its map position and occupied cell rectangle")]
    [Tool("rimworld/get_map_target_info", Description = "Resolve a current-map pawn or thing to its map position and occupied cell rectangle")]
    public object GetMapTargetInfo(
        [ToolParameter(Description = "Optional stable current-map thing id")] string thingId = null,
        [ToolParameter(Description = "Optional pawn name on the current map")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_colonists")] string pawnId = null)
    {
        return InvokeAlias(Arguments((nameof(thingId), thingId), (nameof(pawnName), pawnName), (nameof(pawnId), pawnId)));
    }

    [ReadmeTool("Camera And Screenshots", "Jump the camera to a pawn by name or stable pawn id")]
    [Tool("rimworld/jump_camera_to_pawn", Description = "Jump the camera to a pawn by name or stable pawn id")]
    public object JumpCameraToPawn(
        [ToolParameter(Description = "Optional pawn name on the current map")] string pawnName = null,
        [ToolParameter(Description = "Optional stable current-map pawn id from rimworld/list_colonists")] string pawnId = null)
    {
        return InvokeAlias(Arguments((nameof(pawnName), pawnName), (nameof(pawnId), pawnId)));
    }

    [ReadmeTool("Camera And Screenshots", "Open the world view and select a world tile or the world object on it, for example to confirm a tile picker")]
    [Tool("rimworld/select_world_tile", Description = "Open the world view and select a world tile, as a click on the world map does. Without a tile, select the tile of the current map. A tile picker, such as the Odyssey gravship destination, then confirms the tile with its Next button on the tile_picker surface of rimworld/get_ui_layout",
        ResultDescription = "tile is the selected tile. objectsAtTile lists the world objects on the tile, such as a settlement. selectedObject is set when selectObject selected one of them. selection has the selected tile and objects, currentMapTile and tilePickerActive. rimworld/list_inspect_tabs then lists the world inspect tabs of the selection.")]
    public object SelectWorldTile(
        [ToolParameter(Description = "Optional tile as the game writes it, for example selection.currentMapTile of an earlier reply. Leave it empty for the tile of the current map")] string tile = null,
        [ToolParameter(Description = "True to select the first selectable world object on the tile, such as a settlement or a caravan, instead of the tile")] bool selectObject = false)
    {
        return InvokeAlias(Arguments((nameof(tile), tile), (nameof(selectObject), selectObject)));
    }

    [ReadmeTool("Camera And Screenshots", "Jump the camera to a map cell")]
    [Tool("rimworld/jump_camera_to_cell", Description = "Jump the camera to a map cell")]
    public object JumpCameraToCell(
        [ToolParameter(Description = "Cell x coordinate")] int x,
        [ToolParameter(Description = "Cell z coordinate")] int z)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z)));
    }

    [ReadmeTool("Camera And Screenshots", "Move the camera by a cell offset")]
    [Tool("rimworld/move_camera", Description = "Move the camera by a cell offset")]
    public object MoveCamera(
        [ToolParameter(Description = "Delta x in map cells")] float deltaX,
        [ToolParameter(Description = "Delta z in map cells")] float deltaZ)
    {
        return InvokeAlias(Arguments((nameof(deltaX), deltaX), (nameof(deltaZ), deltaZ)));
    }

    [ReadmeTool("Camera And Screenshots", "Adjust the current camera zoom/root size")]
    [Tool("rimworld/zoom_camera", Description = "Adjust the current camera zoom/root size")]
    public object ZoomCamera([ToolParameter(Description = "Positive values zoom out, negative values zoom in")] float delta)
    {
        return InvokeAlias(Arguments((nameof(delta), delta)));
    }

    [ReadmeTool("Camera And Screenshots", "Set the current camera root size directly")]
    [Tool("rimworld/set_camera_zoom", Description = "Set the current camera root size directly")]
    public object SetCameraZoom([ToolParameter(Description = "Desired camera root size")] float rootSize)
    {
        return InvokeAlias(Arguments((nameof(rootSize), rootSize)));
    }

    [ReadmeTool("Camera And Screenshots", "Frame a comma-separated list of pawns by name and/or stable pawn id so they fit in view")]
    [Tool("rimworld/frame_pawns", Description = "Frame a comma-separated list of pawns by name and/or stable pawn id so they fit in view")]
    public object FramePawns(
        [ToolParameter(Description = "Comma-separated pawn names. If omitted together with pawnIdsCsv, uses the current selection.")] string pawnNamesCsv = null,
        [ToolParameter(Description = "Comma-separated stable pawn ids from rimworld/list_colonists. If omitted together with pawnNamesCsv, uses the current selection.")] string pawnIdsCsv = null)
    {
        return InvokeAlias(Arguments((nameof(pawnNamesCsv), pawnNamesCsv), (nameof(pawnIdsCsv), pawnIdsCsv)));
    }

    [ReadmeTool("Camera And Screenshots", "Frame a requested map-cell rectangle plus optional margin cells at the current camera zoom, or at an explicit root size when provided")]
    [Tool("rimworld/frame_cell_rect", Description = "Frame a requested map-cell rectangle plus optional margin cells at the current camera zoom, or at an explicit root size when provided")]
    public object FrameCellRect(
        [ToolParameter(Description = "South-west cell x coordinate of the requested rectangle. This is the cell with the lowest x and the lowest z")] int x,
        [ToolParameter(Description = "South-west cell z coordinate of the requested rectangle. z grows north")] int z,
        [ToolParameter(Description = "Requested rectangle width in map cells")] int width = 1,
        [ToolParameter(Description = "Requested rectangle height in map cells")] int height = 1,
        [ToolParameter(Description = "Extra margin cells to add around the requested rectangle before framing and cropping")] int paddingCells = 4,
        [ToolParameter(Description = "Optional camera root size to use; omit or pass 0 to preserve the current camera zoom")] float rootSize = 0f)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z), (nameof(width), width), (nameof(height), height), (nameof(paddingCells), paddingCells), (nameof(rootSize), rootSize)));
    }

    [ReadmeTool("Camera And Screenshots", "Center a requested map-cell rectangle plus optional margin cells at the current camera zoom, capture it, crop to the cell bounds, and restore the prior camera immediately after by default")]
    [Tool("rimworld/screenshot_cell_rect", Description = "Center a requested map-cell rectangle plus optional margin cells at the current camera zoom, capture it, crop to the cell bounds, and restore the prior camera immediately after by default")]
    public object ScreenshotCellRect(
        [ToolParameter(Description = "South-west cell x coordinate of the requested rectangle. This is the cell with the lowest x and the lowest z")] int x,
        [ToolParameter(Description = "South-west cell z coordinate of the requested rectangle. z grows north")] int z,
        [ToolParameter(Description = "Requested rectangle width in map cells")] int width = 1,
        [ToolParameter(Description = "Requested rectangle height in map cells")] int height = 1,
        [ToolParameter(Description = "Extra margin cells to add around the requested rectangle before framing and cropping")] int paddingCells = 4,
        [ToolParameter(Description = "Optional screenshot file name without extension")] string fileName = null,
        [ToolParameter(Description = "Include current screen target metadata such as windows and context menus")] bool includeTargets = true,
        [ToolParameter(Description = "Suppress RimWorld's screenshot-taken message during this automated capture")] bool suppressMessage = true,
        [ToolParameter(Description = "True to leave the camera at the framed view after capture instead of restoring it")] bool doNotResetCamera = false,
        [ToolParameter(Description = "Optional camera root size to use; omit or pass 0 to preserve the current camera zoom")] float rootSize = 0f,
        [ToolParameter(Description = OutputDirectoryDescription)] string outputDirectory = null)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z), (nameof(width), width), (nameof(height), height), (nameof(paddingCells), paddingCells), (nameof(fileName), fileName), (nameof(includeTargets), includeTargets), (nameof(suppressMessage), suppressMessage), (nameof(doNotResetCamera), doNotResetCamera), (nameof(rootSize), rootSize), (nameof(outputDirectory), outputDirectory)));
    }

    [ReadmeTool("Camera And Screenshots", "Take an in-game screenshot and optionally crop it to a screen target, UI surface, UI element, or scroll-view region")]
    [Tool("rimworld/take_screenshot", Description = "Take an in-game screenshot and optionally crop it to a screen target, UI surface, UI element, or scroll-view region", ResultDescription = "The saved screenshot path and, when requested, current target metadata describing visible windows, menus, and other screen targets.")]
    public object TakeScreenshot(
        [ToolParameter(Description = "Optional screenshot file name without extension")] string fileName = null,
        [ToolParameter(Description = "Include current screen target metadata such as windows and context menus")] bool includeTargets = true,
        [ToolParameter(Description = "Suppress RimWorld's screenshot-taken message during this automated capture")] bool suppressMessage = true,
        [ToolParameter(Description = "Optional target id from rimworld/get_screen_targets or rimworld/get_ui_layout to crop around, including windows, ui-surface ids, ui-element ids, and scroll_view elements")] string clipTargetId = null,
        [ToolParameter(Description = "Logical screen-pixel padding to include around the clip target")] int clipPadding = 8,
        [ToolParameter(Description = OutputDirectoryDescription)] string outputDirectory = null,
        [ToolParameter(Description = "Optional crop left in logical UI coordinates, origin top-left. Relative to clipTargetId when supplied; otherwise relative to the screen. Supply all four clip coordinates together.")] float? clipX = null,
        [ToolParameter(Description = "Optional crop top in logical UI coordinates, relative to clipTargetId or the screen.")] float? clipY = null,
        [ToolParameter(Description = "Optional crop width in logical UI coordinates; must be positive.")] float? clipWidth = null,
        [ToolParameter(Description = "Optional crop height in logical UI coordinates; must be positive.")] float? clipHeight = null)
    {
        return InvokeAlias(Arguments((nameof(fileName), fileName), (nameof(includeTargets), includeTargets), (nameof(suppressMessage), suppressMessage), (nameof(clipTargetId), clipTargetId), (nameof(clipPadding), clipPadding), (nameof(outputDirectory), outputDirectory), (nameof(clipX), clipX), (nameof(clipY), clipY), (nameof(clipWidth), clipWidth), (nameof(clipHeight), clipHeight)));
    }

    private const string OutputDirectoryDescription = "Optional absolute directory (~/ is expanded) that receives the final PNG instead of RimWorld's screenshot folder, for example the caller's working directory; it is created if missing and an existing file of the same name is replaced";

    [ReadmeTool("Save/Load And Spawning", "List saved RimWorld games and optionally return only saves whose recorded mods are all currently active")]
    [Tool("rimworld/list_saves", Description = "List saved RimWorld games with mod-compatibility details and optionally return only saves whose recorded mods are all currently active")]
    public object ListSaves(
        [ToolParameter(Description = "Return only saves whose recorded mods are all currently active; extra currently active mods are allowed")] bool compatibleOnly = false,
        [ToolParameter(Description = "Zero-based save (newest first) offset for paging; long results return page.nextOffset when the response size budget is reached")] int offset = 0)
    {
        return InvokeAlias(Arguments((nameof(compatibleOnly), compatibleOnly), (nameof(offset), offset)));
    }

    [ReadmeTool("Save/Load And Spawning", "Spawn a thing or a generated pawn on the current map at a target cell")]
    [Tool("rimworld/spawn_thing", Description = "Spawn a thing or a generated pawn on the current map at a target cell. In a multiplayer session, the change runs on every peer. The player must have dev mode in the session",
        ResultDescription = "The spawned thing. A thing made from stuff uses the default stuff of its def, and stuff reports it. A thing that can have a faction, such as a building, belongs to the player, as with the game's own debug spawner. An insect cocoon belongs to the insects. A thing that is larger than one cell must fit in the map, and the target cell is its center cell. A pawn also reports pawnKindDef, faction and factionIsPlayer. If a pawn race does not have exactly one pawn kind, the call fails. pawnKinds then lists the kinds of that race.")]
    public object SpawnThing(
        [ToolParameter(Description = "ThingDef defName to spawn. A pawn race ThingDef or a PawnKindDef defName spawns a generated pawn with the kind's default faction.")] string defName,
        [ToolParameter(Description = "Target cell x coordinate")] int x,
        [ToolParameter(Description = "Target cell z coordinate")] int z,
        [ToolParameter(Description = "Optional stack count. Clamped to the thing's stack limit.")] int stackCount = 1)
    {
        return InvokeAlias(Arguments((nameof(defName), defName), (nameof(x), x), (nameof(z), z), (nameof(stackCount), stackCount)));
    }

    [ReadmeTool("Save/Load And Spawning", "Save the current game to a named save")]
    [Tool("rimworld/save_game", Description = "Save the current game to a named save. In a multiplayer session, the tool saves through the save of the multiplayer mod")]
    public object SaveGame([ToolParameter(Description = "Save name without extension")] string saveName)
    {
        return InvokeAlias(Arguments((nameof(saveName), saveName)));
    }

    [ReadmeTool("Save/Load And Spawning", "Load a named RimWorld save after verifying every recorded mod is active, with an explicit compatibility-check override")]
    [Tool("rimworld/load_game", Description = "Load a named RimWorld save after verifying every recorded mod is active unless ignoreModCompatibility is true. The tool refuses in a multiplayer session")]
    public object LoadGame(
        [ToolParameter(Description = "Save name without extension")] string saveName,
        [ToolParameter(Description = "Load even when recorded mods are missing or compatibility metadata cannot be read")] bool ignoreModCompatibility = false)
    {
        return InvokeAlias(Arguments((nameof(saveName), saveName), (nameof(ignoreModCompatibility), ignoreModCompatibility)));
    }

    [ReadmeTool("Save/Load And Spawning", "Load a named RimWorld save with an explicit compatibility-check override, then wait until the requested readiness level")]
    [Tool("rimworld/load_game_ready", Description = "Load a named RimWorld save after verifying every recorded mod is active unless ignoreModCompatibility is true, then wait until the requested readiness level. The tool refuses in a multiplayer session")]
    public object LoadGameReady(
        [ToolParameter(Description = "Save name without extension")] string saveName,
        [ToolParameter(Description = "Maximum time to wait in milliseconds")] int timeoutMs = 120000,
        [ToolParameter(Description = "Polling interval in milliseconds")] int pollIntervalMs = 50,
        [ToolParameter(Description = "Readiness target: gameData, mapData, currentMap, playable, or visual")] string readiness = AutomationReadiness.DefaultTargetName,
        [ToolParameter(Description = "Pause the game before returning success if it is still running")] bool pauseIfNeeded = false,
        [ToolParameter(Description = "Alias for readiness; useful when callers naturally name the requested readiness target explicitly")] string targetReadiness = null,
        [ToolParameter(Description = "Convenience alias that forces readiness to visual when true")] bool waitForVisualReady = false,
        [ToolParameter(Description = "Load even when recorded mods are missing or compatibility metadata cannot be read")] bool ignoreModCompatibility = false)
    {
        return InvokeAlias(Arguments((nameof(saveName), saveName), (nameof(timeoutMs), timeoutMs), (nameof(pollIntervalMs), pollIntervalMs), (nameof(readiness), readiness), (nameof(pauseIfNeeded), pauseIfNeeded), (nameof(targetReadiness), targetReadiness), (nameof(waitForVisualReady), waitForVisualReady), (nameof(ignoreModCompatibility), ignoreModCompatibility)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Dispatch a live map click at a target pawn or cell and capture the resulting context menu when one remains open")]
    [Tool("rimworld/open_context_menu", Description = "Dispatch a live map click at a target pawn or cell and capture the resulting context menu when one remains open. The tool refuses while the world view is open, because the game would send the input to the world map")]
    public object OpenContextMenu(
        [ToolParameter(Description = "Optional target pawn name on the current map.")] string targetPawnName = null,
        [ToolParameter(Description = "Optional stable target pawn id from rimworld/list_colonists.")] string targetPawnId = null,
        [ToolParameter(Description = "Target cell x coordinate when no pawn name or id is given")] int x = 0,
        [ToolParameter(Description = "Target cell z coordinate when no pawn name or id is given")] int z = 0,
        [ToolParameter(Description = "Compatibility hint. 'vanilla', 'auto', and 'live' are accepted; the tool always routes through the live play-UI click path.")] string mode = "vanilla",
        [ToolParameter(Description = "Mouse button to inject. Supported values are 'left', 'right', and 'middle'.")] string button = "right",
        [ToolParameter(Description = "How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.")] int holdDurationMs = 0,
        [ToolParameter(Description = "Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.")] string modifiers = null)
    {
        return InvokeAlias(Arguments((nameof(targetPawnName), targetPawnName), (nameof(targetPawnId), targetPawnId), (nameof(x), x), (nameof(z), z), (nameof(mode), mode), (nameof(button), button), (nameof(holdDurationMs), holdDurationMs), (nameof(modifiers), modifiers)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Dispatch a live map click interaction for the current pawn selection so vanilla and modded handlers see the same input path as a real click")]
    [Tool("rimworld/right_click_cell", Description = "Dispatch a live map click interaction for the current pawn selection so vanilla and modded handlers see the same input path as a real click. The tool refuses while the world view is open, because the game would send the input to the world map")]
    public object RightClickCell(
        [ToolParameter(Description = "Optional target pawn name on the current map.")] string targetPawnName = null,
        [ToolParameter(Description = "Optional stable target pawn id from rimworld/list_colonists.")] string targetPawnId = null,
        [ToolParameter(Description = "Target cell x coordinate when no pawn name or id is given")] int x = 0,
        [ToolParameter(Description = "Target cell z coordinate when no pawn name or id is given")] int z = 0,
        [ToolParameter(Description = "Mouse button to inject. Supported values are 'left', 'right', and 'middle'.")] string button = "right",
        [ToolParameter(Description = "How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.")] int holdDurationMs = 0,
        [ToolParameter(Description = "Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.")] string modifiers = null)
    {
        return InvokeAlias(Arguments((nameof(targetPawnName), targetPawnName), (nameof(targetPawnId), targetPawnId), (nameof(x), x), (nameof(z), z), (nameof(button), button), (nameof(holdDurationMs), holdDurationMs), (nameof(modifiers), modifiers)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Dispatch a live map click at a current-map cell without requiring OS focus, using left, right, or middle mouse button and reporting before/after selection")]
    [Tool("rimworld/click_cell", Description = "Dispatch a live map click at a current-map cell without requiring OS focus, using left, right, or middle mouse button and reporting before/after selection. The tool refuses while the world view is open, because the game would send the input to the world map")]
    public object ClickCell(
        [ToolParameter(Description = "Target cell x coordinate")] int x = 0,
        [ToolParameter(Description = "Target cell z coordinate")] int z = 0,
        [ToolParameter(Description = "Mouse button to inject. Supported values are 'left', 'right', and 'middle'.")] string button = "left",
        [ToolParameter(Description = "How long to hold the mouse button down before releasing it. Use this for mods that distinguish tap from hold on map clicks.")] int holdDurationMs = 0,
        [ToolParameter(Description = "Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.")] string modifiers = null)
    {
        return InvokeAlias(Arguments((nameof(x), x), (nameof(z), z), (nameof(button), button), (nameof(holdDurationMs), holdDurationMs), (nameof(modifiers), modifiers)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Dispatch a literal live map mouse drag from one current-map cell to another without requiring OS focus, using left, right, or middle mouse button")]
    [Tool("rimworld/drag_cell", Description = "Dispatch a literal live map mouse drag from one current-map cell to another without requiring OS focus, publishing mouse position plus held/down/up button state so vanilla and modded input handlers see the gesture. Left drag can select, right drag can drive drafted formation targets, and middle drag can pan the camera. The tool refuses while the world view is open, because the game would send the input to the world map")]
    public object DragCell(
        [ToolParameter(Description = "Start cell x coordinate")] int fromX = 0,
        [ToolParameter(Description = "Start cell z coordinate")] int fromZ = 0,
        [ToolParameter(Description = "End cell x coordinate")] int toX = 0,
        [ToolParameter(Description = "End cell z coordinate")] int toZ = 0,
        [ToolParameter(Description = "Mouse button to inject. Supported values are 'left', 'right', and 'middle'. The gesture is not translated into a fake action; RimWorld and mods receive the real synthetic mouse button state.")] string button = "left",
        [ToolParameter(Description = "How long to hold the drag at the end cell before releasing it. Use this for mods that distinguish tap from hold on map drags.")] int holdDurationMs = 0,
        [ToolParameter(Description = "Optional comma-, space-, or plus-separated event modifiers such as 'shift', 'ctrl', 'alt', or 'command'.")] string modifiers = null)
    {
        return InvokeAlias(Arguments((nameof(fromX), fromX), (nameof(fromZ), fromZ), (nameof(toX), toX), (nameof(toZ), toZ), (nameof(button), button), (nameof(holdDurationMs), holdDurationMs), (nameof(modifiers), modifiers)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Get the options of the open context menu: one opened by a bridge map click, or any pop-up option menu RimWorld itself opened, such as gizmo, crop or material pickers")]
    [Tool("rimworld/get_context_menu_options", Description = "Get the options of the open context menu: one opened by a bridge map click, or any pop-up option menu RimWorld itself opened, such as gizmo, crop or material pickers")]
    public object GetContextMenuOptions()
    {
        return InvokeAlias();
    }

    [ReadmeTool("Context Menus And Map Interaction", "Execute an option of the open context menu or pop-up option menu by index or label")]
    [Tool("rimworld/execute_context_menu_option", Description = "Execute an option of the open context menu or pop-up option menu by index or label")]
    public object ExecuteContextMenuOption(
        [ToolParameter(Description = "1-based option index. Use -1 to resolve by label instead.")] int optionIndex = -1,
        [ToolParameter(Description = "Exact or partial menu label to execute when optionIndex is -1")] string label = null)
    {
        return InvokeAlias(Arguments((nameof(optionIndex), optionIndex), (nameof(label), label)));
    }

    [ReadmeTool("Context Menus And Map Interaction", "Close the currently opened debug context menu")]
    [Tool("rimworld/close_context_menu", Description = "Close the currently opened debug context menu")]
    public object CloseContextMenu()
    {
        return InvokeAlias();
    }

    private static object InvokeAlias(Dictionary<string, object> arguments = null, [CallerMemberName] string memberName = null)
    {
        return LegacyToolExecution.InvokeAlias(memberName, arguments);
    }

    private static Dictionary<string, object> Arguments(params (string Name, object Value)[] arguments)
    {
        var result = new Dictionary<string, object>(arguments.Length, System.StringComparer.Ordinal);
        foreach (var argument in arguments)
            result[argument.Name] = argument.Value;

        return result;
    }
}
