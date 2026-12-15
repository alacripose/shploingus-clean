namespace Shploingus;

/// <summary>Loads a shploingus.layer/1 declaration as text after the grammar check.</summary>
public sealed class LayerLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		var text = MountedFile.Decode( bytes, RelativePath );
		LayerCheck.Check( bytes, text, RelativePath );
		return text;
	}
}
