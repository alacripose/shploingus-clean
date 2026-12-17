namespace Shploingus;

public sealed partial class ShploingusMount
{
	private const string DisplayPackages = "display-packages";
	private const string PackagesFolder = "packages";

	/// <summary>
	/// Register the resources this mount carries. Every path is relative to the configured
	/// shploingus-clean folder (the folder that holds display-packages/ and packages/).
	/// </summary>
	protected override Task Mount( MountContext context )
	{
		if ( FileSystem is null )
			return Task.CompletedTask;

		var registered = 0;

		void Add( MountContext mountContext, ResourceType type, string path, ResourceLoader loader )
		{
			if ( !FileSystem.FileExists( path ) )
			{
				mountContext.AddError( $"shploingus-refused [missing-resource] {path}: the configured folder does not carry this file; nothing is registered for it" );
				return;
			}

			mountContext.Add( type, path, loader );
			registered++;
		}

		// shploingus.recipe/3 sources (Read in crates/voxel-package/src/recipe.rs).
		Add( context, ResourceType.Text, $"{DisplayPackages}/alpha-shell/package.shspec", new ShSpecLoader() );
		Add( context, ResourceType.Text, $"{DisplayPackages}/biomes/package.shspec", new ShSpecLoader() );
		Add( context, ResourceType.Text, $"{DisplayPackages}/horizon-lod/package.shspec", new ShSpecLoader() );
		Add( context, ResourceType.Text, $"{DisplayPackages}/worldgen/package.shspec", new ShSpecLoader() );

		// shploingus.cells/1 declarations (crates/voxel-package/src/cells.rs).
		Add( context, ResourceType.Text, $"{DisplayPackages}/alpha-shell/package.cells", new CellsLoader() );
		Add( context, ResourceType.Text, $"{DisplayPackages}/biomes/package.cells", new CellsLoader() );

		// shploingus.layer/1 and its own WGSL shader (crates/voxel-package/src/layer.rs).
		Add( context, ResourceType.Text, $"{DisplayPackages}/horizon-lod/layers/LOD-0001.layer", new LayerLoader() );
		Add( context, ResourceType.Text, $"{DisplayPackages}/horizon-lod/src/LOD-0001.wgsl", new WgslLoader() );

		// shploingus.cellframe/1 frames (crates/voxel-package/src/cellframe.rs). Enumerated so a
		// frame added to the folder is registered without editing this list; ordinal sort keeps
		// registration deterministic.
		var frameNames = FileSystem.FindFile( $"{DisplayPackages}/alpha-shell/frames", "*.frame" )
			.OrderBy( name => name, StringComparer.Ordinal )
			.ToArray();
		foreach ( var frameName in frameNames )
		{
			Add( context, ResourceType.Text, $"{DisplayPackages}/alpha-shell/frames/{frameName}", new CellFrameLoader() );
		}

		if ( frameNames.Length == 0 )
			context.AddError( $"shploingus-refused [missing-resource] {DisplayPackages}/alpha-shell/frames/*.frame: no frame found in the configured folder" );

		// Compiled packages: packages/<name>.shpkg, reached through the derived-child hook
		// ResourceLoader.ResolveChild (Facepunch/sbox-public, commit
		// 6a72e9fcc9593148c63ef492c4e498684fde8bd2,
		// engine/Sandbox.Mounting/MountedAsset/ResourceLoader.cs, ResolveChild).
		if ( FileSystem.DirectoryExists( PackagesFolder ) )
		{
			context.Add( ResourceType.Binary, PackagesFolder, new PackageDirectoryLoader() );
			registered++;
		}
		else
		{
			context.AddError( $"shploingus-refused [missing-resource] {PackagesFolder}: the configured folder has no packages directory" );
		}

		IsMounted = registered > 0;
		return Task.CompletedTask;
	}
}
