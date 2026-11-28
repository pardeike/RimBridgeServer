using System;
using System.Threading.Tasks;

namespace RimBridgeServer.Core;

// Main-thread tools have no cap on their own run time, so a slow frame or a large save does not count as a timeout.
// But a call that the main thread never starts, for example while RimWorld runs no frames in the background, must not
// wait forever. It would also block the connection and run late, after the caller gave up and maybe retried.
public static class MainThreadStartDeadline
{
    public const int DefaultStartDeadlineMs = 30000;

    // Returns true when the work finished or started within the deadline. Returns false when it was cancelled before
    // it started. cancelIfPending must cancel the work only if it has not started, and return whether it did.
    public static bool WaitUntilStartedOrDone(Task completion, Func<bool> cancelIfPending, int startDeadlineMs)
    {
        if (completion == null)
            throw new ArgumentNullException(nameof(completion));
        if (cancelIfPending == null)
            throw new ArgumentNullException(nameof(cancelIfPending));

        if (WaitQuietly(completion, startDeadlineMs))
            return true;

        return !cancelIfPending();
    }

    private static bool WaitQuietly(Task task, int timeoutMs)
    {
        try
        {
            return task.Wait(timeoutMs);
        }
        catch (AggregateException)
        {
            return true;
        }
    }
}
