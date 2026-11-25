#!/usr/bin/env bash
# Entry to the maui-build skill for macOS, Linux and Git Bash. Example: ./scripts/maui.sh run ios --device <udid>
# Verbatim copy of ~/.claude/skills/maui-build/assets/maui.sh. Do not edit the copy.

driver="$HOME/.claude/skills/maui-build/scripts/maui.sh"
if [ ! -f "$driver" ]; then
    echo "The maui-build skill is not installed. Unzip tools/maui-build.zip into $HOME/.claude/skills." >&2
    exit 1
fi

repository="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
verb="${1:-help}"
[ $# -gt 0 ] && shift
# --repo goes right after the verb, so it never lands behind a "--" pass-through marker.
exec bash "$driver" "$verb" --repo "$repository" "$@"
