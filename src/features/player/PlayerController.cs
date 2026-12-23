using System;
using BloodyShooter.Core;
using Godot;
using GodotDoctor.Core;
using GodotDoctor.Core.Primitives;
using static GodotDoctor.Core.Primitives.ValidationCondition;

namespace BloodyShooter.Features.Player;

public partial class PlayerController : CharacterBody3D, IValidatable
{
    [Export] public float MoveSpeed { get; set; } = 6.0f;
    [Export] public float Acceleration { get; set; } = 40.0f;
    [Export] public float JumpVelocity { get; set; } = 5.0f;
    [Export] public float TurnSpeed { get; set; } = 12.0f;
    [Export] public Node3D? Visual { get; set; }

    public Godot.Collections.Array GetValidationConditions()
    {
        ValidationCondition[] conditions =
        [
            ValidationCondition.Simple(MoveSpeed > 0f, "MoveSpeed must be greater than 0", Severity.Error),
            ValidationCondition.Simple(Acceleration > 0f, "Acceleration must be greater than 0", Severity.Error),
            ValidationCondition.Simple(JumpVelocity > 0f, "JumpVelocity must be greater than 0", Severity.Error),
            ValidationCondition.Simple(TurnSpeed > 0f, "TurnSpeed must be greater than 0", Severity.Error),
        ];
        return conditions.ToGodotArray();
    }

    public override void _Ready()
    {
        if (Visual is null) throw new InvalidOperationException("PlayerController.Visual must be assigned");
    }

    public override void _PhysicsProcess(double delta)
    {
        var deltaSeconds = (float)delta;
        var cameraYaw = GetViewport().GetCamera3D()?.GlobalRotation.Y ?? 0f;
        Velocity = BuildVelocity(ReadMoveDirection(cameraYaw), deltaSeconds);
        MoveAndSlide();
        FaceYaw(cameraYaw, deltaSeconds);
    }

    private static Vector3 ReadMoveDirection(float cameraYaw)
    {
        var input = Input.GetVector(
            InputActions.MoveLeft,
            InputActions.MoveRight,
            InputActions.MoveForward,
            InputActions.MoveBack);
        return new Vector3(input.X, 0f, input.Y).Rotated(Vector3.Up, cameraYaw);
    }

    private Vector3 BuildVelocity(Vector3 moveDirection, float deltaSeconds)
    {
        var targetHorizontal = new Vector2(moveDirection.X, moveDirection.Z) * MoveSpeed;
        var horizontal = new Vector2(Velocity.X, Velocity.Z).MoveToward(targetHorizontal, Acceleration * deltaSeconds);
        return new Vector3(horizontal.X, ComputeVerticalVelocity(deltaSeconds), horizontal.Y);
    }

    private float ComputeVerticalVelocity(float deltaSeconds)
    {
        if (!IsOnFloor()) return Velocity.Y + GetGravity().Y * deltaSeconds;
        return Input.IsActionJustPressed(InputActions.Jump) ? JumpVelocity : 0f;
    }

    // Shooter style: the body always faces where the camera looks, so movement strafes.
    private void FaceYaw(float targetYaw, float deltaSeconds)
    {
        if (Visual is null) return;
        var turnWeight = Mathf.Min(TurnSpeed * deltaSeconds, 1f);
        var rotation = Visual.Rotation;
        rotation.Y = Mathf.LerpAngle(rotation.Y, targetYaw, turnWeight);
        Visual.Rotation = rotation;
    }
}
