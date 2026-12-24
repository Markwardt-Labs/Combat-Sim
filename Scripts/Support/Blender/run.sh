#!/bin/sh
# Supports Scripts/MakeAssets.cs and is not run directly. Runs a Blender script headless with
# Blender's settings and add-ons kept under Scripts/Support/Data, away from the user's own.
# Usage (from the repository root): sh Scripts/Support/Blender/run.sh <script.py> [arguments]
data="$(pwd)/Scripts/Support/Data/Blender"
mkdir -p "$data/xdg" "$data/scripts/addons" "$data/config"
script="$1"
shift
XDG_CONFIG_HOME="$data/xdg" BLENDER_USER_SCRIPTS="$data/scripts" BLENDER_USER_CONFIG="$data/config" \
    exec blender --background --factory-startup --python "$script" -- "$@"
