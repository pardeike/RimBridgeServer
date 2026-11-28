using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimBridgeServer.Core;
using UnityEngine;
using Verse;

namespace RimBridgeServer;

// Sliders, and events that a window gets for its whole contents: a click at a point and a key press. These reach
// controls that the bridge does not patch, for example a mod's own Mouse.IsOver and Event.current checks.
internal static partial class RimBridgeUiWorkbench
{
    private sealed class SliderRequest
    {
        public string TargetId { get; set; } = string.Empty;

        public string SurfaceTargetId { get; set; } = string.Empty;

        public int ElementIndex { get; set; }

        public string Label { get; set; }

        public UiRectSnapshot ScreenRect { get; set; } = new();

        public int Depth { get; set; }

        public float Value { get; set; }

        public float? Before { get; set; }

        public float? After { get; set; }

        public bool Applied { get; set; }

        public int AppliedFrame { get; set; } = -1;

        public TaskCompletionSource<bool> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal sealed class SliderPatchState
    {
        public float Min { get; set; }

        public float Max { get; set; }

        public float Before { get; set; }
    }

    private sealed class SurfaceEventRequest
    {
        public string SurfaceTargetId { get; set; } = string.Empty;

        public bool IsKey { get; set; }

        public Vector2 ScreenPoint { get; set; }

        public bool HasPoint { get; set; }

        public int Button { get; set; }

        public EventModifiers Modifiers { get; set; }

        public KeyCode Key { get; set; }

        public char Character { get; set; }

        public bool UpPhase { get; set; }

        public int PhaseInjectedFrame { get; set; } = -1;

        public string Failure { get; set; }

        public TaskCompletionSource<bool> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal const string HorizontalSliderSource = "widgets.horizontal_slider";
    internal const string TextAreaSource = "gui.text_area";

    private static SliderRequest _pendingSlider;
    private static string _nextSliderLabel;
    private static SurfaceEventRequest _pendingSurfaceEvent;

    public static object SetSliderValueResponse(string targetId, float value, int timeoutMs = 2000)
    {
        timeoutMs = timeoutMs <= 0 ? 2000 : timeoutMs;
        SliderRequest request;
        try
        {
            request = RimBridgeMainThread.Invoke(() => QueueSlider(targetId, value), timeoutMs: 5000);
        }
        catch (Exception ex)
        {
            return new { success = false, command = "set_slider_value", message = ex.Message, targetId };
        }

        if (!request.Completion.Task.Wait(timeoutMs))
        {
            RimBridgeMainThread.Invoke(() => CancelSlider(request), timeoutMs: 5000);
            return new
            {
                success = false,
                command = "set_slider_value",
                message = $"Timed out waiting {timeoutMs}ms for slider '{targetId}' to be redrawn. Capture a fresh layout and retry.",
                targetId
            };
        }

        return new
        {
            success = true,
            command = "set_slider_value",
            message = request.After.HasValue && Math.Abs(request.After.Value - value) > 0.0001f
                ? $"The slider took {FormatSliderValue(request.After.Value)}, because the game clamps or rounds the value."
                : $"Set slider '{request.Label}' to {FormatSliderValue(value)}.",
            targetId,
            label = request.Label,
            requestedValue = value,
            before = request.Before,
            value = request.After
        };
    }

    private static SliderRequest QueueSlider(string targetId, float value)
    {
        lock (Sync)
        {
            if (_pendingSlider != null)
                throw new InvalidOperationException("A slider change is already pending.");
            if (!UiLayoutTargetIds.TryParse(targetId, out var target) || target.Kind != UiLayoutTargetKind.Element)
                throw new InvalidOperationException($"Target id '{targetId}' is not a UI element target id returned by rimworld/get_ui_layout.");
            if (!TryResolveTarget(target, out var surface, out var element))
                throw new InvalidOperationException($"UI layout target '{targetId}' is no longer available. Capture a fresh layout snapshot.");
            if (element == null || !string.Equals(element.Source, HorizontalSliderSource, StringComparison.Ordinal))
                throw new InvalidOperationException($"UI layout target '{targetId}' is not a slider from {HorizontalSliderSource}. rimworld/set_slider_value drives only those.");
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new InvalidOperationException("value must be a finite number.");

            var request = new SliderRequest
            {
                TargetId = targetId,
                SurfaceTargetId = surface.SurfaceTargetId,
                ElementIndex = element.ElementIndex,
                Label = element.Label,
                ScreenRect = element.ScreenRect,
                Depth = element.Depth,
                Value = value
            };
            _pendingSlider = request;
            return request;
        }
    }

    private static void CancelSlider(SliderRequest request)
    {
        lock (Sync)
        {
            if (ReferenceEquals(_pendingSlider, request))
                _pendingSlider = null;
        }
    }

    // Listing_Standard.SliderLabeled draws its label beside the slider. The label goes to the next slider.
    public static void SetNextSliderLabel(string label)
    {
        lock (Sync)
        {
            _nextSliderLabel = label;
        }
    }

    public static SliderPatchState BeginSlider(Rect rect, float value, float min, float max, string label)
    {
        lock (Sync)
        {
            var effectiveLabel = string.IsNullOrWhiteSpace(label) ? _nextSliderLabel : label;
            _nextSliderLabel = null;
            FlushLingeringClick();
            var surface = GetCurrentSurface();
            if (surface == null || !surface.TrackingEnabled || surface.CompoundDepth > 0)
                return null;

            RegisterElement(
                surface,
                "slider",
                HorizontalSliderSource,
                rect,
                effectiveLabel,
                FormatSliderValue(value),
                actionable: false,
                checkedState: null,
                disabled: null,
                minimum: Math.Min(min, max),
                maximum: Math.Max(min, max));

            var request = _pendingSlider;
            if (request == null || request.Applied || !string.Equals(request.SurfaceTargetId, surface.SurfaceTargetId, StringComparison.Ordinal))
                return null;
            if (request.ElementIndex != surface.ElementIndex && !MatchesShiftedElement(surface, request.Depth, request.ScreenRect, rect))
                return null;

            return new SliderPatchState { Min = Math.Min(min, max), Max = Math.Max(min, max), Before = value };
        }
    }

    public static void EndSlider(SliderPatchState state, float roundTo, ref float result)
    {
        if (state == null)
            return;

        lock (Sync)
        {
            var request = _pendingSlider;
            if (request == null || request.Applied)
                return;

            var next = Mathf.Clamp(request.Value, state.Min, state.Max);
            if (roundTo > 0f)
                next = Mathf.RoundToInt(next / roundTo) * roundTo;

            result = next;
            request.Before = state.Before;
            request.After = next;
            request.Applied = true;
            request.AppliedFrame = Time.frameCount;
        }
    }

    private static string FormatSliderValue(float value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static object ClickUiPointResponse(string targetId, float? x, float? y, string button, string modifiers, int timeoutMs)
    {
        if (!ContextMenuCapabilityModule.TryParseMouseButton(string.IsNullOrWhiteSpace(button) ? "left" : button, out var parsedButton, out var buttonName))
            return new { success = false, command = "click_ui_point", message = $"Unknown mouse button '{button}'. Use left, right or middle.", targetId };
        if (!ContextMenuCapabilityModule.TryParseModifiers(modifiers, out var parsedModifiers, out var modifiersText, out var modifierError))
            return new { success = false, command = "click_ui_point", message = modifierError, targetId };
        if (x.HasValue != y.HasValue)
            return new { success = false, command = "click_ui_point", message = "Pass both x and y, or neither.", targetId };

        var before = RimBridgeMainThread.Invoke(RimWorldInput.GetUiState, timeoutMs: 5000);
        SurfaceEventRequest request;
        try
        {
            request = RimBridgeMainThread.Invoke(() =>
            {
                var resolved = ResolvePointTarget(targetId, x, y);
                return QueueSurfaceEvent(new SurfaceEventRequest
                {
                    SurfaceTargetId = resolved.SurfaceTargetId,
                    ScreenPoint = resolved.Point,
                    HasPoint = true,
                    Button = parsedButton,
                    Modifiers = parsedModifiers
                });
            }, timeoutMs: 5000);
        }
        catch (Exception ex)
        {
            return new { success = false, command = "click_ui_point", message = ex.Message, targetId };
        }

        if (!WaitForSurfaceEvent(request, timeoutMs, out var failure))
            return new { success = false, command = "click_ui_point", message = failure, targetId };

        ContextMenuSnapshot openedMenu = null;
        var after = RimBridgeMainThread.Invoke(() =>
        {
            openedMenu = RimBridgeContextMenus.AdoptOpenMenu("ui-click");
            return RimWorldInput.GetUiState();
        }, timeoutMs: 5000);
        var message = $"Dispatched a {buttonName} click at ({request.ScreenPoint.x:0}, {request.ScreenPoint.y:0}) with modifiers {modifiersText} to the window contents. "
            + "The tool cannot tell which control reacted. Read a fresh layout or the game state.";
        return CreateClickResponse(targetId, before, after, message, openedMenu, "click_ui_point");
    }

    public static object PressKeyInSurfaceResponse(string surfaceId, KeyCode key, char character, EventModifiers modifiers, string modifiersText, int timeoutMs)
    {
        SurfaceEventRequest request;
        try
        {
            request = RimBridgeMainThread.Invoke(() => QueueSurfaceEvent(new SurfaceEventRequest
            {
                SurfaceTargetId = ResolveSurfaceTargetId(surfaceId),
                IsKey = true,
                Key = key,
                Character = character,
                Modifiers = modifiers
            }), timeoutMs: 5000);
        }
        catch (Exception ex)
        {
            return new { success = false, command = "press_key", message = ex.Message, surfaceId };
        }

        if (!WaitForSurfaceEvent(request, timeoutMs, out var failure))
            return new { success = false, command = "press_key", message = failure, surfaceId };

        return new
        {
            success = true,
            command = "press_key",
            message = "Dispatched the key press to the window contents. Success means the window got the event, not that a control handled it.",
            surfaceId = request.SurfaceTargetId,
            key = key.ToString(),
            character = character == '\0' ? null : character.ToString(),
            modifiers = modifiersText
        };
    }

    private static bool WaitForSurfaceEvent(SurfaceEventRequest request, int timeoutMs, out string failure)
    {
        timeoutMs = timeoutMs <= 0 ? 2000 : timeoutMs;
        failure = null;
        if (!request.Completion.Task.Wait(timeoutMs))
        {
            RimBridgeMainThread.Invoke(() => CancelSurfaceEvent(request), timeoutMs: 5000);
            failure = $"Timed out waiting {timeoutMs}ms for surface '{request.SurfaceTargetId}' to draw. Verify that the window is open and retry.";
            return false;
        }

        if (request.Completion.Task.GetAwaiter().GetResult())
            return true;

        failure = request.Failure;
        return false;
    }

    private static SurfaceEventRequest QueueSurfaceEvent(SurfaceEventRequest request)
    {
        lock (Sync)
        {
            if (_pendingSurfaceEvent != null)
                throw new InvalidOperationException("A window click or key press is already pending.");
            if (_pendingClick != null || _pendingText != null || _pendingScroll != null)
                throw new InvalidOperationException("Another UI target request is pending. Wait for it to end.");

            _pendingSurfaceEvent = request;
            return request;
        }
    }

    private static void CancelSurfaceEvent(SurfaceEventRequest request)
    {
        lock (Sync)
        {
            if (ReferenceEquals(_pendingSurfaceEvent, request))
                _pendingSurfaceEvent = null;
        }
    }

    // A ui-element target gives its surface and, without x and y, its center. A ui-surface target or a window or
    // main-tab surface id needs x and y.
    private static (string SurfaceTargetId, Vector2 Point) ResolvePointTarget(string targetId, float? x, float? y)
    {
        if (string.IsNullOrWhiteSpace(targetId))
            throw new InvalidOperationException("targetId is required. Pass a ui-element or ui-surface target id from rimworld/get_ui_layout, or a window surface id.");

        if (UiLayoutTargetIds.TryParse(targetId, out var target))
        {
            if (!TryResolveTarget(target, out var surface, out var element))
                throw new InvalidOperationException($"UI layout target '{targetId}' is no longer available. Capture a fresh layout snapshot.");
            EnsureWindowSurface(surface.SurfaceKind, surface.SurfaceTargetId);

            Vector2 point;
            if (x.HasValue)
                point = new Vector2(x.Value, y.Value);
            else if (element != null)
                point = new Vector2(element.ScreenRect.X + element.ScreenRect.Width / 2f, element.ScreenRect.Y + element.ScreenRect.Height / 2f);
            else
                throw new InvalidOperationException("Pass x and y for a ui-surface target.");

            var bounds = surface.ScreenRect;
            if (bounds != null && bounds.Width > 0f && (point.x < bounds.X || point.x > bounds.X + bounds.Width || point.y < bounds.Y || point.y > bounds.Y + bounds.Height))
                throw new InvalidOperationException($"The point ({point.x:0}, {point.y:0}) is outside surface '{surface.SurfaceTargetId}'.");

            return (surface.SurfaceTargetId, point);
        }

        if (!x.HasValue)
            throw new InvalidOperationException("Pass x and y in screen coordinates, as in the screenRect fields of rimworld/get_ui_layout.");

        return (ResolveSurfaceTargetId(targetId), new Vector2(x.Value, y.Value));
    }

    private static string ResolveSurfaceTargetId(string surfaceId)
    {
        if (string.IsNullOrWhiteSpace(surfaceId))
            throw new InvalidOperationException("surfaceId is required.");

        var trimmed = surfaceId.Trim();
        if (UiLayoutTargetIds.TryParse(trimmed, out var target))
        {
            if (!TryResolveTarget(target, out var surface, out _))
                throw new InvalidOperationException($"UI layout target '{trimmed}' is no longer available. Capture a fresh layout snapshot.");
            EnsureWindowSurface(surface.SurfaceKind, surface.SurfaceTargetId);
            return surface.SurfaceTargetId;
        }

        if (!trimmed.StartsWith("window:", StringComparison.Ordinal) && !trimmed.StartsWith("main-tab:", StringComparison.Ordinal))
            throw new InvalidOperationException($"'{trimmed}' is not a window or main-tab surface. Pass a surfaceTargetId or a ui-surface target id from rimworld/get_ui_layout.");

        return trimmed;
    }

    private static void EnsureWindowSurface(string surfaceKind, string surfaceTargetId)
    {
        if (surfaceKind != "window" && surfaceKind != "main_tab")
            throw new InvalidOperationException($"Surface '{surfaceTargetId}' is a {surfaceKind} surface. Window clicks and key presses go only to window and main_tab surfaces.");
    }

    private static bool ShouldTrackSurfaceEvent(string surfaceTargetId)
    {
        return _pendingSurfaceEvent != null && string.Equals(_pendingSurfaceEvent.SurfaceTargetId, surfaceTargetId, StringComparison.Ordinal);
    }

    // Replaces the current event for the whole window contents. Called at the start of the window's drawing, where GUI
    // coordinates start at the window's top-left corner.
    private static void TryInjectSurfaceEvent(LiveSurfaceState state, SurfaceDescriptor descriptor)
    {
        var request = _pendingSurfaceEvent;
        if (request == null || !string.Equals(request.SurfaceTargetId, descriptor.SurfaceTargetId, StringComparison.Ordinal))
            return;
        if (request.PhaseInjectedFrame == Time.frameCount)
            return;
        var current = Event.current;
        if (current == null || current.type == EventType.Layout)
            return;

        var origin = UI.GUIToScreenPoint(Vector2.zero);
        var injected = new Event(current);
        if (request.IsKey)
        {
            SyntheticEvents.SetType(injected, request.UpPhase ? EventType.KeyUp : EventType.KeyDown);
            injected.keyCode = request.Key;
            injected.character = request.UpPhase ? '\0' : request.Character;
        }
        else
        {
            var bounds = descriptor.ScreenRect ?? descriptor.Rect;
            if (!request.UpPhase && bounds != null && bounds.Width > 0f
                && (request.ScreenPoint.x < bounds.X || request.ScreenPoint.x > bounds.X + bounds.Width
                    || request.ScreenPoint.y < bounds.Y || request.ScreenPoint.y > bounds.Y + bounds.Height))
            {
                request.Failure = $"The point ({request.ScreenPoint.x:0}, {request.ScreenPoint.y:0}) is outside surface '{descriptor.SurfaceTargetId}'.";
                _pendingSurfaceEvent = null;
                request.Completion.TrySetResult(false);
                return;
            }

            SyntheticEvents.SetType(injected, request.UpPhase ? EventType.MouseUp : EventType.MouseDown);
            injected.mousePosition = request.ScreenPoint - origin;
            injected.button = request.Button;
            injected.clickCount = 1;
            state.SurfaceEventPointerToken = RimBridgeVirtualPointer.PushTransientOverride(request.ScreenPoint);
        }

        SyntheticEvents.SetModifiers(injected, request.Modifiers);
        request.PhaseInjectedFrame = Time.frameCount;
        state.SurfaceEventPrevious = current;
        state.SurfaceEventInjected = injected;
        Event.current = injected;
        if (!request.IsKey)
            state.SurfaceEventPhysMouse = WaylithPhysicalMouse.MoveTo(request.ScreenPoint - origin);
    }

    private static void RestoreSurfaceEvent(LiveSurfaceState state)
    {
        if (state?.SurfaceEventInjected == null)
            return;

        if (ReferenceEquals(Event.current, state.SurfaceEventInjected))
        {
            Event.current = state.SurfaceEventPrevious;
            WaylithPhysicalMouse.Restore(state.SurfaceEventPhysMouse);
        }
        if (state.SurfaceEventPointerToken != 0)
            RimBridgeVirtualPointer.PopTransientOverride(state.SurfaceEventPointerToken);

        state.SurfaceEventInjected = null;
        state.SurfaceEventPrevious = null;
        state.SurfaceEventPointerToken = 0;
        state.SurfaceEventPhysMouse = null;
    }

    // Moves the slider and window event requests forward. Called once per frame inside the lock.
    private static void AdvanceInputRequests(int frameCount, out SliderRequest completedSlider, out SurfaceEventRequest completedSurfaceEvent)
    {
        completedSlider = null;
        completedSurfaceEvent = null;

        if (_pendingSlider != null && _pendingSlider.Applied && frameCount > _pendingSlider.AppliedFrame)
        {
            completedSlider = _pendingSlider;
            _pendingSlider = null;
        }

        var surfaceEvent = _pendingSurfaceEvent;
        if (surfaceEvent != null && surfaceEvent.PhaseInjectedFrame >= 0 && frameCount > surfaceEvent.PhaseInjectedFrame)
        {
            if (!surfaceEvent.UpPhase)
            {
                surfaceEvent.UpPhase = true;
                surfaceEvent.PhaseInjectedFrame = -1;
            }
            else
            {
                completedSurfaceEvent = surfaceEvent;
                _pendingSurfaceEvent = null;
            }
        }
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.HorizontalSlider), new[] { typeof(Rect), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(string), typeof(string), typeof(string), typeof(float) })]
internal static class Widgets_HorizontalSlider_UiWorkbench_Patch
{
    public static void Prefix(Rect rect, float value, float min, float max, string label, ref RimBridgeUiWorkbench.SliderPatchState __state)
    {
        __state = RimBridgeUiWorkbench.IsTrackingCurrentSurface() ? RimBridgeUiWorkbench.BeginSlider(rect, value, min, max, label) : null;
    }

    public static void Postfix(float roundTo, ref float __result, RimBridgeUiWorkbench.SliderPatchState __state)
    {
        RimBridgeUiWorkbench.EndSlider(__state, roundTo, ref __result);
    }
}

// The other GUI.TextArea overloads call this one. Widgets.TextArea uses it too.
[HarmonyPatch(typeof(GUI), nameof(GUI.TextArea), new[] { typeof(Rect), typeof(string), typeof(int), typeof(GUIStyle) })]
internal static class Gui_TextArea_UiWorkbench_Patch
{
    public static void Prefix(Rect position, ref string text, ref RimBridgeUiWorkbench.TextFieldPatchState __state)
    {
        __state = RimBridgeUiWorkbench.BeginTextField(RimBridgeUiWorkbench.TextAreaSource, position, null, ref text);
    }

    public static void Postfix(ref string __result, RimBridgeUiWorkbench.TextFieldPatchState __state)
    {
        RimBridgeUiWorkbench.EndTextField(__state, ref __result);
    }
}

