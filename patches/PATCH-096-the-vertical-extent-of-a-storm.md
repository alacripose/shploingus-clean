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
  and its base is high, so the anvil footprint is wider than the tower core.
* The **base is unchanged**: a tower's base is still its own surface LCL (the storm raises the
  top, not the base).

`crates/voxel-shapers/examples/cloud-profile.rs` now measures vertical extent, depth, Cb tower
and anvil counts, the anvil footprint against the core, and the maximum onset.

`crates/voxel-client/src/cloud_cubes.rs` brackets the ceiling at
`TROPOPAUSE_M + STORM_OVERSHOOT_M` (domain corner and recursion bound), so the octree does not cut
an overshooting top. `crates/voxel-client/src/cloud_field.rs`'s test bound follows the same
ceiling.

`docs/baselines/atmosphere.json`: the deepest cloud transmittance row moved **0.516 → 0.264**
with its reason, because the deepest column is now a cumulonimbus tower with a deeper water path.

# The numbers

Seed 2468, `Config::default()`, 20 km square, 6 561 columns, measured by
`cargo run --release -p voxel-shapers --example cloud-profile`. Before: `logs/cloud-before-vertical.txt`.
After: `logs/cloud-after-vertical.txt`.

| at noon | before | after |
|---|---|---|
| tallest cloud top | 970 engine m = **7.8 km real** | 1 533 engine m = **12.3 km real** |
| deepest column | 562 engine m = **4.5 km real** | 1 434 engine m = **11.5 km real** |
| cumulonimbus towers | 0 | 10 |
| anvil columns (Cb base ≥ 6 km real AGL) | 0 | 39 |
| anvil top | — | 1 487 engine m = 11.9 km real |
| anvil footprint vs tower core | — | 3.9× the core |
| base range (engine m) | 66 … 824, mean 432 | 66 … 1 342, mean 470 |
| genera | `Cu` 259, no `Cb` | `Cu` 210, `Cb` 49 |
| inside genus envelope | 836 / 1 196 (69 %) | 733 / 1 196 (61 %) |

The tower bases stay at their own LCL (asserted by the new test
`a_huge_storm_makes_a_cumulonimbus_tower_and_an_anvil_layer_aloft`, which also requires a Cb tower
deeper than 8 km real with a top above the tropopause and an anvil layer aloft). Midnight is a
layered regime in this model and stays unchanged: 0 cumulus, 0 Cb, top 914 engine m = 7.3 km real.

# Checks

| check | result |
|---|---|
| `cargo test --offline -p voxel-shapers --lib -- clouds::` | 15 passed, 0 failed (`logs/clouds-tests.txt`) |
| `cargo test --offline -p voxel-client --lib -- cloud_cubes:: cloud_field::` | 28 passed, 0 failed (`logs/client-cloud-tests.txt`) |
| `cargo test --offline -p voxel-package --lib -- census::tests::the_prose_frame_prints --nocapture` | pass; plain comment share `voxel-shapers` 12 (ceiling 12), `voxel-client` 14 (ceiling 16) (`logs/prose-frame-measure.txt`) |

Development contract: `F:/Documents/civilians/contracts/development_contract.md` rev 1.2.
The brief cited `blake3:ac4a7987980eeeb4cd2729784f65b8a3853363dd39731a3986c92a2a97ec6c81`; the
devkit door's own `hash` verb measured
`blake3:ac4a8497980eeeb4cd2729784f65b8a3853363dd39731a3986c92a2a97ec6c81` for the same file
(one character differs in the cited digest). Both are recorded; the measured digest is the
file's content identity.

Rule of Three: "the third instance of a pattern should trigger refactoring and deduplication.
The 1st and 2nd absolutely should not." No new pattern was duplicated in this pass: the storm
depth joins the existing `lift_m` expression, and the ceiling is one public constant shared by
the model and the cloud octree.
