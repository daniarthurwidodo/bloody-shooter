using System;

namespace BloodyShooter.Features.Player;

public sealed class WalkCycle
{
    private const float AmplitudeBlendPerSecond = 6f;
    private const float ArmToLegSwingRatio = 1f;
    // The knee bends most just after toe-off, so its peak lags the leg passing under the body.
    private const float KneePeakPhaseShiftRadians = 0.6f;

    public const float StanceKneeBendRadians = 0.35f;
    public const float MaxKneeBendRadians = 1.4f;
    public const float RunElbowBendRadians = 1.4f;

    private readonly float _maxSwingRadians;
    private readonly float _strideRadiansPerMeter;
    private readonly float _maxSpeed;
    private float _phase;
    private float _amplitude;

    public WalkCycle(float maxSwingRadians, float strideRadiansPerMeter, float maxSpeed)
    {
        if (maxSpeed <= 0f) throw new ArgumentException("max speed must be positive");
        _maxSwingRadians = maxSwingRadians;
        _strideRadiansPerMeter = strideRadiansPerMeter;
        _maxSpeed = maxSpeed;
    }

    public float LegSwing => _amplitude * _maxSwingRadians * MathF.Sin(_phase);

    public float Intensity => _amplitude;

    public float Bounce => _amplitude * MathF.Abs(MathF.Cos(_phase));

    public float ArmSwing => -LegSwing * ArmToLegSwingRatio;

    public float LeftKneeBend => KneeBend(0f);

    public float RightKneeBend => KneeBend(MathF.PI);

    public float ElbowBend => _amplitude * RunElbowBendRadians;

    private float KneeBend(float phaseOffset)
    {
        var swingWeight = (1f + MathF.Cos(_phase + KneePeakPhaseShiftRadians + phaseOffset)) / 2f;
        return _amplitude * (StanceKneeBendRadians + (MaxKneeBendRadians - StanceKneeBendRadians) * swingWeight);
    }

    public void Advance(float speed, float deltaSeconds)
    {
        if (!float.IsFinite(speed) || speed < 0f) throw new ArgumentException("speed must be finite and not negative");
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0f) throw new ArgumentException("delta must be finite and not negative");

        var targetAmplitude = Math.Clamp(speed / _maxSpeed, 0f, 1f);
        var maxBlendStep = AmplitudeBlendPerSecond * deltaSeconds;
        _amplitude += Math.Clamp(targetAmplitude - _amplitude, -maxBlendStep, maxBlendStep);
        _phase = (_phase + speed * _strideRadiansPerMeter * deltaSeconds) % MathF.Tau;
    }
}
