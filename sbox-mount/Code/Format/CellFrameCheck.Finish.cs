namespace Shploingus;

internal static partial class CellFrameCheck
{
	static void Finish( string relativePath, string id, Dictionary<string, string> keys, List<(uint col, uint row, uint cols)> fills, List<(uint col, uint row, int glyphs)> runs, bool map, List<string> errors )
	{
		foreach ( var key in Required ) if ( !keys.ContainsKey( key ) ) errors.Add( $"frame {id}: missing required `{key}`" );
		var width = keys.TryGetValue( "cols", out var cs ) ? uint.Parse( cs, CultureInfo.InvariantCulture ) : 0;
		var height = keys.TryGetValue( "rows", out var rs ) ? uint.Parse( rs, CultureInfo.InvariantCulture ) : 0;
		if ( width > MaxCols || height > MaxRows || (long)width * height > MaxCells ) errors.Add( $"frame {id}: {width} x {height} exceeds {MaxCols} x {MaxRows} / {MaxCells} cells" );
		if ( map )
		{
			foreach ( var key in new[] { "shaper", "projection", "centre", "cell", "extent", "pitch" } )
				if ( !keys.ContainsKey( key ) ) errors.Add( $"frame {id}: GPU map declares no `{key}`" );
			if ( keys.TryGetValue( "extent", out var ex ) )
			{
				var p = ex.Split( '\t' );
				if ( uint.Parse( p[0], CultureInfo.InvariantCulture ) > MaxCols || uint.Parse( p[1], CultureInfo.InvariantCulture ) > MaxRows )
					errors.Add( $"frame {id}: map extent exceeds {MaxCols} x {MaxRows}" );
			}
		}
		if ( fills.Count == 0 && runs.Count == 0 && !map ) errors.Add( $"frame {id}: no fill, run or GPU map; it draws nothing" );
		foreach ( var f in fills )
		{
			if ( f.cols == 0 ) errors.Add( $"frame {id}: fill at ({f.col}, {f.row}) is zero cells wide" );
			if ( width > 0 && (f.col >= width || f.row >= height) ) errors.Add( $"frame {id}: fill starts at ({f.col}, {f.row}), outside {width} x {height}" );
			else if ( width > 0 && (long)f.col + f.cols > width ) errors.Add( $"frame {id}: fill from ({f.col}, {f.row}) runs outside the grid, past {width}" );
		}
		foreach ( var r in runs )
		{
			if ( width > 0 && (r.col >= width || r.row >= height) ) errors.Add( $"frame {id}: run starts at ({r.col}, {r.row}), outside {width} x {height}" );
			else if ( width > 0 && (long)r.col + r.glyphs > width ) errors.Add( $"frame {id}: run from ({r.col}, {r.row}) is {r.glyphs} glyphs, outside the grid width {width}" );
		}
		FormatRefusal.Throw( relativePath, errors );
	}
}
