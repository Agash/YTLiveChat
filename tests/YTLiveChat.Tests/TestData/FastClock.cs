namespace YTLiveChat.Tests.TestData;

/// <summary>A clock on which time passes many times faster, so waits of seconds and minutes take milliseconds.</summary>
internal sealed class FastClock(double speed) : TimeProvider
{
    private readonly long _start = System.GetTimestamp();

    public override DateTimeOffset GetUtcNow() =>
        Fixtures.Now + (System.GetElapsedTime(_start) * speed);

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period
    ) => System.CreateTimer(callback, state, Scale(dueTime), Scale(period));

    private TimeSpan Scale(TimeSpan time) => time > TimeSpan.Zero ? time / speed : time;
}
