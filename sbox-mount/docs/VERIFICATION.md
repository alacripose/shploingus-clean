# Verification status

## Sources read

* Facepunch/sbox-public, commit `6a72e9fcc9593148c63ef492c4e498684fde8bd2`:
  `engine/Sandbox.Mounting/MountedGame/InitializeContext.cs` (lines cited in CLIENT-PATH.md),
  `MountedGame/BaseGameMount.cs`, `MountedGame/MountContext.cs`,
  `MountHost/MountHost.cs`, `MountedAsset/ResourceLoader.cs`, `engine/Sandbox.Filesystem/BaseFileSystem.cs`.
* Facepunch/sbox-mounts, commit `b916d87a7f0c41a066d2daf8d566730581b15c1c`:
  `Doom/.sbproj`, `Doom/Code/Assembly.cs`, `Doom/Code/Registration/GameMount.cs`,
  `Doom/Code/Resource/Sound.cs`, `Doom/Code/Resource/Texture.cs`, and the other shipped mount trees.
* shploingus-clean, head `36362cb`, read through the devkit door under ticket T-BUFFY-0010:
  `display-packages/{alpha-shell,biomes,horizon-lod,worldgen}` (files and READMEs),
  `packages/` (529 entries: 526 .shpkg, census.tsv, alpha-shell.shspec, voxel-von.ballot),
  `crates/voxel-package/src/{recipe,layer,cellframe,cells,compiler}.rs`, `ballot.rs`,
  `crates/voxel-appearance/src/{lib,openpbr,npr}.rs`, `crates/voxel-audio/src/lib.rs`,
  `crates/voxel-model/src/identity.rs`, `docs/APPEARANCE.md`, `docs/MATERIALS.md`,
  `git status`, `git log`, `git ls-files` extension sweep.

Authority digests read earlier through the door: development contract rev 1.2
`blake3:ac4a8497980eeeb4cd2729784f65b8a3853363dd39731a3986c92a2a97ec6c81`; project AGENTS.md
`blake3:24675907fc7a1c20d6576d635e86d006e37fc4a0c98cb46552490f52d947a54c`; AGENT-language.md
`blake3:40145546d10fb3e130474b88694ace7dc98e7b1e47ed229ee3587efa3b4cfc3a`.

## Machine check

* s&box editor is installed at `C:/Program Files (x86)/Steam/steamapps/common/sbox`
  (Steam appmanifest_590830, installdir `sbox`, buildid `27423381`).
* `.version` at that folder: `26.12.15b`, `49636345402`, `build-pr`, `handsomematt`,
  `15/12/2026 20:13:21`. Executables present: `sbox-dev.exe`, `sbox-server.exe`, `sbox.exe`.
* Installed `config/mounts.json`: `{ "deadlock": { "Enabled": true } }`; shipped mounts folder has
  Doom, GoldSrc, IdTech3, NaturalSelection2, Overgrowth, Quake, SeriousEngine3, SourceEngine,
  SourceEngine2, UnrealEngine2.
* dotnet SDK `10.0.400` is installed. Nothing was installed for this work. The editor was not
  launched, so no GUI session or editor compile happened.

## Ran here (offline harness, not the s&box runtime)

A scratch harness at `.scratch/buffy-sbox-mount/harness/` (untracked, door-written) compiles the
addon `Code/**/*.cs` against local stubs of the public mounting API and runs `Program.cs`.
Result: **ALL CHECKS PASSED**.

* Ident `shploingus`, title `shploingus-clean`, `SteamAppId == null`.
* Dedicated simulation: `IsInstalled == true` when `Config.Path` exists.
* Client simulation (stub mirrors engine's Steam-only branch): `IsInstalled == false`.
* `Mount` registers 16 entries with 0 `AddError`; 15 file resources load (`string` for Text,
  `string` for WGSL, `byte[]` for package frames); derived `packages` child resolves `.shpkg` to
  Binary and rejects other names.
* All 526 packages: 517 pass magic + SHA-256 payload digest + recipe/3 + artifact checks; 9 empty
  legacy packages (BLD-0207..BLD-0215) throw `shploingus-refused [refused] packages/BLD-02xx.shpkg:
  the recipe declares no window and no row, so it declares nothing`.
* Negative cases pass: recipe/2 header refused; unknown recipe content value/key refused;
  cells/0 refused; layer with shading.wgsl refused; layer unknown key refused; frame fill outside
  grid refused; cellframe/0 refused; SHPKG001 magic refused; tampered payload digest refused.

Limits of the harness: it proves the C# compiles and the grammar checks and loader flow behave
against stub types. It does NOT prove the s&box compiler accepts the assembly, that the engine
resolves resources or what runtime object types it expects from Text/Binary loaders.

## Owed, with the exact check that proves each

1. **s&box editor compile and mount registration** — open `sbox-mount/shploingus.sbproj` in the
   installed editor; the project compiles with zero errors and the Mounting log registers ident
   `shploingus` without "Failed to initialize ...". Not run (editor not launched).
2. **Dedicated server live load** — put the addon where s&box loads mount projects, set the
   config/mounts.json entry from README.md, start sbox-server. Log must show the mount installed;
   `mount://shploingus/display-packages/alpha-shell/package.shspec` must return the recipe text;
   `mount://shploingus/packages/alpha-shell.shpkg` must return bytes;
   `mount://shploingus/packages/BLD-0207.shpkg` must log the empty-recipe refusal. Record the
   actual runtime types of Text and Binary results. Not run.
3. **Client route** — before the engine change in docs/CLIENT-PATH.md: with `Path` set in
   mounts.json, a client mount shows `IsInstalled == false` and no `mount://shploingus/` content.
   After the change: `IsInstalled == true` and the same resource checks pass on a client. Not run.
4. **Dedicated server Config.Path and ident keying** — verify the dedicated host reads
   `"shploingus": { "Enabled": true, "Path": ... }` into `mount.Config.Path` (MountHost.cs:93 and
   InitializeContext.cs:30) and that no Steam app id is required on that route. Not run.

## Door run-route attempt, 2026-12-16 (ticket T-MAREN-0001)

The two rows for `sbox-dev.exe` and `sbox-server.exe` were written through the door into
`F:/Documents/systems_orchestration_manager/orchestration-devkit/scope/programs.json`
(`blake3:73ab724e7e80fbcc059c7377a4bb55c50af9875e218a8e3fa58dec7a4c84d645`, 3726 bytes).
The active door binary (`blake3:86423ac68b93e0cea2ceabda1b153198ea8a577f7298b2b8e55010b66e5210a1`)
was built from `lives/tamsin/door-routes-tree/orchestration-devkit`; its `program_row_file()`
uses compile-time `env!("CARGO_MANIFEST_DIR")` and therefore reads that worktree's
`scope/programs.json` (which has no sbox rows), not the office file named by the ticket.

* Owed check 1 (editor compile and mount registration): **not run**; door `run` of
  `sbox-dev.exe` refused `run-script-program-refused`; `program-refresh` refused
  `program-row-absent`. Receipts: `run-route-editor.json`, `program-refresh-editor.json`.
* Owed check 2 (dedicated-server live load and runtime `ResourceType.Text`/`Binary` types):
  **not run**; door `run` of `sbox-server.exe` refused `run-script-program-refused`;
  `program-refresh` refused `program-row-absent`. Receipts: `run-route-server.json`,
  `program-refresh-server.json`.
* Owed check 3 (client route before/after engine change): **not run**; same editor/server
  launch block, refusal `run-script-program-refused`.
* Owed check 4 (dedicated server `Config.Path` and ident keying live): **not run**; same
  server launch block, refusal `run-script-program-refused`.

See `door-2026-12-16.md` and `door-program-table-diagnosis.txt` for the measured evidence.
