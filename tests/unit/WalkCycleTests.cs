using System;
using BloodyShooter.Features.Player;
using BloodyShooter.Tests;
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
    [Criterion("AC-ANM-01")]
    public void Idle_HasNoSwing()
    {
        var cycle = CreateCycle();
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.LegSwing, Tolerance);
        Assert.Equal(0f, cycle.ArmSwing, Tolerance);
    }

    [Fact]
    [Criterion("AC-ANM-02")]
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
    [Criterion("AC-ANM-02")]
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
    [Criterion("AC-ANM-03")]
    public void Walking_ArmsSwingOppositeToLegs()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames / 4);
        Assert.True(cycle.LegSwing * cycle.ArmSwing < 0f);
    }

    [Fact]
    [Criterion("AC-ANM-04")]
    public void Stopping_EasesBackToRest()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames);
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.LegSwing, Tolerance);
    }

    [Fact]
    [Criterion("AC-ANM-06")]
    public void Constructor_RejectsNonPositiveMaxSpeed()
    {
        Assert.Throws<ArgumentException>(() => new WalkCycle(MaxSwing, StrideRadiansPerMeter, 0f));
    }

    [Theory]
    [InlineData(-1f, FrameSeconds)]
    [InlineData(float.NaN, FrameSeconds)]
    [InlineData(1f, -FrameSeconds)]
    [InlineData(1f, float.PositiveInfinity)]
    [Criterion("AC-ANM-06")]
    public void Advance_RejectsInvalidInput(float speed, float deltaSeconds)
    {
        var cycle = CreateCycle();
        Assert.Throws<ArgumentException>(() => cycle.Advance(speed, deltaSeconds));
    }

    [Fact]
    [Criterion("AC-ANM-05")]
    public void Intensity_IsZeroWhenIdleAndFullAtMaxSpeed()
    {
        var cycle = CreateCycle();
        Assert.Equal(0f, cycle.Intensity, Tolerance);
        Run(cycle, MaxSpeed, OneSecondFrames);
        Assert.Equal(1f, cycle.Intensity, Tolerance);
    }

    [Fact]
    [Criterion("AC-ANM-05")]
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

    [Fact]
    [Criterion("AC-ANM-07")]
    public void Idle_HasStraightKneesAndElbows()
    {
        var cycle = CreateCycle();
        Run(cycle, 0f, OneSecondFrames);
        Assert.Equal(0f, cycle.LeftKneeBend, Tolerance);
        Assert.Equal(0f, cycle.RightKneeBend, Tolerance);
        Assert.Equal(0f, cycle.ElbowBend, Tolerance);
    }

    [Fact]
    [Criterion("AC-ANM-07")]
    public void Running_KneesNeverBendForwardAndNeverExceedTheMaximum()
    {
        var cycle = CreateCycle();
        var peak = 0f;
        for (var frame = 0; frame < OneSecondFrames * 3; frame++)
        {
            cycle.Advance(MaxSpeed, FrameSeconds);
            Assert.InRange(cycle.LeftKneeBend, 0f, WalkCycle.MaxKneeBendRadians + Tolerance);
            Assert.InRange(cycle.RightKneeBend, 0f, WalkCycle.MaxKneeBendRadians + Tolerance);
            peak = Math.Max(peak, cycle.LeftKneeBend);
        }
        Assert.True(peak > WalkCycle.MaxKneeBendRadians * 0.95f);
    }

    [Fact]
    [Criterion("AC-ANM-07")]
    public void Running_KneesPeakHalfACycleApart()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames);
        for (var frame = 0; frame < OneSecondFrames; frame++)
        {
            cycle.Advance(MaxSpeed, FrameSeconds);
            // Exactly half a cycle apart means one knee is as bent as the other is relaxed, at every moment.
            Assert.Equal(WalkCycle.MaxKneeBendRadians + WalkCycle.StanceKneeBendRadians, cycle.LeftKneeBend + cycle.RightKneeBend, Tolerance);
        }
    }

    [Fact]
    [Criterion("AC-ANM-07")]
    public void Running_KneeBendsMoreWhileTheLegSwingsForward()
    {
        var cycle = CreateCycle();
        Run(cycle, MaxSpeed, OneSecondFrames);
        float forwardTotal = 0f, backwardTotal = 0f;
        int forwardFrames = 0, backwardFrames = 0;
        var previousSwing = cycle.LegSwing;
        for (var frame = 0; frame < OneSecondFrames * 2; frame++)
        {
            cycle.Advance(MaxSpeed, FrameSeconds);
            if (cycle.LegSwing > previousSwing) { forwardTotal += cycle.LeftKneeBend; forwardFrames++; }
            else { backwardTotal += cycle.LeftKneeBend; backwardFrames++; }
            previousSwing = cycle.LegSwing;
        }
        Assert.True(forwardTotal / forwardFrames > backwardTotal / backwardFrames);
    }

    [Fact]
    [Criterion("AC-ANM-08")]
    public void Running_HoldsElbowsBentAndSlowerSpeedBendsLess()
    {
        var fast = CreateCycle();
        var slow = CreateCycle();
        Run(fast, MaxSpeed, OneSecondFrames);
        Run(slow, MaxSpeed / 4f, OneSecondFrames);
        Assert.Equal(WalkCycle.RunElbowBendRadians, fast.ElbowBend, Tolerance);
        Assert.InRange(slow.ElbowBend, Tolerance, fast.ElbowBend - Tolerance);
    }
}
