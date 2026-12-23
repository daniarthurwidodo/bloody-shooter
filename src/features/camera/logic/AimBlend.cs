using System;

namespace BloodyShooter.Features.Camera;

public sealed class AimBlend
{
    private readonly float _blendPerSecond;

    public AimBlend(float blendPerSecond)
    {
        if (!(blendPerSecond > 0f)) throw new ArgumentException("blend rate must be positive");
        _blendPerSecond = blendPerSecond;
    }

    public float Value { get; private set; }

    public void Advance(bool isAiming, float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0f) throw new ArgumentException("delta must be finite and not negative");
        var step = _blendPerSecond * deltaSeconds;
        Value = Math.Clamp(Value + (isAiming ? step : -step), 0f, 1f);
    }
}
