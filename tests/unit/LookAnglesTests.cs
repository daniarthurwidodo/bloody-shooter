using System;
using BloodyShooter.Features.Camera;
using BloodyShooter.Tests;
using Xunit;

namespace BloodyShooter.Unit;

public class LookAnglesTests
{
    private const float MinPitch = -1f;
    private const float MaxPitch = 0.5f;
    private const float Delta = 0.25f;

    private static LookAngles CreateLook() => new(MinPitch, MaxPitch);

    [Fact]
    [Criterion("AC-CAM-03")]
    public void Apply_PositiveX_TurnsYawNegative()
    {
        var look = CreateLook();
        look.Apply(Delta, 0f);
        Assert.Equal(-Delta, look.Yaw);
    }

    [Fact]
    [Criterion("AC-CAM-03")]
    public void Apply_NegativeY_RaisesPitch()
    {
        var look = CreateLook();
        look.Apply(0f, -Delta);
        Assert.Equal(Delta, look.Pitch);
    }

    [Fact]
    [Criterion("AC-CAM-03")]
    public void Apply_ClampsPitchToMax()
    {
        var look = CreateLook();
        look.Apply(0f, -10f);
        Assert.Equal(MaxPitch, look.Pitch);
    }

    [Fact]
    [Criterion("AC-CAM-03")]
    public void Apply_ClampsPitchToMin()
    {
        var look = CreateLook();
        look.Apply(0f, 10f);
        Assert.Equal(MinPitch, look.Pitch);
    }

    [Fact]
    [Criterion("AC-CAM-04")]
    public void Constructor_RejectsMinAboveMax()
    {
        Assert.Throws<ArgumentException>(() => new LookAngles(MaxPitch, MinPitch));
    }

    [Fact]
    [Criterion("AC-CAM-04")]
    public void Apply_RejectsNonFiniteInput()
    {
        var look = CreateLook();
        Assert.Throws<ArgumentException>(() => look.Apply(float.NaN, 0f));
    }
}
