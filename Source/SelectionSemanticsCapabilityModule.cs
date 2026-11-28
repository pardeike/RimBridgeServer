namespace RimBridgeServer;

internal sealed class SelectionSemanticsCapabilityModule
{
    public object GetSelectionSemantics()
    {
        return RimWorldSelectionSemantics.GetSelectionSemanticsResponse();
    }

    public object ListSelectedGizmos(int offset = 0)
    {
        return RimWorldSelectionSemantics.ListSelectedGizmosResponse(offset);
    }

    public object ExecuteGizmo(string gizmoId)
    {
        return RimWorldSelectionSemantics.ExecuteGizmoResponse(gizmoId);
    }
}
