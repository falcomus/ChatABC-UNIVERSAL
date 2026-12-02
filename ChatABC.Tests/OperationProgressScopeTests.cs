using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class OperationProgressScopeTests
{
    [TestMethod]
    public async Task ShortOperationNeverShowsOrClosesAWindow()
    {
        var shown = 0;
        var closed = 0;
        using var scope = new OperationProgressScope(() => shown++, () => closed++);
        scope.Dispose();
        await scope.PendingDisplay;
        Assert.AreEqual(0, shown);
        Assert.AreEqual(0, closed);
    }

    [TestMethod]
    public async Task CompletedShortOperationCannotShowLaterEvenIfDelayIgnoresCancellation()
    {
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = 0;
        using var scope = new OperationProgressScope(() => shown++, () => Assert.Fail("No window opened"),
            _ => release.Task);
        scope.Dispose();
        release.SetResult(true);
        await scope.PendingDisplay;
        Assert.AreEqual(0, shown);
    }

    [TestMethod]
    [DataRow("Success")]
    [DataRow("VerificationFailure")]
    [DataRow("Rollback")]
    [DataRow("ControlledAbort")]
    public async Task LongOperationClosesExactlyOnceOnEveryReturnPath(string outcome)
    {
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = 0;
        var closed = 0;
        var scope = new OperationProgressScope(() => shown++, () => closed++, token => release.Task.WaitAsync(token));
        async Task<string> RunOperationAsync()
        {
            using (scope)
            {
                Assert.AreEqual(0, shown);
                release.SetResult(true);
                await scope.PendingDisplay;
                Assert.AreEqual(1, shown);
                Assert.AreEqual(0, closed);
                return outcome;
            }
        }
        Assert.AreEqual(outcome, await RunOperationAsync());
        scope.Dispose();
        Assert.AreEqual(1, closed);
    }

    [TestMethod]
    public void ExceptionClosesBeforeErrorDialogOrHumanGate()
    {
        var shown = 0;
        var closed = 0;
        var scope = new OperationProgressScope(() => shown++, () => closed++, _ => Task.CompletedTask);
        Assert.Throws<InvalidOperationException>(() =>
        {
            using (scope)
            {
                Assert.AreEqual(1, shown);
                throw new InvalidOperationException("Operation failed");
            }
        });
        // The caller can now show its existing error dialog without a Busy window.
        Assert.AreEqual(1, closed);
    }
}
