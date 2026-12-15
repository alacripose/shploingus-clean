namespace Shploingus;

/// <summary>
/// Loads a package's own WGSL shader source as text. It does not compile WGSL and does not turn
/// it into an s&box shader; it is the source artifact the layer names.
/// </summary>
public sealed class WgslLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		var text = MountedFile.Decode( bytes, RelativePath );
		if ( string.IsNullOrWhiteSpace( text ) )
			throw FormatRefusal.Make( RelativePath, "empty-shader", "a WGSL source file is empty" );
		return text;
	}
}
