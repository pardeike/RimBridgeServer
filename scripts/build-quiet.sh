#!/usr/bin/env bash
# The build command that all mods share. It builds, writes the package and runs the tests.
# With RIMWORLD_MOD_DIR or RIMWORLD_MOD_TARGET_DIR set, it installs the mod instead of the tests.
# Options go to build-mod.sh or deploy-local-mod.sh. Use those scripts directly for special targets.
set -euo pipefail

scripts="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
case "$(printf '%s\n' "$@" | tr '[:upper:]' '[:lower:]')" in
	*rimworld_mod_*=*)
		printf 'Set RIMWORLD_MOD_DIR in the environment, not as an MSBuild argument.\n'
		exit 2
		;;
esac
if [[ -n "${RIMWORLD_MOD_DIR:-}${RIMWORLD_MOD_TARGET_DIR:-}" ]]; then
	exec "$scripts/deploy-local-mod.sh" "$@"
fi
exec "$scripts/build-mod.sh" --test "$@"
