# Assets

This folder is intentionally empty of engine-native assets.

shploingus-clean at `36362cb` has no `.vmdl`, `.vmat`, `.vtex`/`.vtf`, `.vsnd`, `.scene`,
`.prefab`, `.ag`, `.skel` or `.anim` file (git ls-files finds only PNG screenshots and diagnostic
images under crates/voxel-client/target, docs/shadow-lattice and logs), and crates/voxel-appearance
admits no `base_color` or complete OpenPBR parameter set for a material. crates/voxel-audio
synthesises PCM in Rust rather than shipping sound files.

The mount registers only the text and binary documents that exist in the configured
shploingus-clean folder (see ../README.md). No placeholder model, texture, material, sound or
scene is invented here.
