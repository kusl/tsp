namespace TravelingSalesman.Cli.Tests;

public sealed class ExecuteTests
{
    [Fact]
    public async Task ExecuteAsync_Success_ReturnsZero()
    {
        using var error = new StringWriter();
        var ran = false;

        var exitCode = await CliApplication.ExecuteAsync(error, () => ran = true, TestContext.Current.CancellationToken);

        Assert.True(ran);
        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task ExecuteAsync_CancelledWhileRunning_ReportsErrorAndReturnsCancelledExitCode()
    {
        using var error = new StringWriter();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var exitCode = await CliApplication.ExecuteAsync(
            error,
            () =>
            {
                cancellation.Cancel();
                cancellation.Token.ThrowIfCancellationRequested();
            },
            cancellation.Token);

        Assert.Equal(ExitCodes.Cancelled, exitCode);
        Assert.Contains("Cancelled", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_DoesNotBlockTheCaller()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var error = new StringWriter();
        using var gate = new ManualResetEventSlim();

        var execution = CliApplication.ExecuteAsync(error, () => gate.Wait(TimeSpan.FromSeconds(10), cancellationToken), cancellationToken);
        var completedBeforeRelease = execution.IsCompleted;
        gate.Set();

        Assert.False(completedBeforeRelease);
        Assert.Equal(ExitCodes.Success, await execution);
    }

    [Fact]
    public async Task ExecuteAsync_OtherExceptions_Propagate()
    {
        using var error = new StringWriter();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CliApplication.ExecuteAsync(error, static () => throw new InvalidOperationException(), TestContext.Current.CancellationToken));
    }
}
