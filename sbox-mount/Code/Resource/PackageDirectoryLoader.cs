namespace Shploingus;

/// <summary>
/// Derived loader for the <c>packages/</c> folder. Looking up
/// <c>mount://shploingus/packages/&lt;name&gt;.shpkg</c> resolves to a <see cref="ShpkgLoader"/>
/// through <c>ResourceLoader.ResolveChild</c> (Facepunch/sbox-public, commit
/// 6a72e9fcc9593148c63ef492c4e498684fde8bd2,
/// engine/Sandbox.Mounting/MountedAsset/ResourceLoader.cs). Only top-level <c>.shpkg</c> names are
/// offered; every other name returns null and is not registered.
/// </summary>
public sealed class PackageDirectoryLoader : ResourceLoader<ShploingusMount>
{
	protected override ResourceLoader ResolveChild( string name, out ResourceType type )
	{
		type = ResourceType.Binary;

		if ( string.IsNullOrEmpty( name ) || name.Contains( '/' ) || name.IndexOf( (char)92 ) >= 0 )
			return null;

		if ( !name.EndsWith( ".shpkg", StringComparison.OrdinalIgnoreCase ) )
			return null;

		return new ShpkgLoader();
	}
}
