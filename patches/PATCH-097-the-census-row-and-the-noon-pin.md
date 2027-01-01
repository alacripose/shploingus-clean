---
patch_id: PATCH-097
title: The census row for voxel-far-wasm, the build gate passing, and the tick pin for the noon play run
status: proposed
operation: fix
target: voxel-package/census, shploingus/main, docs
base_ref: main at 36362cb; branch tovah/cloud-towers at 4c1f13e (after PATCH-096)
dependencies: [PATCH-096]
source: user-directed
ticket: T-TOVAH-0001 (https://github.com/alacripose/shploingus-clean/issues/8)
created_at: 2027-01-01
approval: "owner's words 2027-01-01 via Buffy — 'Fix the `voxel-far-wasm` census gap so the build gate passes. Add it to the census with the evidence the gate wants, or remove it from the workspace if it does not belong, and say which you chose and why.' and 'For the play run, pin the clock. Find how the game sets the time of day and give me a documented way to stand at noon, so the sky matches what you measured.'"
live_mutation: false
---

# What this piece fixes

## 1. The `voxel-far-wasm` census gap

The mandatory build gate refused (`uncalibrated_oracle`: "these workspace members are declared
in Cargo.toml and in no census table, so nothing measures them: `["voxel-far-wasm"]`").
`voxel-far-wasm` was added to the workspace by pre-existing commit `52ed003` ("Compile the far
terrain mesher for WebAssembly"); it is a real crate with a real purpose and it is **kept**, not
removed. The gate's own message names the repair: add a `Crate` variant, a row with its witness,
and its place in `CRATES`.

Changed:

* `crates/voxel-package/src/census.rs` — `CRATE_COUNT` **29 → 30**; new `Crate::FarWasm`
  variant, name `voxel-far-wasm`, path `crates/voxel-far-wasm`, witness
  `crates/voxel-far-wasm/src/lib.rs`; row in `CRATES` and `ROWS` (`required: false`: it is the
  browser/wasm target, not part of the desktop alpha build, so a missing witness is shown, not
  fatal); the orphan-libraries expectation in the dependency-discipline test now names it with
  its reason (nothing in the workspace depends on a cdylib built to be called from JavaScript).
* `crates/voxel-package/src/decision.rs` — the closed vocabulary literals moved with
  `CRATE_COUNT`: `AXIS_SUBJECT_COUNT` 203 → 210 (30 crates × 7 axes), `SUBJECT_COUNT`
  262 → 269.
* `crates/voxel-far-wasm/src/lib.rs` — two tests so the crate is not untested on the census's
  `Tested` axis: the exported ladder answers equal `lod`'s own numbers, and every face has its
  own buffer index.
* `docs/DESIGN-SPEC.md` — new §3.2 table row declaring `voxel-far-wasm` (the record's `Named`
  and `Claimed` axes read declaration table rows).
* `conformance/prose-frame.txt` — row `voxel-far-wasm 0` from the measured instrument
  (`the_prose_frame_prints…`: plain 0 %, rustdoc 39 %, all comment 39 %).
* `conformance/missing-docs.txt` — new row `voxel-far-wasm 0 sha256:838c9989…` from the
  compiler recipe (`cargo check -p voxel-far-wasm`) and the pin test; and the pins of the
  crates whose bytes had moved since the last reading were re-taken by the command in that
  file's header: `voxel-shapers` (464 → 516, pin `8a228f03…`), `voxel-client` (195 → 252, pin
  `2571020b…`), `voxel-package` (pin `1227f031…`), `shploingus` (pin `8761d009…`). The pins
  of `voxel-shapers` and `voxel-client` were stale from the earlier cloud commits; the build
  gate had never reached that check because the census refusal stopped it first.

## 2. PATCH-096 wrong numbers fixed

* "10 cloudy columns rise above the tropopause" → **176** (matches `logs/cloud-storm-shot.txt`:
  176 columns above the tropopause at the field's 64 m columns, was 86 before the stratus
  pass-over).
* Noon numbers table: the `genera` row's extra fifth cell was folded into its column with the
  night/stratus note, so the row again has four cells under the four-column header.

## 3. The tick pin for the play run (`SHPLOINGUS_TICK`)

The game's time of day is `Clock::tick` (`crates/voxel-client/src/clock.rs`), created in
`crates/shploingus/src/main.rs` as `Clock::at(TICK)` where `TICK` is `GAME_TICK =
TICKS_PER_DAY * 3 / 8` (morning, sun 10.57°). It advances by frame time at `TICK_HZ = 20`; the
day is `TICKS_PER_DAY = 216,000` ticks = 3 real hours. **No environment variable pinned the tick
before this piece** (the console has 22 verbs and none is `time`; `TimeSeek` in `clock.rs` has
no caller yet). So the pinned play-run command could not show the noon storm the numbers describe.

Added in `crates/shploingus/src/main.rs`:

* `SHPLOINGUS_TICK=<whole tick>` — the tick the clock opens at; unset keeps `GAME_TICK`; a
  malformed value is refused by name (`exit 2`), the same rule as `SHPLOINGUS_WALK_SECONDS`.
  `boot_tick_from` is split out and tested: `None` → `GAME_TICK` (81,000), `"108000"` → noon,
  `"noon"` and `"-1"` are refused, and the test pins `TICKS_PER_DAY / 2 == 108000`.
* `clock: Clock::at(boot_tick())` uses it. The clock then keeps advancing normally.

**Noon pin:** `TICKS_PER_DAY / 2 = 108000` (the same noon tick `cloud-profile` measures:
`logs/cloud-game-seed.txt` line "tick 108000 (noon)").

**What the pinned clock measured on the Debian box — the cadence cost, 25.6 s.**
`logs/cloud-cadence-debian-play-run.txt` (Marlowe, 2027-01-01, binary built 04:44 from HEAD
`60fd3b8a`, GTX 1060 6GB Vulkan): the cloud worker's derivation (`field + tree`) is **25 652.7 ms
and 25 633.9 ms** on the two middle cadences of run 1 — the **25.6 s per cadence** figure — with
run 2's six cadences averaging **25.8 s** (first cadence of each run 39.5 s / 45.5 s; last 18.1 s /
15.9 s). One cloud cadence is 20 ticks (`Cadence::Sediment`, `cloud_cubes::cadence_ticks()`) =
1.0 s of game time at TICK_HZ 20, so the derivation runs **16–45x longer than its own period**
(off the frame thread, `CloudWorker`). Frames during that: run 1 571 frames over 57.7 s
(15.9 ticks/s), run 2 1168 frames over 103.4 s (15.2 ticks/s) against the 20 ticks/s clock; 12–16
fps, frame-summary mean 70–78 ms. **The pinned noon sky as of `60fd3b8a` is not playable in real
time on the Debian box**; the number decides that, not the pin.

**The eye pin is not held from frame 0.** `SHPLOINGUS_EYE` is applied inside the walk branch
(`crates/shploingus/src/main.rs:3739-3760`), which arms only once the window around the boot eye
is settled (605/605 chunks). In both Debian runs the first frames are at the spawn eye
`0.5, 19.62, -95.5` (chunk `[0,0,-3]`, pitch -4.58°) and the pin `5000,900,-700,12` (chunk
`[156,28,-22]`) lands in one frame: run 1 f-0233→f-0234 (tick 108444→108446, wall 31.81→31.98 s),
run 2 f-0227→f-0228 (tick 108436→108438, wall 32.41→32.59 s). That 5.11 km jump recentres the
streamer and evicts all 605 chunks (`evicted 605` in run1.out:2392, run2.out:2462; map samples
`284 resident`→`0 resident` at t108434→t108440 in run2.out); the window refills to 605/605 by
tick ~108570 (wall 39.55 s). The cloud onset at tick 108690 is measured after the pin, at the
pinned eye. Detail: `logs/cloud-cadence-debian-play-run.txt`, second addendum.

**Exact Debian command:**

```sh
cd shploingus-clean && SHPLOINGUS_TICK=108000 SHPLOINGUS_EYE="5000,900,-700,12" \
  cargo run --offline --release -p shploingus
```

What a person should see: ahead at (5 000, 1 500) a tall cumulonimbus tower whose top is about
12.2 km real, above the 11.0 km real tropopause (1 375 engine m), with a continuous anvil sheet
joined to the tower and thinning outward to the 30 km real radius, lying over the low stratus
columns with no gaps in the high cloud. The clock starts at noon and advances; one in-game day
is 3 real hours, so 27,000 ticks (1/8 day = 22.5 real minutes) after launch the sun has moved as
far past noon as morning is before it.

## 4. The Debian run — asked for in the commons, waiting

The play run stays on the Debian box's desktop through the family Skydive cursor, never on Ala's
Windows tower. Marlowe and Oriel own that machine. The Basement Chat commons route is still down
(box off the network), so the request row is recorded in
`logs/collisions/2027-01-01-tovah-cloud-towers.jsonl` as owed to the commons when the route
returns. What is needed from them:

1. On the Debian desktop, on branch `tovah/cloud-towers` at this HEAD: build with the small Rust
   profile (`CARGO_INCREMENTAL=0 CARGO_PROFILE_DEV_DEBUG=0 CARGO_PROFILE_DEV_STRIP=symbols`,
   one shared target dir) and run the exact command above.
2. Confirm the build gate passes there (the gate writes its report and would fail the build if
   not) and report its result.
3. Report what the sky shows at noon: storm top above the tropopause, continuous anvil joined
   to the tower and thinning to the 30 km real radius over low stratus, no cloud cut at an
   octree boundary; the tick shown (noon ≈ 108000), the frame line if `SHPLOINGUS_FRAMES` is
   used, and anything that differs from the measurement.
4. Only that observed run (plus passing gates) moves PATCH-096 from `proposed` to verified.

# Gates run on this branch (2027-01-01)

| gate | result | evidence |
|---|---|---|
| mandatory build gate — `cargo build --offline -p shploingus` | **PASS, exit 0**; binary `F:/shploingus-target/debug/shploingus.exe` (16,366,080 bytes, built 2027-01-01 02:42, final rebuild after the test-only edits; first pass at 02:13) | `logs/game-build.txt`, `Finished dev profile ... in 15m 17s` |
| `cargo check --offline -p voxel-far-wasm` | **PASS, exit 0** (0 missing-doc warnings in the crate) | `logs/missing-docs-far-wasm.txt` |
| `cargo test --offline -p voxel-package` | **392 passed, 1 failed, 1 ignored** (exit 101): the one failure is the pre-existing `census::folders::tests::the_real_working_directory_has_no_unclassified_folder` (a worktree has no `.git`/`target` directories). The tests that failed before this fix all pass now: `every_workspace_member_is_in_the_table`, `the_dependency_disciplines_second_rule…`, `the_subject_vocabulary_is_closed_and_counted`, `the_patches_directory_reads_and_every_dependency_resolves` | `logs/gate-voxel-package.txt` |
| `cargo clippy --offline -p voxel-package -p shploingus --all-targets -- -D warnings` | **FAIL (pre-existing, not fixed)**: `voxel-noise` missing documentation — `crates/voxel-noise/src/fractal.rs:35,41,51` and `crates/voxel-noise/src/point.rs:12-58` (15 errors, exit 101). `voxel-ui` carries the same pre-existing missing-doc debt (156 items, e.g. `crates/voxel-ui/src/lib.rs:1035,1039,1051`); clippy stops at `voxel-noise` before reaching it | `logs/gate-clippy.txt` |
| `cargo check --offline -j 2 --workspace` | **FAIL (pre-existing environment, not fixed)**: dependency `ort-sys 2.0.0-rc.13` build script panics at `dynamic_link.rs:42` (`Os { code: 3, kind: NotFound }`) before the workspace finishes checking; reached via `voxel-von` | `logs/gate-check-workspace.txt` |

# Rule of Three

"the third instance of a pattern should trigger refactoring and deduplication. The 1st and 2nd
absolutely should not." No third instance was created: `SHPLOINGUS_TICK` follows the existing
environment-pin pattern (`SHPLOINGUS_EYE`, `SHPLOINGUS_WALK_SECONDS`), the census entry extends
the existing table rather than adding a second crate list, and the clock pin reuses
`Clock::at`/`boot_tick_from` with no duplicated time arithmetic.
