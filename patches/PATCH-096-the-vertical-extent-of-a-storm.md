---
patch_id: PATCH-096
title: The vertical extent of a storm — deep convective lift, tropopause overshoot and an anvil layer
status: proposed
operation: feature
target: voxel-shapers/clouds
base_ref: main at 36362cb
dependencies: [PATCH-029]
source: user-directed
ticket: T-TOVAH-0001 (https://github.com/alacripose/shploingus-clean/issues/8)
created_at: 2027-01-01
approval: "owner's words 2027-01-01 — 'hmm the vertical axis of the clouds seems really small which wouldn't be so good for the super huge storm cumulo clouds?' — find where the cloud layer's vertical extent is set, measure it now, and make tall cumulonimbus stacks possible with the huge storms; show tops, anvil spread and base before and after"
live_mutation: false
---

# What the owner saw

The cloud model set a cumulus column's depth from the sum of a shallow thermal (3 km real), an
orographic term and a weak synoptic term, all divided by the world's 1/8 scale, and capped every
top at the tropopause. A raw storm's onset (up to about 0.55, p99 = 0.31) added only
`3 km × onset` of lift, so on the client's own seed (2468) at noon no column reached the guide's
cumulonimbus band at all: the tallest cloud top on the 20 km square was **970 engine m = 7.8 km
real**, the deepest column **562 engine m = 4.5 km real**, and **no cumulonimbus and no anvil
existed**. Midnight was the same, 914 engine m = 7.3 km real.

# What changed

`crates/voxel-shapers/src/clouds.rs`:

* `STORM_ONSET = 0.36` — the onset at which convection is a storm. A ramp from
  `COLD_FRONT_ONSET` (0.24) to it, weighted by relative humidity, is the column's storm strength
  `[0, 1]`, continuous in both inputs so no column steps into a storm.
* `STORM_LIFT_M = 20 km real` — the deep convective lift a full storm adds. It enters the
  convective lift only (`lift_m`), so the cumulus depth `(lift − LCL)` now reaches the top of the
  troposphere for a huge storm.
* `STORM_OVERSHOOT_M = 2 km real` (public) — the storm's top may stand above the tropopause by
  this much scaled by storm strength. Weak clouds still stop at the lid.
* An **anvil layer**: under a storm's strong onset (`storm ≥ ANVIL_STORM_MIN = 0.25`) the
  column's own updraft is too weak to reach the storm's ceiling, so instead of a shallow cumulus
  it carries the storm's outflow aloft: base at the equilibrium level less
  `ANVIL_DEPTH_M = 1.6 km real` (scaled by strength), top at the ceiling, water
  `ANVIL_WATER_FRACTION = 0.6` of the column's own. Its genus is Cumulonimbus (top ≥ 8 km real)
  and its base is high.
* **The anvil is tied to a tower core** (owner ruling 2027-01-01): a column gets the anvil only
  when a tower core lies within `ANVIL_RADIUS_M = 30 km real` of it, found by a fixed lattice
  search at `ANVIL_SEARCH_STEP_M = 6 km real`. A column with no core in that radius keeps its own
  shallower cloud (a deep column without anvil). Before this rule the anvil reached 82.5 km real
  from the nearest tower.
* **The anvil is one continuous sheet growing from the tower outward and thinning as it goes**
  (owner ruling 2027-01-01, the last change of the night). The top stays the storm ceiling and
  the depth at the core stays `ANVIL_DEPTH_M × (0.5 + 0.5 × storm)`; at distance `d` from the
  nearest tower core the depth is multiplied by `reach = 1 − d / ANVIL_RADIUS_M`, so the sheet
  is full where it leaves the spire and fades to zero at the 30 km real radius. The anvil is no
  longer gated by `storm ≥ ANVIL_STORM_MIN`: every cumulus column within reach of a core carries
  the outflow layer, so weak columns beside a tower no longer make a broken halo. The core
  search has a **joint pass** on the 64 engine m cloud-column step within `ANVIL_JOINT_REACH_M
  = 256 engine m` (2 km real) so an anvil column touches the tower core itself, a **dense
  local pass** at 128 engine m to 6 km real, and the coarse 6 km real lattice out to the
  radius. `storm_core_distance_m` reads the same search and still reports every anvil column at
  most 30 km real from a tower core.
* The **base is unchanged**: a tower's base is still its own surface LCL (the storm raises the
  top, not the base).
* **The anvil distance is measured on the model's own core lattice** (owner ruling 2027-01-01):
  `nearest_storm_core_m` scans the cloud-column joint pass (64 engine m to 2 km real), the dense
  local pass (128 engine m to 6 km real) and the fixed 6 km real-step lattice inside
  `ANVIL_RADIUS_M`, and returns the minimum engine-metre distance to a tower core;
  `storm_core_distance_m` exposes it, the unit test and `cloud-profile` both read it instead of
  a display grid, so every anvil column reads at most 30 km real.

`crates/voxel-shapers/examples/cloud-profile.rs` now measures vertical extent, depth, Cb tower
cores, deep columns without anvil, anvil columns, the anvil footprint against the core, and the
maximum onset. Its envelope line states the reason for the raised anvil columns in the same line:
*anvil columns sit outside the low cumulonimbus base band* (owner accepted the reading). Beside
the cumulonimbus count it also prints why the 18 deep columns carry no anvil (owner ruling
2027-01-01): *the deep columns without anvil sit outside the 30 km real anvil radius*; they stay
counted as cumulonimbus, because a deep tower that has not spread is a real cloud.
`clouds::is_storm_core` exposes the tower-core predicate for that measurement.

`crates/voxel-client/src/cloud_cubes.rs` brackets the ceiling at
`TROPOPAUSE_M + STORM_OVERSHOOT_M` (domain corner and recursion bound), so the octree does not cut
an overshooting top. `crates/voxel-client/src/cloud_field.rs`'s test bound follows the same
ceiling.

`docs/baselines/atmosphere.json`: the deepest cloud transmittance row moved **0.516 → 0.264**
with its reason, because the deepest column is now a cumulonimbus tower with a deeper water path.
The median row moved **0.978 → 0.968** with its reason when the midnight regime was corrected and
the anvil was allowed over stratus columns (below).

* **Night storms stay possible** (owner ruling 2027-01-01, correcting answer 5). Storm strength is
  now computed with the **same formula and the same sourced inputs as noon** (onset ramp from
  `COLD_FRONT_ONSET` to `STORM_ONSET` × near-surface relative humidity) for every column; at
  night (`heating < CUMULUS_HEATING`) a column with `storm ≥ ANVIL_STORM_MIN = 0.25` becomes
  convective cloud, and its lift uses the same `STORM_LIFT_M` term. The night keeps its own
  cooling and stability: the cooled surface parcel from `surface_air` gives the night LCL, the
  thermal term is zero (no sun), and orographic and synoptic lift are unchanged. **Source recorded
  beside the numbers:** Geerts et al. 2017, *The 2015 Plains Elevated Convection at Night Field
  Project*, Bull. Amer. Meteor. Soc. 98(4), doi:10.1175/BAMS-D-15-00257.1 (central Great Plains
  nocturnal precipitation maximum from MCSs, elevated convection above a stable boundary layer);
  NOAA, *Noaa scientists tackle mystery of nighttime thunderstorms*, 2015-05-20; Squitieri et al.,
  SPC derecho climatology (derechos peak late afternoon/evening and dissipate overnight).
* **The anvil passes over low stratus columns** (owner ruling 2027-01-01): a stratus column within
  the anvil's reach keeps its own low stratus base and is not lifted to the anvil; the anvil layer
  is added over it at anvil height by raising its top to the storm ceiling (same taper and radius).
  This model carries one cloud layer per column, so the column spans stratus base to anvil top and
  does not draw two separated layers with clear air between. Noon tower, anvil-column and deep
  counts do not change; columns above the tropopause in the field's 64 m grid move from 86 to
  176 because stratus columns now reach the storm ceiling as well.

# The numbers

Seed 2468, `Config::default()`, 20 km square, 6 561 columns, measured by
`cargo run --release -p voxel-shapers --example cloud-profile`. Before: `logs/cloud-before-vertical.txt`.
After: `logs/cloud-after-vertical.txt`.

| at noon | before | after (radius rule) | after (continuous anvil sheet) |
|---|---|---|---|
| tallest cloud top | 970 engine m = **7.8 km real** | 1 533 engine m = **12.3 km real** | 1 533 engine m = **12.3 km real** |
| deepest column | 562 engine m = **4.5 km real** | 1 434 engine m = **11.5 km real** | 1 434 engine m = **11.5 km real** |
| cumulonimbus tower cores | 0 | 10 | 10 |
| deep columns without anvil | 0 | 18 | 5 (all outside the 30 km real radius; the rest gained the joined anvil) |
| anvil columns (Cb base ≥ 6 km real AGL) | 0 | 4 | **92** |
| anvil top | — | 1 482 engine m = 11.9 km real | 1 487 engine m = 11.9 km real (same ceiling formula) |
| anvil footprint vs tower core | — | 0.4× the core | **9.2× the core** |
| farthest anvil column from a core (profile grid, superseded) | — | 3 824 engine m = 30.6 km real | not read |
| farthest anvil column from a core (model's own core lattice) | — | **3 750 engine m = 30.0 km real** | **3 354 engine m = 26.8 km real** (inside the 30 km real radius) |
| anvil footprint at the field's own 64 m columns (tallest tower, renderer check) | — | 51 within the radius, nearest 741 engine m = 5.9 km real, farthest 3 534 engine m = 28.3 km real | 185 within the radius (218 in the field), **nearest 122 engine m = 1.0 km real**, farthest 3 741 engine m = 29.9 km real |
| base range (engine m) | 66 … 824, mean 432 | 66 … 1 339, mean 436 | 66 … 1 437, mean 521 |
| genera | `Cu` 259, no `Cb` | `Cu` 227, `Cb` 32 | `Cb` 107, `Cu` 152 (of 1 196 cloudy) | `Cb` 107, `Cu` 152 after the night/stratus change; `Cc` 17, `Cs` 21 |
| inside genus envelope | 836 / 1 196 (69 %) | 751 / 1 196 (62 %); the anvil columns sit outside the low cumulonimbus base band | 627 / 1 196 (52 %) after stratus tops reach the anvil ceiling; same reason |

## Midnight, before and after (seed 2468, `Config::default()`, 20 km square, `logs/cloud-night.txt`)

| at midnight | before (layered only) | now (night storms allowed) |
|---|---|---|
| cumulus columns | 0 | 42 |
| cumulonimbus tower cores | 0 | 10 |
| deep columns without anvil | 0 | 7 (all outside the 30 km real radius) |
| anvil columns (Cb base ≥ 6 km real AGL) | 0 | 14 |
| anvil footprint vs tower core | — | 1.4× the core |
| farthest anvil column from a core (core lattice) | — | 572 engine m = 4.6 km real |
| tallest cloud top | 914 engine m = **7.3 km real** | 1 528 engine m = **12.2 km real** |
| deepest column | 562 engine m = 4.5 km real | 1 474 engine m = **11.8 km real** |
| anvil top | — | 1 486 engine m = 11.9 km real |
| genera | `Cu` 0, no `Cb` | `Cb` 31, `Cu` 11, `Ns` 655 |

Source for the night regime, recorded here beside these numbers: Geerts et al. 2017, *The 2015 Plains
Elevated Convection at Night Field Project*, Bull. Amer. Meteor. Soc. 98(4),
doi:10.1175/BAMS-D-15-00257.1 (abstract: central Great Plains nocturnal precipitation maximum
from organized MCSs, elevated convection above a stable boundary layer); NOAA, *Noaa scientists
tackle mystery of nighttime thunderstorms*, 2015-05-20; Squitieri et al., SPC derecho climatology
(most derechos peak late afternoon or early evening and dissipate overnight). The noon regime and
the guide's frontal shield rule by day are unchanged; at night an elevated storm may sit above a
warm-front shield, so the shield test asserts its no-Cb rule by day only.

For comparison, the same model **before** the 30 km real core radius made 39 anvil columns
with a 3.9× footprint whose farthest column was 10 308 engine m = 82.5 km real from the nearest
tower, with top max 1 533 engine m = 12.3 km real and 733/1 196 (61 %) inside envelope. The radius
rule dropped the anvil to the 4 columns that had a tower core within reach; the 18 columns that
lost the anvil kept their own pre-anvil cloud instead and were counted as deep columns without
anvil. The tallest top and deepest column did not change. The **continuous sheet** then grew the
anvil from the tower core outward: 92 columns (9.2× the 10 tower cores), joined at the tower
(nearest anvil column 122 engine m = 1.0 km real from the tallest core at 64 m field columns,
against 741 engine m = 5.9 km real before), thinning linearly to zero at the radius (depth ×
`1 − d / 30 km real`), farthest column 3 354 engine m = 26.8 km real on the profile lattice and
3 741 engine m = 29.9 km real at the field's own columns — inside the 30 km real radius. Five
deep columns still carry no anvil because no tower core is within the radius of them; they stay
counted as cumulonimbus.

The tower bases stay at their own LCL (asserted by the new test
`a_huge_storm_makes_a_cumulonimbus_tower_and_an_anvil_layer_aloft`, which also requires a Cb tower
deeper than 8 km real with a top above the tropopause and an anvil layer aloft). Midnight is a
layered regime in this model and stays unchanged: 0 cumulus, 0 Cb, top 914 engine m = 7.3 km real.

# The picture

`crates/voxel-client/examples/cloud-storm-shot.rs` renders the same profile offscreen from the
model's own data (`cargo run --offline -p voxel-client --example cloud-storm-shot`, no window) and
writes **`docs/baselines/cloud-storm.png`**. Same seed 2468, `Config::default()`, noon
(`TICKS_PER_DAY / 2`), same `CloudField::sample` and `CloudCubes::build` octree, drawn by the game's
own `WorldPipeline` into a 960 × 540 BGRA8 render target at 4× MSAA on the RTX 2070 SUPER
(Vulkan), then read back and saved as PNG. The camera is the map's own orthographic kind, a side
elevation from the sun's side at half-height 900 engine m = 7.2 km real, so a cloud's width on the
picture is its real width. The **dashed orange line** is drawn over the pixels at the model's own
`TROPOPAUSE_M` (1 375 engine m = 11.0 km real) in the tallest tower core's plane; it is a reference
marker derived from the model constant and the camera projection, not cloud data.

What the picture showed (viewed, `logs/cloud-storm-shot.txt`):

1. **The storm top stands above the flat tropopause layer.** The tallest tower core sits at
   (−7 000, −3 000) with its top at 1 533 engine m = 12.3 km real; the tallest cloud in the field
   is 1 554 engine m = 12.4 km real; the ceiling is 1 625 engine m = 13.0 km real. In the frame's
   own projection the tower top lands at y = 50.1 px and the tropopause line at the tower axis at
   y = 97.5 px — the tower's tip is **47.4 px above the orange line**, and the picture shows the
   spire crossing the line. 10 cloudy columns rise above the tropopause.
2. **The anvil spreads wider than the tower, joined to the spire.** Around the tallest tower
   the 64 m cloud columns carry 185 anvil columns inside the 30 km real radius (218 in the whole
   field, spanning 7 936 × 6 912 engine m), from **122 engine m = 1.0 km real at the nearest**
   to 3 741 engine m = 29.9 km real at the farthest — a sheet that starts at the spire, grows
   outward and thins to zero at the radius (depth × `1 − d / 30 km real`), wider than the
   single-column tower core. The picture shows the elevated anvil blocks attached to the centre
   spire just below the orange line and thinning away to both sides, and now covering the low
   stratus columns too so the storm's high cloud has no gaps; 176 columns rise above the
   tropopause (was 86 before the stratus pass-over; stratus keeps its low base and gains the
   anvil as its top).
3. **No cloud is cut off at an octree boundary.** `cubes.clipped = 0`; the octree domain corner
   is (−15 232, −7 424, −11 264) engine m with **7 406 engine m** of vertical margin above the
   tallest cloud and **4 096 / 4 160 engine m** of horizontal margin to the nearest domain face;
   the picture shows every cloud closed inside the frame of the sky, with no cloud touching any
   octree face.

# Checks

| check | result |
|---|---|
| `cargo test --offline -p voxel-shapers --lib -- clouds::` | 15 passed, 0 failed (`logs/clouds-tests.txt`); the cumulonimbus test asserts an anvil column touches a tower core within the 2 km real joint reach, and the night test now asserts a midnight storm cloud exists instead of forbidding one |
| `cargo test --offline -p voxel-client --lib -- cloud_cubes:: cloud_field::` | 28 passed, 0 failed (`logs/client-cloud-tests.txt`); the first run failed on the old median atmosphere row 0.978, the row moved to 0.968 with its reason, and the full suite passed on re-run (`logs/client-cloud-tests-baseline.txt` is the isolated pass) |
| `cargo test --offline -p voxel-package --lib -- census::tests::the_prose_frame_prints --nocapture` | pass; plain comment share `voxel-shapers` 12 (ceiling 12), `voxel-client` 14 (ceiling 16) (`logs/prose-frame-measure.txt`) |
| radius rule measurement | `logs/cloud-after-radius.txt` (before radius: `logs/cloud-after-vertical.txt`; lattice measure: `logs/cloud-after-lattice.txt`) |
| continuous sheet measurement | `logs/cloud-after-continuous.txt` (after the anvil shape change, before `logs/cloud-after-lattice.txt`) |
| night regime and stratus pass-over measurement | `logs/cloud-night.txt` (noon and midnight after this change) |
| renderer check | `cargo run --offline -p voxel-client --example cloud-storm-shot` exit 0, wrote `docs/baselines/cloud-storm.png`; output in `logs/cloud-storm-shot.txt` (same camera, 960 × 540, 4× MSAA, orthographic half-height 900 engine m, sun side) |

Development contract: `F:/Documents/civilians/contracts/development_contract.md` rev 1.2,
content identity `blake3:ac4a8497980eeeb4cd2729784f65b8a3853363dd39731a3986c92a2a97ec6c81` — measured
by the devkit door's own allowed `hash` verb on 2027-01-01 and confirmed as the true digest by
the owner (Buffy, 2027-01-01). Her brief carried a typo (`ac4a798…` instead of `ac4a849…`);
the true measured digest is used here.

Rule of Three: "the third instance of a pattern should trigger refactoring and deduplication.
The 1st and 2nd absolutely should not." No new pattern was duplicated in this pass: the storm
depth joins the existing `lift_m` expression, and the ceiling is one public constant shared by
the model and the cloud octree.
