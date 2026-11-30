using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace RimBridgeServer;

// The bridge's view of a multiplayer mod. An adapter connects one mod. Without a supported mod, the adapter is null
// and every tool runs as in single player.
//
// A lockstep multiplayer mod turns calls from interface code into commands. Interface code is main-thread code outside
// a tick, a command and a long event, which includes the bridge's Root.Update work. The original call then does
// nothing. The game runs the command some frames later, on every peer. A tool therefore waits for its own commands
// before it checks a result, and a change that no vanilla method syncs goes through RimBridgeSyncedActions.
internal interface IMultiplayerAdapter
{
    string Name { get; }

    bool InSession { get; }

    // True when a call that the mod syncs becomes a command now.
    bool InInterface { get; }

    bool CanUseDevMode { get; }

    // True while the game runs a command that this peer sent.
    bool ExecutingOwnCommand { get; }

    long SentSequence { get; }

    // Waits until the game ran every command that this peer sent after sequence `since`. Returns the number of those
    // commands that did not run within the timeout.
    int WaitForOwnCommands(long since, int timeoutMs);

    // Registers methods that must run on every peer. Every peer must register the same methods in the same order.
    void RegisterSyncMethods(IReadOnlyList<(MethodInfo Method, bool DebugOnly)> methods);

    RimBridgeClockState ReadClock();

    // Returns null when the request was sent, else the reason why not.
    string RequestTimeSpeed(TimeSpeed speed);

    void NotifyGodMode(bool enabled);

    // Ends the session through the mod's own cleanup. Returns null on success.
    string Leave();

    // Saves through the mod's own save. Returns the file or the reason for a failure.
    (string Path, string Error) Save(string saveName);
}

internal readonly struct RimBridgeClockState(bool available, TimeSpeed speed, bool paused, bool forcePaused, int ticks)
{
    public bool Available { get; } = available;

    public TimeSpeed Speed { get; } = speed;

    // True when the clock does not run: a paused speed or a forced pause.
    public bool Paused { get; } = paused;

    // True when the speed is not paused but something else stops the clock, for example a window or a trade.
    public bool ForcePaused { get; } = forcePaused;

    public int Ticks { get; } = ticks;
}

internal static class RimBridgeMultiplayer
{
    public const int DefaultSettleTimeoutMs = 5000;

    // Null until Initialize runs, and null without a supported multiplayer mod.
    public static IMultiplayerAdapter Adapter { get; private set; }

    public static bool InSession => Adapter?.InSession == true;

    public static long SentSequence => Adapter?.SentSequence ?? 0;

    public static int WaitForOwnCommands(long since, int timeoutMs = DefaultSettleTimeoutMs)
    {
        return Adapter?.WaitForOwnCommands(since, timeoutMs) ?? 0;
    }

    // A tool returns this for a result that must see the effect of its commands. Without a session, the check runs
    // at once. In a session, the bridge runs it after the commands of the call ran, or with settled false after the
    // timeout.
    public static object Settle(Func<bool, object> complete)
    {
        return InSession ? new MultiplayerDeferredResult(complete) : complete(true);
    }

    public static string PendingMessage(string action)
    {
        return $"{Adapter?.Name ?? "Multiplayer"} did not run {action} within {DefaultSettleTimeoutMs} ms. The server can drop a command, for example a debug command from a player without dev mode. Read the game state before you send the call again.";
    }

    // Runs after all Mod constructors, when every mod assembly is loaded. Add an adapter here to support another
    // multiplayer mod. The first adapter whose mod is active wins.
    public static void Initialize()
    {
        var adapter = Adapter = RwmtMultiplayerAdapter.TryCreate();
        if (adapter == null)
            return;

        var methods = typeof(RimBridgeSyncedActions)
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Select(method => (Method: method, Attribute: method.GetCustomAttribute<BridgeSyncMethodAttribute>()))
            .Where(entry => entry.Attribute != null)
            .OrderBy(entry => entry.Method.Name, StringComparer.Ordinal)
            .Select(entry => (entry.Method, entry.Attribute.DebugOnly))
            .ToList();
        try
        {
            adapter.RegisterSyncMethods(methods);
        }
        catch (Exception ex)
        {
            Log.Error($"[RimBridge] Could not register sync methods with {adapter.Name}: {ex}");
        }
    }
}

internal sealed class MultiplayerDeferredResult(Func<bool, object> complete)
{
    public Func<bool, object> Complete { get; } = complete;
}

// Multiplayer mods register sync methods at startup, so that every peer has the same handlers in the same order.
[StaticConstructorOnStartup]
internal static class RimBridgeMultiplayerStartup
{
    static RimBridgeMultiplayerStartup()
    {
        RimBridgeMultiplayer.Initialize();
    }
}
