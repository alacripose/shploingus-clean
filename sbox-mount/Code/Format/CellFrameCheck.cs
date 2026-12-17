namespace Shploingus;

/// <summary>shploingus.cellframe/1 grammar, mirroring Frame::parse in crates/voxel-package/src/cellframe.rs.</summary>
internal static partial class CellFrameCheck
{
	const string Header = "shploingus.cellframe/1";
	const int MaxFrameBytes = 8 * 1024 * 1024;
	const uint MaxCols = 512, MaxRows = 512, MaxCells = 16_384;
	static readonly string[] Required = ["window", "cols", "rows", "order", "requires"];
	static readonly string[] Papers = ["surface", "chrome", "background", "divider", "transparent"];
	static readonly string[] Inks = ["text", "dim", "disabled", "accent", "divider", "red", "green", "orange"];
	static readonly string[] Fields = ["elevation", "biome"];

	public static void Check( byte[] bytes, string text, string relativePath )
	{
		var errors = new List<string>();
		if ( bytes.Length > MaxFrameBytes ) { errors.Add( $"frame has {bytes.Length} bytes; ceiling {MaxFrameBytes}" ); FormatRefusal.Throw( relativePath, errors ); }
		var all = FormatRefusal.Lines( text );
		var header = all.Length > 0 ? all[0] : "";
		if ( header != Header ) { errors.Add( $"unknown cellframe schema \"{header}\"; accepts [{Header}]" ); FormatRefusal.Throw( relativePath, errors ); }
		if ( all.Length < 2 ) { errors.Add( "frame declaration ends at the header; needs `frame<TAB>id`" ); FormatRefusal.Throw( relativePath, errors ); }
		var decl = all[1].Split( '\t' );
		var id = "";
		if ( decl.Length == 2 && decl[0] == "frame" && FormatRefusal.RowIdentifier( decl[1] ) ) id = decl[1];
		else errors.Add( $"expected `frame<TAB>id` after the header, found \"{all[1]}\"" );

		var keys = new Dictionary<string, string>();
		var map = false;
		var fills = new List<(uint col, uint row, uint cols)>();
		var runs = new List<(uint col, uint row, int glyphs)>();

		for ( var index = 2; index < all.Length; index++ )
		{
			var no = index + 1;
			var line = all[index].TrimEnd( '\r' );
			if ( line.Trim().Length == 0 || line.TrimStart().StartsWith( "#", StringComparison.Ordinal ) ) continue;
			var c = line.TrimStart().Split( '\t' );
			var key = c[0];

			if ( key == "fill" )
			{
				if ( c.Length != 5 || !U32( c[1], out var fc ) || !U32( c[2], out var fr ) || !U32( c[3], out var fw ) || Array.IndexOf( Papers, c[4] ) < 0 ) errors.Add( $"frame {id} line {no}: malformed fill" );
				else fills.Add( (fc, fr, fw) );
				continue;
			}
			if ( key == "run" )
			{
				if ( c.Length != 5 || !U32( c[1], out var rc ) || !U32( c[2], out var rr ) || Array.IndexOf( Inks, c[3] ) < 0 || c[4].Length == 0 ) errors.Add( $"frame {id} line {no}: malformed run" );
				else runs.Add( (rc, rr, Glyphs( c[4] )) );
				continue;
			}

			if ( key is "field" or "shaper" or "projection" or "centre" or "cell" or "extent" or "pitch" ) map = true;
			var known = key is "window" or "cols" or "rows" or "order" or "requires" or "feature" or "field" or "shaper" or "projection" or "centre" or "cell" or "extent" or "pitch";
			if ( !known ) { errors.Add( $"frame {id} line {no}: key \"{key}\" is not in the grammar" ); continue; }
			var arity = key is "field" or "shaper" or "centre" or "extent" ? 3 : 2;
			if ( c.Length != arity ) { errors.Add( $"frame {id} line {no}: `{key}` has the wrong arity" ); continue; }
			var storeKey = key == "field" ? "field:" + c[1] : key;
			if ( keys.ContainsKey( storeKey ) ) { errors.Add( $"frame {id} line {no}: `{key}` declared twice" ); continue; }
			var v = c[1];
			switch ( key )
			{
				case "window": if ( FormatRefusal.Identifier( v ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad window id \"{v}\"" ); break;
				case "cols": if ( U32( v, out _ ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad cols \"{v}\"" ); break;
				case "rows": if ( U32( v, out _ ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad rows \"{v}\"" ); break;
				case "order": if ( U32( v, out _ ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad order \"{v}\"" ); break;
				case "feature": if ( v.Length > 0 && v[0] >= 'a' && v[0] <= 'z' && v.All( x => (x >= 'a' && x <= 'z') || (x >= '0' && x <= '9') || x == '-' ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad feature \"{v}\"" ); break;
				case "requires": if ( v == "none" || v.Split( ',' ).All( FormatRefusal.RowIdentifier ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad requires \"{v}\"" ); break;
				case "field":
					if ( Array.IndexOf( Fields, v ) < 0 ) errors.Add( $"frame {id} line {no}: field {v} is not sampled" );
					else if ( !c[2].Contains( "::", StringComparison.Ordinal ) || !c[2].All( x => char.IsLetterOrDigit( x ) || x == '_' || x == ':' ) ) errors.Add( $"frame {id} line {no}: bad law source \"{c[2]}\"" );
					else keys[storeKey] = c[2];
					break;
				case "shaper": if ( v != "profile32" ) errors.Add( $"frame {id} line {no}: unknown shaper {v}" ); else if ( c[2] != "32" ) errors.Add( $"frame {id} line {no}: shaper takes 32 divisions" ); else keys[key] = v; break;
				case "projection": if ( v != "orthographic" ) errors.Add( $"frame {id} line {no}: unknown projection {v}" ); else keys[key] = v; break;
				case "centre": if ( !FormatRefusal.NumberF64( c[1], out _ ) || !FormatRefusal.NumberF64( c[2], out _ ) ) errors.Add( $"frame {id} line {no}: bad centre" ); else keys[key] = v; break;
				case "cell": if ( !FormatRefusal.NumberF64( v, out var cm ) || cm <= 0 ) errors.Add( $"frame {id} line {no}: bad cell {v}" ); else keys[key] = v; break;
				case "extent": if ( !U32( c[1], out var ec ) || !U32( c[2], out var er ) || ec == 0 || er == 0 ) errors.Add( $"frame {id} line {no}: bad extent" ); else keys[key] = ec + "\t" + er; break;
				case "pitch": if ( FormatRefusal.NumberF64( v, out _ ) ) keys[key] = v; else errors.Add( $"frame {id} line {no}: bad pitch {v}" ); break;
			}
		}
		Finish( relativePath, id, keys, fills, runs, map, errors );
	}

	static bool U32( string t, out uint v ) => FormatRefusal.AnyU32( t, out v );
	static int Glyphs( string t ) { var n = 0; foreach ( var ch in t ) if ( !char.IsLowSurrogate( ch ) ) n++; return n; }
}
