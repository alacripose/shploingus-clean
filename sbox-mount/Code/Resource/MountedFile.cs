namespace Shploingus;

/// <summary>Read a mounted file and decode strict UTF-8, refusing by path.</summary>
internal static class MountedFile
{
	public static byte[] Read( BaseFileSystem fileSystem, string relativePath )
	{
		if ( fileSystem is null )
			throw FormatRefusal.Make( relativePath, "no-filesystem", "the mount has no filesystem; Initialize found no install folder" );

		try
		{
			return fileSystem.ReadAllBytes( relativePath ).ToArray();
		}
		catch ( Exception e ) when ( e is IOException or UnauthorizedAccessException or ArgumentException )
		{
			throw FormatRefusal.Make( relativePath, "unreadable", e.Message );
		}
	}

	public static string Decode( byte[] bytes, string relativePath )
	{
		try
		{
			return new UTF8Encoding( encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true ).GetString( bytes );
		}
		catch ( DecoderFallbackException e )
		{
			throw FormatRefusal.Make( relativePath, "not-utf8", e.Message );
		}
	}
}
