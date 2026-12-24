using System.Collections.Concurrent;
using System.Threading;
using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlaybackFacadePositionLockTests
{
    private static readonly TimeSpan DeadlockTimeout = TimeSpan.FromSeconds(2);

    private sealed class BlockingPositionObserver : IPlaybackObserver
    {
        private readonly Action<double, double> _onPosition;

        public BlockingPositionObserver(Action<double, double> onPosition)
        {
            _onPosition = onPosition;
        }

        public void OnFirstFrame() { }
        public void OnStateChanged(PlaybackState state) { }
        public void OnError(string code, string message, bool recoverable) { }
        public void OnHardwareAccelChanged(bool active, string reason) { }
        public void OnPositionChanged(double positionSeconds, double durationSeconds) =>
            _onPosition(positionSeconds, durationSeconds);
    }

    /// <summary>P0-F3: awaits completion without blocking the test thread (no xUnit1031).</summary>
    private static async Task<bool> CompletesWithinAsync(Task task, TimeSpan timeout)
    {
        var completed = await Task.WhenAny(task, Task.Delay(timeout));
        if (completed != task)
        {
            return false;
        }

        await task;
        return true;
    }

    [Fact]
    public async Task Dispose_WhileObserverCallbackBlockedInPositionFanOut_DoesNotDeadlock()
    {
        var fake = new FakePlaybackEngine();
        using var enteredCallback = new ManualResetEventSlim(false);
        using var allowCallbackExit = new ManualResetEventSlim(false);

        var observer = new BlockingPositionObserver((_, _) =>
        {
            enteredCallback.Set();
            allowCallbackExit.Wait(TimeSpan.FromSeconds(5));
        });

        var facade = new PlaybackFacade(fake, observer);

        try
        {
            // First emission runs immediately on background thread and blocks inside observer callback
            // (simulating a timer/engine thread blocked in Dispatcher.Invoke waiting on UI thread).
            var emitTask = Task.Run(() => facade.OnPositionChanged(1.0, 100.0));
            Assert.True(enteredCallback.Wait(TimeSpan.FromSeconds(2)), "Observer callback did not start.");

            // Enqueue a pending position while callback is blocked so Dispose also exercises the pending-flush path.
            facade.OnPositionChanged(2.0, 100.0);

            // UI thread calling Dispose must not block on _positionGate or _positionDeliverGate.
            var disposeTask = Task.Run(() => facade.Dispose());
            Assert.True(
                await CompletesWithinAsync(disposeTask, DeadlockTimeout),
                "Facade.Dispose deadlocked while position fan-out was in progress.");
            Assert.True(fake.Disposed);

            allowCallbackExit.Set();
            Assert.True(
                await CompletesWithinAsync(emitTask, DeadlockTimeout),
                "Emit thread did not finish after callback unblocked.");
        }
        finally
        {
            allowCallbackExit.Set();
        }
    }

    [Fact]
    public async Task Dispose_InsideObserverCallback_DoesNotDeadlock()
    {
        var fake = new FakePlaybackEngine();
        PlaybackFacade? facade = null;
        var callbackRan = false;

        var observer = new BlockingPositionObserver((_, _) =>
        {
            callbackRan = true;
            facade?.Dispose();
        });

        facade = new PlaybackFacade(fake, observer);

        var emitTask = Task.Run(() => facade.OnPositionChanged(5.0, 60.0));
        Assert.True(
            await CompletesWithinAsync(emitTask, DeadlockTimeout),
            "Reentrant Dispose inside OnPositionChanged deadlocked.");
        Assert.True(callbackRan);
        Assert.True(fake.Disposed);
    }

    [Fact]
    public async Task OnPositionChanged_SerializesDeliveryOrder_WithoutConcurrentCallbacks()
    {
        var fake = new FakePlaybackEngine();
        var delivered = new ConcurrentQueue<double>();
        var activeCallbacks = 0;
        var maxConcurrent = 0;

        var observer = new BlockingPositionObserver((pos, _) =>
        {
            var current = Interlocked.Increment(ref activeCallbacks);
            int observed;
            do
            {
                observed = Volatile.Read(ref maxConcurrent);
                if (current <= observed)
                {
                    break;
                }
            }
            while (Interlocked.CompareExchange(ref maxConcurrent, current, observed) != observed);

            Thread.Sleep(20);
            delivered.Enqueue(pos);
            Interlocked.Decrement(ref activeCallbacks);
        });

        using var facade = new PlaybackFacade(fake, observer);

        // Emit 3 distinct throttled updates spaced > 100ms apart.
        facade.OnPositionChanged(1.0, 100.0);
        await Task.Delay(120);
        facade.OnPositionChanged(2.0, 100.0);
        await Task.Delay(120);
        facade.OnPositionChanged(3.0, 100.0);
        await Task.Delay(160);

        var items = delivered.ToArray();
        Assert.Equal(1, maxConcurrent);
        Assert.Equal(new[] { 1.0, 2.0, 3.0 }, items);
    }
}
