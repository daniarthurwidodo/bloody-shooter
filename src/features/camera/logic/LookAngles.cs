using System;

namespace BloodyShooter.Features.Camera;

public sealed class LookAngles
{
    private readonly float _minPitch;
    private readonly float _maxPitch;

    public LookAngles(float minPitchRadians, float maxPitchRadians)
    {
        if (minPitchRadians > maxPitchRadians) throw new ArgumentException("min pitch must not exceed max pitch");
        _minPitch = minPitchRadians;
        _maxPitch = maxPitchRadians;
    }

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }

    public void Apply(float deltaX, float deltaY)
    {
        if (!float.IsFinite(deltaX) || !float.IsFinite(deltaY)) throw new ArgumentException("look delta must be finite");
        Yaw -= deltaX;
        Pitch = Math.Clamp(Pitch - deltaY, _minPitch, _maxPitch);
    }
}
