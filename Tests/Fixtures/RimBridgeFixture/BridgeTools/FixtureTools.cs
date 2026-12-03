using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RimBridgeFixture.Missing;
using RimBridgeServer.Sdk;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimBridgeFixture.BridgeTools;

public sealed class FixtureRequest
{
    public string Name { get; set; }

    public int Count { get; set; }
}

public sealed class FixtureTools
{
    [Tool("fixture/echo_names", Description = "Return the count and the joined text of a string array")]
    public static object EchoNames([ToolParameter(Description = "Names")] string[] names)
    {
        return new { count = names?.Length ?? 0, joined = string.Join(",", names ?? []) };
    }

    [Tool("fixture/sum_numbers", Description = "Return the sum of a list of numbers")]
    public static object SumNumbers([ToolParameter(Description = "Numbers")] List<int> numbers)
    {
        return new { sum = numbers?.Sum() ?? 0, count = numbers?.Count ?? 0 };
    }

    [Tool("fixture/echo_request", Description = "Return the fields of a request object")]
    public static object EchoRequest([ToolParameter(Description = "A request with Name and Count")] FixtureRequest request)
    {
        return new { name = request?.Name, count = request?.Count ?? 0 };
    }

    [Tool("fixture/list_result", Description = "Return a list of numbers")]
    public static List<int> ListResult() => [1, 2, 3];

    [Tool("fixture/array_result", Description = "Return an array of strings")]
    public static string[] ArrayResult() => ["x", "y"];

    [Tool("fixture/dictionary_result", Description = "Return a dictionary of numbers")]
    public static Dictionary<string, int> DictionaryResult() => new() { ["a"] = 1, ["b"] = 2 };

    [Tool("fixture/frame_gap", Description = "Read the frame count before and after one NextFrameAsync")]
    public static async Task<object> FrameGap(IRimBridgeContext context)
    {
        var before = await context.MainThread.InvokeAsync(() => Time.frameCount);
        await context.Game.NextFrameAsync();
        var after = await context.MainThread.InvokeAsync(() => Time.frameCount);
        return new { before, after };
    }

    [Tool("fixture/wait_forever", Description = "Wait until the call is cancelled")]
    public static async Task<object> WaitForever(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new { finished = true };
    }

    [Tool("fixture/call_wait_forever", Description = "Call fixture/wait_forever through the SDK with a short timeout")]
    public static async Task<object> CallWaitForever(IRimBridgeContext context)
    {
        var started = DateTime.UtcNow;
        var result = await context.Tools.CallAsync("fixture/wait_forever", null, new RimBridgeToolCallOptions { TimeoutMs = 300 });
        return new
        {
            innerSuccess = result.Success,
            innerStatus = result.Status,
            innerErrorCode = result.Error?.Code,
            elapsedMs = (int)(DateTime.UtcNow - started).TotalMilliseconds
        };
    }

    [Tool("fixture/settings_state", Description = "Read the fixture mod's settings as the mod holds them")]
    public static object SettingsState()
    {
        var mod = FixtureMod.Instance;
        var current = mod?.GetSettings<FixtureSettings>();
        return new
        {
            staticCounter = FixtureMod.Settings?.counter,
            label = FixtureMod.Settings?.label,
            currentCounter = current?.counter,
            sameObject = ReferenceEquals(FixtureMod.Settings, current)
        };
    }

    [Tool("fixture/queue_letter", Description = "Queue a letter that arrives after delayTicks game ticks")]
    public static object QueueLetter([ToolParameter(Description = "Game ticks until the letter arrives")] int delayTicks)
    {
        var letter = LetterMaker.MakeLetter("RimBridge fixture letter", "A letter from the live test fixture.", LetterDefOf.NeutralEvent);
        Find.LetterStack.ReceiveLetter(letter, null, delayTicks);
        return new { arrivalTick = letter.arrivalTick, letterId = letter.GetUniqueLoadID() };
    }

    private static string _chosenTile;

    [Tool("fixture/start_tile_picker", Description = "Open the world view and start a tile picker that accepts any tile")]
    public static object StartTilePicker()
    {
        _chosenTile = null;
        CameraJumper.TryShowWorld();
        Find.TilePicker.StartTargeting_NewTemp(_ => true, tile => _chosenTile = tile.ToString(), null, null, true, null, "RimBridge fixture tile", false, false, false, true, true, "Choose a tile.");
        return new { active = Find.TilePicker.Active };
    }

    [Tool("fixture/tile_picker_result", Description = "Read the tile that the fixture tile picker got")]
    public static object TilePickerResult()
    {
        return new { chosenTile = _chosenTile, active = Find.TilePicker.Active };
    }

    [Tool("fixture/open_widget_window", Description = "Reset the widget state and open the fixture widget window")]
    public static object OpenWidgetWindow()
    {
        Find.WindowStack.TryRemove(typeof(Dialog_FixtureWidgets), doCloseSound: false);
        FixtureWidgetState.Reset();
        var window = new Dialog_FixtureWidgets();
        Find.WindowStack.Add(window);
        return new { windowId = window.ID, type = typeof(Dialog_FixtureWidgets).FullName };
    }

    [Tool("fixture/close_widget_window", Description = "Close the fixture widget window")]
    public static object CloseWidgetWindow()
    {
        return new { closed = Find.WindowStack.TryRemove(typeof(Dialog_FixtureWidgets), doCloseSound: false) };
    }

    [Tool("fixture/widget_state", Description = "Read what the player did in the fixture widget window")]
    public static object WidgetState()
    {
        return new
        {
            tab = FixtureWidgetState.Tab,
            plainClicks = FixtureWidgetState.PlainClicks,
            plainButton = FixtureWidgetState.PlainButton,
            plainMultiplier = FixtureWidgetState.PlainMultiplier,
            subtleClicks = FixtureWidgetState.SubtleClicks,
            rowClicks = FixtureWidgetState.RowClicks,
            rowRightClicks = FixtureWidgetState.RowRightClicks,
            quantity = FixtureWidgetState.Quantity,
            choice = FixtureWidgetState.Choice,
            slider = FixtureWidgetState.Slider,
            listingSlider = FixtureWidgetState.ListingSlider,
            area = FixtureWidgetState.Area,
            field = FixtureWidgetState.Field,
            namedField = FixtureWidgetState.NamedField,
            repeatedField = FixtureWidgetState.RepeatedField,
            customClicks = FixtureWidgetState.CustomClicks,
            customButton = FixtureWidgetState.CustomButton,
            customShift = FixtureWidgetState.CustomShift,
            keyPresses = FixtureWidgetState.KeyPresses,
            lastItem = FixtureWidgetState.LastItem,
            disabledClicks = FixtureWidgetState.DisabledClicks,
            checkbox = FixtureWidgetState.Checkbox,
            draws = FixtureWidgetState.Draws
        };
    }

    // The parameter type lives in RimBridgeFixture.Missing.dll, which the deploy script does not install.
    [Tool("fixture/uses_missing_type", Description = "A tool whose parameter type cannot load")]
    public static object UsesMissingType([ToolParameter(Description = "A value of a type from a missing assembly")] MissingType value)
    {
        return new { name = value?.Name };
    }
}
