namespace Shploingus;

/// <summary>
/// The <c>package.cells</c> declaration: <c>shploingus.cells/1</c> then one <c>cells</c> line with
/// 0 or 1. Mirrors <c>declare</c> in crates/voxel-package/src/cells.rs.
/// </summary>
internal static class CellsCheck
{
	private const string Header = "shploingus.cells/1";
	private const string OldHeader = "shploingus.cells/0";

	public static void Check( byte[] bytes, string text, string relativePath )
	{
		var errors = new List<string>();
		var lines = FormatRefusal.Lines( text );
		var header = lines.Length > 0 ? lines[0] : "";

		if ( header == OldHeader )
		{
			errors.Add( $"{relativePath}:1 declares {OldHeader} an old cell declaration this build does not read: it reads {Header}, whose `cells` line selects version 0 or version 1" );
			FormatRefusal.Throw( relativePath, errors );
		}

		if ( header != Header )
		{
			errors.Add( $"expected `{Header}`, found \"{header}\"; a cell declaration is one header and one `cells` line" );
			FormatRefusal.Throw( relativePath, errors );
		}

		var seen = false;

		for ( var index = 1; index < lines.Length; index++ )
		{
			var number = index + 1;
			var trimmed = lines[index].Trim();
			if ( trimmed.Length == 0 || trimmed.StartsWith( "#", StringComparison.Ordinal ) )
				continue;

			var fields = trimmed.Split( '\t' );
			if ( fields.Length != 2 || fields[0] != "cells" )
			{
				errors.Add( $"line {number}: expected `cells<TAB>0|1`, found \"{trimmed}\"" );
				continue;
			}

			if ( seen )
			{
				errors.Add( $"line {number}: `cells` is declared twice; a package asks for one drawing" );
				continue;
			}

			if ( fields[1] != "0" && fields[1] != "1" )
			{
				errors.Add( $"line {number}: `cells` takes 0 or 1, not \"{fields[1]}\"" );
				continue;
			}

			seen = true;
		}

		if ( !seen )
			errors.Add( "no `cells` line; a package.cells declaration must select version 0 or version 1" );

		FormatRefusal.Throw( relativePath, errors );
	}
}
