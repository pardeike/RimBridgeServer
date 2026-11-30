using RimWorld;
using Verse;

namespace RimBridgeServer;

// The game clock as the player sees it. Without a multiplayer session it is the TickManager. In a session, the
// multiplayer mod runs the clock, and the TickManager only mirrors it for some UI code. A change in a session is a
// command that the game runs later. Use these members on the main thread.
internal static class RimBridgeClock
{
    public static RimBridgeClockState Read()
    {
        if (Current.Game == null || Find.TickManager == null)
            return default;

        if (RimBridgeMultiplayer.InSession)
        {
            // Every tool reply reads the clock. If the adapter cannot read it, report the TickManager instead.
            try
            {
                var state = RimBridgeMultiplayer.Adapter.ReadClock();
                if (state.Available)
                    return state;
            }
            catch (System.Exception)
            {
            }
        }

        var tickManager = Find.TickManager;
        return new RimBridgeClockState(true, tickManager.CurTimeSpeed, tickManager.Paused, tickManager.ForcePaused, tickManager.TicksGame);
    }

    // Returns null when the speed is set or requested, else the reason why not.
    public static string SetSpeed(TimeSpeed speed)
    {
        if (Current.Game == null || Find.TickManager == null)
            return "No game is loaded.";
        if (RimBridgeMultiplayer.InSession)
            return RequestInSession(speed);

        Find.TickManager.CurTimeSpeed = speed;
        return null;
    }

    // TickManager.Paused is also true while a window, a long event or a cutscene forces a pause (ForcePaused), and
    // TogglePaused only looks at the time speed. So pause decisions read and set the time speed, never Paused.
    // Otherwise a forced pause hides the real speed: a "pause" leaves the game running after the window closes, and
    // an "unpause" sets the speed to Paused.
    public static string SetPaused(bool pause)
    {
        if (Current.Game == null || Find.TickManager == null)
            return "No game is loaded.";

        if (RimBridgeMultiplayer.InSession)
        {
            if ((Read().Speed == TimeSpeed.Paused) == pause)
                return null;
            return RequestInSession(pause ? TimeSpeed.Paused : TimeSpeed.Normal);
        }

        var tickManager = Find.TickManager;
        if ((tickManager.CurTimeSpeed == TimeSpeed.Paused) == pause)
            return null;

        tickManager.TogglePaused();
        if (pause && tickManager.CurTimeSpeed != TimeSpeed.Paused)
            tickManager.CurTimeSpeed = TimeSpeed.Paused;
        return null;
    }

    private static string RequestInSession(TimeSpeed speed)
    {
        try
        {
            return RimBridgeMultiplayer.Adapter.RequestTimeSpeed(speed);
        }
        catch (System.Exception ex)
        {
            return $"{RimBridgeMultiplayer.Adapter.Name} refused the time change: {(ex.InnerException ?? ex).Message}";
        }
    }
}
