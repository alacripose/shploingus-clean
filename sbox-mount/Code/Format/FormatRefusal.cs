namespace Shploingus;

/// <summary>Shared refusal text and grammar predicates that mirror the Rust crates.</summary>
internal static class FormatRefusal
{
	public static InvalidDataException Make( string relativePath, string code, string detail )
		=> new( $"shploingus-refused [{code}] {relativePath}: {detail}" );

	public static void Throw( string relativePath, List<string> errors )
	{
		if ( errors.Count == 0 )
			return;

		throw Make( relativePath, "refused", string.Join( " | ", errors ) );
	}

	/// <summary>The canonical identifier <c>identifier</c> in crates/voxel-package/src/recipe.rs.</summary>
	public static bool Identifier( string text )
		=> !string.IsNullOrEmpty( text )
			&& text.Length <= 64
			&& text.All( c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' );

	/// <summary>The record's row id shape <c>row_identifier</c> in crates/voxel-package/src/layer.rs.</summary>
	public static bool RowIdentifier( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 64 )
			return false;

		var dash = text.LastIndexOf( '-' );
		if ( dash < 0 )
			return LettersThenDigits( text );

		var kind = text[..dash];
		var number = text[(dash + 1)..];
		return kind.Length > 0
			&& kind.Length <= 32
			&& kind.All( c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') )
			&& number.Length > 0
			&& number.Length <= 8
			&& number.All( c => c >= '0' && c <= '9' );
	}

	private static bool LettersThenDigits( string text )
	{
		var split = 0;
		while ( split < text.Length && !(text[split] >= '0' && text[split] <= '9') )
			split++;

		return split > 0
			&& split <= 32
			&& text[..split].All( c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') )
			&& split < text.Length
			&& text[split..].All( c => c >= '0' && c <= '9' );
	}

	/// <summary>A u32 written exactly as its canonical decimal, as Rust's <c>number()</c> requires.</summary>
	public static bool CanonicalU32( string text, out uint value )
	{
		value = 0;
		return uint.TryParse( text, NumberStyles.None, CultureInfo.InvariantCulture, out value )
			&& value.ToString( CultureInfo.InvariantCulture ) == text;
	}

	public static bool AnyU32( string text, out uint value )
		=> uint.TryParse( text, NumberStyles.None, CultureInfo.InvariantCulture, out value );

	public static bool NumberF64( string text, out double value )
		=> double.TryParse( text, NumberStyles.Float, CultureInfo.InvariantCulture, out value )
			&& double.IsFinite( value );

	/// <summary>Split lines the way Rust's <c>str::lines()</c> does: LF, optional CR stripped, no trailing empty line.</summary>
	public static string[] Lines( string source )
	{
		var lines = new List<string>();
		var start = 0;

		for ( var i = 0; i < source.Length; i++ )
		{
			if ( source[i] != '\n' )
				continue;

			var length = i - start;
			if ( length > 0 && source[start + length - 1] == '\r' )
				length--;

			lines.Add( source.Substring( start, length ) );
			start = i + 1;
		}

		if ( start < source.Length )
		{
			var length = source.Length - start;
			if ( length > 0 && source[source.Length - 1] == '\r' )
				length--;
			lines.Add( source.Substring( start, length ) );
		}

		return lines.ToArray();
	}

	/// <summary>Whole-line comment: first non-tab, non-space character is <c>#</c>.</summary>
	public static bool IsComment( string line )
		=> line.TrimStart( '\t' ).TrimStart().StartsWith( "#", StringComparison.Ordinal );
}
