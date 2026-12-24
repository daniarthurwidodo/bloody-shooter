using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BloodyShooter.Core;
using BloodyShooter.Tests;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BloodyShooter.E2E;

[TestSuite]
public class CharacterRigE2ETest
{
    private const string LevelScenePath = "res://src/features/level/Level.tscn";
    private const string SkeletonNodeName = "Skeleton3D";
    private const string CharacterMeshNodeName = "Character";
    private const uint SettleMillis = 600;
    private const int RunSamples = 24;
    private const uint RunSampleMillis = 50;

    private const float GroundToleranceMeters = 0.02f;
    private const float MinCharacterHeight = 2.0f;
    private const float MaxCharacterHeight = 2.2f;

    private const float MinLegSwingDegrees = 20f;
    private const float MaxUpperLimbSwingDegrees = 60f;
    private const float LegSwingMatchToleranceDegrees = 1f;
    private const float OppositePhaseToleranceRadiansSquared = 0.0001f;
    private const float SidewaysToleranceMeters = 0.01f;

    private const float MinJointBendDegrees = 45f;
    private const float MaxKneeBendDegrees = 100f;
    private const float BendToleranceDegrees = 1f;

    private const string LeftUpperLeg = "LeftUpperLeg";
    private const string LeftLowerLeg = "LeftLowerLeg";
    private const string RightUpperLeg = "RightUpperLeg";
    private const string RightLowerLeg = "RightLowerLeg";
    private const string LeftUpperArm = "LeftUpperArm";
    private const string LeftLowerArm = "LeftLowerArm";
    private const string RightUpperArm = "RightUpperArm";
    private const string RightLowerArm = "RightLowerArm";

    private static readonly string[] RequiredBoneNames =
    [
        "Hips", "Spine", "Head",
        LeftUpperArm, LeftLowerArm, RightUpperArm, RightLowerArm,
        LeftUpperLeg, LeftLowerLeg, "LeftFoot", RightUpperLeg, RightLowerLeg, "RightFoot",
    ];

    // The far end of each bone in the rest pose (GDD "Character model" skeleton), in skeleton space.
    private readonly record struct LimbProbe(string BoneName, Vector3 RestTip);

    private static readonly LimbProbe[] LimbProbes =
    [
        new(LeftUpperLeg, new Vector3(-0.16f, 0.47f, 0f)),
        new(LeftLowerLeg, new Vector3(-0.16f, 0.13f, 0f)),
        new(RightUpperLeg, new Vector3(0.16f, 0.47f, 0f)),
        new(RightLowerLeg, new Vector3(0.16f, 0.13f, 0f)),
        new(LeftUpperArm, new Vector3(-0.42f, 1.22f, 0f)),
        new(LeftLowerArm, new Vector3(-0.42f, 0.90f, 0f)),
        new(RightUpperArm, new Vector3(0.42f, 1.22f, 0f)),
        new(RightLowerArm, new Vector3(0.42f, 0.90f, 0f)),
    ];

    // Angles are measured from "hanging straight down" and are positive when the limb points forward (-Z).
    private readonly record struct PoseSample(IReadOnlyDictionary<string, float> Angles, float Sideways)
    {
        public float Angle(string boneName) => Angles[boneName];

        public float KneeBend(string upperLeg, string lowerLeg) => Angle(upperLeg) - Angle(lowerLeg);

        public float ElbowBend(string upperArm, string lowerArm) => Angle(lowerArm) - Angle(upperArm);
    }

    [TestCase]
    [Criterion("AC-CHR-01")]
    [RequireGodotRuntime]
    public void CharacterModel_StandsOnGroundAndMatchesGddHeight()
    {
        var bounds = LoadCharacterMesh().GetAabb();

        AssertThat(Mathf.Abs(bounds.Position.Y) < GroundToleranceMeters).IsTrue();
        AssertThat(bounds.End.Y > MinCharacterHeight && bounds.End.Y < MaxCharacterHeight).IsTrue();
    }

    [TestCase]
    [Criterion("AC-CHR-02")]
    [RequireGodotRuntime]
    public void CharacterSkeleton_HasEveryRequiredBone()
    {
        var skeleton = LoadSkeleton();

        foreach (var boneName in RequiredBoneNames)
            AssertThat(skeleton.FindBone(boneName) >= 0).IsTrue();
    }

    [TestCase]
    [Criterion("AC-CHR-05")]
    [RequireGodotRuntime]
    public void CharacterModel_FacesNegativeZ()
    {
        var bounds = LoadCharacterMesh().GetAabb();

        // The backpack sticks out behind the body, so more of the model lies on +Z than on -Z when it faces -Z.
        AssertThat(bounds.End.Z > -bounds.Position.Z).IsTrue();
    }

    [TestCase]
    [Criterion("AC-CHR-04")]
    [RequireGodotRuntime]
    public async Task Running_SwingsLimbsForwardAndBackAndNeverSideways()
    {
        var samples = await RecordRunningPose();

        AssertThat(samples.Max(sample => Mathf.Abs(sample.Angle(LeftUpperLeg))) > Mathf.DegToRad(MinLegSwingDegrees)).IsTrue();
        AssertThat(samples.All(sample => LargestUpperLimbAngle(sample) < Mathf.DegToRad(MaxUpperLimbSwingDegrees))).IsTrue();
        AssertThat(samples.All(sample => Mathf.Abs(sample.Angle(LeftUpperLeg) + sample.Angle(RightUpperLeg)) < Mathf.DegToRad(LegSwingMatchToleranceDegrees))).IsTrue();
        AssertThat(samples.All(sample => sample.Angle(LeftUpperArm) * sample.Angle(LeftUpperLeg) < OppositePhaseToleranceRadiansSquared)).IsTrue();
        AssertThat(samples.All(sample => sample.Angle(RightUpperArm) * sample.Angle(RightUpperLeg) < OppositePhaseToleranceRadiansSquared)).IsTrue();
        AssertThat(samples.All(sample => sample.Sideways < SidewaysToleranceMeters)).IsTrue();
    }

    [TestCase]
    [Criterion("AC-CHR-07")]
    [RequireGodotRuntime]
    public async Task Running_BendsKneesBackwardAndElbowsForwardOnly()
    {
        var samples = await RecordRunningPose();
        var tolerance = Mathf.DegToRad(BendToleranceDegrees);

        var kneeBends = samples.SelectMany(sample => new[] { sample.KneeBend(LeftUpperLeg, LeftLowerLeg), sample.KneeBend(RightUpperLeg, RightLowerLeg) }).ToList();
        var elbowBends = samples.SelectMany(sample => new[] { sample.ElbowBend(LeftUpperArm, LeftLowerArm), sample.ElbowBend(RightUpperArm, RightLowerArm) }).ToList();

        AssertThat(kneeBends.Min() > -tolerance).IsTrue();
        AssertThat(kneeBends.Max() > Mathf.DegToRad(MinJointBendDegrees)).IsTrue();
        AssertThat(kneeBends.Max() < Mathf.DegToRad(MaxKneeBendDegrees)).IsTrue();
        AssertThat(elbowBends.Min() > -tolerance).IsTrue();
        AssertThat(elbowBends.Max() > Mathf.DegToRad(MinJointBendDegrees)).IsTrue();
    }

    private static float LargestUpperLimbAngle(PoseSample sample) =>
        new[] { LeftUpperLeg, RightUpperLeg, LeftUpperArm, RightUpperArm }.Max(boneName => Mathf.Abs(sample.Angle(boneName)));

    private static async Task<List<PoseSample>> RecordRunningPose()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        var skeleton = (Skeleton3D)runner.Scene().FindChild(SkeletonNodeName, true, false)!;
        await runner.AwaitMillis(SettleMillis);

        runner.SimulateActionPress(InputActions.MoveForward);
        var samples = new List<PoseSample>();
        for (var sample = 0; sample < RunSamples; sample++)
        {
            await runner.AwaitMillis(RunSampleMillis);
            samples.Add(MeasurePose(skeleton));
        }
        runner.SimulateActionRelease(InputActions.MoveForward);
        return samples;
    }

    private static PoseSample MeasurePose(Skeleton3D skeleton)
    {
        var angles = new Dictionary<string, float>();
        var sideways = 0f;
        foreach (var probe in LimbProbes)
        {
            var (angle, drift) = MeasureLimb(skeleton, probe);
            angles[probe.BoneName] = angle;
            sideways = Mathf.Max(sideways, drift);
        }
        return new PoseSample(angles, sideways);
    }

    // Where the bone's far end ends up relative to its own posed joint, as an angle from hanging straight down plus its drift to the side.
    private static (float Angle, float Sideways) MeasureLimb(Skeleton3D skeleton, LimbProbe probe)
    {
        var index = skeleton.FindBone(probe.BoneName);
        var rest = skeleton.GetBoneGlobalRest(index);
        var pose = skeleton.GetBoneGlobalPose(index);
        var posedTip = pose * rest.AffineInverse() * probe.RestTip;
        var fromJoint = posedTip - pose.Origin;
        var restSideways = probe.RestTip.X - rest.Origin.X;
        return (Mathf.Atan2(-fromJoint.Z, -fromJoint.Y), Mathf.Abs(fromJoint.X - restSideways));
    }

    private static MeshInstance3D LoadCharacterMesh()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        return (MeshInstance3D)runner.Scene().FindChild(CharacterMeshNodeName, true, false)!;
    }

    private static Skeleton3D LoadSkeleton()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        return (Skeleton3D)runner.Scene().FindChild(SkeletonNodeName, true, false)!;
    }
}
