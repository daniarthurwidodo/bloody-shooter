# Project Memory

Short, durable facts for agents and humans. Add a line when a decision or gotcha will matter later. Do not log task history.

## Environment

- Godot editor: `/Users/dani.widodo/Documents/apps/Godot_mono_4.8.app/Contents/MacOS/Godot` (4.8 stable, mono). Not on `PATH`.
- Godot 4.8 C# targets `net10.0`. Use `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH` before `dotnet` or Godot CLI. System `dotnet` is 8 and fails.
- Blender 5.2.6 LTS: `/Users/dani.widodo/Documents/apps/Blender.app/Contents/MacOS/Blender`. `uv`/`uvx` 0.5.9 at `~/.local/bin`. MCP for Blender addon installed at `~/Library/Application Support/Blender/5.2/scripts/addons/blender_mcp.py` and enabled in the user preferences.
- Headless smoke run: `Godot --headless --path . --quit-after 120` (look for `ERROR: System.` lines).

## Decisions

- Art direction: Fortnite-like (bright, saturated, chunky, exaggerated animation). Camera: PUBG-style over the shoulder, body faces camera direction. Values live in `docs/gdd/GDD.md`.
- Design values are documented in the GDD; keep it in sync with code (see AGENTS.md).
- Tests: xUnit (`tests/unit`, pure logic in `logic/` folders) and GdUnit4Net (`tests/e2e`, needs `GODOT_BIN`, set in `tests/e2e/.runsettings`). GdUnit4Net `5.1.0-rc7` is the only build with a net10.0 target.
- Blender: agents have control of it through the `blender` MCP server (`.mcp.json`, MCP for Blender 2.7.0 pinned, telemetry and update check off). Chosen over a custom bpy bridge because it is maintained, GPL-3.0 and the addon is one auditable file (read 2026-12-23: binds `localhost` only, optional integrations need user keys, telemetry gated on consent). VERIFIED 2026-12-23: a stdio MCP session against a live Blender got `get_scene_info` and ran code in Blender 5.2.6. Agent tools appear only in a Claude Code session started after the `.mcp.json` change. Rules and setup: AGENTS.md "Blender MCP".
- Godot Doctor 2.2.0 installed in `addons/godot_doctor` (examples folder left out, update check off).

- Engine: Godot 4.8, C#, GL Compatibility renderer (mobile viable), Jolt physics.
- Architecture: feature folders under `src/features/`, shared code in `src/core/`, `level` is the only composition root.
- Input: everything goes through the Input Map; the touch HUD injects actions so all platforms share one path.
- Assembly name is `BloodyShooter` (no space) and namespaces are `BloodyShooter.*`.
- Class names avoid matching feature namespace names (`PlayerController`, `LevelRoot`) to prevent C# namespace/type clashes.

## Gotchas

- macOS: the Godot editor's Build/Play button runs `/usr/local/share/dotnet/dotnet` (hardcoded in Godot's `DotNetFinder`) and ignores PATH and `DOTNET_ROOT`. That folder must contain a .NET 10 SDK, or the editor build fails with `MSB1021 ... System.Runtime, Version=10.0.0.0`. `~/.dotnet` (10.0.405) only helps terminal `dotnet` commands. Real fix needs admin: `brew install --cask dotnet-sdk@10` (installs next to SDK 6/7/8, which can stay). This machine has no admin access, so the editor's Build/Play button does not work here. Use `tools/play.sh` (builds with `~/.dotnet`, then runs Godot) and keep the editor for editing scenes. Ask IT to install the .NET 10 SDK pkg if the Play button is needed.
- `tools/editor-sandboxed.sh` hides `/usr/local/share/dotnet` from the editor via `sandbox-exec` so Godot falls back to PATH (`~/.dotnet`). VERIFIED 2026-12-23: with it, Play (via `EditorInterface.PlayMainScene()` through Godot-MCP `csharp-exec`) built with .NET 10 (clean `msbuild_log.txt`, no MSB1021) and launched the game; `IsPlayingScene` was true. Never run it while another editor is open on the project. Relies on deprecated `sandbox-exec`; if a macOS update breaks it, use `tools/play.sh`. To trigger Play from an agent: Godot-MCP `csharp-exec` with `EditorInterface.Singleton.PlayMainScene()`; stop with `StopPlayingScene()`.

- Godot-MCP runs in local mode via `.env` (gitignored; has the token). Server port is fixed at 48080. Cloud mode is the addon default, so never delete the `.env` mode line. `.mcp.json` expects `GODOT_MCP_TOKEN` in the shell env: `set -a; source .env; set +a; claude`.
- Godot-MCP's NuGet deps `com.IvanMurzak.Rql` and `CodeExec` are PolyForm Shield licensed (fine for a game, not for building a competing tool). Roslyn packages are editor-only (excluded in export builds).
- Blender MCP: `uvx mcp-for-blender addon-paths` finds nothing until Blender has run once, so pass `BLENDERMCP_ADDONS_DIR`. uv 0.5.9 rejects `uvx pkg==x.y`; use `uvx --from pkg==x.y cmd`. A Blender started with a bare `&` in an agent shell call quits after about 7 seconds; start it as `( blender & )`. Stop only the Blender pid you started.
- zsh: never use `path` as a loop variable, it is tied to `PATH`.

- Compatibility renderer clips bright values: keep light energies low or colors wash out to white. Extra directional lights draw as a sun disc in the sky unless `sky_mode = 1` (light only).
- SpringArm3D overwrites its child's position, so the shoulder offset is applied to the arm itself, not the camera.
- Godot Doctor conditions default to Warning severity; use `Severity.Error` or the CLI exits 0 on bad values.
- A headless `--editor` run can crash with SIGBUS if the scene cache is changing at the same time; rerun.
- A windowed screenshot script that grabs the mouse can tilt the camera from stray mouse motion.

- Node-typed `[Export]` properties set in a `.tscn` need `node_paths=PackedStringArray("Prop")` on the node line, or they arrive as null. Hand-written scenes must include it.
- Exported node references are guarded in `_Ready` and throw, so a bad scene fails loudly at startup.
- Hand-written `.tscn` and `project.godot` input map entries are valid, but the editor will rewrite them (adds uids). That is fine.
