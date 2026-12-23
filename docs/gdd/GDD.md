# Bloody Shooter: Game Design Document

Status: draft v0.2. Source of truth for design and current tuning values.
Rule: when you change a value or behavior listed here, update this file in the same change (see [AGENTS.md](../../AGENTS.md)).

## 1. Pitch

A third-person arena shooter with a bright, stylized look. The player moves through a small arena with a PUBG-style over-the-shoulder camera. The current slice covers movement, camera, aiming zoom, character animation and lighting. Combat comes next.

## 2. Pillars

- **Responsive controls.** Movement and camera feel snappy on keyboard/mouse, gamepad and touch.
- **Same game everywhere.** One codebase, one input path, for desktop (Windows, macOS) and mobile.
- **Readable, stylized look.** Fortnite-like: bright, saturated, chunky shapes, exaggerated animation.
- **Simple first.** Primitive geometry until the loop is fun.

## 3. Art direction

- Reference: Fortnite. Bright sunny sky, saturated colors, soft shadows, rounded chunky characters with big heads.
- Character is built only from primitive meshes (capsules, spheres, boxes). No imported models yet.
- Animation style is exaggerated: big limb swing, forward lean, bounce on every step.
- Note: the earlier "dark/bloody" mood is not the current direction. Revisit when gore effects are designed.

## 4. Platforms

| Platform | Status | Input |
|---|---|---|
| Windows | Target | Keyboard + mouse, gamepad |
| macOS | Target | Keyboard + mouse, gamepad |
| Android / iOS | Prepared (touch HUD, no export preset yet) | Virtual stick, drag-look, jump button |

Renderer: GL Compatibility on every platform. Physics: Jolt. Landscape, 1280x720 base viewport, `canvas_items` stretch.

## 5. Core loop (MVP)

1. Spawn in test arena.
2. Move, look, aim, jump over blocks.
3. (Next) Shoot targets / enemies.

## 6. Controls

| Action | Keyboard + mouse | Gamepad | Touch |
|---|---|---|---|
| Move | W A S D | Left stick | Left-half virtual stick |
| Look | Mouse | Right stick | Right-half drag |
| Jump | Space | A / Cross | On-screen button (bottom right) |
| Aim (zoom) | Hold right mouse button | Left trigger | Not available yet |
| Release mouse | Esc | n/a | n/a |

Movement is relative to the camera. The character always turns to face the camera direction (shooter style), so moving sideways strafes.

## 7. Camera (PUBG-style over the shoulder)

Implemented in `src/features/camera/CameraRig`. Values are exported properties.

| Property | Value | Notes |
|---|---|---|
| Follow height | 1.6 m | Pivot above player feet |
| Shoulder offset | 0.7 m right | Camera sits over the right shoulder |
| Arm length, hip | 3.2 m | Spring arm shortens on collision |
| Arm length, aiming | 2.4 m | |
| FOV hip / aiming | 75 / 55 degrees | |
| Aim blend speed | 10 per second | Smooth zoom in and out |
| Mouse sensitivity | 0.003 rad per pixel | Touch drag uses the same value |
| Stick look speed | 2.5 rad per second | |
| Pitch limits | -60 to +30 degrees | |

Not done yet: shoulder swap, first-person toggle, free-look while holding a key.

## 8. Player

Implemented in `src/features/player`.

| Property | Value |
|---|---|
| Move speed | 6 m/s |
| Acceleration | 40 m/s^2 |
| Jump velocity | 5 m/s |
| Turn speed | 12 (lerp rate toward camera yaw) |
| Collision | Capsule, radius 0.5 m, height 2 m |

### Character model

Primitive meshes, feet at the node origin, about 2.1 m tall including the head.

| Part | Shape | Color |
|---|---|---|
| Torso, sleeves | Capsule | Orange (1.0, 0.45, 0.1) |
| Head, hands | Sphere | Skin (0.9, 0.62, 0.45) |
| Goggles | Box | Near-black blue |
| Backpack | Box | Green (0.2, 0.8, 0.4) |
| Legs | Capsule | Blue (0.15, 0.35, 0.9) |
| Boots | Flattened sphere | Dark slate |

### Run animation

Driven in code (`PlayerAnimator` plus pure `WalkCycle`), no animation files.

| Property | Value |
|---|---|
| Max limb swing | 55 degrees |
| Stride | 1.6 radians of cycle per meter |
| Forward lean at full speed | 12 degrees |
| Bounce height | 0.08 m |
| Blend in/out | Reaches full intensity in about 0.17 s |

Arms swing opposite to the same-side leg. Limbs ease back to rest when the player stops or is airborne. No dedicated jump or land pose yet.

## 9. Lighting and environment

Implemented in `src/features/lighting/Lighting.tscn`.

| Element | Setting |
|---|---|
| Sky | Procedural. Top (0.25, 0.55, 0.95), horizon (0.75, 0.88, 1.0) |
| Ambient | From sky, energy 0.4 |
| Sun | Warm (1.0, 0.95, 0.85), energy 0.8, rotation (-50, 35, 0) degrees |
| Sun shadows | On, blur 2.0, max distance 60 m |
| Fill light | Cool (0.6, 0.75, 1.0), energy 0.3, no shadows, hidden from sky |
| Tonemap | Linear (keeps colors saturated) |
| Glow | On, intensity 0.2 |
| Fog | Light blue (0.75, 0.88, 1.0), density 0.004, does not affect sky |
| Adjustments | Contrast 1.05, saturation 1.15 |

Why these values: the Compatibility renderer clips bright values, so energies are kept low to avoid washed-out colors. A directional light is drawn as a sun disc in the sky unless its sky mode is set to light-only.

## 10. Test arena

| Object | Value |
|---|---|
| Ground | 40 x 40 m, green (0.45, 0.8, 0.3) |
| Block A | 2 m cube, yellow, at (5, 1, -4) |
| Block B | 2 m cube, purple, at (-6, 1, -8) |
| Player spawn | (0, 0.5, 0) |

## 11. Technical setup

| Area | Setup |
|---|---|
| Engine | Godot 4.8, C#, .NET 10 |
| Unit tests | xUnit in `tests/unit`, covers pure logic in `src/features/*/logic` |
| End-to-end tests | GdUnit4Net 5.1.0-rc7 in `tests/e2e`, runs the real level in Godot |
| Scene validation | Godot Doctor 2.2.0, suite at `tools/godot_doctor/project_suite.tres`, update check disabled |
| Agent access | Godot-MCP 0.47.0, local mode only with token auth, port 48080 (see AGENTS.md) |
| 3D asset tooling | Blender 5.2 LTS driven through MCP for Blender 2.7.0, localhost:9876, telemetry off (see AGENTS.md) |

Commands are in [AGENTS.md](../../AGENTS.md).

## 12. Scope

**In (v0.2):** test arena, player movement and strafing, shoulder camera with aim zoom, character model and run animation, lighting, touch HUD.

**Out (later):** weapons, enemies, health, gore effects, audio, menus, save data, final art.

## 13. Open questions

- Shooting model: hitscan or projectile? Aim assist on touch?
- Touch controls for aim.
- Camera extras: shoulder swap, first-person toggle, free-look.
- Jump, land and aim animation poses.
- Gore level and store rating requirements, since the look is now family-friendly.
- Android/iOS C# export: confirm Godot 4.8 toolchain support before committing to mobile release.
