#!/usr/bin/env bash
# Install the live-smoke test fixture into a test game. The fixture is a mod with settings and a companion with tools
# that exercise the bridge. Use it only in a test clone, never in a real game.
#
# usage: scripts/deploy-live-fixture.sh --mods-dir ABSOLUTE_MODS_DIR
#
# The mod goes to MODS_DIR/RimBridgeFixture and the companion to MODS_DIR/../BridgeTools/RimBridgeFixture.
# RimBridgeFixture.Missing.dll is not installed, so one fixture tool has a parameter type that cannot load.
# Activate the packageId brrainz.rimbridgefixture in the test game's ModsConfig.xml once.
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd -- "$SCRIPT_DIR/.." && pwd)"
LOG="$ROOT/artifacts/logs/deploy-live-fixture.log"
MODS_DIR=""

while [ $# -gt 0 ]; do
	case "$1" in
		--mods-dir) MODS_DIR="${2:-}"; shift 2 ;;
		*) echo "unknown option: $1" >&2; exit 2 ;;
	esac
done

if [ -z "$MODS_DIR" ] || [ "${MODS_DIR:0:1}" != "/" ] || [ ! -d "$MODS_DIR" ]; then
	echo "deploy-live-fixture: pass an existing absolute Mods folder with --mods-dir" >&2
	exit 2
fi

GAME_ROOT="$(cd -- "$MODS_DIR/.." && pwd)"
if pgrep -f "$GAME_ROOT/" >/dev/null 2>&1; then
	echo "deploy-live-fixture: a RimWorld process runs from $GAME_ROOT. Stop it first." >&2
	exit 1
fi

mkdir -p "$(dirname "$LOG")"
if ! dotnet build --disable-build-servers -c Release "$ROOT/Tests/Fixtures/RimBridgeFixture/BridgeTools/RimBridgeFixture.BridgeTools.csproj" >"$LOG" 2>&1; then
	echo "deploy-live-fixture: build failed. Log: $LOG" >&2
	grep -E "error" "$LOG" | head -5 >&2 || true
	exit 1
fi

MOD_TARGET="$MODS_DIR/RimBridgeFixture"
TOOLS_TARGET="$GAME_ROOT/BridgeTools/RimBridgeFixture"
rm -rf "$MOD_TARGET" "$TOOLS_TARGET"
mkdir -p "$MOD_TARGET/1.7/Assemblies" "$TOOLS_TARGET"
cp -R "$ROOT/Tests/Fixtures/RimBridgeFixture/About" "$MOD_TARGET/"
cp "$ROOT/artifacts/fixture/RimBridgeFixture/1.7/Assemblies/RimBridgeFixture.dll" "$MOD_TARGET/1.7/Assemblies/"
cp "$ROOT/artifacts/fixture/BridgeTools/RimBridgeFixture/RimBridgeFixture.BridgeTools.dll" "$TOOLS_TARGET/"

if [ -e "$TOOLS_TARGET/RimBridgeFixture.Missing.dll" ] || [ -e "$MOD_TARGET/1.7/Assemblies/RimBridgeFixture.Missing.dll" ]; then
	echo "deploy-live-fixture: RimBridgeFixture.Missing.dll must not be installed" >&2
	exit 1
fi

echo ok
