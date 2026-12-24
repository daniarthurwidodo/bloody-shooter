using System;
using BloodyShooter.Features.Camera;
using BloodyShooter.Tests;
using Xunit;

namespace BloodyShooter.Unit;

public class AimBlendTests
{
    private const float BlendPerSecond = 10f;
    private const float FrameSeconds = 1f / 60f;
    private const int HalfSecondFrames = 30;
    private const float Tolerance = 0.0001f;

    private static void Run(AimBlend blend, bool isAiming, int frames)
    {
        for (var frame = 0; frame < frames; frame++) blend.Advance(isAiming, FrameSeconds);
    }

    [Fact]
    [Criterion("AC-CAM-02")]
    public void StartsAtHip()
    {
        Assert.Equal(0f, new AimBlend(BlendPerSecond).Value, Tolerance);
    }

    [Fact]
    [Criterion("AC-CAM-02")]
    public void Aiming_ReachesFullAndStaysClamped()
    {
        var blend = new AimBlend(BlendPerSecond);
        Run(blend, true, HalfSecondFrames);
        Assert.Equal(1f, blend.Value, Tolerance);
    }

    [Fact]
    [Criterion("AC-CAM-02")]
    public void Releasing_ReturnsToHipAndStaysClamped()
    {
        var blend = new AimBlend(BlendPerSecond);
        Run(blend, true, HalfSecondFrames);
        Run(blend, false, HalfSecondFrames);
        Assert.Equal(0f, blend.Value, Tolerance);
    }

    [Fact]
    [Criterion("AC-CAM-02")]
    public void Aiming_BlendsGraduallyNotInstantly()
    {
        var blend = new AimBlend(BlendPerSecond);
        blend.Advance(true, FrameSeconds);
        Assert.InRange(blend.Value, Tolerance, 1f - Tolerance);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [Criterion("AC-CAM-04")]
    public void Constructor_RejectsNonPositiveRate(float rate)
    {
        Assert.Throws<ArgumentException>(() => new AimBlend(rate));
    }

    [Theory]
    [InlineData(-FrameSeconds)]
    [InlineData(float.NaN)]
    [Criterion("AC-CAM-04")]
    public void Advance_RejectsInvalidDelta(float deltaSeconds)
    {
        Assert.Throws<ArgumentException>(() => new AimBlend(BlendPerSecond).Advance(true, deltaSeconds));
    }
}
