namespace ShploingusHost;

/// <summary>
/// Minimal dedicated-host probe for the shploingus mount route. It runs once when the startup
/// scene initializes on the host and logs observable results only; it does not change mount state.
/// </summary>
public sealed class HostProbe : GameObjectSystem, ISceneStartup
{
	const string Prefix = "shploingus-host: ";
	const string TextPath = "mount://shploingus/display-packages/alpha-shell/package.shspec";
	const string BinaryPath = "mount://shploingus/packages/alpha-shell.shpkg";
	const string BinaryExistingPath = "mount://shploingus/packages/BLD-0056-a99c4703e717b5ff126d8b39be943b6df37c9e764bbd50cf40520f210438f049.shpkg";
	const string RefusedPath = "mount://shploingus/packages/BLD-0207.shpkg";

	bool _ran;

	public HostProbe( Scene scene ) : base( scene )
	{
	}

	void ISceneStartup.OnHostInitialize()
	{
		if ( _ran ) return;
		_ran = true;

		try
		{
			Probe();
		}
		catch ( Exception e )
		{
			Log.Info( $"{Prefix}probe_exception type={e.GetType().FullName} message={e.Message}" );
		}
	}

	void Probe()
	{
		var mount = Directory.Get( "shploingus" );
		if ( mount is null )
		{
			Log.Info( $"{Prefix}mount_registered=False ident=shploingus" );
			return;
		}

		var titleLookup = Directory.Get( "shploingus-clean" );
		var appId = mount.SteamAppId.HasValue ? mount.SteamAppId.Value.ToString() : "<null>";
		Log.Info( $"{Prefix}mount_registered=True ident={mount.Ident} title={mount.Title} isInstalled={mount.IsInstalled} isMounted={mount.IsMounted} isIndexed={mount.IsIndexed} isOwned={mount.IsOwned} steamAppId={appId} titleLookupIdent={(titleLookup is null ? "<null>" : titleLookup.Ident)}" );

		var resources = mount.Resources;
		var textCount = resources.Count( r => r.Type == ResourceType.Text );
		var binaryCount = resources.Count( r => r.Type == ResourceType.Binary );
		Log.Info( $"{Prefix}mount_resources count={resources.Count} text={textCount} binary={binaryCount}" );

		ProbeResource( TextPath, "text" );
		ProbeResource( BinaryPath, "binary_prescribed" );
		ProbeResource( BinaryExistingPath, "binary_existing" );
		ProbeResource( RefusedPath, "empty_recipe" );
	}

	void ProbeResource( string path, string label )
	{
		var loader = MountUtility.FindLoader( path );
		if ( loader is null )
		{
			Log.Info( $"{Prefix}resource label={label} path={path} loader=<null>" );
			return;
		}

		var declaredType = loader.Type.ToString();
		object result;
		try
		{
			result = loader.GetOrCreate().GetAwaiter().GetResult();
		}
		catch ( Exception e )
		{
			Log.Info( $"{Prefix}resource label={label} path={path} declaredType={declaredType} exception={e.GetType().FullName} message={e.Message}" );
			return;
		}

		if ( result is null )
		{
			Log.Info( $"{Prefix}resource label={label} path={path} declaredType={declaredType} runtimeType=<null>" );
			return;
		}

		var runtimeType = result.GetType().FullName;
		if ( result is string text )
		{
			Log.Info( $"{Prefix}resource label={label} path={path} declaredType={declaredType} runtimeType={runtimeType} length={text.Length} firstLine={FirstLine( text )}" );
		}
		else if ( result is byte[] bytes )
		{
			Log.Info( $"{Prefix}resource label={label} path={path} declaredType={declaredType} runtimeType={runtimeType} length={bytes.Length} magic={Magic( bytes )}" );
		}
		else
		{
			Log.Info( $"{Prefix}resource label={label} path={path} declaredType={declaredType} runtimeType={runtimeType}" );
		}
	}

	static string FirstLine( string text )
	{
		var end = text.IndexOf( '\n' );
		var line = end >= 0 ? text[..end] : text;
		return line.TrimEnd( '\r' );
	}

	static string Magic( byte[] bytes )
	{
		return Convert.ToHexString( bytes.AsSpan( 0, Math.Min( bytes.Length, 8 ) ) );
	}
}
