namespace Shploingus;

internal static partial class ShSpecCheck
{
	static readonly string[] WindowFields = ["title", "content", "lane", "extent", "geometry", "min-size", "opacity", "elevation", "theme-role", "pinnable", "layout", "behavior", "record-id"];
	static readonly string[] Contents = ["world-view", "readout", "table", "log", "console", "ledger", "api-viewer", "shaper-panel", "mods", "map-plan", "tools", "inventory", "trees", "settings", "streamer", "notifications"];
	static readonly string[] Lanes = ["frame", "control", "tab", "world", "beacon", "motion"];
	static readonly string[] ExtentUnits = ["square-pixels", "cubic-world-units"];
	static readonly string[] LayoutWords = ["minimize", "maximize", "close", "title-position"];
	static readonly string[] BehaviorWords = ["drag", "resize", "maximize", "minimize", "close"];

	static void ReadWindow( string[] all, ref int cursor, string id, List<string> errors )
	{
		var seen = new HashSet<string>();
		var valid = new HashSet<string>();

		while ( cursor < all.Length )
		{
			var line = all[cursor];
			if ( string.IsNullOrWhiteSpace( line ) || FormatRefusal.IsComment( line ) ) { cursor++; continue; }
			var fields = line.TrimStart( '\t' ).Split( '\t' );
			var key = fields[0];
			if ( Array.IndexOf( WindowFields, key ) < 0 ) break;
			cursor++;
			if ( !seen.Add( key ) ) { errors.Add( $"window {id}: duplicate key \"{key}\"" ); continue; }
			if ( fields.Length < 2 || fields[1].Length > MaxValueBytes ) { errors.Add( $"window {id}: {key} needs a value" ); continue; }
			var value = fields[1];
			if ( WindowValue( key, value ) ) valid.Add( key );
			else errors.Add( $"window {id}: {key} value \"{value}\" is not admitted" );
		}

		foreach ( var field in WindowFields ) if ( !valid.Contains( field ) ) errors.Add( $"window {id}: {field} is required" );
	}

	static bool WindowValue( string key, string v ) => key switch
	{
		"title" => v.Length > 0,
		"content" => Array.IndexOf( Contents, v ) >= 0,
		"lane" => Array.IndexOf( Lanes, v ) >= 0,
		"extent" => Array.IndexOf( ExtentUnits, v ) >= 0,
		"geometry" => Ints( v, 4 ),
		"min-size" => Ints( v, 2 ),
		"opacity" => U32( v, out var o ) && o >= 930 && o <= 1000,
		"elevation" => U32( v, out var e ) && e <= 4,
		"theme-role" => FormatRefusal.Identifier( v ),
		"pinnable" => v is "true" or "false",
		"layout" => Mask( v, LayoutWords ),
		"behavior" => Mask( v, BehaviorWords ),
		"record-id" => FormatRefusal.Identifier( v ),
		_ => false,
	};

	static bool Mask( string v, string[] words ) => v == "none" || (v.Length > 0 && v.Split( ',' ).All( x => Array.IndexOf( words, x ) >= 0 ));
	static bool Ints( string v, int count ) { var parts = v.Split( ' ' ); if ( parts.Length != count ) return false; foreach ( var p in parts ) if ( !U32( p, out _ ) ) return false; return true; }
	static bool U32( string t, out uint value ) => FormatRefusal.AnyU32( t, out value );
}
