using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace RimBridgeServer.LiveSmoke;

internal static partial class SmokeScenarioCatalog
{
    public const string UiWidgetFixtureScenarioName = "ui-widget-fixture";
    public const string UiWindowSweepScenarioName = "ui-window-sweep";
    private const string FixtureWidgetWindowType = "RimBridgeFixture.Dialog_FixtureWidgets";

    private static IEnumerable<KeyValuePair<string, SmokeScenarioDefinition>> UiScenarios()
    {
        yield return new(UiWidgetFixtureScenarioName, new SmokeScenarioDefinition
        {
            Name = UiWidgetFixtureScenarioName,
            Description = "Needs the test fixture. Open the fixture widget window and drive each control through the UI tools: tabs, subtle buttons and a row that click through an unlabelled invisible button, right clicks and modifier keys, a dropdown, two sliders, typed text in a text field, two text fields with one control name and a text area, a control that reads Event.current itself, a key handler in the window contents, a scroll list whose clipped rows refuse a click, a disabled button and a checkbox. Verify each result in the fixture state.",
            RunAsync = RunUiWidgetFixtureAsync
        });
        yield return new(UiWindowSweepScenarioName, new SmokeScenarioDefinition
        {
            Name = UiWindowSweepScenarioName,
            Description = "Open each main tab, each inspect tab of a colonist and the options dialog. Verify that rimworld/get_ui_layout captures each one and that most of its actionable elements have a label or an icon. Note the counts of each surface.",
            RunAsync = RunUiWindowSweepAsync
        });
    }

    private static async Task RunUiWidgetFixtureAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("ui_widgets.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"ui_widgets.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        var opened = await context.CallGameToolAsync(Step("open"), "fixture/open_widget_window", new { }, cancellationToken);
        if (!opened.Success)
        {
            context.Note($"The test fixture is not installed, so the widget checks did not run: {opened.Message}");
            return;
        }

        try
        {
            string? surfaceId = null;
            async Task<List<JsonNode?>> ElementsAsync(string step)
            {
                var elements = new List<JsonNode?>();
                int? offset = 0;
                while (offset.HasValue)
                {
                    object arguments = surfaceId == null ? new { offset = offset.Value } : new { surfaceId, offset = offset.Value };
                    var layout = await CallAsync(step, "rimworld/get_ui_layout", arguments, "Reading the fixture window layout");
                    var surface = JsonNodeHelpers.ReadArray(layout, "surfaces").FirstOrDefault(item => JsonNodeHelpers.ReadString(item, "type") == FixtureWidgetWindowType)
                        ?? throw new InvalidOperationException($"rimworld/get_ui_layout must list the fixture window: {layout?.ToJsonString()}");
                    surfaceId ??= ReadRequiredString(surface, "surfaceTargetId");
                    elements.AddRange(JsonNodeHelpers.ReadArray(surface, "elements"));
                    var next = JsonNodeHelpers.ReadDouble(layout, "page", "nextOffset");
                    offset = next.HasValue ? (int)next.Value : null;
                }

                return elements;
            }

            static JsonNode Find(List<JsonNode?> elements, Func<JsonNode, bool> match, string description)
            {
                return elements.FirstOrDefault(element => element != null && match(element))
                    ?? throw new InvalidOperationException($"The fixture window layout has no {description}: {string.Join(", ", elements.Select(element => $"{JsonNodeHelpers.ReadString(element, "kind")}:{JsonNodeHelpers.ReadString(element, "label")}"))}");
            }

            static JsonNode Button(List<JsonNode?> elements, string label)
            {
                return Find(elements, element => JsonNodeHelpers.ReadBoolean(element, "actionable") == true && JsonNodeHelpers.ReadString(element, "label") == label, $"actionable element '{label}'");
            }

            async Task<JsonNode?> StateAsync() => await CallAsync("state", "fixture/widget_state", new { }, "Reading the fixture widget state");

            void Expect(JsonNode? state, string field, string expected, string action)
            {
                var actual = JsonNodeHelpers.GetPath(state, field)?.ToString();
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                    throw new InvalidOperationException($"{action} must set {field} to {expected}, not {actual ?? "null"}: {state?.ToJsonString()}");
            }

            var elements = await ElementsAsync("layout");

            // TabDrawer draws unlabelled invisible buttons and then the tab labels. The layout takes the label inside.
            var beta = Button(elements, "Beta");
            if (JsonNodeHelpers.ReadBoolean(beta, "labelInferred") != true)
                throw new InvalidOperationException($"The Beta tab must report its label as inferred: {beta.ToJsonString()}");
            await CallAsync("tab", "rimworld/click_ui_target", new { targetId = ReadRequiredString(beta, "targetId") }, "Clicking the Beta tab");
            Expect(await StateAsync(), "tab", "1", "Clicking the Beta tab");

            // The code after the button reads Event.current.button and the modifier keys.
            elements = await ElementsAsync("layout_plain");
            await CallAsync("plain", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Plain button"), "targetId"), button = "right", modifiers = "shift" }, "Right-clicking the plain button with shift");
            var state = await StateAsync();
            Expect(state, "plainClicks", "1", "A right click with shift");
            Expect(state, "plainButton", "1", "A right click with shift");
            // The default key bindings use ctrl for 10x and shift for 100x steps.
            Expect(state, "plainMultiplier", "100", "A right click with shift");

            await CallAsync("subtle", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Subtle button"), "targetId") }, "Clicking the subtle button");
            Expect(await StateAsync(), "subtleClicks", "1", "Clicking the subtle button");

            var row = ReadRequiredString(Button(elements, "Row label"), "targetId");
            await CallAsync("row_right", "rimworld/click_ui_target", new { targetId = row, button = "right" }, "Right-clicking the row");
            await CallAsync("row_left", "rimworld/click_ui_target", new { targetId = row }, "Clicking the row");
            state = await StateAsync();
            Expect(state, "rowRightClicks", "1", "Right-clicking the row");
            Expect(state, "rowClicks", "1", "Clicking the row");

            await CallAsync("add", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Add"), "targetId"), modifiers = "ctrl" }, "Clicking Add with ctrl");
            Expect(await StateAsync(), "quantity", "10", "Clicking Add with ctrl");

            // Widgets.Dropdown draws its text through ButtonTextDraggable and opens a FloatMenu.
            await CallAsync("dropdown", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Choice One"), "targetId") }, "Clicking the dropdown");
            var menu = await CallAsync("dropdown_options", "rimworld/get_context_menu_options", new { }, "Reading the dropdown options");
            if (JsonNodeHelpers.ReadArray(menu, "options").All(option => JsonNodeHelpers.ReadString(option, "label") != "Two"))
                throw new InvalidOperationException($"The dropdown menu must list Two: {menu?.ToJsonString()}");
            await CallAsync("dropdown_choose", "rimworld/execute_context_menu_option", new { label = "Two" }, "Choosing Two");
            Expect(await StateAsync(), "choice", "Two", "Choosing Two in the dropdown");

            var slider = Find(elements, element => JsonNodeHelpers.ReadString(element, "kind") == "slider" && JsonNodeHelpers.ReadString(element, "label") == "Fixture slider", "slider 'Fixture slider'");
            if (JsonNodeHelpers.ReadDouble(slider, "range", "max") != 100)
                throw new InvalidOperationException($"The slider must report its range: {slider.ToJsonString()}");
            var moved = await CallAsync("slider", "rimworld/set_slider_value", new { targetId = ReadRequiredString(slider, "targetId"), value = 73.4 }, "Setting the slider");
            if (JsonNodeHelpers.ReadDouble(moved, "value") != 73)
                throw new InvalidOperationException($"The slider rounds to whole numbers, so it must take 73: {moved?.ToJsonString()}");
            Expect(await StateAsync(), "slider", "73", "Setting the slider");

            var listingSlider = Find(elements, element => JsonNodeHelpers.ReadString(element, "kind") == "slider" && JsonNodeHelpers.ReadString(element, "label") == "Listing slider", "slider 'Listing slider'");
            await CallAsync("listing_slider", "rimworld/set_slider_value", new { targetId = ReadRequiredString(listingSlider, "targetId"), value = 7.5 }, "Setting the listing slider");
            Expect(await StateAsync(), "listingSlider", "7.5", "Setting the listing slider");

            // Waylith focuses a text field by a hash of its screen rect, not by the IMGUI control id.
            var field = Find(elements, element => JsonNodeHelpers.ReadString(element, "source") == "widgets.text_field" && JsonNodeHelpers.ReadString(element, "valueText") == "field", "text field");
            await CallAsync("field_typed", "rimworld/set_text_field", new { targetId = ReadRequiredString(field, "targetId"), text = "abc", charsPerSecond = 30 }, "Typing into the text field");
            Expect(await StateAsync(), "field", "abc", "Typing into the text field");

            // A field with a control name takes an id from its name on Waylith. The call gives no controlName.
            var namedField = Find(elements, element => JsonNodeHelpers.ReadString(element, "source") == "widgets.text_field" && JsonNodeHelpers.ReadString(element, "valueText") == "named", "named text field");
            await CallAsync("named_field_typed", "rimworld/set_text_field", new { targetId = ReadRequiredString(namedField, "targetId"), text = "abc", charsPerSecond = 30 }, "Typing into the named text field");
            Expect(await StateAsync(), "namedField", "abc", "Typing into the named text field");

            // The next field has the same control name as the named field. Waylith gives it an id of its own.
            var repeatedField = Find(elements, element => JsonNodeHelpers.ReadString(element, "source") == "widgets.text_field" && JsonNodeHelpers.ReadString(element, "valueText") == "repeated", "text field with a repeated control name");
            await CallAsync("repeated_field_typed", "rimworld/set_text_field", new { targetId = ReadRequiredString(repeatedField, "targetId"), text = "xyz", charsPerSecond = 30 }, "Typing into the text field with a repeated control name");
            var repeatedState = await StateAsync();
            Expect(repeatedState, "repeatedField", "xyz", "Typing into the text field with a repeated control name");
            if (JsonNodeHelpers.GetPath(repeatedState, "namedField")?.ToString() != "abc")
                throw new InvalidOperationException($"Typing into the text field with a repeated control name must not change the named text field: {repeatedState?.ToJsonString()}");

            await CallAsync("repeated_field_explicit_name", "rimworld/set_text_field", new
            {
                targetId = ReadRequiredString(repeatedField, "targetId"),
                controlName = "RimBridgeFixtureNamedField",
                text = "explicit",
                charsPerSecond = 30
            }, "Typing into the second field with an explicit shared name");
            repeatedState = await StateAsync();
            Expect(repeatedState, "repeatedField", "explicit", "Typing with an explicit shared name");
            Expect(repeatedState, "namedField", "abc", "Leaving the first field unchanged");

            var area = Find(elements, element => JsonNodeHelpers.ReadString(element, "source") == "gui.text_area", "text area");
            await CallAsync("area_instant", "rimworld/set_text_field", new { targetId = ReadRequiredString(area, "targetId"), text = "line one\nline two", mode = "instant" }, "Writing the text area");
            Expect(await StateAsync(), "area", "line one\nline two", "Writing the text area");
            elements = await ElementsAsync("layout_area");
            area = Find(elements, element => JsonNodeHelpers.ReadString(element, "source") == "gui.text_area", "text area");
            await CallAsync("area_typed", "rimworld/set_text_field", new { targetId = ReadRequiredString(area, "targetId"), text = "typed", charsPerSecond = 30 }, "Typing into the text area");
            Expect(await StateAsync(), "area", "typed", "Typing into the text area");

            // No widget call registers this control. A point click gives the window contents a real mouse down.
            elements = await ElementsAsync("layout_custom");
            var custom = Find(elements, element => (JsonNodeHelpers.ReadString(element, "label") ?? string.Empty).StartsWith("Custom control", StringComparison.Ordinal), "custom control label");
            await CallAsync("custom", "rimworld/click_ui_point", new { targetId = ReadRequiredString(custom, "targetId"), modifiers = "shift" }, "Clicking the custom control");
            state = await StateAsync();
            Expect(state, "customClicks", "1", "A point click on the custom control");
            Expect(state, "customButton", "0", "A point click on the custom control");
            Expect(state, "customShift", "true", "A point click with shift");

            await CallAsync("key", "rimworld/press_key", new { key = "F7", surfaceId }, "Pressing F7 in the window");
            Expect(await StateAsync(), "keyPresses", "1", "Pressing F7 in the window contents");

            // The game clips rows below the scroll viewport. The layout omits them, and a click refuses them.
            if (elements.Any(element => JsonNodeHelpers.ReadString(element, "label") == "Item 12"))
                throw new InvalidOperationException("Item 12 lies below the scroll viewport, so the layout must omit it.");
            var clippedLayout = await CallAsync("layout_offscreen", "rimworld/get_ui_layout", new { surfaceId, includeOffscreen = true }, "Reading the layout with clipped rows");
            var clipped = JsonNodeHelpers.ReadArray(JsonNodeHelpers.ReadArray(clippedLayout, "surfaces").FirstOrDefault(), "elements")
                .FirstOrDefault(element => JsonNodeHelpers.ReadString(element, "label") == "Item 12")
                ?? throw new InvalidOperationException("includeOffscreen must list Item 12.");
            await ExpectRefusalAsync(context, Step("clipped_click"), "rimworld/click_ui_target", new { targetId = ReadRequiredString(clipped, "targetId") }, "outside its scroll view", cancellationToken);

            var scrollView = Find(elements, element => JsonNodeHelpers.ReadString(element, "kind") == "scroll_view", "scroll view");
            await CallAsync("scroll", "rimworld/scroll_ui_target", new { targetId = ReadRequiredString(scrollView, "targetId"), deltaY = 600 }, "Scrolling the item list");
            elements = await ElementsAsync("layout_scrolled");
            await CallAsync("item", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Item 25"), "targetId") }, "Clicking Item 25");
            Expect(await StateAsync(), "lastItem", "25", "Clicking Item 25 after the scroll");

            var disabled = Button(elements, "Disabled button");
            if (JsonNodeHelpers.ReadBoolean(disabled, "disabled") != true)
                throw new InvalidOperationException($"The disabled button must report disabled: {disabled.ToJsonString()}");
            await ExpectRefusalAsync(context, Step("disabled"), "rimworld/click_ui_target", new { targetId = ReadRequiredString(disabled, "targetId") }, "disabled", cancellationToken);

            await CallAsync("checkbox", "rimworld/click_ui_target", new { targetId = ReadRequiredString(Button(elements, "Fixture checkbox"), "targetId") }, "Clicking the checkbox");
            state = await StateAsync();
            Expect(state, "checkbox", "true", "Clicking the checkbox");
            Expect(state, "disabledClicks", "0", "The refused click");

            var unlabelled = elements.Where(element => JsonNodeHelpers.ReadBoolean(element, "actionable") == true && string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(element, "label")) && string.IsNullOrWhiteSpace(JsonNodeHelpers.ReadString(element, "icon"))).ToList();
            if (unlabelled.Count > 0)
                throw new InvalidOperationException($"Each actionable control of the fixture window must have a label or an icon: {string.Join(", ", unlabelled.Select(element => JsonNodeHelpers.ReadString(element, "source")))}");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close"), "fixture/close_widget_window", new { }, cancellationToken);
        }
    }

    private static async Task RunUiWindowSweepAsync(SmokeScenarioContext context, CancellationToken cancellationToken)
    {
        await context.EnsurePlayableGameAsync(cancellationToken);
        await context.WaitForLongEventIdleAsync("ui_sweep.wait_for_long_event_idle", cancellationToken);
        var stepIndex = 0;
        string Step(string name) => $"ui_sweep.{name}_{++stepIndex}";

        async Task<JsonNode?> CallAsync(string step, string tool, object arguments, string action)
        {
            var reply = await context.CallGameToolAsync(Step(step), tool, arguments, cancellationToken);
            context.EnsureSucceeded(reply, action);
            return reply.StructuredContent;
        }

        var failures = new List<string>();
        async Task MeasureAsync(string name, Func<JsonNode?, bool> isSurface)
        {
            var layout = await CallAsync("layout", "rimworld/get_ui_layout", new { }, $"Reading the layout of {name}");
            var surfaces = JsonNodeHelpers.ReadArray(layout, "surfaces").Where(isSurface).ToList();
            if (surfaces.Count == 0)
            {
                // The World tab draws no window contents. It shows the world view.
                context.Note($"{name}: no surface");
                return;
            }

            foreach (var surface in surfaces)
            {
                var actionable = (int)(JsonNodeHelpers.ReadDouble(surface, "actionableElementCount") ?? 0);
                var unlabelled = (int)(JsonNodeHelpers.ReadDouble(surface, "unlabelledActionableElementCount") ?? 0);
                var elements = (int)(JsonNodeHelpers.ReadDouble(surface, "elementCount") ?? 0);
                var type = JsonNodeHelpers.ReadString(surface, "type");
                context.Note($"{name} {type}: {elements} elements, {actionable} actionable, {unlabelled} without a label");
                if (actionable >= 4 && unlabelled * 2 > actionable)
                    failures.Add($"{name} {type}: {unlabelled} of {actionable} actionable elements have no label");
            }
        }

        await CallAsync("pause", "rimworld/pause_game", new { pause = true }, "Pausing the game");
        var tabs = await CallAsync("main_tabs", "rimworld/list_main_tabs", new { }, "Listing the main tabs");
        foreach (var tab in JsonNodeHelpers.ReadArray(tabs, "tabs"))
        {
            var id = JsonNodeHelpers.ReadString(tab, "targetId");
            var defName = JsonNodeHelpers.ReadString(tab, "defName");
            if (string.IsNullOrWhiteSpace(id) || defName is "Menu" or "Inspect")
                continue;

            var open = await context.CallGameToolAsync(Step("open_tab"), "rimworld/open_main_tab", new { mainTabId = id }, cancellationToken);
            if (!open.Success)
            {
                context.Note($"Main tab {defName} did not open: {open.Message}");
                continue;
            }

            try
            {
                await MeasureAsync($"main tab {defName}", surface => JsonNodeHelpers.ReadString(surface, "surfaceTargetId") == id);
            }
            finally
            {
                await context.CallGameToolAsync(Step("close_tab"), "rimworld/close_main_tab", new { mainTabId = id }, cancellationToken);
            }
        }

        var colonists = await CallAsync("colonists", "rimworld/list_colonists", new { }, "Listing colonists");
        var pawnId = ReadRequiredString(JsonNodeHelpers.ReadArray(colonists, "colonists").FirstOrDefault(), "pawnId");
        await CallAsync("select", "rimworld/select_pawn", new { pawnId }, "Selecting a colonist");
        try
        {
            var inspectTabs = await CallAsync("inspect_tabs", "rimworld/list_inspect_tabs", new { }, "Listing the inspect tabs");
            foreach (var tab in JsonNodeHelpers.ReadArray(inspectTabs, "tabs"))
            {
                var tabId = JsonNodeHelpers.ReadString(tab, "inspectTabId");
                var type = JsonNodeHelpers.ReadString(tab, "type");
                var open = await context.CallGameToolAsync(Step("open_inspect_tab"), "rimworld/open_inspect_tab", new { inspectTabId = tabId }, cancellationToken);
                if (!open.Success)
                {
                    context.Note($"Inspect tab {type} did not open: {open.Message}");
                    continue;
                }

                // An inspect tab draws its contents in an ImmediateWindow above the inspect pane.
                await MeasureAsync($"inspect tab {type}", surface => JsonNodeHelpers.ReadString(surface, "type") == "RimWorld.MainTabWindow_Inspect"
                    || (JsonNodeHelpers.ReadString(surface, "type") == "Verse.ImmediateWindow" && (JsonNodeHelpers.ReadDouble(surface, "screenRect", "height") ?? 0) >= 150));
            }
        }
        finally
        {
            await context.CallGameToolAsync(Step("deselect"), "rimworld/clear_selection", new { }, cancellationToken);
        }

        await CallAsync("open_options", "rimworld/open_window_by_type", new { windowType = "Dialog_Options" }, "Opening the options dialog");
        try
        {
            await MeasureAsync("options", surface => JsonNodeHelpers.ReadString(surface, "type") == "RimWorld.Dialog_Options");
        }
        finally
        {
            await context.CallGameToolAsync(Step("close_options"), "rimworld/close_window", new { windowType = "Dialog_Options" }, cancellationToken);
        }

        if (failures.Count > 0)
            throw new InvalidOperationException("Surfaces whose actionable elements mostly have no label: " + string.Join("; ", failures));
    }
}
