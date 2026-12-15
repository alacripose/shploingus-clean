namespace Shploingus;

/// <summary>shploingus.recipe/3 grammar, mirroring Recipe::parse in crates/voxel-package/src/recipe.rs.</summary>
internal static partial class ShSpecCheck
{
	const string Header = "shploingus.recipe/3";
	const int MaxRecipeBytes = 1_048_576, MaxWindows = 256, MaxRows = 256, MaxValueBytes = 256, MaxRowTextBytes = 4096;
	static readonly string[] BallotFields = ["ballot", "claim", "artifact", "kind", "instruction", "presenter", "max-age", "passes", "floor", "threshold", "option", "level"];

	public static void Check( byte[] bytes, string text, string relativePath )
	{
		var errors = new List<string>();
		if ( bytes.Length > MaxRecipeBytes ) { errors.Add( $"recipe has {bytes.Length} bytes; ceiling {MaxRecipeBytes}" ); FormatRefusal.Throw( relativePath, errors ); }
		if ( !text.EndsWith( '\n' ) || text.Contains( '\r' ) ) errors.Add( "recipe requires LF lines and a final newline" );

		var all = FormatRefusal.Lines( text );
		var cursor = 0;
		var header = all.Length > 0 ? all[0] : "";
		if ( all.Length > 0 ) cursor++;
		if ( header != Header )
		{
			errors.Add( header.StartsWith( "shploingus.recipe/", StringComparison.Ordinal )
				? $"legacy recipe header {header} refused, not converted; this build accepts {Header}"
				: $"unknown recipe schema \"{header}\"; this build accepts [{Header}]" );
			FormatRefusal.Throw( relativePath, errors );
		}

		var pkg = (cursor < all.Length ? all[cursor] : "").Split( '\t' );
		cursor++;
		if ( !(pkg.Length == 3 && pkg[0] == "package" && FormatRefusal.Identifier( pkg[1] ) && FormatRefusal.Identifier( pkg[2] )) )
			errors.Add( "package row requires `package`, a canonical name and a canonical version" );

		var rows = new HashSet<string>();
		var windows = new List<string>();
		var pinned = new List<string>();
		var tabs = new List<string>();
		var bar = new List<string>();
		var filed = new List<(string window, string tab)>();

		while ( cursor < all.Length )
		{
			var line = all[cursor];
			cursor++;
			var no = cursor;
			if ( string.IsNullOrWhiteSpace( line ) || FormatRefusal.IsComment( line ) ) continue;

			if ( line.Split( '\t' )[0] == "row" )
			{
				var rf = line.Split( new[] { '\t' }, 3 );
				if ( rf.Length != 3 ) { errors.Add( $"line {no}: a row is `row<TAB>id<TAB>text`" ); continue; }
				if ( !FormatRefusal.RowIdentifier( rf[1] ) ) errors.Add( $"row \"{rf[1]}\" is not an id the record uses" );
				else if ( string.IsNullOrWhiteSpace( rf[2] ) ) errors.Add( $"row \"{rf[1]}\" carries no text" );
				else if ( rf[2].Contains( '\t' ) ) errors.Add( $"row \"{rf[1]}\" carries a tab in its text" );
				else if ( rf[2].Length > MaxRowTextBytes ) errors.Add( $"row \"{rf[1]}\" carries {rf[2].Length} bytes; ceiling {MaxRowTextBytes}" );
				else if ( !rows.Add( rf[1] ) ) errors.Add( $"row \"{rf[1]}\" is declared twice" );
				else if ( rows.Count == MaxRows ) errors.Add( $"recipe declares more than {MaxRows} rows" );
				continue;
			}

			var fields = line.Split( '\t' );
			switch ( fields[0] )
			{
				case "window":
					if ( fields.Length != 2 || !FormatRefusal.Identifier( fields[1] ) ) { errors.Add( $"line {no}: window row is `window<TAB>id` with a canonical id" ); break; }
					if ( windows.Count == MaxWindows ) { errors.Add( $"recipe declares more than {MaxWindows} windows" ); break; }
					if ( windows.Contains( fields[1] ) ) { errors.Add( $"window {fields[1]}: declared twice" ); break; }
					windows.Add( fields[1] );
					ReadWindow( all, ref cursor, fields[1], errors );
					break;
				case "pin": AddRef( fields, pinned, no, errors ); break;
				case "tab": AddRef( fields, tabs, no, errors ); break;
				case "bar": AddRef( fields, bar, no, errors ); break;
				case "filed":
					if ( fields.Length == 3 && FormatRefusal.Identifier( fields[1] ) && FormatRefusal.Identifier( fields[2] ) ) filed.Add( (fields[1], fields[2]) );
					else errors.Add( $"line {no}: filed is `filed<TAB>window-id<TAB>tab-id`" );
					break;
				case "ballot":
					if ( fields.Length == 2 && FormatRefusal.Identifier( fields[1] ) ) ReadBallotBlock( all, ref cursor );
					else errors.Add( $"line {no}: ballot row is `ballot<TAB>id` with a canonical id" );
					break;
				default:
					errors.Add( $"line {no}: \"{fields[0]}\" is not a row this grammar reads; the rows are `package`, `row`, `window`, `pin`, `tab`, `bar`, `filed` and `ballot`" );
					break;
			}
		}

		foreach ( var p in pinned ) if ( !windows.Contains( p ) ) errors.Add( $"pin names \"{p}\", which is not a declared window" );
		foreach ( var t in tabs ) if ( !windows.Contains( t ) ) errors.Add( $"tab names \"{t}\", which is not a declared window" );
		foreach ( var b in bar )
		{
			if ( !windows.Contains( b ) ) errors.Add( $"the bar names \"{b}\", which is not a declared window" );
			if ( tabs.Contains( b ) ) errors.Add( $"\"{b}\" is both a tab and a bar entry; the bar draws a window once" );
		}
		if ( tabs.Distinct().Count() != tabs.Count ) errors.Add( "one window is on the bar twice, and a tab is an entry rather than a position" );
		foreach ( var (w, t) in filed )
		{
			if ( !windows.Contains( w ) ) errors.Add( $"filed names \"{w}\", which is not a declared window" );
			if ( !tabs.Contains( t ) ) errors.Add( $"filed files \"{w}\" under \"{t}\", which is not a declared tab" );
			if ( tabs.Contains( w ) || bar.Contains( w ) ) errors.Add( $"\"{w}\" is a bar entry and is also filed under \"{t}\"; a window has one home" );
		}
		if ( filed.Select( x => x.window ).Distinct().Count() != filed.Count ) errors.Add( "one window is filed under two tabs, so two menus would offer it" );
		if ( windows.Count == 0 && rows.Count == 0 ) errors.Add( "the recipe declares no window and no row, so it declares nothing" );
		FormatRefusal.Throw( relativePath, errors );
	}

	static void AddRef( string[] fields, List<string> list, int no, List<string> errors )
	{
		if ( fields.Length == 2 && FormatRefusal.Identifier( fields[1] ) ) list.Add( fields[1] );
		else errors.Add( $"line {no}: {fields[0]} row is `{fields[0]}<TAB>window-id`" );
	}

	static void ReadBallotBlock( string[] all, ref int cursor )
	{
		while ( cursor < all.Length )
		{
			var line = all[cursor];
			if ( string.IsNullOrWhiteSpace( line ) || FormatRefusal.IsComment( line ) ) { cursor++; continue; }
			var key = line.TrimStart( '\t' ).Split( '\t' )[0];
			if ( key == "ballot" || Array.IndexOf( BallotFields, key ) < 0 ) break;
			cursor++;
		}
	}
}
