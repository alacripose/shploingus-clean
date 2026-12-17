# The client-path refusal and the smallest engine change

Source: Facepunch/sbox-public, commit `6a72e9fcc9593148c63ef492c4e498684fde8bd2`.
File: `engine/Sandbox.Mounting/MountedGame/InitializeContext.cs`.

## Blocking member

`InitializeContext.ServerInstallPath` is the only code that reads `mount.Config.Path`, and every
public entry to it is gated on `system.IsDedicatedServer`. Line numbers from that commit:

* `26`: `readonly string ServerInstallPath`
* `30`: `var path = mount?.Config?.Path;` (inside `ServerInstallPath`)
* `40-44`: `IsAppInstalled( long appid )` — line `42` `if ( system.IsDedicatedServer ) return ServerInstallPath is not null;`; line `44` `return system.Steam?.IsAppInstalled( appid ) ?? false;`
* `53`: `IsDlcInstalled` — same dedicated branch.
* `63-70`: `GetFileSystem( long appid )` — line `65` returns null when `!IsAppInstalled(appid)`; lines `67-68` `if ( system.IsDedicatedServer ) return new LocalFileSystem( ServerInstallPath, makereadonly: true );`; line `70` `return system.Steam?.GetFileSystem( appid );`
* `61-62` comment: the mount "only ever knows the AppID - it never sees or handles a real disk path, so this works from sandboxed mount code."

So on a client (not dedicated) `IsAppInstalled` consults Steam with the supplied app id and
`GetFileSystem` returns the Steam filesystem for that app id. `Config.Path` is never read. There is
no other member on `InitializeContext`: `AddError`, `IsAppInstalled`, `IsDlcInstalled`,
`GetFileSystem`, and the private `ServerInstallPath`. `BaseGameMount.Config` is `internal`
(`BaseGameMount.cs:116`), so `Initialize` cannot read `Config.Path` itself. `BaseGameMount.SteamAppId`
is `null` for a mount that names no Steam app (`BaseGameMount.cs:72`).

## Routes looked for and their result

| Candidate route | Result |
|---|---|
| Project config field (`.sbproj`) | addon/project metadata only (`Title`, `Type`, `Org`, `Ident`, `Schema`, `Mounts`, `Metadata`); no install path field in the mount API. |
| `config/mounts.json` `Path` | exists as `MountSettings.Path` and reaches `CustomMount.Config` via `MountHost.cs:93` (`Settings.GetOrCreate(t.Ident)`), but is read only through the dedicated-gated `ServerInstallPath`. |
| Engine command or environment variable for a client mount root | none found in `InitializeContext`, `BaseGameMount`, `MountContext`, `MountHost` or the shipped sbox-mounts API usage. |
| File read by mount code with `System.IO` | not verified in the public engine. Public `InitializeContext` deliberately exposes only a `BaseFileSystem` for a Steam app id and documents sandboxed mount code; using unverified host disk access would bypass that contract, so it is not used. |

## Smallest engine change that opens a client route

In `InitializeContext.cs`, allow the configured path for a mount that names no Steam app
(`SteamAppId is null`), on client and dedicated server alike:

```csharp
public bool IsAppInstalled( long appid )
{
    if ( system.IsDedicatedServer || mount.SteamAppId is null )
        return ServerInstallPath is not null;
    return system.Steam?.IsAppInstalled( appid ) ?? false;
}

public BaseFileSystem GetFileSystem( long appid )
{
    if ( !IsAppInstalled( appid ) ) return null;
    if ( system.IsDedicatedServer || mount.SteamAppId is null )
        return new LocalFileSystem( ServerInstallPath, makereadonly: true );
    return system.Steam?.GetFileSystem( appid );
}
```

That is a two-condition change (line 42 and line 67), plus a doc update on lines 61-62. Why it is
small and bounded: `Config.Path` is user-set in `config/mounts.json`, the filesystem remains
read-only `LocalFileSystem`, sandboxed mount code still receives only a `BaseFileSystem`, and every
mount that names a Steam app keeps the existing Steam route. An explicit opt-in setting (for example
`MountSettings.AllowLocalPath`) would be a slightly larger variant if the engine wants an explicit
flag rather than `SteamAppId is null`.

## The mount is ready for the day it ships

`ShploingusMount.Initialize` calls `context.IsAppInstalled(0)` and `context.GetFileSystem(0)` with
`StorageProbeAppId = 0`. After the change above, a client mount with `"shploingus": { "Enabled": true,
"Path": "..." }` in config/mounts.json takes the local-folder branch with no addon edit: 0 is not a
Steam app, `SteamAppId` is null, so `IsAppInstalled(0)` returns true when `Path` exists and
`GetFileSystem(0)` returns the read-only filesystem rooted there.

Until that change exists, a client gets `IsInstalled == false` and no `mount://shploingus/` content.
The mount does not fake detection.
