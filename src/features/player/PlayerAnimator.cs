using System;
using Godot;
using GodotDoctor.Core;
using GodotDoctor.Core.Primitives;
using static GodotDoctor.Core.Primitives.ValidationCondition;

namespace BloodyShooter.Features.Player;

// Stylized, exaggerated run: big limb swing, bent knees and elbows, forward lean and a bounce on every step.
public partial class PlayerAnimator : Node, IValidatable
{
    [Export] public PlayerController Controller { get; set; } = null!;
    [Export] public Node3D Model { get; set; } = null!;
    [Export] public Skeleton3D Skeleton { get; set; } = null!;
    [Export] public float MaxSwingDegrees { get; set; } = 55f;
    [Export] public float StrideRadiansPerMeter { get; set; } = 1.6f;
    [Export] public float MaxLeanDegrees { get; set; } = 12f;
    [Export] public float BounceHeight { get; set; } = 0.08f;

    private const string LeftSide = "Left";
    private const string RightSide = "Right";
    private const string UpperArmBoneSuffix = "UpperArm";
    private const string LowerArmBoneSuffix = "LowerArm";
    private const string UpperLegBoneSuffix = "UpperLeg";
    private const string LowerLegBoneSuffix = "LowerLeg";
    private const string FootBoneSuffix = "Foot";
    // How much the ankle cancels the leg's angle so the boot stays roughly level instead of pointing down or up.
    private const float FootLevelRatio = 0.7f;

    private readonly record struct LimbBone(int Index, Basis ParentRest, Basis Rest);

    private readonly record struct Leg(LimbBone Thigh, LimbBone Shin, LimbBone Foot);

    private readonly record struct Arm(LimbBone Upper, LimbBone Lower);

    private WalkCycle _cycle = null!;
    private Arm _leftArm;
    private Arm _rightArm;
    private Leg _leftLeg;
    private Leg _rightLeg;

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
        if (Controller is null || Model is null || Skeleton is null)
            throw new InvalidOperationException("PlayerAnimator: Controller, Model and Skeleton must be assigned");
        _cycle = new WalkCycle(Mathf.DegToRad(MaxSwingDegrees), StrideRadiansPerMeter, Controller.MoveSpeed);
        _leftArm = FindArm(LeftSide);
        _rightArm = FindArm(RightSide);
        _leftLeg = FindLeg(LeftSide);
        _rightLeg = FindLeg(RightSide);
    }

    private Arm FindArm(string side) => new(FindLimbBone(side + UpperArmBoneSuffix), FindLimbBone(side + LowerArmBoneSuffix));

    private Leg FindLeg(string side) =>
        new(FindLimbBone(side + UpperLegBoneSuffix), FindLimbBone(side + LowerLegBoneSuffix), FindLimbBone(side + FootBoneSuffix));

    private LimbBone FindLimbBone(string boneName)
    {
        var index = Skeleton.FindBone(boneName);
        if (index < 0)
            throw new InvalidOperationException($"PlayerAnimator: skeleton has no bone '{boneName}'");
        var parentIndex = Skeleton.GetBoneParent(index);
        var parentRest = parentIndex < 0 ? Basis.Identity : Skeleton.GetBoneGlobalRest(parentIndex).Basis.Orthonormalized();
        return new LimbBone(index, parentRest, Skeleton.GetBoneGlobalRest(index).Basis.Orthonormalized());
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
        PoseLeg(_leftLeg, _cycle.LegSwing, _cycle.LeftKneeBend);
        PoseLeg(_rightLeg, -_cycle.LegSwing, _cycle.RightKneeBend);
        PoseArm(_leftArm, _cycle.ArmSwing);
        PoseArm(_rightArm, -_cycle.ArmSwing);
    }

    // Angles are rotations around the model's X axis: positive swings forward. The knee only bends backward.
    private void PoseLeg(Leg leg, float thighAngle, float kneeBend)
    {
        var shinAngle = -kneeBend;
        PoseBone(leg.Thigh, 0f, thighAngle);
        PoseBone(leg.Shin, thighAngle, shinAngle);
        PoseBone(leg.Foot, thighAngle + shinAngle, -(thighAngle + shinAngle) * FootLevelRatio);
    }

    private void PoseArm(Arm arm, float shoulderAngle)
    {
        PoseBone(arm.Upper, 0f, shoulderAngle);
        PoseBone(arm.Lower, shoulderAngle, _cycle.ElbowBend);
    }

    // Godot 4 bone poses are local transforms that replace the rest pose, not offsets from it. The wanted global
    // rotation (swing around the model's X axis, then the bone's rest) is turned into a local one using the
    // parent's global rotation, which the same swing has already moved by parentAngle.
    private void PoseBone(LimbBone bone, float parentAngle, float ownAngle)
    {
        var parentGlobal = new Basis(Vector3.Right, parentAngle) * bone.ParentRest;
        var wantedGlobal = new Basis(Vector3.Right, parentAngle + ownAngle) * bone.Rest;
        var localPose = parentGlobal.Inverse() * wantedGlobal;
        Skeleton.SetBonePoseRotation(bone.Index, localPose.GetRotationQuaternion());
    }

    private void ApplyBody()
    {
        Model.Rotation = new Vector3(-Mathf.DegToRad(MaxLeanDegrees) * _cycle.Intensity, 0f, 0f);
        Model.Position = new Vector3(0f, BounceHeight * _cycle.Bounce, 0f);
    }
}
