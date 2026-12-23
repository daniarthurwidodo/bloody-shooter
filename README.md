# Bloody Shooter

Third-person arena shooter built with Godot 4.8 (C#). Desktop first (Windows, macOS), mobile-ready.

Current state: test arena, stylized character with run animation, PUBG-style shoulder camera with aim zoom, bright lighting, touch HUD. No combat yet.

## Requirements

- Godot 4.8 **.NET** build
- .NET 10 SDK (Godot 4.8 targets `net10.0`)

## Setup

```bash
# Godot 4.8 needs .NET 10; make sure the shell uses it.
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH

dotnet build
dotnet test tests/unit   # unit tests
```

Full command list (e2e tests, scene validation, Godot MCP setup): see [AGENTS.md](AGENTS.md).

The project also has a `.env` file (not committed) holding the local Godot MCP token. If you clone this fresh, create your own: see the MCP section in AGENTS.md.

Run with `tools/play.sh` (builds, then launches the game). Open the editor with `tools/play.sh --editor`. Main scene: `src/features/level/Level.tscn`.

On macOS the editor's own Play button needs a .NET 10 SDK installed in `/usr/local/share/dotnet` (admin install). Without it, use the script, or open the editor with `tools/editor-sandboxed.sh` so Play works (it hides the system dotnet from the editor; quit any other open editor first). See `memory.md`.

## Controls

| Action | Keyboard + mouse | Gamepad | Touch |
|---|---|---|---|
| Move | W A S D | Left stick | Left-half stick |
| Look | Mouse | Right stick | Right-half drag |
| Jump | Space | A / Cross | On-screen button |
| Aim (zoom) | Right mouse button | Left trigger | Not yet |
| Release mouse | Esc | n/a | n/a |

## Project layout

```
src/
  core/            shared code (input action names, platform check)
  features/        one folder per feature: player, camera, hud, lighting, level
tests/             unit (xUnit) and e2e (GdUnit4Net)
docs/gdd/          game design document
AGENTS.md          rules for AI agents and contributors
memory.md          durable project decisions and gotchas
```

Architecture rules are in [AGENTS.md](AGENTS.md). Design and current tuning values are in [docs/gdd/GDD.md](docs/gdd/GDD.md).

## Platforms

Renderer is GL Compatibility everywhere. `export_presets.cfg` has Windows and macOS stubs. Mobile export is not configured yet.
