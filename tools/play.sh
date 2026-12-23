#!/usr/bin/env bash
# Builds with the user-level .NET 10 SDK, then runs the game (or any Godot args).
# Use this instead of the editor's Play button on machines where /usr/local/share/dotnet has no .NET 10 SDK.
# Extra args go to Godot, e.g.: tools/play.sh --editor   or   tools/play.sh --headless --quit-after 60
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
GODOT_BIN="${GODOT_BIN:-/Users/dani.widodo/Documents/apps/Godot_mono_4.8.app/Contents/MacOS/Godot}"

if [ ! -x "$DOTNET_ROOT/dotnet" ]; then echo "No .NET SDK at $DOTNET_ROOT" >&2; exit 1; fi
if [ ! -x "$GODOT_BIN" ]; then echo "Godot not found at $GODOT_BIN (set GODOT_BIN)" >&2; exit 1; fi

cd "$PROJECT_DIR"
dotnet build --nologo -v quiet
exec "$GODOT_BIN" --path "$PROJECT_DIR" "$@"
