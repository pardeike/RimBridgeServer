using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimBridgeServer;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class BridgeSyncMethodAttribute(bool debugOnly = false) : Attribute
{
    // A debug-only method runs in a session only for a player who may use dev mode.
    public bool DebugOnly { get; } = debugOnly;
}

// Game changes that the bridge makes itself, where no vanilla method syncs the change. A multiplayer adapter registers
// these methods at startup. A call in a session then runs on every peer, at the same tick. Without a session, a call
// runs at once. Parameters must be types that a multiplayer mod can send, such as defs, maps, areas and numbers.
// NoInlining keeps callers on the method body that the multiplayer mod patches.
internal static class RimBridgeSyncedActions
{
    private static readonly Dictionary<int, object> Results = [];
    private static int _lastRequestId;

    // A method that makes a result takes a request id and stores the result for the peer that called it.
    public static int NewRequestId() => Interlocked.Increment(ref _lastRequestId);

    public static bool TryTakeResult(int requestId, out object result)
    {
        lock (Results)
        {
            if (!Results.TryGetValue(requestId, out result))
                return false;

            Results.Remove(requestId);
            return true;
        }
    }

    private static void StoreResult(int requestId, object result)
    {
        // Every peer runs the method, but only the peer that called it reads the result.
        var adapter = RimBridgeMultiplayer.Adapter;
        if (adapter != null && adapter.InSession && !adapter.ExecutingOwnCommand)
            return;

        lock (Results)
            Results[requestId] = result;
    }

    // As the game's own debug spawner does, a thing made from stuff gets a material and a building gets the player's
    // faction. Without a material, MakeThing logs an error. Without a faction, colonists do not use the building.
    [BridgeSyncMethod(debugOnly: true)]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void SpawnThing(Map map, ThingDef def, IntVec3 cell, int stackCount, int requestId)
    {
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        if (thing.def.stackLimit > 1)
            thing.stackCount = Mathf.Clamp(stackCount, 1, thing.def.stackLimit);
        if (thing.def.CanHaveFaction)
            thing.SetFaction(thing.def.building?.isInsectCocoon == true ? Faction.OfInsects : Faction.OfPlayerSilentFail);

        StoreResult(requestId, GenSpawn.Spawn(thing, cell, map, WipeMode.Vanish));
    }

    // Generate the pawn the way RimWorld's "Spawn pawn" debug action does: the kind's default faction, then the debug
    // spawner's lord setup.
    private static readonly MethodInfo DebugPostPawnSpawn = AccessTools.Method("Verse.DebugToolsSpawning:PostPawnSpawn", [typeof(Pawn)]);

    [BridgeSyncMethod(debugOnly: true)]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void SpawnPawn(Map map, PawnKindDef kind, IntVec3 cell, int requestId)
    {
        var pawn = PawnGenerator.GeneratePawn(kind, FactionUtility.DefaultFactionFrom(kind.defaultFactionDef), map.Tile);
        GenSpawn.Spawn(pawn, cell, map);
        DebugPostPawnSpawn?.Invoke(null, [pawn]);
        StoreResult(requestId, pawn);
    }

    [BridgeSyncMethod]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ClearArea(Area area)
    {
        area?.Clear();
    }
}
