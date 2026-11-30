using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Verse;

namespace RimBridgeServer;

// Adapter for the Multiplayer mod by rwmt (packageId rwmt.multiplayer), bound by reflection as in TotalFog, so the
// bridge has no dependency on it. It records the commands that this peer sends and the commands of this peer that
// the game runs. The server keeps a command's type, map and data, so the same bytes identify it.
//
// Multiplayer's loader mod loads Multiplayer.dll in its own Mod constructor, after the bridge's Mod constructor.
// So create the adapter only after all Mod constructors ran. Resolve no Multiplayer type in a static initializer.
internal sealed class RwmtMultiplayerAdapter : IMultiplayerAdapter
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private const int MaxPendingAgeMs = 60000;

    private sealed class SentCommand
    {
        public long Sequence;
        public int Type;
        public int MapId;
        public byte[] Data;
        public DateTime SentAtUtc;
    }

    private static readonly object Sync = new();
    private static readonly List<SentCommand> Pending = [];
    private static long _sentSequence;

    private readonly Type ApiType = AccessTools.TypeByName("Multiplayer.API.MP");
    private readonly Type ClientType = AccessTools.TypeByName("Multiplayer.Client.Multiplayer");
    private readonly Type CommandTypeEnum = AccessTools.TypeByName("Multiplayer.Common.CommandType");
    private readonly Type ExtensionsType = AccessTools.TypeByName("Multiplayer.Client.Extensions");

    // Bound by the adapter that patched the command methods. RecordExecuted runs in Multiplayer's command loop.
    private static FieldInfo SessionField;
    private static FieldInfo SessionPlayerIdField;
    private static FieldInfo CommandTypeField;
    private static FieldInfo CommandMapIdField;
    private static FieldInfo CommandPlayerIdField;
    private static FieldInfo CommandDataField;

    private RwmtMultiplayerAdapter()
    {
    }

    public static IMultiplayerAdapter TryCreate()
    {
        try
        {
            var adapter = new RwmtMultiplayerAdapter();
            if (adapter.ApiType == null || adapter.ClientType == null || AccessTools.Field(adapter.ApiType, "enabled")?.GetValue(null) is not true)
                return null;

            adapter.PatchCommandMethods();
            return adapter;
        }
        catch (Exception ex)
        {
            Log.Warning($"[RimBridge] Multiplayer is present, but the bridge cannot bind to it: {ex.Message}");
            return null;
        }
    }

    private void PatchCommandMethods()
    {
        var scheduledCommandType = AccessTools.TypeByName("Multiplayer.Common.ScheduledCommand")
            ?? throw new MissingMemberException("Multiplayer.Common.ScheduledCommand");
        SessionField = AccessTools.Field(ClientType, "session");
        SessionPlayerIdField = SessionField == null ? null : AccessTools.Field(SessionField.FieldType, "playerId");
        CommandTypeField = AccessTools.Field(scheduledCommandType, "type");
        CommandMapIdField = AccessTools.Field(scheduledCommandType, "mapId");
        CommandPlayerIdField = AccessTools.Field(scheduledCommandType, "playerId");
        CommandDataField = AccessTools.Field(scheduledCommandType, "data");

        // Extensions.SendCommand(ConnectionBase, CommandType, int, byte[]). The params overload calls this one.
        var send = SendCommandMethod(typeof(byte[])) ?? throw new MissingMethodException("Multiplayer.Client.Extensions", "SendCommand");
        var harmony = new Harmony("pardeike.rimbridgeserver.multiplayer");
        harmony.Patch(send, postfix: new HarmonyMethod(typeof(RwmtMultiplayerAdapter), nameof(SendCommandPostfix)));
        foreach (var typeName in new[] { "Multiplayer.Client.AsyncTimeComp", "Multiplayer.Client.AsyncTime.AsyncWorldTimeComp" })
        {
            var execute = AccessTools.Method(AccessTools.TypeByName(typeName), "ExecuteCmd", [scheduledCommandType])
                ?? throw new MissingMethodException(typeName, "ExecuteCmd");
            // A finalizer also runs when the command throws. The command is no longer pending then either.
            harmony.Patch(execute, finalizer: new HarmonyMethod(typeof(RwmtMultiplayerAdapter), nameof(ExecuteCommandFinalizer)));
        }
    }

    private MethodInfo SendCommandMethod(Type dataType)
    {
        return ExtensionsType?
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "SendCommand"
                && method.GetParameters() is { Length: 4 } parameters
                && parameters[3].ParameterType == dataType);
    }

    private static void SendCommandPostfix(object[] __args) => RecordSent(__args[1], (int)__args[2], __args[3] as byte[]);

    private static void ExecuteCommandFinalizer(object[] __args) => RecordExecuted(__args[0]);

    public string Name => "Multiplayer";

    public bool InSession => ApiBool("IsInMultiplayer");

    public bool InInterface => InSession && ApiBool("InInterface");

    public bool CanUseDevMode => ApiBool("CanUseDevMode");

    public bool ExecutingOwnCommand => ApiBool("IsExecutingSyncCommandIssuedBySelf");

    public long SentSequence
    {
        get
        {
            lock (Sync)
                return _sentSequence;
        }
    }

    public int WaitForOwnCommands(long since, int timeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        lock (Sync)
        {
            while (true)
            {
                var pending = Pending.Count(sent => sent.Sequence > since);
                // The game runs commands on the main thread, so a wait there could never end.
                if (pending == 0 || RimBridgeMainThread.IsMainThread)
                    return pending;

                var remainingMs = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                if (remainingMs <= 0)
                    return pending;

                Monitor.Wait(Sync, Math.Min(remainingMs, 100));
            }
        }
    }

    public void RegisterSyncMethods(IReadOnlyList<(MethodInfo Method, bool DebugOnly)> methods)
    {
        var register = AccessTools.Method(ApiType, "RegisterSyncMethod", [typeof(MethodInfo), AccessTools.TypeByName("Multiplayer.API.SyncType").MakeArrayType()])
            ?? throw new MissingMethodException("Multiplayer.API.MP", "RegisterSyncMethod");
        var setDebugOnly = AccessTools.TypeByName("Multiplayer.API.ISyncMethod")?.GetMethod("SetDebugOnly")
            ?? throw new MissingMethodException("Multiplayer.API.ISyncMethod", "SetDebugOnly");
        foreach (var (method, debugOnly) in methods)
        {
            var handle = register.Invoke(null, [method, null]);
            if (debugOnly)
                setDebugOnly.Invoke(handle, null);
        }
    }

    public RimBridgeClockState ReadClock()
    {
        var tickable = CurrentTickable();
        if (tickable == null)
            return default;

        var speed = (TimeSpeed)Get(tickable, "DesiredTimeSpeed");
        var rate = AccessTools.Method(tickable.GetType(), "TickRateMultiplier", [typeof(TimeSpeed)])?.Invoke(tickable, [speed]) as float? ?? 1f;
        var ticks = Get(tickable, "mapTicks") ?? Get(tickable, "worldTicks");
        return new RimBridgeClockState(
            available: true,
            speed,
            paused: speed == TimeSpeed.Paused || rate <= 0f,
            forcePaused: speed != TimeSpeed.Paused && rate <= 0f,
            ticks: ticks is int value ? value : 0);
    }

    public string RequestTimeSpeed(TimeSpeed speed)
    {
        var tickable = CurrentTickable();
        if (tickable == null)
            return "Multiplayer has no clock for the current view.";

        // Under lowest-wins voting, the game's time controls send a vote. The slowest vote of all players wins.
        if (Get(GameComp(), "IsLowestWins") is true)
        {
            var sendParams = SendCommandMethod(typeof(object[]));
            if (sendParams == null || CommandTypeEnum == null)
                return "Multiplayer has no time vote command.";

            sendParams.Invoke(null, [Get(null, "Client", ClientType), Enum.Parse(CommandTypeEnum, "TimeSpeedVote"), -1, new object[] { (byte)speed, Get(tickable, "TickableId") }]);
            return null;
        }

        var send = AccessTools.Method(AccessTools.TypeByName("Multiplayer.Client.AsyncTime.MpTimeControls"), "SendTimeChange");
        if (send == null)
            return "Multiplayer has no time change command.";

        send.Invoke(null, [tickable, speed]);
        return null;
    }

    public void NotifyGodMode(bool enabled)
    {
        var gameComp = GameComp();
        var playerId = SessionField?.GetValue(null) is { } session ? SessionPlayerIdField?.GetValue(session) : null;
        if (gameComp != null && playerId != null)
            AccessTools.Method(gameComp.GetType(), "SetGodMode")?.Invoke(gameComp, [playerId, enabled]);
    }

    public string Leave()
    {
        var stop = AccessTools.Method(ClientType, "StopMultiplayerAndClearAllWindows", Type.EmptyTypes);
        if (stop == null)
            return "Multiplayer has no session cleanup method.";

        stop.Invoke(null, null);
        return null;
    }

    public (string Path, string Error) Save(string saveName)
    {
        var save = AccessTools.Method(AccessTools.TypeByName("Multiplayer.Client.Autosaving"), "SaveGameToFile_Overwrite", [typeof(string), typeof(bool)]);
        if (save == null || Get(null, "ReplaysDir", ClientType) is not string directory)
            return (null, "Multiplayer has no save method.");

        save.Invoke(null, [saveName, false]);
        var file = new FileInfo(Path.Combine(directory, saveName + ".zip"));
        return file.Exists && file.Length > 0 ? (file.FullName, null) : (file.FullName, "Multiplayer wrote no save file.");
    }

    internal static void RecordSent(object type, int mapId, byte[] data)
    {
        lock (Sync)
        {
            var oldest = DateTime.UtcNow.AddMilliseconds(-MaxPendingAgeMs);
            Pending.RemoveAll(sent => sent.SentAtUtc < oldest);
            Pending.Add(new SentCommand
            {
                Sequence = ++_sentSequence,
                Type = Convert.ToInt32(type),
                MapId = mapId,
                Data = data,
                SentAtUtc = DateTime.UtcNow
            });
        }
    }

    internal static void RecordExecuted(object command)
    {
        if (command == null || CommandPlayerIdField == null || SessionPlayerIdField == null)
            return;

        var session = SessionField.GetValue(null);
        if (session == null || !Equals(CommandPlayerIdField.GetValue(command), SessionPlayerIdField.GetValue(session)))
            return;

        var type = Convert.ToInt32(CommandTypeField.GetValue(command));
        var mapId = (int)CommandMapIdField.GetValue(command);
        var data = CommandDataField.GetValue(command) as byte[];
        lock (Sync)
        {
            // The commands of one peer run in the order it sends them. If the bytes differ, take the oldest command
            // of the same type and map.
            var match = Pending.FirstOrDefault(sent => sent.Type == type && sent.MapId == mapId && SameBytes(sent.Data, data))
                ?? Pending.FirstOrDefault(sent => sent.Type == type && sent.MapId == mapId);
            if (match == null)
                return;

            Pending.Remove(match);
            Monitor.PulseAll(Sync);
        }
    }

    private bool ApiBool(string property)
    {
        try
        {
            return AccessTools.PropertyGetter(ApiType, property)?.Invoke(null, null) is true;
        }
        catch
        {
            return false;
        }
    }

    // TimeControlPatch.Tickable is the clock that the game's time controls change: the world clock, or the current
    // map's clock under asynchronous time.
    private static object CurrentTickable()
    {
        return Get(null, "Tickable", AccessTools.TypeByName("Multiplayer.Client.AsyncTime.TimeControlPatch"));
    }

    private object GameComp()
    {
        return Get(null, "GameComp", ClientType);
    }

    private static object Get(object target, string name, Type staticType = null)
    {
        var type = staticType ?? target?.GetType();
        if (type == null)
            return null;

        var field = type.GetField(name, All);
        if (field != null)
            return field.GetValue(target);

        return type.GetProperty(name, All)?.GetValue(target, null);
    }

    private static bool SameBytes(byte[] left, byte[] right)
    {
        if (left == null || right == null)
            return left == right;
        return left.AsSpan().SequenceEqual(right);
    }
}
