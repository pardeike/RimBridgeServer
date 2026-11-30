using System.Collections.Generic;

namespace RimBridgeServer;

// Tools that a multiplayer session cannot route. Every other tool runs in a session: the multiplayer mod syncs its
// game calls, or the tool uses RimBridgeClock, RimBridgeSyncedActions or the adapter.
internal static class MultiplayerToolPolicy
{
    private static readonly HashSet<string> LoadTools =
    [
        "rimworld/load_game",
        "rimworld/load_game_ready",
        "rimworld/start_debug_game",
        "rimworld/start_debug_game_ready"
    ];

    // These tools run debug code. A multiplayer server drops debug commands from a player without dev mode.
    private static readonly HashSet<string> DevModeTools =
    [
        "rimworld/execute_debug_action",
        "rimworld/set_debug_setting",
        "rimworld/set_god_mode",
        "rimworld/spawn_thing"
    ];

    // Returns a failure result for a tool that must not run now, else null.
    public static object Refusal(string toolName, IDictionary<string, object> arguments)
    {
        var adapter = RimBridgeMultiplayer.Adapter;
        if (adapter == null || !adapter.InSession)
            return null;

        if (LoadTools.Contains(toolName))
            return Failure(adapter, $"{toolName} cannot run in a {adapter.Name} session. A session loads a game through its own host and join flow. Leave the session first with rimworld/go_to_main_menu.");
        if (DevModeTools.Contains(toolName) && !adapter.CanUseDevMode)
            return Failure(adapter, $"{adapter.Name} does not give this player dev mode, so the server would drop {toolName}. The host can allow dev mode in the session settings.");
        return null;
    }

    private static object Failure(IMultiplayerAdapter adapter, string message)
    {
        return new { success = false, multiplayer = adapter.Name, message };
    }
}
