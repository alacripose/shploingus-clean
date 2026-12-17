namespace Shploingus;

/// <summary>
/// The shploingus-clean game mount.
///
/// Ident <c>shploingus</c>, title <c>shploingus-clean</c>. It names no Steam app:
/// shploingus-clean is a local project, not a product on Steam, so <see cref="BaseGameMount.SteamAppId"/>
/// keeps the base value <c>null</c> (Facepunch/sbox-public, commit
/// 6a72e9fcc9593148c63ef492c4e498684fde8bd2, engine/Sandbox.Mounting/MountedGame/BaseGameMount.cs:72).
///
/// Detection is the dedicated-server route only. See <see cref="Initialize"/> and README.md for the
/// client-path refusal.
/// </summary>
public sealed partial class ShploingusMount : BaseGameMount
{
	public const string MountIdent = "shploingus";
	public const string MountTitle = "shploingus-clean";

	/// <summary>
	/// The id handed to <c>InitializeContext.IsAppInstalled</c> and <c>GetFileSystem</c>.
	///
	/// On a dedicated server <c>InitializeContext</c> ignores the id and returns whether
	/// <c>mount.Config.Path</c> exists (Facepunch/sbox-public, commit
	/// 6a72e9fcc9593148c63ef492c4e498684fde8bd2, engine/Sandbox.Mounting/MountedGame/InitializeContext.cs:40-44
	/// and :63-70). On a client the same call asks Steam about app id 0, which is not a Steam
	/// application, so it reports false. Zero is therefore a probe id, never a claimed Steam app.
	/// </summary>
	internal const long StorageProbeAppId = 0;

	public override string Ident => MountIdent;
	public override string Title => MountTitle;

	/// <summary>The read-only filesystem rooted at the configured install folder, or null.</summary>
	public BaseFileSystem FileSystem { get; private set; }

	protected override void Initialize( InitializeContext context )
	{
		// Dedicated-server route, verified in the public engine source:
		// InitializeContext.IsAppInstalled (InitializeContext.cs:40-44) checks ServerInstallPath
		// when system.IsDedicatedServer (line 42); ServerInstallPath reads mount.Config.Path at
		// line 30 only inside that branch. GetFileSystem (line 63) then returns a read-only
		// LocalFileSystem rooted at that path (lines 67-68).
		//
		// Client route: there is none in this InitializeContext. On a client IsAppInstalled calls
		// system.Steam?.IsAppInstalled(appid) (line 44) and GetFileSystem calls
		// system.Steam?.GetFileSystem(appid) (line 70). Config.Path is never read on a client.
		// Do not fake detection: if the probe is false, IsInstalled stays false.
		if ( !context.IsAppInstalled( StorageProbeAppId ) )
			return;

		FileSystem = context.GetFileSystem( StorageProbeAppId );
		IsInstalled = FileSystem is not null;
	}
}
