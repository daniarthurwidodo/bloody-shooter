#!/usr/bin/env bash
# EXPERIMENTAL. Opens the Godot editor so its Build/Play button can use .NET 10 without admin rights.
#
# Why: on macOS the editor runs /usr/local/share/dotnet/dotnet whenever that file exists, and ignores
# PATH and DOTNET_ROOT. On this machine that folder only has SDKs 6-8, so the editor build fails with
# MSB1021. This script hides that folder from the editor process (sandbox-exec) so Godot falls back to
# the first `dotnet` on PATH, which is ~/.dotnet (.NET 10).
#
# sandbox-exec is deprecated by Apple. If this stops working, use tools/play.sh instead.
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
GODOT_BIN="${GODOT_BIN:-/Users/dani.widodo/Documents/apps/Godot_mono_4.8.app/Contents/MacOS/Godot}"
HIDDEN_DOTNET_DIR="/usr/local/share/dotnet"
SANDBOX_PROFILE="(version 1)(allow default)(deny file-read* (subpath \"$HIDDEN_DOTNET_DIR\"))"

if [ ! -x "$DOTNET_ROOT/dotnet" ]; then echo "No .NET SDK at $DOTNET_ROOT" >&2; exit 1; fi
if [ ! -x "$GODOT_BIN" ]; then echo "Godot not found at $GODOT_BIN (set GODOT_BIN)" >&2; exit 1; fi
if ! command -v sandbox-exec >/dev/null; then echo "sandbox-exec not available" >&2; exit 1; fi

if pgrep -f "$GODOT_BIN --path $PROJECT_DIR --editor" >/dev/null; then
  echo "A Godot editor is already open on this project. Quit it first (two editors on one project can corrupt scenes and the cache)." >&2
  exit 1
fi

cd "$PROJECT_DIR"
dotnet build --nologo -v quiet
exec sandbox-exec -p "$SANDBOX_PROFILE" "$GODOT_BIN" --path "$PROJECT_DIR" --editor "$@"
