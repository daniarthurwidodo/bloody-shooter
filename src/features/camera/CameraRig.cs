using System;
using BloodyShooter.Core;
using Godot;
using GodotDoctor.Core;
using GodotDoctor.Core.Primitives;
using static GodotDoctor.Core.Primitives.ValidationCondition;

namespace BloodyShooter.Features.Camera;

// Over-the-shoulder third-person camera: shifted to the right shoulder, zooms in while aiming.
public partial class CameraRig : Node3D, IValidatable
{
    private const string SpringArmNodePath = "SpringArm3D";
    private const string CameraNodePath = "SpringArm3D/Camera3D";

    [Export] public Node3D? Target { get; set; }
    [Export] public float FollowHeight { get; set; } = 1.6f;
    [Export] public float ShoulderOffset { get; set; } = 0.7f;
    [Export] public float HipArmLength { get; set; } = 3.2f;
    [Export] public float AimArmLength { get; set; } = 2.4f;
    [Export] public float HipFov { get; set; } = 75f;
    [Export] public float AimFov { get; set; } = 55f;
    [Export] public float AimBlendPerSecond { get; set; } = 10f;
    [Export] public float PointerSensitivity { get; set; } = 0.003f;
    [Export] public float StickLookSpeed { get; set; } = 2.5f;
    [Export] public float MinPitchDegrees { get; set; } = -60f;
    [Export] public float MaxPitchDegrees { get; set; } = 30f;

    private LookAngles _look = null!;
    private AimBlend _aim = null!;
    private SpringArm3D _arm = null!;
    private Camera3D _camera = null!;

    public Godot.Collections.Array GetValidationConditions()
    {
        ValidationCondition[] conditions =
        [
            ValidationCondition.Simple(MinPitchDegrees <= MaxPitchDegrees, "MinPitchDegrees must not exceed MaxPitchDegrees", Severity.Error),
            ValidationCondition.Simple(HipArmLength > 0f && AimArmLength > 0f, "Arm lengths must be greater than 0", Severity.Error),
            ValidationCondition.Simple(HipFov > 0f && AimFov > 0f, "Field of view values must be greater than 0", Severity.Error),
            ValidationCondition.Simple(AimBlendPerSecond > 0f, "AimBlendPerSecond must be greater than 0", Severity.Error),
            ValidationCondition.Simple(PointerSensitivity > 0f, "PointerSensitivity must be greater than 0", Severity.Error),
            ValidationCondition.Simple(StickLookSpeed > 0f, "StickLookSpeed must be greater than 0", Severity.Error),
        ];
        return conditions.ToGodotArray();
    }

    public override void _Ready()
    {
        if (Target is null) throw new InvalidOperationException("CameraRig.Target must be assigned");
        _arm = GetNode<SpringArm3D>(SpringArmNodePath);
        _camera = GetNode<Camera3D>(CameraNodePath);
        _arm.Position = new Vector3(ShoulderOffset, 0f, 0f);
        if (Target is CollisionObject3D body) _arm.AddExcludedObject(body.GetRid());

        _look = new LookAngles(Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));
        _aim = new AimBlend(AimBlendPerSecond);
        SetProcessUnhandledInput(!Platform.IsMobile);
        if (!Platform.IsMobile) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Process(double delta)
    {
        if (Target is null) return;
        var deltaSeconds = (float)delta;
        ApplyStickLook(deltaSeconds);
        ApplyAim(deltaSeconds);
        GlobalPosition = Target.GlobalPosition + Vector3.Up * FollowHeight;
        Rotation = new Vector3(_look.Pitch, _look.Yaw, 0f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var isCaptured = Input.MouseMode == Input.MouseModeEnum.Captured;
        if (@event is InputEventMouseMotion motion && isCaptured) LookPixels(motion.Relative);
        else if (@event.IsActionPressed(InputActions.ReleaseMouse)) Input.MouseMode = Input.MouseModeEnum.Visible;
        else if (@event is InputEventMouseButton { Pressed: true } && !isCaptured) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void LookPixels(Vector2 pixelDelta)
    {
        var radians = pixelDelta * PointerSensitivity;
        _look.Apply(radians.X, radians.Y);
    }

    private void ApplyStickLook(float deltaSeconds)
    {
        var stick = Input.GetVector(
            InputActions.LookLeft,
            InputActions.LookRight,
            InputActions.LookUp,
            InputActions.LookDown);
        var radians = stick * StickLookSpeed * deltaSeconds;
        _look.Apply(radians.X, radians.Y);
    }

    private void ApplyAim(float deltaSeconds)
    {
        _aim.Advance(Input.IsActionPressed(InputActions.Aim), deltaSeconds);
        _arm.SpringLength = Mathf.Lerp(HipArmLength, AimArmLength, _aim.Value);
        _camera.Fov = Mathf.Lerp(HipFov, AimFov, _aim.Value);
    }
}
