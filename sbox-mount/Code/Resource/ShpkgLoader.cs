namespace Shploingus;

/// <summary>
/// Loads a .shpkg package frame as its validated bytes: magic, SHA-256 payload digest, the
/// recipe/3 source and any SHPKG003 artifact table are checked before the frame is returned.
/// </summary>
public sealed class ShpkgLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		ShpkgCheck.Check( bytes, RelativePath );
		return bytes;
	}
}
