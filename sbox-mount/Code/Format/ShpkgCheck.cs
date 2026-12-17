namespace Shploingus;

/// <summary>
/// The .shpkg frame: magic, payload length, SHA-256 payload digest, source, then (SHPKG003 only)
/// the artifact table. Mirrors recipe::load in crates/voxel-package/src/recipe.rs.
/// SHPKG002 and SHPKG003 are accepted; any other magic (including version 1) is refused, not converted.
/// </summary>
internal static class ShpkgCheck
{
	const string SourceMagic = "SHPKG002";
	const string ArtifactsMagic = "SHPKG003";
	const int MagicLen = 8, Head = 8 + 4 + 32;
	const int ArtifactPathMax = 256, ArtifactBytesMax = 4 * 1024 * 1024, ArtifactCountMax = 1024;

	public static void Check( byte[] frame, string relativePath )
	{
		var errors = new List<string>();
		if ( frame.Length < Head ) { errors.Add( "package frame is shorter than its own header" ); FormatRefusal.Throw( relativePath, errors ); }

		var magic = Encoding.ASCII.GetString( frame, 0, MagicLen );
		bool withArtifacts;
		if ( magic == ArtifactsMagic ) withArtifacts = true;
		else if ( magic == SourceMagic ) withArtifacts = false;
		else
		{
			errors.Add( $"package frame carries magic \"{Printable( magic )}\", not this build's magic; a version-1 frame is refused, not converted" );
			FormatRefusal.Throw( relativePath, errors );
			return;
		}

		var length = ReadU32( frame, MagicLen );
		var sourceEnd = (long)Head + length;
		if ( sourceEnd > frame.Length )
		{
			errors.Add( $"package frame declares {length} payload bytes and carries {frame.Length - Head}" );
			FormatRefusal.Throw( relativePath, errors );
			return;
		}

		var source = new byte[length];
		Array.Copy( frame, Head, source, 0, (int)length );
		var digest = SHA256.HashData( source );
		var match = true;
		for ( var i = 0; i < 32; i++ ) if ( frame[MagicLen + 4 + i] != digest[i] ) match = false;
		if ( !match ) errors.Add( "package payload does not match the digest the frame declares; a payload edited after the frame was written is refused rather than mounted" );

		if ( withArtifacts )
		{
			long at = sourceEnd;
			long count = 0;
			if ( at + 4 <= frame.Length ) { count = ReadU32( frame, (int)at ); at += 4; }
			else errors.Add( "package carries no artifact count after its recipe" );

			if ( count > ArtifactCountMax )
			{
				errors.Add( $"package declares {count} artifacts; the ceiling is {ArtifactCountMax}" );
			}
			else
			{
				var paths = new HashSet<string>( StringComparer.Ordinal );
				for ( long i = 0; i < count; i++ )
				{
					if ( at + 2 > frame.Length ) { errors.Add( $"package artifact table ends before a path at byte {at}" ); break; }
					var pathLen = frame[at] | (frame[at + 1] << 8);
					at += 2;
					if ( at + pathLen > frame.Length ) { errors.Add( $"package artifact path at byte {at} declares {pathLen} bytes and the frame ends first" ); break; }
					var path = Encoding.UTF8.GetString( frame, (int)at, pathLen );
					at += pathLen;
					if ( at + 4 > frame.Length ) { errors.Add( $"package artifact bytes at byte {at} are truncated" ); break; }
					var blen = ReadU32( frame, (int)at );
					at += 4;
					if ( blen > ArtifactBytesMax ) errors.Add( $"artifact \"{path}\" has {blen} bytes; the ceiling is {ArtifactBytesMax}" );
					if ( at + blen > frame.Length ) { errors.Add( $"package artifact \"{path}\" declares {blen} bytes and the frame ends first" ); break; }
					at += blen;
					if ( !WellFormedArtifactPath( path, pathLen ) ) errors.Add( $"\"{path}\" is not a package-relative artifact path; a package is read by the same rule it was written by" );
					if ( !paths.Add( path ) ) errors.Add( $"artifact \"{path}\" appears twice; a package names each file once" );
				}
			}
			if ( at != frame.Length ) errors.Add( $"package carries {Math.Max( 0, frame.Length - at )} bytes after its artifact table; a frame with a tail is a frame this build did not write" );
		}
		else if ( frame.Length != sourceEnd )
		{
			errors.Add( $"package frame declares {length} payload bytes and carries {frame.Length - Head}" );
		}

		if ( errors.Count > 0 ) FormatRefusal.Throw( relativePath, errors );

		try
		{
			var text = new UTF8Encoding( false, true ).GetString( source );
			ShSpecCheck.Check( source, text, relativePath );
		}
		catch ( DecoderFallbackException e )
		{
			errors.Add( $"recipe is not UTF-8: {e.Message}" );
			FormatRefusal.Throw( relativePath, errors );
		}
	}

	static uint ReadU32( byte[] b, int at ) => (uint)(b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24));

	static bool WellFormedArtifactPath( string path, int byteLength )
	{
		if ( byteLength == 0 || byteLength > ArtifactPathMax || path.Length == 0 || path.StartsWith( "/", StringComparison.Ordinal ) || path.IndexOf( (char)92 ) >= 0 ) return false;
		foreach ( var part in path.Split( '/' ) )
			if ( part.Length == 0 || part == "." || part == ".." ) return false;
		return true;
	}

	static string Printable( string s )
	{
		var sb = new StringBuilder();
		foreach ( var c in s ) sb.Append( c >= 32 && c < 127 ? c : '?' );
		return sb.ToString();
	}
}
