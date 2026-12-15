namespace Shploingus;

/// <summary>Loads a shploingus.cells/1 declaration as text after the grammar check.</summary>
public sealed class CellsLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		var text = MountedFile.Decode( bytes, RelativePath );
		CellsCheck.Check( bytes, text, RelativePath );
		return text;
	}
}
