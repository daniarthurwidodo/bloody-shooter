# AGENTS.md

Guide for AI agents (and humans) working in this repo.

## Read the GDD first

**[docs/gdd/GDD.md](docs/gdd/GDD.md) is the source of truth for design and current tuning values** (controls, camera, player, animation, lighting, art direction, scope).

- Read it before any gameplay, camera, control, art or lighting change.
- If your change alters a value or behavior listed there, update the GDD in the same change.
- If the GDD and the code disagree, do not guess. Ask which one is right.
- New design ideas go in the GDD "Open questions" section, not straight into code.

Also read [memory.md](memory.md) for environment facts and gotchas.

## Stack

- Godot 4.8, C# (.NET 10), GL Compatibility renderer, Jolt Physics.
- Targets: Windows, macOS (keyboard + mouse, gamepad). Mobile-ready (touch HUD); Android/iOS export not configured yet.
- Godot editor binary is not on `PATH`. Path is in `memory.md`.
- Blender 5.2 LTS (3D assets) is driven by agents through MCP, see "Blender MCP" below.
- On macOS the editor's Build/Play button uses `/usr/local/share/dotnet/dotnet`, which has no .NET 10 SDK on this machine (no admin access to add it). Do not tell the user to press Play in the editor. Run `tools/play.sh` instead: it builds with `~/.dotnet` and launches the game. `tools/editor-sandboxed.sh` opens the editor with the system dotnet hidden so the editor's own Play button builds with .NET 10 (verified, see `memory.md`). Quit any other editor first. Details in `memory.md`.

## Commands

```bash
# Godot 4.8 needs .NET 10; the system default is older.
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH
GODOT=/Users/dani.widodo/Documents/apps/Godot_mono_4.8.app/Contents/MacOS/Godot

dotnet build                                   # compile C# (keep at 0 errors, 0 warnings)
dotnet test tests/unit                         # xUnit, pure logic, no Godot needed
dotnet test BloodyShooter.csproj --settings tests/e2e/.runsettings   # e2e via GdUnit4Net, launches Godot
$GODOT --headless --path . --quit-after 120    # smoke run; look for "ERROR" lines
tools/run_doctor.sh                            # scene validation, exit 1 on errors (use this, not the raw Godot command, see memory.md)
tools/check_criteria.sh                        # GDD acceptance criteria and test tags must match
Blender --background --factory-startup --python tools/blender/build_character.py   # rebuild src/features/player/character.glb
tools/play.sh --script tools/visual/capture_walk.gd -- /abs/folder   # side-view PNGs of the player running, to look at
```

Run the game with `tools/play.sh` (main scene: `src/features/level/Level.tscn`). Use `tools/play.sh --editor` to open the editor after a fresh build.

Before calling work done: build, unit tests, e2e, doctor, `tools/check_criteria.sh` and the smoke run must all pass. For anything you can see (models, animation, lighting), also look at it: capture frames and open the PNGs, because tests alone missed a limb-rotation bug that was obvious in one picture.

## Architecture: modular, feature-based

```
src/
  core/                 Shared, feature-agnostic code (input action names, platform checks)
  features/
    player/             PlayerController, PlayerAnimator, Player.tscn, logic/WalkCycle
    camera/             CameraRig (shoulder camera + aim zoom), CameraRig.tscn, logic/LookAngles, logic/AimBlend
    hud/                TouchHud (virtual stick, look drag, jump button; mobile only)
    lighting/           Lighting.tscn (sky, sun, fill light, environment; no script)
    level/              LevelRoot + Level.tscn  <- composition root
tests/
  unit/                 xUnit tests for logic/ folders
  e2e/                  GdUnit4Net tests that run the real level
tools/godot_doctor/     Godot Doctor validation suite
addons/godot_doctor/    Third-party plugin (do not edit)
addons/godot_mcp/       Third-party Godot-MCP addon (do not edit)
.mcp.json               Claude Code MCP config (no secrets)
.env                    Local MCP settings and token (gitignored, never commit)
docs/gdd/               Game design document
```

Rules:

1. **One folder per feature.** Scripts and scenes for a feature live together. Namespace = `BloodyShooter.Features.<Feature>`.
2. **Features never reference each other's code.** They talk through `core` (e.g. `InputActions`) or Godot signals/exports. Exception: a feature's own scripts can reference each other (e.g. `PlayerAnimator` reads `PlayerController`).
3. **`level` is the composition root.** It is the only place features are wired together.
4. **`core` depends on no feature.**
5. **Input goes through the Input Map.** Gameplay reads actions via `InputActions`, never raw keys. The touch HUD injects actions with `Input.ActionPress/ActionRelease`, so desktop, gamepad and touch share one path.
6. **Pure logic goes in `src/features/<name>/logic/`** and must not reference Godot. The unit test project compiles those files directly. Node scripts stay thin and call into logic classes.
7. **New feature:** create `src/features/<name>/`, add script + scene there, instance it in `Level.tscn`, wire in `LevelRoot` only if needed.
8. Class name must equal file name (Godot requirement). Avoid class names equal to a feature namespace (hence `PlayerController`, `LevelRoot`).

## Acceptance criteria

Every behavior worth protecting has a Given / When / Then row with an ID (`AC-<AREA>-<NN>`) in GDD section 14, plus how it is verified (`test:`, `script:` or `manual:`). Tests carry `[Criterion("AC-...")]` (from `tests/shared`), and `tools/check_criteria.sh` fails if the GDD and the tests disagree. For a new feature: add the rows first, write the failing tests, then implement. A test you have never seen fail proves little: break the code on purpose once and confirm the test catches it.

## Test-driven development

For pure logic: write the test in `tests/unit` first, run it and see it fail, then implement, then see it pass. For behavior that needs the engine, add an e2e test in `tests/e2e` (use `ISceneRunner`, `[RequireGodotRuntime]`). Do not add tests for trivial one-liners.

## Scene validation (Godot Doctor)

- Scripts with tunable values implement `IValidatable` (`GetValidationConditions`). Use `Severity.Error` for conditions that must hold, otherwise they only warn and the CLI still passes.
- Run Doctor with `tools/run_doctor.sh`. The raw headless-editor command crashes (SIGBUS) when `Level.tscn` was the open scene in the last editor session, so the script clears the saved open-scene list for the run and restores it. Quit any open editor first.
- The suite `tools/godot_doctor/project_suite.tres` validates everything in `res://src`. Prefab `CameraRig.tscn` is excluded because its `Target` is set per instance in `Level.tscn`.
- Do not edit `addons/godot_doctor`. Its update check is turned off in its settings resource.

## Godot MCP (agent access to the editor)

[Godot-MCP](https://github.com/IvanMurzak/Godot-MCP) v0.47.0 lets an agent read and change scenes, run the game, take screenshots and run C# in the editor. It is set up in **local mode only**: nothing goes to the ai-game.dev cloud.

- Settings and the bearer token live in `.env` (gitignored): mode `Custom`, host `http://localhost:48080`, token auth. Never commit it or print the token.
- Fresh clone: create `.env` with these four lines, using a random token (for example `openssl rand -hex 32`):

  ```
  GODOT_MCP_CONNECTION_MODE=Custom
  GODOT_MCP_HOST=http://localhost:48080
  GODOT_MCP_AUTH_OPTION=token
  GODOT_MCP_TOKEN=<random token>
  ```

- To use it: open the project in the Godot .NET editor, open the **AI Game Developer** dock, press **Start Server**. The addon downloads a checksum-verified server binary into `.godot/mcp-server/` on first use.
- Start Claude Code from a shell that has the token, because `.mcp.json` reads `${GODOT_MCP_TOKEN}`:

  ```bash
  set -a; source .env; set +a; claude
  ```

- Do not switch the dock to Cloud mode or sign in to ai-game.dev without asking the user: scene data would pass through a third-party relay.
- The server has no auth if the token is removed. Keep `GODOT_MCP_AUTH_OPTION=token`.
- Do not edit `addons/godot_mcp`.

## Blender MCP (agent access to Blender)

Agents control Blender through the `blender` server in `.mcp.json`: [MCP for Blender](https://github.com/ahujasid/mcp-for-blender) 2.7.0 (GPL-3.0, version pinned because the addon code was audited at this version). It reads and edits the open scene, runs Python in Blender (`execute_blender_code`), looks at the viewport and imports assets. Use it to make or change 3D assets, then export glTF for Godot.

- Needs Blender open with the addon server running. The addon is enabled in the user's Blender preferences and starts its server on `localhost:9876` when Blender opens. Check: sidebar (`N`) > **MCP for Blender** tab.
- Claude Code loads the `blender` server at startup. After changing `.mcp.json`, restart Claude Code, then approve the server when asked.
- Fresh machine: install `uv`, run `BLENDERMCP_ADDONS_DIR="$HOME/Library/Application Support/Blender/<version>/scripts/addons" uvx --from mcp-for-blender==2.7.0 mcp-for-blender install-addon` (the folder must exist, and the plain command finds nothing until Blender has run once), then enable **Interface: MCP for Blender** in Blender Preferences > Add-ons.
- Launch Blender detached (`( blender & )`), or it dies when the agent's shell call ends.
- `execute_blender_code` runs arbitrary Python with the user's rights and the socket has no auth. Ask the user to save the `.blend` first. Keep the addon's bind address on `localhost`.
- Telemetry stays off: `.mcp.json` sets `DISABLE_TELEMETRY=true` and `BLENDERMCP_NO_UPDATE_CHECK=1`. Do not tick the telemetry consent box in the addon preferences.
- Do not use the cloud tools (`generate_3d`, `generate_image`, `generate_video`, `generate_gaussian_world`, `render_cloud`, `rig_model`) or asset downloads (`search_assets`, `import_asset`) without asking the user. They send data to third-party services and need keys or a licence.

## Code conventions

- Simple, readable code. No abstractions the current feature does not need.
- No magic numbers or strings in logic: use `const`, exported properties, or `InputActions`.
- Guard clauses over nesting (max 2 levels). Functions <= 40 lines, <= 3 params.
- Validate required `[Export]` references in `_Ready` and throw `InvalidOperationException` with a clear message.
- No `GD.Print` left in committed code. No commented-out code.
- Nullable reference types are on.

## Hand-editing scenes

- A node-typed `[Export]` set in a `.tscn` needs `node_paths=PackedStringArray("Prop")` on the node line, or it loads as null.
- Godot may rewrite `project.godot` and scenes when the editor runs. That is fine.

## Platform notes

- `Platform.IsMobile` (core) checks feature tags `mobile`, `web_android`, `web_ios`.
- Desktop captures the mouse on start; `Esc` releases, click recaptures.
- Mobile: mouse capture off, `TouchHud` active. To test the HUD on desktop, enable `ShowOnDesktop` on the `TouchHud` node and turn on Project Settings > Input Devices > Pointing > Emulate Touch From Mouse.
- `export_presets.cfg` has Windows and macOS stubs. Fill in the macOS bundle identifier and signing before shipping.

## Git

- Git repo on branch `main`, no commits yet. The user writes all commit messages. Stage files if asked, then stop and ask for the message. Never auto-commit and never add `Co-Authored-By` lines unless the user asks.
- Never stage `.env` (it holds the Godot-MCP token). It is gitignored; do not use `git add -f`.
