using System;
using BloodyShooter.Features.Player;
using Xunit;

namespace BloodyShooter.Unit;

public class WalkCycleTests
{
    private const float MaxSwing = 0.7f;
    private const float StrideRadiansPerMeter = 1.5f;
    private const float MaxSpeed = 6f;
    private const float FrameSeconds = 1f / 60f;
    private const int OneSecondFrames = 60;
    private const float Tolerance = 0.0001f;

    private static WalkCycle CreateCycle() => new(MaxSwing, StrideRadiansPerMeter, MaxSpeed);

    private static void Run(WalkCycle cycle, float speed, int frames)
    {
        for (var frame = 0; frame < frames; frame++) cycle.Advance(speed, FrameSeconds);
    }

    [Fact]
    public void Idle_HasNoSwing()
    {
        var cycle = CreateCycle();
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.LegSwing, Tolerance);
        Assert.Equal(0f, cycle.ArmSwing, Tolerance);
    }

    [Fact]
    public void Walking_SwingStaysWithinMaxAndReachesIt()
    {
        var cycle = CreateCycle();
        var peak = 0f;
        for (var frame = 0; frame < OneSecondFrames * 3; frame++)
        {
            cycle.Advance(MaxSpeed, FrameSeconds);
            peak = Math.Max(peak, Math.Abs(cycle.LegSwing));
            Assert.InRange(cycle.LegSwing, -MaxSwing - Tolerance, MaxSwing + Tolerance);
        }
        Assert.True(peak > MaxSwing * 0.95f);
    }

    [Fact]
    public void Walking_SlowerSpeedSwingsLess()
    {
        var slow = CreateCycle();
        var fast = CreateCycle();
        float slowPeak = 0f, fastPeak = 0f;
        for (var frame = 0; frame < OneSecondFrames * 3; frame++)
        {
            slow.Advance(MaxSpeed / 4f, FrameSeconds);
            fast.Advance(MaxSpeed, FrameSeconds);
            slowPeak = Math.Max(slowPeak, Math.Abs(slow.LegSwing));
            fastPeak = Math.Max(fastPeak, Math.Abs(fast.LegSwing));
        }
        Assert.True(slowPeak < fastPeak);
    }

    [Fact]
    public void Walking_ArmsSwingOppositeToLegs()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames / 4);
        Assert.True(cycle.LegSwing * cycle.ArmSwing < 0f);
    }

    [Fact]
    public void Stopping_EasesBackToRest()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames);
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.LegSwing, Tolerance);
    }

    [Fact]
    public void Constructor_RejectsNonPositiveMaxSpeed()
    {
        Assert.Throws<ArgumentException>(() => new WalkCycle(MaxSwing, StrideRadiansPerMeter, 0f));
    }

    [Theory]
    [InlineData(-1f, FrameSeconds)]
    [InlineData(float.NaN, FrameSeconds)]
    [InlineData(1f, -FrameSeconds)]
    [InlineData(1f, float.PositiveInfinity)]
    public void Advance_RejectsInvalidInput(float speed, float deltaSeconds)
    {
        var cycle = CreateCycle();
        Assert.Throws<ArgumentException>(() => cycle.Advance(speed, deltaSeconds));
    }

    [Fact]
    public void Intensity_IsZeroWhenIdleAndFullAtMaxSpeed()
    {
        var cycle = CreateCycle();
        Assert.Equal(0f, cycle.Intensity, Tolerance);
        Run(cycle, MaxSpeed, OneSecondFrames);
        Assert.Equal(1f, cycle.Intensity, Tolerance);
    }

    [Fact]
    public void Bounce_StaysBetweenZeroAndOneAndIsZeroWhenIdle()
    {
        var cycle = CreateCycle();
        Assert.Equal(0f, cycle.Bounce, Tolerance);
        for (var frame = 0; frame < OneSecondFrames * 3; frame++)
        {
            cycle.Advance(MaxSpeed, FrameSeconds);
            Assert.InRange(cycle.Bounce, 0f, 1f);
        }
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.Bounce, Tolerance);
    }
}
