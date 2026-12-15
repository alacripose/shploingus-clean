namespace Shploingus;

/// <summary>Loads a shploingus.recipe/3 source as text after the grammar check.</summary>
public sealed class ShSpecLoader : ResourceLoader<ShploingusMount>
{
	protected override object Load()
	{
		var bytes = MountedFile.Read( Host.FileSystem, RelativePath );
		var text = MountedFile.Decode( bytes, RelativePath );
		ShSpecCheck.Check( bytes, text, RelativePath );
		return text;
	}
}
