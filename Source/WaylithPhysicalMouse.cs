using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RimBridgeServer;

// Waylith's GUI backend derives Event.current.mousePosition from its physical mouse each time a group or clip begins or
// ends. Event.type also reports a mouse event as Ignore while the physical mouse lies outside the current clip. A
// synthetic click therefore moves the backend's physical mouse to the clicked point while the event is current, and
// moves it back afterwards. Without the Waylith backend, for example under Unity, these calls do nothing.
internal static class WaylithPhysicalMouse
{
    private static readonly Type BackendType = AccessTools.TypeByName("RimWorldWaylith.Imgui.ImGuiGuiBackend");
    private static readonly FieldInfo PhysMouse = BackendType == null ? null : AccessTools.Field(BackendType, "physMouse");
    private static readonly MethodInfo UpdateEventMouse = BackendType == null ? null : AccessTools.Method(BackendType, "UpdateEventMouse");
    private static readonly MethodInfo GuiToDevicePoint = BackendType == null ? null : AccessTools.Method(BackendType, "GuiToDevicePoint", [typeof(Vector2)]);
    private static readonly Func<object> CurrentBackend = CreateCurrentBackendReader();

    private static Func<object> CreateCurrentBackendReader()
    {
        var holder = AccessTools.TypeByName("UnityStubs.Gui.GuiBackend");
        if (holder == null)
            return null;

        var property = AccessTools.Property(holder, "Current");
        if (property != null)
            return () => property.GetValue(null);

        var field = AccessTools.Field(holder, "Current");
        return field == null ? null : () => field.GetValue(null);
    }

    // Moves the physical mouse to a point in the GUI coordinates of the current group. Returns the previous value for
    // Restore, or null when the backend is not Waylith's.
    public static object MoveTo(Vector2 guiPoint)
    {
        var backend = Backend();
        if (backend == null)
            return null;

        var device = (Vector2)GuiToDevicePoint.Invoke(backend, [guiPoint]);
        var previous = PhysMouse.GetValue(backend);
        PhysMouse.SetValue(backend, Activator.CreateInstance(PhysMouse.FieldType, device.x, device.y));
        UpdateEventMouse.Invoke(backend, null);
        return previous;
    }

    // Call after the real event is current again, so that its mouse position comes from the real physical mouse.
    public static void Restore(object previous)
    {
        var backend = previous == null ? null : Backend();
        if (backend == null)
            return;

        PhysMouse.SetValue(backend, previous);
        UpdateEventMouse.Invoke(backend, null);
    }

    private static object Backend()
    {
        if (PhysMouse == null || UpdateEventMouse == null || GuiToDevicePoint == null || CurrentBackend == null)
            return null;

        var backend = CurrentBackend();
        return backend != null && BackendType.IsInstanceOfType(backend) ? backend : null;
    }
}
