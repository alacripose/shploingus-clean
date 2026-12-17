# Installed engine patch record: Sandbox.Mounting.dll

Status: applied to the installed s&box client on 2026-12-16 under ticket `T-MAREN-0004`.
This file is the durable repo record of the patch described in `CLIENT-PATH.md`, so an engine
update does not lose the exact change, its digests, or the reapply and rollback steps.

## Installed files and digests

Install root: `C:/Program Files (x86)/Steam/steamapps/common/sbox` (installed version `26.12.15b`,
build `49636345402`).

| File | Bytes | BLAKE3 | State |
|---|---:|---|---|
| `bin/managed/Sandbox.Mounting.dll` (original) | 46,928 | `blake3:5c970bb0219f2a2e3b2e0e3a940a3d6540cedd4c40675dc4b54505e6410a3223` | before patch; durable backup beside the DLL as `bin/managed/Sandbox.Mounting.dll.original-T-MAREN-0004` (46,928 bytes, verified readback) |
| `bin/managed/Sandbox.Mounting.dll` (patched) | 33,280 | `blake3:15ef8e9e5ec9d61855d2a7f1a4db08a26534d4db54e02349b9797882e7d19cc7` | installed after patch; assembly `Sandbox.Mounting version=1.0.1.0 publicKeyToken=none runtime=v4.0.30319`, 15 types |
| `bin/managed/Sandbox.Mounting.xml` | 22,097 | `blake3:c3af98bebd531c1c025b600860866840f553dc67d822fcd08dd78604b18f2bc0` | unchanged |
| `config/mounts.json` | 151 | `blake3:3fbe2f8a117a69ac2b51072060d40aac14f3173bf87440cead248dcc412c10f4` | unchanged |

Base64 copies used by the signed door writes (scratch, regenerable):
`.scratch/buffy-sbox-mount/turn8/original.b64` and `.scratch/buffy-sbox-mount/turn8/patched.b64`.
The durable original is the installed backup `bin/managed/Sandbox.Mounting.dll.original-T-MAREN-0004`.

## Exact patch

The patch implements the two-condition change in `CLIENT-PATH.md` as an IL prologue before the
original body of two methods of `Sandbox.Mounting.InitializeContext`. Both prologues test
`mount.SteamAppId.HasValue` (`BaseGameMount.SteamAppId`, `Nullable<long>`). When it is true, control
branches to the original first instruction and every Steam-app route is unchanged. When it is
false, the method uses the local `ServerInstallPath` (read from `mount.Config.Path`):

1. `IsAppInstalled(long)`: return `ServerInstallPath is not null`, using local `Nullable<long> steamId`:

```il
ldarg.0
ldfld Sandbox.Mounting.InitializeContext::mount
callvirt instance valuetype [System.Runtime]System.Nullable`1<int64> Sandbox.Mounting.BaseGameMount::get_SteamAppId()
stloc steamId
ldloca.s steamId
call instance bool valuetype [System.Runtime]System.Nullable`1<int64>::get_HasValue()
brtrue originalFirst
ldarg.0
call instance string Sandbox.Mounting.InitializeContext::get_ServerInstallPath()
ldnull
cgt.un
ret
```

2. `GetFileSystem(long)`: if `ServerInstallPath` is non-null, return
   `new LocalFileSystem(path, makereadonly: true)`; if it is null, branch to the original body
   (which returns null through the installed check), using locals `Nullable<long> steamId` and
   `string path`:

```il
ldarg.0
ldfld Sandbox.Mounting.InitializeContext::mount
callvirt instance valuetype [System.Runtime]System.Nullable`1<int64> Sandbox.Mounting.BaseGameMount::get_SteamAppId()
stloc steamId
ldloca.s steamId
call instance bool valuetype [System.Runtime]System.Nullable`1<int64>::get_HasValue()
brtrue originalFirst
ldarg.0
call instance string Sandbox.Mounting.InitializeContext::get_ServerInstallPath()
stloc path
ldloc path
brfalse originalFirst
ldloc path
ldc.i4.1
newobj instance void Sandbox.Mounting.LocalFileSystem::.ctor(string, bool)
ret
```

The patcher refuses rather than guesses: it throws if `InitializeContext`, its `mount` field,
`ServerInstallPath`, `BaseGameMount.SteamAppId`, `IsAppInstalled(long)`, `GetFileSystem(long)` or
the `LocalFileSystem` constructor reference is missing.

Patcher binary from the recorded build: `MountingPatcher.exe`, 162,304 bytes,
`blake3:dbe261fe8cc4a27e9d24806c74032b3d21f8e5a4ea847d99296bf227682882da`, at
`.scratch/buffy-sbox-mount/engine-patch/patcher/publish-fd/MountingPatcher.exe`, declared in the
office program table (`orchestration-devkit/scope/programs.json`) under project `sbox-installed`
(the table after the two signed writes is 5,370 bytes,
`blake3:84fe2af7f89766600834b8019139b097a71d5fa2e8f6f82b6f6af26020829adb`).
Built with the installed `dotnet.exe` 10.0.400 (`C:/Program Files/dotnet/dotnet.exe`, 146,728
bytes, `blake3:cdf53da352107124ce7d89c9810c16730e42dc97fb94f72ae380b0a6d54bc072`).
The patcher source is `Program.cs` (10,498 bytes,
`blake3:ce6d1f7633656249fcd3678e11f63ab6ecf297e2befe0debab7b1c911fdb4ed0`) and
`Patcher.csproj` (666 bytes,
`blake3:ed8550a47f5783105f1129a66a8b63e6568a98d23ac133b01e7753623f669168`):

```csharp
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text;

namespace MountingPatcher;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: MountingPatcher <dump|read-b64|patch> <input.dll>");
            return 2;
        }

        string mode = args[0];
        string input = args[1];

        switch (mode)
        {
            case "read-b64":
            {
                byte[] bytes = File.ReadAllBytes(input);
                Console.Out.Write(Convert.ToBase64String(bytes));
                return 0;
            }
            case "dump":
                Dump(input);
                return 0;
            case "patch":
            {
                byte[] bytes = Patch(input);
                Console.Out.Write(Convert.ToBase64String(bytes));
                return 0;
            }
            default:
                Console.Error.WriteLine($"unknown mode: {mode}");
                return 2;
        }
    }

    private static void Dump(string input)
    {
        using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(input);
        ModuleDefinition module = asm.MainModule;
        Console.WriteLine($"assembly={asm.Name.Name} version={asm.Name.Version} publicKeyToken={(asm.Name.PublicKeyToken is { Length: > 0 } ? Convert.ToHexString(asm.Name.PublicKeyToken) : "none")} runtime={module.RuntimeVersion}");
        Console.WriteLine($"modules={asm.Modules.Count} types={module.Types.Count}");
        TypeDefinition? ctx = module.GetType("Sandbox.Mounting.InitializeContext");
        if (ctx is null)
        {
            Console.WriteLine("InitializeContext: MISSING");
            return;
        }
        Console.WriteLine($"InitializeContext: kind={ctx.IsValueType} fields={ctx.Fields.Count} methods={ctx.Methods.Count} properties={string.Join(",", ctx.Properties.Select(p => p.Name))}");
        foreach (string name in new[] { "AddError", "get_ServerInstallPath", "IsAppInstalled", "IsDlcInstalled", "GetFileSystem" })
        {
            MethodDefinition? method = ctx.Methods.FirstOrDefault(m => m.Name == name);
            if (method is null)
            {
                Console.WriteLine($"method {name}: MISSING");
                continue;
            }
            Console.WriteLine($"--- method {method.FullName} attrs={method.Attributes} impl={method.ImplAttributes}");
            Console.WriteLine($"    return={method.ReturnType.FullName} params={string.Join(",", method.Parameters.Select(p => p.ParameterType.FullName))}");
            if (!method.HasBody)
            {
                Console.WriteLine("    body: none");
                continue;
            }
            Console.WriteLine($"    initlocals={method.Body.InitLocals} maxstack={method.Body.MaxStackSize} vars={method.Body.Variables.Count} code_size={method.Body.CodeSize}");
            for (int i = 0; i < method.Body.Variables.Count; i++)
                Console.WriteLine($"    local[{i}]={method.Body.Variables[i].VariableType.FullName}");
            foreach (Instruction ins in method.Body.Instructions)
            {
                string operand = ins.Operand switch
                {
                    null => "",
                    Instruction target => $" -> IL_{target.Offset:x4}",
                    Instruction[] targets => " -> [" + string.Join(",", targets.Select(t => $"IL_{t.Offset:x4}")) + "]",
                    MethodReference mr => $" {mr.FullName}",
                    FieldReference fr => $" {fr.FullName}",
                    ParameterDefinition p => $" {p.Name}",
                    VariableDefinition v => $" V_{v.Index}",
                    string s => $" \"{s}\"",
                    _ => $" {ins.Operand}"
                };
                Console.WriteLine($"    IL_{ins.Offset:x4}: {ins.OpCode}{operand}");
            }
        }
        TypeDefinition? baseMount = module.GetType("Sandbox.Mounting.BaseGameMount");
        if (baseMount is null)
        {
            Console.WriteLine("BaseGameMount: MISSING");
        }
        else
        {
            PropertyDefinition? steam = baseMount.Properties.FirstOrDefault(p => p.Name == "SteamAppId");
            Console.WriteLine($"BaseGameMount.SteamAppId: {(steam is null ? "MISSING" : steam.PropertyType.FullName + " get=" + steam.GetMethod?.FullName)}");
        }
    }

    private static byte[] Patch(string input)
    {
        using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(input);
        ModuleDefinition module = asm.MainModule;
        TypeDefinition ctx = module.GetType("Sandbox.Mounting.InitializeContext") ?? throw new InvalidOperationException("InitializeContext type missing");
        TypeDefinition baseMount = module.GetType("Sandbox.Mounting.BaseGameMount") ?? throw new InvalidOperationException("BaseGameMount type missing");
        FieldDefinition mountField = ctx.Fields.FirstOrDefault(f => f.Name == "mount") ?? throw new InvalidOperationException("InitializeContext.mount field missing");
        MethodDefinition serverPathGetter = ctx.Properties.FirstOrDefault(p => p.Name == "ServerInstallPath")?.GetMethod ?? throw new InvalidOperationException("ServerInstallPath getter missing");
        PropertyDefinition steamAppId = baseMount.Properties.FirstOrDefault(p => p.Name == "SteamAppId") ?? throw new InvalidOperationException("BaseGameMount.SteamAppId property missing");
        MethodDefinition getSteamAppId = steamAppId.GetMethod ?? throw new InvalidOperationException("SteamAppId getter missing");
        MethodDefinition isAppInstalled = FindAppIdMethod(ctx, "IsAppInstalled");
        MethodDefinition getFileSystem = FindAppIdMethod(ctx, "GetFileSystem");

        MethodReference? localCtor = getFileSystem.Body.Instructions
            .Where(i => i.OpCode == OpCodes.Newobj)
            .Select(i => i.Operand)
            .OfType<MethodReference>()
            .FirstOrDefault(m => m.DeclaringType.Name == "LocalFileSystem");
        if (localCtor is null) throw new InvalidOperationException("LocalFileSystem constructor reference missing from GetFileSystem");

        TypeReference nullableLong = getSteamAppId.ReturnType;
        if (nullableLong.Name != "Nullable`1" || nullableLong is not GenericInstanceType git || git.GenericArguments.Count != 1 || git.GenericArguments[0].MetadataType != MetadataType.Int64)
            throw new InvalidOperationException($"SteamAppId getter return type is {nullableLong.FullName}, expected Nullable<long>");
        var hasValueRef = new MethodReference("get_HasValue", module.TypeSystem.Boolean, nullableLong) { HasThis = true };

        PatchIsAppInstalled(isAppInstalled, mountField, getSteamAppId, hasValueRef, nullableLong, serverPathGetter);
        PatchGetFileSystem(getFileSystem, mountField, getSteamAppId, hasValueRef, nullableLong, serverPathGetter, localCtor);

        using var stream = new MemoryStream();
        asm.Write(stream);
        return stream.ToArray();
    }

    private static MethodDefinition FindAppIdMethod(TypeDefinition ctx, string name)
    {
        MethodDefinition? method = ctx.Methods.FirstOrDefault(m =>
            m.Name == name &&
            m.Parameters.Count == 1 &&
            m.Parameters[0].ParameterType.MetadataType == MetadataType.Int64 &&
            m.HasBody);
        return method ?? throw new InvalidOperationException($"{name}(long) missing or has no body");
    }

    private static void PatchIsAppInstalled(
        MethodDefinition method,
        FieldDefinition mountField,
        MethodReference getSteamAppId,
        MethodReference hasValueRef,
        TypeReference nullableLong,
        MethodReference serverPathGetter)
    {
        MethodBody body = method.Body;
        ILProcessor il = body.GetILProcessor();
        Instruction originalFirst = body.Instructions[0];
        var steamId = new VariableDefinition(nullableLong);
        body.Variables.Add(steamId);
        body.InitLocals = true;
        body.MaxStackSize = Math.Max(body.MaxStackSize, 4);

        Instruction[] prologue =
        {
            il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Ldfld, mountField),
            il.Create(OpCodes.Callvirt, getSteamAppId),
            il.Create(OpCodes.Stloc, steamId),
            il.Create(OpCodes.Ldloca_S, steamId),
            il.Create(OpCodes.Call, hasValueRef),
            il.Create(OpCodes.Brtrue, originalFirst),
            il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Call, serverPathGetter),
            il.Create(OpCodes.Ldnull),
            il.Create(OpCodes.Cgt_Un),
            il.Create(OpCodes.Ret)
        };
        foreach (Instruction instruction in prologue)
            il.InsertBefore(originalFirst, instruction);
    }

    private static void PatchGetFileSystem(
        MethodDefinition method,
        FieldDefinition mountField,
        MethodReference getSteamAppId,
        MethodReference hasValueRef,
        TypeReference nullableLong,
        MethodReference serverPathGetter,
        MethodReference localCtor)
    {
        MethodBody body = method.Body;
        ILProcessor il = body.GetILProcessor();
        Instruction originalFirst = body.Instructions[0];
        var steamId = new VariableDefinition(nullableLong);
        var path = new VariableDefinition(body.Method.Module.TypeSystem.String);
        body.Variables.Add(steamId);
        body.Variables.Add(path);
        body.InitLocals = true;
        body.MaxStackSize = Math.Max(body.MaxStackSize, 4);

        Instruction[] prologue =
        {
            il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Ldfld, mountField),
            il.Create(OpCodes.Callvirt, getSteamAppId),
            il.Create(OpCodes.Stloc, steamId),
            il.Create(OpCodes.Ldloca_S, steamId),
            il.Create(OpCodes.Call, hasValueRef),
            il.Create(OpCodes.Brtrue, originalFirst),
            il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Call, serverPathGetter),
            il.Create(OpCodes.Stloc, path),
            il.Create(OpCodes.Ldloc, path),
            il.Create(OpCodes.Brfalse, originalFirst),
            il.Create(OpCodes.Ldloc, path),
            il.Create(OpCodes.Ldc_I4_1),
            il.Create(OpCodes.Newobj, localCtor),
            il.Create(OpCodes.Ret)
        };
        foreach (Instruction instruction in prologue)
            il.InsertBefore(originalFirst, instruction);
    }
}
```

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AssemblyName>MountingPatcher</AssemblyName>
    <RootNamespace>MountingPatcher</RootNamespace>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Mono.Cecil">
      <HintPath>C:/Users/ala/Documents/shploingus-clean/.scratch/buffy-sbox-mount/engine-patch/tools/mono.cecil/lib/netstandard2.0/Mono.Cecil.dll</HintPath>
      <Private>true</Private>
    </Reference>
  </ItemGroup>
</Project>
```

`Patcher.csproj` references the local Mono.Cecil 0.11.6 assembly
(`Mono.Cecil.dll`, 361,472 bytes,
`blake3:892b96ffcdf2e38ae7cad2702399e75008f86b00f440e36fe3444a359062d76a`). If the scratch
tree is gone, restore Mono.Cecil 0.11.6 from NuGet to a scratch folder inside the project and
point `HintPath` at its `lib/netstandard2.0/Mono.Cecil.dll`.

## Reapply steps after an engine update

All writes and program runs go through the door under ticket `T-MAREN-0004` with the installed
scope stamp. Use the installed scope projection so the paths under the s&box install are authorized:

```bash
DOOR="F:/Documents/systems_orchestration_manager/orchestration-devkit/target/release/devkit-example.exe"
STAMP="T-MAREN-0004 agents=blake3:ff9144c4b0adc28cc1aeed44eeca47f3533b143e346366d639c1502298a2b66a@sbox-installed"
KEYA="F:/Documents/systems_orchestration_manager/keys/release-a.key"
KEYB="F:/Documents/systems_orchestration_manager/keys/release-b.key"
DLL="C:/Program Files (x86)/Steam/steamapps/common/sbox/bin/managed/Sandbox.Mounting.dll"
```

The active door binary must read the program table that carries the `MountingPatcher.exe` row.
Measured on 2026-12-16: `program_row_file()` uses the build tree's `scope/programs.json`
(`VERIFICATION.md`, `door-program-table-diagnosis.txt`). If the active door refuses the patcher
with `run-script-program-refused`, add the same row (`name`, `path`, `bytes`, `digest`, `project:
sbox-installed`, `purpose`) to the table that the active door reads through signed `prove-write`,
and rebuild or refresh the door before continuing. Do not edit the installed DLL outside the door.

1. Confirm the target and expected methods with the patcher dump. If the engine update removed or
   changed the methods, stop: the patcher will throw and must not be forced.
   ```bash
   "$DOOR" run --program MountingPatcher.exe --ticket "$STAMP" -- dump "$DLL"
   ```
   The 26.12.15b dump reported `assembly=Sandbox.Mounting version=1.0.1.0 publicKeyToken=none runtime=v4.0.30319`, `modules=1 types=15`, `InitializeContext` with `IsAppInstalled`, `GetFileSystem`, `get_ServerInstallPath`, and `BaseGameMount.SteamAppId: System.Nullable`1<System.Int64>`.

2. Read the current installed bytes as base64 through the door and save `stdout` as the backup payload:
   ```bash
   "$DOOR" run --program MountingPatcher.exe --ticket "$STAMP" -- read-b64 "$DLL" > .scratch/buffy-sbox-mount/reapply-read.json
   ```
   Extract the `stdout` field of that JSON receipt to
   `.scratch/buffy-sbox-mount/reapply/original.b64`. If the engine already patched is being
   re-backed-up, record the current digest; after an update this file is the new engine original.

3. Write the backup beside the DLL through signed door `prove-write --encoding base64`. Choose a
   fresh backup suffix if an older engine version's backup already exists (the existing 26.12.15b
   backup is `Sandbox.Mounting.dll.original-T-MAREN-0004`):
   ```bash
   "$DOOR" prove-write --path "$DLL.original-T-MAREN-0004" --ticket "$STAMP" \
     --key-a "$KEYA" --key-b "$KEYB" --encoding base64 \
     < .scratch/buffy-sbox-mount/reapply/original.b64
   ```
   Verify the receipt: for 26.12.15b the original is 46,928 bytes and
   `blake3:5c970bb0219f2a2e3b2e0e3a940a3d6540cedd4c40675dc4b54505e6410a3223`.

4. Generate and write the patched DLL through the door. Capture the patcher's base64 `stdout` and
   extract it to `.scratch/buffy-sbox-mount/reapply/patched.b64`:
   ```bash
   "$DOOR" run --program MountingPatcher.exe --ticket "$STAMP" -- patch "$DLL" > .scratch/buffy-sbox-mount/reapply-patch.json
   "$DOOR" prove-write --path "$DLL" --ticket "$STAMP" \
     --key-a "$KEYA" --key-b "$KEYB" --encoding base64 \
     < .scratch/buffy-sbox-mount/reapply/patched.b64
   ```
   Verify the integer byte count and digest through the door. For 26.12.15b the patched DLL is
   33,280 bytes and `blake3:15ef8e9e5ec9d61855d2a7f1a4db08a26534d4db54e02349b9797882e7d19cc7`.
   Do not change `Sandbox.Mounting.xml` or `config/mounts.json`.

5. Verify the patched engine still loads the client host: run the client host under the door and
   check the log for `mount_registered=True ident=shploingus ... isInstalled=True` and
   `game.load success`. Record the readback in ticket `T-MAREN-0004`.

## Rollback

The 26.12.15b original is in `bin/managed/Sandbox.Mounting.dll.original-T-MAREN-0004` and in
`.scratch/buffy-sbox-mount/turn8/original.b64`. Restore it through signed door `prove-write`:

```bash
"$DOOR" prove-write --path "$DLL" --ticket "$STAMP" \
  --key-a "$KEYA" --key-b "$KEYB" --encoding base64 \
  < C:/Users/ala/Documents/shploingus-clean/.scratch/buffy-sbox-mount/turn8/original.b64
```

After an engine update, obtain the backup base64 by running `MountingPatcher.exe read-b64` on the
backup file through the door, extract `stdout`, and write it to `$DLL` with the same `prove-write`
command. Confirm the restored digest matches the original digest recorded in step 3.
