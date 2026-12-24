using System.Threading.Tasks;
using BloodyShooter.Core;
using BloodyShooter.Tests;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace BloodyShooter.E2E;

[TestSuite]
public class PlayerMovementE2ETest
{
    private const string LevelScenePath = "res://src/features/level/Level.tscn";
    private const string PlayerNodeName = "Player";
    private const uint SettleMillis = 600;
    private const uint MoveMillis = 800;
    private const float MinForwardDistance = 1.0f;
    private const float MinJumpHeight = 0.3f;
    private const float MinFovChange = 5f;

    [TestCase]
    [Criterion("AC-PLR-01")]
    [RequireGodotRuntime]
    public async Task HoldingForward_MovesPlayerAwayFromSpawn()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        var player = (Node3D)runner.Scene().GetNode(PlayerNodeName);
        await runner.AwaitMillis(SettleMillis);
        var startZ = player.GlobalPosition.Z;

        runner.SimulateActionPress(InputActions.MoveForward);
        await runner.AwaitMillis(MoveMillis);
        runner.SimulateActionRelease(InputActions.MoveForward);

        AssertThat(startZ - player.GlobalPosition.Z > MinForwardDistance).IsTrue();
    }

    [TestCase]
    [Criterion("AC-PLR-02")]
    [RequireGodotRuntime]
    public async Task Jump_LiftsPlayerOffGround()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        var player = (Node3D)runner.Scene().GetNode(PlayerNodeName);
        await runner.AwaitMillis(SettleMillis);
        var groundY = player.GlobalPosition.Y;

        runner.SimulateActionPress(InputActions.Jump);
        await runner.AwaitMillis(SettleMillis / 2);

        AssertThat(player.GlobalPosition.Y - groundY > MinJumpHeight).IsTrue();
    }

    [TestCase]
    [Criterion("AC-CAM-01")]
    [RequireGodotRuntime]
    public async Task Aiming_NarrowsCameraFieldOfView()
    {
        var runner = ISceneRunner.Load(LevelScenePath, true);
        var camera = runner.Scene().GetViewport().GetCamera3D();
        await runner.AwaitMillis(SettleMillis);
        var hipFov = camera.Fov;

        runner.SimulateActionPress(InputActions.Aim);
        await runner.AwaitMillis(SettleMillis);

        AssertThat(hipFov - camera.Fov > MinFovChange).IsTrue();
    }
}
