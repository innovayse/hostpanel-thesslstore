using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

/// <summary>
/// The fixed addresses of the partner API. The plugin sends the partner code and the auth token to these two hosts only,
/// over HTTPS on the standard port, below the <c>/rest/</c> path; the host name a server record holds is never used.
/// </summary>
public static class TheSslStoreHosts
{
    /// <summary>
    /// The sandbox host, as the vendor's own white label store configures it
    /// (TheSSLStore-Reseller/TheSSLStore-White-Label, <c>RestAPIURL</c> of the scheduler's <c>app.config</c>).
    /// </summary>
    public const string SandboxHost = "sandbox-api.thesslstore.com";

    /// <summary>The HTTPS port.</summary>
    public const int Port = 443;

    /// <summary>The path below which every call lives, from the same configuration.</summary>
    public const string BasePath = "/rest/";

    /// <summary>
    /// Gives the host of an environment.
    /// </summary>
    /// <param name="mode">The environment.</param>
    /// <returns>The host name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The mode is not defined.</exception>
    public static string HostOf(TheSslStoreMode mode)
    {
        return mode switch
        {
            TheSslStoreMode.Sandbox => SandboxHost,
            TheSslStoreMode.Live => TheSslStoreUnverifiedWire.LiveHost,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not a mode."),
        };
    }
}
