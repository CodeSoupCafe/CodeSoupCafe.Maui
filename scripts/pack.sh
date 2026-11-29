#!/usr/bin/env bash
# Packs CodeSoupCafe.Maui into a local NuGet feed for the platforms you name.
#
# Usage: scripts/pack.sh [platform...]
#   platforms: ios, maccatalyst, android, windows, all   (default: android ios)
#   PACK_OUT sets the output folder (default: ~/Projects/LocalNuGetPackages)
#
# Examples:
#   scripts/pack.sh                    # Android and iOS
#   scripts/pack.sh ios android        # iOS and Android
#   scripts/pack.sh all
#
# Each platform needs its own toolchain: Xcode for ios and maccatalyst,
# an Android SDK for android, and a Windows machine for windows.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
out_dir="${PACK_OUT:-$HOME/Projects/LocalNuGetPackages}"

platforms=("$@")
((${#platforms[@]})) || platforms=(android ios)

# net10.0 is always packed: it has no platform code and the unit tests use it.
frameworks=(net10.0)
for platform in "${platforms[@]}"; do
    case "$platform" in
        ios)         frameworks+=(net10.0-ios) ;;
        maccatalyst) frameworks+=(net10.0-maccatalyst) ;;
        android)     frameworks+=(net10.0-android) ;;
        windows)     frameworks+=(net10.0-windows10.0.19041.0) ;;
        all)         frameworks+=(net10.0-ios net10.0-maccatalyst net10.0-android net10.0-windows10.0.19041.0) ;;
        *) echo "Unknown platform '$platform'. Use: ios, maccatalyst, android, windows, all" >&2; exit 1 ;;
    esac
done

tfm_list="$(printf '%s\n' "${frameworks[@]}" | awk '!seen[$0]++' | paste -sd ';' -)"
echo "Packing: $tfm_list"

mkdir -p "$out_dir"
# The inner quotes keep MSBuild from splitting the value at ';' into separate
# properties. Do not escape ';' as %3B: MSBuild then treats it as a literal
# character, so the whole list becomes one framework (NETSDK1046).
dotnet pack "$repo_root/CodeSoupCafe.Maui.csproj" -c Release -o "$out_dir" \
    "-p:TargetFrameworks=\"$tfm_list\""
