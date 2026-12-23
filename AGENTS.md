# RimBridgeServer Agent Guide

RimBridgeServer is a C# RimWorld 1.7 mod with a frozen published 1.6 payload that turns a running RimWorld session into a live automation bridge for external tools, test harnesses, and AI agents. It is a Harmony-heavy runtime mod plus a small tool/documentation/test ecosystem, so keep source changes narrow and verify both the mod assembly and the generated tool surface when you touch public tools.

Start here before making non-trivial changes:

- [README.md](README.md) for the user-facing setup model, GABS vs direct mode, and generated grouped tool surface.
- [docs/architecture.md](docs/architecture.md) for the runtime bridge architecture and ownership boundaries.
- [docs/tool-reference.md](docs/tool-reference.md) for the generated annotation-driven tool contract.
- [docs/lua-frontend-design.md](docs/lua-frontend-design.md) for lowered Lua scripting behavior.
- [docs/semantic-state-design.md](docs/semantic-state-design.md) for semantic inspection and notification surfaces.

## Working Rules

- Run `env -u RIMWORLD_MOD_DIR ./scripts/build-quiet.sh` for the local Release build and all checks. It never deploys.
- Set `RIMWORLD_MOD_DIR` to the RimWorld 1.7 `Mods` directory to also deploy and create the ZIP. A running game stops the deployment.
- The command prints `ok`, or the failed step and the log path.
- It calls `scripts/build-mod.sh --test`, or `scripts/deploy-local-mod.sh` for a deployment. Use those scripts directly for a build without tests, `--mods-dir`, `--target-dir` or `--zip-path`.
- The normal build also produces and verifies `artifacts/package/RimBridgeServer.zip`. The public ZIP uses the pinned published legacy payload. Local installation preserves existing 1.6 files in place even when their bytes differ. Missing or extra legacy files, mismatched shared frozen resources, symlinks, a running game, or unknown process status stop installation.
- Build after C#, project or dependency changes; add `--test` when test projects are affected. Deployment verifies installed and ZIP DLLs against build bytes and keeps test companions outside the player mod ZIP.
- Some live scenarios need the test fixture mod in `Tests/Fixtures/RimBridgeFixture`. Install it into a test game with `scripts/deploy-live-fixture.sh --mods-dir <absolute test Mods folder>` and activate `brrainz.rimbridgefixture` there. Never install it in a real game. The harness build compiles it.
- The main build includes the optional `Companions/Multiplayer` project. Normal Mods-folder deployment places its sole DLL in sibling `BridgeTools/Multiplayer`; it is excluded from player mod ZIPs. Use its README for native local host/join/status/leave controls.
- The active build writes mod assemblies under `1.7/Assemblies/`. The published `1.6/` payload is frozen and must never be rewritten. If `RIMWORLD_MOD_DIR` is set, the build copies the mod into `$RIMWORLD_MOD_DIR/RimBridgeServer` and creates a zip there. If the enabled mod is an exact active root such as a Steam Workshop item folder, use `RIMWORLD_MOD_TARGET_DIR` instead so the build deploys into that folder directly; verify the active root with `rimworld/get_mod_configuration_status` before live smoke testing.
- For companion-tool guidance and downstream mod work, normal paired local deploys must derive the companion root from the active RimWorld `Mods` folder: mod DLLs deploy under `$(RIMWORLD_MOD_DIR)/SomeMod`, and companion DLLs deploy under `$(RIMWORLD_MOD_DIR)/../BridgeTools/SomeMod`. Do not replace this with a separate BridgeTools override or a mod-local `1.6/BridgeTools` layout unless the task explicitly targets the rare packaged-mod edge case.
- `Directory.Build.props` is the source of truth for `ModVersion`, `ModFileName`, repository metadata, and RimBridge package version pins.
- `RimBridgeServerSdkVersion` stays at published version 2.0.0 independently of server releases. The host and bundled companions restore it from NuGet.org. Keep SDK project references only for SDK development/tests; normal builds require no local SDK feed or package generation.
- Public tool docs are generated from `[Tool]`, `[ReadmeTool]`, and `[ToolParameter]` annotations in `Source/RimBridgeTools.cs`. After changing public tools, run `scripts/generate-tool-reference.sh` and then `scripts/install-skills.sh` so the generated live-bridge skill and repo-owned companion-tool skill are both refreshed locally.
- Write tool descriptions in ASD-STE100 Simplified Technical English. Use one idea per sentence. Do not use semicolons or parenthetical asides.
- Do not use the live `rimbridge-server` Codex skill just because you are editing this repository. Use it only when the task requires a running RimWorld session or live bridge interaction.
- Keep old public tool names out of the annotated surface unless compatibility is explicitly required. Agents discover tools dynamically through the bridge.
- For UI or visible in-game validation on macOS, use the home-directory Computer Use/BrrainzTools instructions and prefer bridge-owned semantic tools for gameplay.

## Current Dependency Note

RimBridgeServer targets RimWorld 1.7 and builds the main mod and Multiplayer companion for `net10.0` and AnyCPU. Shared contracts and SDK projects retain their existing multi-target architecture. The published 1.6 runtime DLLs remain unchanged. Root `global.json` pins .NET SDK 10.0.400 with `rollForward` set to `latestPatch`.

## RimWorld 1.7 development proofs

Use `scripts/live-smoke.sh --waylith-poc --game-root PATH --gabs-bin PATH` for the isolated Waylith proof suite. Read `skills/rimworld-17/references/autonomous-development.md` first. Optional companion builds use the existing build/deploy commands with `-- -p:BuildWaylithTools=true -p:RimWorld17ManagedDir=PATH`; normal builds exclude it. See `Companions/Waylith/README.md`. Test-method hot reload is iteration-only; final acceptance needs a clean built/deployed/restarted game.
