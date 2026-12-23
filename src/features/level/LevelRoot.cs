using System;
using BloodyShooter.Features.Camera;
using BloodyShooter.Features.Hud;
using Godot;

namespace BloodyShooter.Features.Level;

// Composition root: the only place features are wired together.
public partial class LevelRoot : Node3D
{
    [Export] public CameraRig? Rig { get; set; }
    [Export] public TouchHud? Hud { get; set; }

    public override void _Ready()
    {
        if (Rig is null) throw new InvalidOperationException("LevelRoot.Rig must be assigned");
        if (Hud is null) throw new InvalidOperationException("LevelRoot.Hud must be assigned");
        Hud.LookDragged += Rig.LookPixels;
    }
}
