namespace Shploingus;

/// <summary>shploingus.layer/1 grammar, mirroring Layer::parse in crates/voxel-package/src/layer.rs.</summary>
internal static class LayerCheck
{
	const string Header = "shploingus.layer/1";
	const string TheLook = "shading.wgsl";
	const int MaxLayerBytes = 64 * 1024;
	const int MaxUniforms = 32;
	static readonly string[] Pipelines = ["world", "body", "cloud", "sky", "wire", "terrain-lod"];
	static readonly string[] Keys = ["pipeline", "shader", "entry", "bind-group", "uniform", "lod", "order", "requires"];

	public static void Check( byte[] bytes, string text, string relativePath )
	{
		var errors = new List<string>();
		if ( bytes.Length > MaxLayerBytes ) { errors.Add( $"layer declaration has {bytes.Length} bytes; ceiling {MaxLayerBytes}" ); FormatRefusal.Throw( relativePath, errors ); }
		var all = FormatRefusal.Lines( text );
		var header = all.Length > 0 ? all[0] : "";
		if ( header != Header ) { errors.Add( $"unknown layer schema \"{header}\"; accepts [{Header}]. A recipe header is not a layer" ); FormatRefusal.Throw( relativePath, errors ); }
		if ( all.Length < 2 ) { errors.Add( "layer declaration ends at the header; needs a `layer<TAB>id` row" ); FormatRefusal.Throw( relativePath, errors ); }

		var decl = all[1].Split( '\t' );
		var id = "";
		if ( decl.Length == 2 && decl[0] == "layer" && FormatRefusal.RowIdentifier( decl[1] ) ) id = decl[1];
		else errors.Add( $"expected `layer<TAB>id` after the header, found \"{all[1]}\"" );

		var seen = new HashSet<string>();
		var uniforms = new HashSet<string>();
		var uniformCount = 0;

		for ( var index = 2; index < all.Length; index++ )
		{
			var line = all[index];
			if ( string.IsNullOrWhiteSpace( line ) || FormatRefusal.IsComment( line ) ) continue;
			var fields = line.TrimStart( '\t' ).Split( '\t' );
			var key = fields[0];
			var values = fields.Skip( 1 ).Select( v => v.Trim() ).ToArray();
			if ( Array.IndexOf( Keys, key ) < 0 ) { errors.Add( $"layer {id}: key \"{key}\" is not in the grammar; keys are [{string.Join( ", ", Keys )}]" ); continue; }
			if ( key != "uniform" && !seen.Add( key ) ) { errors.Add( $"layer {id}: `{key}` is declared twice" ); continue; }

			switch ( key )
			{
				case "pipeline":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: pipeline takes one word" );
					else if ( Array.IndexOf( Pipelines, values[0] ) < 0 ) errors.Add( $"layer {id}: pipeline \"{values[0]}\" is not one this build runs; along with others the pipelines are [{string.Join( ", ", Pipelines )}]" );
					break;
				case "shader":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: shader takes one package-relative path" );
					else
					{
						var path = values[0];
						if ( path == TheLook || path.EndsWith( $"/{TheLook}", StringComparison.Ordinal ) ) errors.Add( $"layer names shader \"{path}\", and {TheLook} is the look: a layer may not write the one shader every window shares (C-33)" );
						else if ( !path.StartsWith( "src/", StringComparison.Ordinal ) ) errors.Add( $"layer names shader \"{path}\", which is not under the package's own src/" );
						else if ( path.Contains( ".." ) || path.IndexOf( (char)92 ) >= 0 ) errors.Add( $"layer names shader \"{path}\", which is not a package-relative path" );
						else if ( !path.EndsWith( ".wgsl", StringComparison.Ordinal ) ) errors.Add( $"layer names shader \"{path}\", and a shader is a .wgsl file this build can read" );
					}
					break;
				case "entry":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: entry takes one name" );
					else if ( !EntryIdentifier( values[0] ) ) errors.Add( $"layer {id}: entry \"{values[0]}\" is not fs_<name> or vs_<name>" );
					break;
				case "bind-group":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: bind-group takes one integer" );
					else if ( !FormatRefusal.CanonicalU32( values[0], out _ ) ) errors.Add( $"layer {id}: bind-group \"{values[0]}\" is not an index" );
					break;
				case "uniform":
					if ( values.Length != 3 || values[0].Length == 0 || values[1].Length == 0 ) errors.Add( $"layer {id}: a uniform is uniform<TAB>name<TAB>type<TAB>bytes" );
					else if ( !FormatRefusal.AnyU32( values[2], out _ ) ) errors.Add( $"layer {id}: uniform \"{values[0]}\" size is not a whole number" );
					else if ( uniformCount >= MaxUniforms ) errors.Add( $"layer {id} declares more than {MaxUniforms} uniforms" );
					else if ( !uniforms.Add( values[0] ) ) errors.Add( $"layer {id}: uniform \"{values[0]}\" is declared twice" );
					else uniformCount++;
					break;
				case "lod":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: lod takes one rung or none" );
					else if ( values[0] != "none" && !FormatRefusal.CanonicalU32( values[0], out _ ) ) errors.Add( $"layer {id}: lod \"{values[0]}\" is not a whole number or none" );
					break;
				case "order":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: order takes one integer" );
					else if ( !FormatRefusal.CanonicalU32( values[0], out _ ) ) errors.Add( $"layer {id}: order \"{values[0]}\" is not an index" );
					break;
				case "requires":
					if ( values.Length != 1 ) errors.Add( $"layer {id}: requires takes ids or none" );
					else if ( values[0] != "none" )
					{
						foreach ( var d in values[0].Split( ',' ) )
							if ( !FormatRefusal.RowIdentifier( d.Trim() ) ) errors.Add( $"layer {id} requires \"{d.Trim()}\", which is not a layer id" );
					}
					break;
			}
		}

		foreach ( var key in new[] { "pipeline", "shader", "entry", "bind-group", "lod", "order", "requires" } )
			if ( !seen.Contains( key ) ) errors.Add( $"layer {id} declares no `{key}`, and every key is required" );

		FormatRefusal.Throw( relativePath, errors );
	}

	static bool EntryIdentifier( string text )
	{
		var rest = text.StartsWith( "fs_", StringComparison.Ordinal ) || text.StartsWith( "vs_", StringComparison.Ordinal ) ? text[3..] : null;
		return rest is { Length: > 0 and <= 64 } && !(rest[0] >= '0' && rest[0] <= '9') && rest.All( c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' );
	}
}
