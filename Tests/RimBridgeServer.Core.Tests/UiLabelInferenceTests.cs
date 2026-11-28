using System.Collections.Generic;
using System.Linq;
using RimBridgeServer.Core;
using Xunit;

namespace RimBridgeServer.Core.Tests;

public class UiLabelInferenceTests
{
    private static UiLabelInferenceItem Button(float x, float y, float width, float height) =>
        new() { X = x, Y = y, Width = width, Height = height, NeedsLabel = true };

    private static UiLabelInferenceItem Label(string text, float x, float y, float width, float height) =>
        new() { X = x, Y = y, Width = width, Height = height, LabelText = text };

    [Fact]
    public void LabelsTabsWhoseLabelsAreDrawnAfterTheButtons()
    {
        // TabDrawer draws the tab buttons in reverse order, then the labels in the same rects.
        var items = new List<UiLabelInferenceItem>
        {
            Button(180, 0, 100, 32),
            Button(90, 0, 100, 32),
            Button(0, 0, 100, 32),
            Label("Alpha", 0, 0, 100, 32),
            Label("Beta", 90, 0, 100, 32),
            Label("Gamma", 180, 0, 100, 32)
        };

        var labels = UiLabelInference.InferLabels(items);

        Assert.Equal(new[] { "Gamma", "Beta", "Alpha", null, null, null }, labels);
    }

    [Fact]
    public void PicksTheLabelWithTheLargestOverlap()
    {
        var items = new List<UiLabelInferenceItem>
        {
            Label("12", 260, 2, 30, 20),
            Label("Steel", 30, 0, 200, 24),
            Button(0, 0, 300, 24)
        };

        Assert.Equal("Steel", UiLabelInference.InferLabels(items)[2]);
    }

    [Fact]
    public void IgnoresLabelsOutsideTheButtonAndLabelledButtons()
    {
        var labelled = Button(0, 0, 100, 30);
        labelled.NeedsLabel = false;
        var items = new List<UiLabelInferenceItem>
        {
            labelled,
            Button(0, 40, 100, 30),
            Label("Outside", 120, 40, 100, 30),
            Label("Inside", 0, 0, 100, 30)
        };

        var labels = UiLabelInference.InferLabels(items);

        Assert.Null(labels[0]);
        Assert.Null(labels[1]);
    }

    [Fact]
    public void LeavesALargeClickAreaUnlabelled()
    {
        var items = new List<UiLabelInferenceItem> { Button(0, 0, 400, 400) };
        items.AddRange(Enumerable.Range(0, UiLabelInference.MaxContainedLabels + 1).Select(index => Label("Row " + index, 0, index * 30, 400, 30)));

        Assert.Null(UiLabelInference.InferLabels(items)[0]);
    }

    [Fact]
    public void GivesTableCellsTheirRowAndColumnLabels()
    {
        // A PawnTable: two column headers, two pawn names on the left and a grid of unlabelled cells.
        var items = new List<UiLabelInferenceItem>
        {
            Label("Cook", 200, 0, 40, 22),
            Label("Hunt", 240, 22, 40, 22),
            Label("Casey", 0, 50, 150, 30),
            Label("Adz", 0, 80, 150, 30),
            Button(205, 52, 25, 25),
            Button(245, 82, 25, 25),
            Button(0, 50, 165, 30)
        };

        var labels = UiLabelInference.InferLabels(items);
        var (rows, columns) = UiLabelInference.InferTableContext(items, labels);

        Assert.Equal("Casey", rows[4]);
        Assert.Equal("Cook", columns[4]);
        Assert.Equal("Adz", rows[5]);
        Assert.Equal("Hunt", columns[5]);
        // The name button has a label of its own, so it gets no table context.
        Assert.Equal("Casey", labels[6]);
        Assert.Null(rows[6]);
        Assert.Null(columns[6]);
    }

    [Fact]
    public void IgnoresEmptyRectsAndBlankLabels()
    {
        var items = new List<UiLabelInferenceItem>
        {
            Button(0, 0, 0, 30),
            Button(0, 0, 100, 30),
            Label("  ", 0, 0, 100, 30)
        };

        Assert.All(UiLabelInference.InferLabels(items), Assert.Null);
    }
}
