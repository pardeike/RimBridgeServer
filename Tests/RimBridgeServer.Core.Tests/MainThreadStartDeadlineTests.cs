using System;
using System.Threading.Tasks;
using RimBridgeServer.Core;
using Xunit;

namespace RimBridgeServer.Core.Tests;

public class MainThreadStartDeadlineTests
{
    [Fact]
    public void ReturnsTrueWhenTheWorkFinishesInTime()
    {
        var cancelled = false;

        var started = MainThreadStartDeadline.WaitUntilStartedOrDone(Task.FromResult(1), () => cancelled = true, 100);

        Assert.True(started);
        Assert.False(cancelled);
    }

    [Fact]
    public void CancelsWorkThatDidNotStart()
    {
        var never = new TaskCompletionSource<int>();
        var cancelled = false;

        var started = MainThreadStartDeadline.WaitUntilStartedOrDone(never.Task, () => cancelled = true, 50);

        Assert.False(started);
        Assert.True(cancelled);
    }

    [Fact]
    public void KeepsWorkThatStartedBeforeTheDeadline()
    {
        var running = new TaskCompletionSource<int>();

        var started = MainThreadStartDeadline.WaitUntilStartedOrDone(running.Task, () => false, 50);

        Assert.True(started);
    }

    [Fact]
    public void TreatsFailedWorkAsDone()
    {
        var failed = Task.FromException<int>(new InvalidOperationException("boom"));

        Assert.True(MainThreadStartDeadline.WaitUntilStartedOrDone(failed, () => true, 50));
    }
}
