namespace Shploingus;

/// <summary>Loads a shploingus.cellframe/1 frame as text after the grammar check.</summary>
public sealed class CellFrameLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		var text = MountedFile.Decode( bytes, RelativePath );
		CellFrameCheck.Check( bytes, text, RelativePath );
		return text;
	}
}
