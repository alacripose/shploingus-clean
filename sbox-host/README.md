# sbox-host

The minimal s&box game host project for the shploingus mount route.

`sbox-host.sbproj` declares a `game` project with `Title` `shploingus host`, `Org` `local`, `Ident` `sboxhost`, the `shploingus` mount, and startup scene `scenes/host.scene`. `Code/HostProbe.cs` is the startup probe that logs whether the mount is registered and checks its resources. The host was added and checked through office ticket `T-MAREN-0004`.

## `host.scene_c`

`Assets/scenes/host.scene_c` is an editor-compiled artifact. The s&box editor regenerates it from `Assets/scenes/host.scene`. It is kept committed with the host because the dedicated server needs it.

Edit `Assets/scenes/host.scene` (the source scene), then let the editor regenerate `Assets/scenes/host.scene_c`. Do not hand-edit `host.scene_c`.
