using System;
using System.Collections.Generic;

namespace RimBridgeServer.Core;

public sealed class UiLabelInferenceItem
{
    public float X { get; set; }

    public float Y { get; set; }

    public float Width { get; set; }

    public float Height { get; set; }

    // An actionable element without its own label, for example Widgets.ButtonInvisible or a table checkbox.
    public bool NeedsLabel { get; set; }

    // The text of a label element. Null or empty for other elements.
    public string LabelText { get; set; }
}

// Many game controls draw their text with Widgets.Label and then click through an unlabelled Widgets.ButtonInvisible
// in the same rect: tabs, subtle buttons, text dropdowns and list rows. This gives such a button the text of a label
// that lies inside it. TabDrawer draws all tab buttons first and the labels after them, so draw order is not used.
public static class UiLabelInference
{
    // A button that contains more labels than this is a large click area, for example a whole panel. One of its labels
    // would not name it.
    public const int MaxContainedLabels = 6;

    // Returns the inferred label for each item, or null. Uses screen rects in one coordinate space.
    public static string[] InferLabels(IReadOnlyList<UiLabelInferenceItem> items)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        var result = new string[items.Count];
        var labels = new List<int>();
        for (var index = 0; index < items.Count; index++)
        {
            if (!string.IsNullOrWhiteSpace(items[index].LabelText))
                labels.Add(index);
        }

        if (labels.Count == 0)
            return result;

        for (var index = 0; index < items.Count; index++)
        {
            var button = items[index];
            if (!button.NeedsLabel || button.Width <= 0f || button.Height <= 0f)
                continue;

            var contained = 0;
            var best = -1;
            var bestArea = 0f;
            foreach (var labelIndex in labels)
            {
                var label = items[labelIndex];
                if (!ContainsCenter(button, label))
                    continue;

                contained++;
                var area = IntersectionArea(button, label);
                if (best < 0 || area > bestArea)
                {
                    best = labelIndex;
                    bestArea = area;
                }
            }

            if (best >= 0 && contained <= MaxContainedLabels)
                result[index] = items[best].LabelText.Trim();
        }

        return result;
    }

    // For a button that stays without a label, as in a table cell: the nearest label to its left on the same row, and
    // the nearest label above it in the same column. PawnTable cells, such as work priorities, get the pawn name and
    // the column header this way. labels is the result of InferLabels.
    public static (string[] Rows, string[] Columns) InferTableContext(IReadOnlyList<UiLabelInferenceItem> items, string[] labels)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));
        if (labels == null || labels.Length != items.Count)
            throw new ArgumentException("labels must have one entry for each item.", nameof(labels));

        var rows = new string[items.Count];
        var columns = new string[items.Count];
        var labelItems = new List<UiLabelInferenceItem>();
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item.LabelText))
                labelItems.Add(item);
        }

        for (var index = 0; index < items.Count; index++)
        {
            var button = items[index];
            if (!button.NeedsLabel || labels[index] != null || button.Width <= 0f || button.Height <= 0f)
                continue;

            var centerX = button.X + button.Width / 2f;
            var centerY = button.Y + button.Height / 2f;
            UiLabelInferenceItem row = null;
            UiLabelInferenceItem column = null;
            foreach (var label in labelItems)
            {
                if (centerY >= label.Y && centerY <= label.Y + label.Height && label.X + label.Width <= button.X + 1f)
                {
                    if (row == null || label.X + label.Width > row.X + row.Width)
                        row = label;
                }

                if (centerX >= label.X && centerX <= label.X + label.Width && label.Y + label.Height <= button.Y + 1f)
                {
                    if (column == null || label.Y + label.Height > column.Y + column.Height)
                        column = label;
                }
            }

            rows[index] = row?.LabelText.Trim();
            columns[index] = column?.LabelText.Trim();
        }

        return (rows, columns);
    }

    private static bool ContainsCenter(UiLabelInferenceItem outer, UiLabelInferenceItem inner)
    {
        var centerX = inner.X + inner.Width / 2f;
        var centerY = inner.Y + inner.Height / 2f;
        return centerX >= outer.X && centerX <= outer.X + outer.Width && centerY >= outer.Y && centerY <= outer.Y + outer.Height;
    }

    private static float IntersectionArea(UiLabelInferenceItem a, UiLabelInferenceItem b)
    {
        var width = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
        var height = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
        return width <= 0f || height <= 0f ? 0f : width * height;
    }
}
