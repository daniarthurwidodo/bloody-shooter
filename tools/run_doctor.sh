#!/usr/bin/env bash
# Runs the Godot Doctor scene validation (exit 1 on errors).
#
# Why a wrapper: the headless editor reopens the scenes that were open in the last editor session. With
# Level.tscn open (it contains the skinned glTF character) Godot 4.8 crashes with SIGBUS before Doctor reports.
# So the saved open-scene list is cleared for the run and restored afterwards, even on failure.
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
GODOT_BIN="${GODOT_BIN:-/Users/dani.widodo/Documents/apps/Godot_mono_4.8.app/Contents/MacOS/Godot}"
LAYOUT_FILE="$PROJECT_DIR/.godot/editor/editor_layout.cfg"
LAYOUT_BACKUP="$(mktemp)"
FRAME_LIMIT=3000

if pgrep -f "$GODOT_BIN --path $PROJECT_DIR --editor" >/dev/null; then
  echo "A Godot editor is open on this project. Quit it first: this script rewrites its saved layout for a moment." >&2
  exit 1
fi

if [ -f "$LAYOUT_FILE" ]; then
  cp "$LAYOUT_FILE" "$LAYOUT_BACKUP"
  trap 'cp "$LAYOUT_BACKUP" "$LAYOUT_FILE"; rm -f "$LAYOUT_BACKUP"' EXIT
  sed -i '' 's#^open_scenes=.*#open_scenes=PackedStringArray()#; s#^current_scene=.*#current_scene=""#' "$LAYOUT_FILE"
fi

"$GODOT_BIN" --headless --editor --path "$PROJECT_DIR" --quit-after "$FRAME_LIMIT" -- --run-godot-doctor
