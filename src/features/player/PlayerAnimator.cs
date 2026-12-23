using System;
using Godot;
using GodotDoctor.Core;
using GodotDoctor.Core.Primitives;
using static GodotDoctor.Core.Primitives.ValidationCondition;

namespace BloodyShooter.Features.Player;

// Stylized, exaggerated run: big limb swing, forward lean and a bounce on every step.
public partial class PlayerAnimator : Node, IValidatable
{
    [Export] public PlayerController Controller { get; set; } = null!;
    [Export] public Node3D Model { get; set; } = null!;
    [Export] public Node3D LeftArm { get; set; } = null!;
    [Export] public Node3D RightArm { get; set; } = null!;
    [Export] public Node3D LeftLeg { get; set; } = null!;
    [Export] public Node3D RightLeg { get; set; } = null!;
    [Export] public float MaxSwingDegrees { get; set; } = 55f;
    [Export] public float StrideRadiansPerMeter { get; set; } = 1.6f;
    [Export] public float MaxLeanDegrees { get; set; } = 12f;
    [Export] public float BounceHeight { get; set; } = 0.08f;

    private WalkCycle _cycle = null!;

    public Godot.Collections.Array GetValidationConditions()
    {
        ValidationCondition[] conditions =
        [
            ValidationCondition.Simple(MaxSwingDegrees > 0f, "MaxSwingDegrees must be greater than 0", Severity.Error),
            ValidationCondition.Simple(StrideRadiansPerMeter > 0f, "StrideRadiansPerMeter must be greater than 0", Severity.Error),
            ValidationCondition.Simple(BounceHeight >= 0f, "BounceHeight must not be negative", Severity.Error),
        ];
        return conditions.ToGodotArray();
    }

    public override void _Ready()
    {
        if (Controller is null || Model is null || LeftArm is null || RightArm is null || LeftLeg is null || RightLeg is null)
            throw new InvalidOperationException("PlayerAnimator: all node exports must be assigned");
        _cycle = new WalkCycle(Mathf.DegToRad(MaxSwingDegrees), StrideRadiansPerMeter, Controller.MoveSpeed);
    }

    public override void _Process(double delta)
    {
        var horizontalSpeed = new Vector2(Controller.Velocity.X, Controller.Velocity.Z).Length();
        _cycle.Advance(Controller.IsOnFloor() ? horizontalSpeed : 0f, (float)delta);
        ApplyLimbs();
        ApplyBody();
    }

    private void ApplyLimbs()
    {
        LeftLeg.Rotation = new Vector3(_cycle.LegSwing, 0f, 0f);
        RightLeg.Rotation = new Vector3(-_cycle.LegSwing, 0f, 0f);
        LeftArm.Rotation = new Vector3(_cycle.ArmSwing, 0f, 0f);
        RightArm.Rotation = new Vector3(-_cycle.ArmSwing, 0f, 0f);
    }

    private void ApplyBody()
    {
        Model.Rotation = new Vector3(-Mathf.DegToRad(MaxLeanDegrees) * _cycle.Intensity, 0f, 0f);
        Model.Position = new Vector3(0f, BounceHeight * _cycle.Bounce, 0f);
    }
}
