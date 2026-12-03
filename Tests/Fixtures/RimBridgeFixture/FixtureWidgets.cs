using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimBridgeFixture;

// What the player did in Dialog_FixtureWidgets. The fixture tools read and reset it.
public static class FixtureWidgetState
{
    public static int Tab;
    public static int PlainClicks;
    public static int PlainButton = -1;
    public static int PlainMultiplier;
    public static int SubtleClicks;
    public static int RowClicks;
    public static int RowRightClicks;
    public static int Quantity;
    public static string Choice = "One";
    public static float Slider = 25f;
    public static float ListingSlider = 2f;
    public static string Area = "first line";
    public static string Field = "field";
    public static string NamedField = "named";
    public static string RepeatedField = "repeated";
    public static int CustomClicks;
    public static int CustomButton = -1;
    public static bool CustomShift;
    public static int KeyPresses;
    public static int LastItem = -1;
    public static int DisabledClicks;
    public static bool Checkbox;
    public static int Draws;

    public static void Reset()
    {
        Tab = 0;
        PlainClicks = 0;
        PlainButton = -1;
        PlainMultiplier = 0;
        SubtleClicks = 0;
        RowClicks = 0;
        RowRightClicks = 0;
        Quantity = 0;
        Choice = "One";
        Slider = 25f;
        ListingSlider = 2f;
        Area = "first line";
        Field = "field";
        NamedField = "named";
        RepeatedField = "repeated";
        CustomClicks = 0;
        CustomButton = -1;
        CustomShift = false;
        KeyPresses = 0;
        LastItem = -1;
        DisabledClicks = 0;
        Checkbox = false;
        Draws = 0;
    }
}

// A window with one control of each common kind: tabs, text and subtle buttons, a row that clicks through an
// invisible button, a quantity button that reads the modifier keys, a dropdown, sliders, a text area, a control that
// reads Event.current itself, a key handler, a scroll list, a disabled button and a checkbox.
public sealed class Dialog_FixtureWidgets : Window
{
    private const float RowHeight = 30f;

    private Vector2 _scroll;
    private List<TabRecord> _tabs;

    public Dialog_FixtureWidgets()
    {
        doCloseX = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        forcePause = true;
    }

    public override Vector2 InitialSize => new(760f, 620f);

    public override void DoWindowContents(Rect inRect)
    {
        FixtureWidgetState.Draws++;
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F7)
        {
            FixtureWidgetState.KeyPresses++;
            Event.current.Use();
        }

        _tabs ??=
        [
            new TabRecord("Alpha", () => FixtureWidgetState.Tab = 0, () => FixtureWidgetState.Tab == 0),
            new TabRecord("Beta", () => FixtureWidgetState.Tab = 1, () => FixtureWidgetState.Tab == 1),
            new TabRecord("Gamma", () => FixtureWidgetState.Tab = 2, () => FixtureWidgetState.Tab == 2)
        ];
        var body = new Rect(inRect.x, inRect.y + 36f, inRect.width, inRect.height - 36f);
        TabDrawer.DrawTabs(body, _tabs);

        var left = new Rect(body.x, body.y + 6f, body.width / 2f - 10f, body.height - 6f);
        var right = new Rect(body.x + body.width / 2f + 10f, body.y + 6f, body.width / 2f - 10f, body.height - 6f);
        DrawLeftColumn(left);
        DrawRightColumn(right);
    }

    private static Rect NextRow(ref Rect column, float height = RowHeight)
    {
        var row = new Rect(column.x, column.y, column.width, height);
        column.yMin += height + 6f;
        return row;
    }

    private void DrawLeftColumn(Rect column)
    {
        Widgets.Label(NextRow(ref column, 24f), "Tab " + FixtureWidgetState.Tab);

        if (Widgets.ButtonText(NextRow(ref column), "Plain button"))
        {
            FixtureWidgetState.PlainClicks++;
            FixtureWidgetState.PlainButton = Event.current.button;
            FixtureWidgetState.PlainMultiplier = GenUI.CurrentAdjustmentMultiplier();
        }

        if (Widgets.ButtonTextSubtle(NextRow(ref column), "Subtle button"))
            FixtureWidgetState.SubtleClicks++;

        var row = NextRow(ref column);
        Widgets.DrawHighlightIfMouseover(row);
        Widgets.Label(row, "Row label");
        if (Widgets.ButtonInvisible(row))
        {
            if (Event.current.button == 1)
                FixtureWidgetState.RowRightClicks++;
            else
                FixtureWidgetState.RowClicks++;
        }

        var quantityRow = NextRow(ref column);
        Widgets.Label(quantityRow.LeftHalf(), "Quantity " + FixtureWidgetState.Quantity);
        if (Widgets.ButtonText(quantityRow.RightHalf(), "Add"))
            FixtureWidgetState.Quantity += GenUI.CurrentAdjustmentMultiplier();

        Widgets.Dropdown(
            NextRow(ref column),
            this,
            _ => FixtureWidgetState.Choice,
            _ => ChoiceMenu(),
            "Choice " + FixtureWidgetState.Choice);

        FixtureWidgetState.Slider = Widgets.HorizontalSlider(NextRow(ref column, 40f), FixtureWidgetState.Slider, 0f, 100f, label: "Fixture slider", roundTo: 1f);

        var listing = new Listing_Standard();
        listing.Begin(NextRow(ref column, 36f));
        FixtureWidgetState.ListingSlider = listing.SliderLabeled("Listing slider", FixtureWidgetState.ListingSlider, 0f, 10f);
        listing.End();

        Widgets.CheckboxLabeled(NextRow(ref column), "Fixture checkbox", ref FixtureWidgetState.Checkbox);

        if (Widgets.ButtonText(NextRow(ref column), "Disabled button", active: false))
            FixtureWidgetState.DisabledClicks++;
    }

    private static IEnumerable<Widgets.DropdownMenuElement<string>> ChoiceMenu()
    {
        foreach (var choice in new[] { "One", "Two", "Three" })
        {
            var value = choice;
            yield return new Widgets.DropdownMenuElement<string>
            {
                option = new FloatMenuOption(value, () => FixtureWidgetState.Choice = value),
                payload = value
            };
        }
    }

    private void DrawRightColumn(Rect column)
    {
        FixtureWidgetState.Field = Widgets.TextField(NextRow(ref column), FixtureWidgetState.Field);

        // A field with a control name, as the game gives its search boxes and the save name field. The second field has
        // the same control name, as the count fields in the rows of a trade dialog have.
        GUI.SetNextControlName("RimBridgeFixtureNamedField");
        FixtureWidgetState.NamedField = Widgets.TextField(NextRow(ref column), FixtureWidgetState.NamedField);
        GUI.SetNextControlName("RimBridgeFixtureNamedField");
        FixtureWidgetState.RepeatedField = Widgets.TextField(NextRow(ref column), FixtureWidgetState.RepeatedField);

        FixtureWidgetState.Area = Widgets.TextArea(NextRow(ref column, 70f), FixtureWidgetState.Area);

        // A control that reads Event.current itself, as many mods do. No widget call registers it.
        var custom = NextRow(ref column, 40f);
        if (Event.current.type == EventType.MouseDown && Mouse.IsOver(custom))
        {
            FixtureWidgetState.CustomClicks++;
            FixtureWidgetState.CustomButton = Event.current.button;
            FixtureWidgetState.CustomShift = Event.current.shift;
            Event.current.Use();
        }

        Widgets.DrawBox(custom);
        Widgets.Label(custom.ContractedBy(6f), "Custom control " + FixtureWidgetState.CustomClicks);

        var outRect = NextRow(ref column, 200f);
        var viewRect = new Rect(0f, 0f, outRect.width - 16f, 30 * RowHeight);
        Widgets.BeginScrollView(outRect, ref _scroll, viewRect);
        for (var index = 0; index < 30; index++)
        {
            if (Widgets.ButtonText(new Rect(0f, index * RowHeight, viewRect.width, RowHeight - 2f), "Item " + index))
                FixtureWidgetState.LastItem = index;
        }

        Widgets.EndScrollView();
    }
}
