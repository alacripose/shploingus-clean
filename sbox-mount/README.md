# shploingus-clean — s&box game mount

Ala's words (2026-12-15): "I need a s&box game mount for shploingus-clean".
Ident `shploingus`, title `shploingus-clean`, project type `mount`.
Branch `sbox-mount`; public half GitHub issue alacripose/shploingus-clean#1.

## Layout

    sbox-mount/
      shploingus.sbproj
      Code/Assembly.cs
      Code/Registration/ShploingusMount.cs
      Code/Registration/ShploingusMount.Resources.cs
      Code/Resource/*.cs        one loader per resource kind + derived packages folder
      Code/Format/*.cs          grammar checks mirroring crates/voxel-package
      Assets/README.md
      docs/CLIENT-PATH.md       blocking member, line and engine change
      docs/VERIFICATION.md      what ran, what is owed, exact proof checks
      README.md

Layout follows Facepunch/sbox-mounts (commit b916d87a7f0c41a066d2daf8d566730581b15c1c: Doom/.sbproj, Doom/Code/Assembly.cs, Doom/Code/Registration/GameMount.cs). Engine claims cite Facepunch/sbox-public commit 6a72e9fcc9593148c63ef492c4e498684fde8bd2. shploingus-clean claims cite tree `36362cb`, read through the devkit door (ticket T-BUFFY-0010).

## What the mount carries

Paths are relative to the configured shploingus-clean folder (the folder holding `display-packages/` and `packages/`). `Mount` registers:

| Type | Path(s) | Loader | Format |
|---|---|---|---|
| Text | display-packages/{alpha-shell,biomes,horizon-lod,worldgen}/package.shspec | ShSpecLoader | `shploingus.recipe/3` |
| Text | display-packages/{alpha-shell,biomes}/package.cells | CellsLoader | `shploingus.cells/1` |
| Text | display-packages/horizon-lod/layers/LOD-0001.layer | LayerLoader | `shploingus.layer/1` |
| Text | display-packages/horizon-lod/src/LOD-0001.wgsl | WgslLoader | WGSL text |
| Text | display-packages/alpha-shell/frames/*.frame (7: MAP-0001..MAP-0007) | CellFrameLoader | `shploingus.cellframe/1` |
| Binary | packages/<name>.shpkg (via ResourceLoader.ResolveChild, ResourceLoader.cs:100) | PackageDirectoryLoader -> ShpkgLoader | `SHPKG002` / `SHPKG003` |

`packages/` holds 526 `.shpkg` frames. In the offline harness 517 pass magic + SHA-256 payload digest + recipe/3 + artifact checks; 9 legacy empty frames (`BLD-0207.shpkg`..`BLD-0215.shpkg`, source `package from-ticket v0`, no window and no row) are refused by name, matching `Recipe::parse` in crates/voxel-package/src/recipe.rs.

## What the mount refuses

* **Engine-native assets.** None registered: no Model, Texture, Sound, Scene, PrefabFile, Material or Animation resource. `git ls-files` at `36362cb` for vmdl/vmat/vtex/vtf/vpk/wav/ogg/mp3/fbx/obj/glb/gltf/blend/mdl/bsp/pak returns only PNG screenshots/diagnostics; the repo holds no such asset. `Assets/` contains nothing invented.
* **Material and sound values.** `crates/voxel-appearance` (`openpbr.rs`): `OpenPbrInputs` has no admitted `base_color`, six parameters are absent, derived rock has 6 of 12; no vmat values may be written. `crates/voxel-audio` synthesises deterministic 48 kHz PCM in Rust, not s&box SoundFiles.
* **Legacy versions by name.** `shploingus.recipe/1,/2` refused, not converted; `shploingus.cells/0` refused by file and line; `shploingus.cellframe/0` and unknown headers refused; `shploingus.layer/1` refuses unknown/duplicate keys and any shader outside the package's own `src/` or equal to `shading.wgsl` (crates/voxel-package/src/layer.rs, THE_LOOK); unknown package magic (including `SHPKG001`) refused; `SHPKG002` and `SHPKG003` accepted as `recipe::load` accepts both.
* **Invalid documents.** Checkers throw `InvalidDataException` with `shploingus-refused [..] <path>: <detail>` for recipe window/row/key/reference errors, layer keys/values, frame grid ceilings (512 x 512, 16384 cells) and out-of-grid fills/runs, package digest mismatch, artifact bounds/duplicates/trailing bytes. They mirror the Rust grammars; deep renderer semantics stay with voxel-package/voxel-client.

## How to enable it

**Dedicated server (real route).** `Initialize` calls `context.IsAppInstalled(0)` (`StorageProbeAppId = 0`; app 0 is not a Steam app and not claimed as one). On a dedicated server `IsAppInstalled` returns `ServerInstallPath is not null` (InitializeContext.cs:40-44); `ServerInstallPath` reads `mount.Config.Path` (line 30); `GetFileSystem(0)` returns a read-only `LocalFileSystem` rooted there (lines 63-68). Set config/mounts.json (keyed by ident; MountHost.cs:93 uses `Settings.GetOrCreate(t.Ident)`; installed config/mounts.json uses `{ "deadlock": { "Enabled": true } }`):

    {
      "shploingus": {
        "Enabled": true,
        "Path": "C:/Users/ala/Documents/shploingus-clean"
      }
    }

Put the addon where s&box loads mount projects (source layout as in Facepunch/sbox-mounts), then start the server. Resources appear under `mount://shploingus/...`. Not executed in a live server here.

**Client (blocked by the engine).** `InitializeContext` has only `AddError`, `IsAppInstalled`, `IsDlcInstalled`, `GetFileSystem` and private `ServerInstallPath` (InitializeContext.cs). `ServerInstallPath` reads `Config.Path` at line 30 only inside dedicated branches: `IsAppInstalled` line 42, `IsDlcInstalled` line 53, `GetFileSystem` lines 67-68. On a client `IsAppInstalled` calls `system.Steam?.IsAppInstalled(appid)` (line 44) and `GetFileSystem` calls `system.Steam?.GetFileSystem(appid)` (line 70); `Config.Path` is never read, and `BaseGameMount.Config` is `internal` (BaseGameMount.cs:116). No other client route (project field, command, env var, verified System.IO) exists in the public engine. The mount is sandboxed by contract (InitializeContext.cs:61-62).

So on a client `IsInstalled` stays false; detection is never faked. Exact member, lines and the smallest engine change are in [docs/CLIENT-PATH.md](docs/CLIENT-PATH.md). The mount already calls `IsAppInstalled(0)`/`GetFileSystem(0)`, so it takes the configured path the day that change ships.

## Verification

Ran here: dotnet 10.0.400 compiled the addon sources against local stubs of the public mounting API and ran the offline harness — 16 registrations, 15 files loaded, 0 AddError, derived packages child works, 517 packages pass, 9 refused by name, all negative cases pass (ALL CHECKS PASSED). The s&box editor is installed (`C:/Program Files (x86)/Steam/steamapps/common/sbox`, `.version` `26.12.15b`, build `49636345402`) but was not launched; editor compile and live mount are OWED. Full status and exact proof checks: [docs/VERIFICATION.md](docs/VERIFICATION.md).
