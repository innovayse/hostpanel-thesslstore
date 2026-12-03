using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

/// <summary>
/// Where the partner API answers and the credentials the plugin sends it. The address is the fixed host of the chosen
/// environment (<see cref="TheSslStoreHosts"/>) over HTTPS; the host name, port and SSL setting of the server record are not
/// used, so a saved record can never steer the credentials elsewhere. The partner code (the record's user name) and the
/// auth token (its API token) go only in the <c>AuthRequest</c> member of a JSON body, never in an address or a header, and
/// never appear in <see cref="ToString"/>.
/// </summary>
public sealed class TheSslStoreEndpoint
{
    /// <summary>The <c>UserAgent</c> member of every request, naming the caller to the vendor's logs.</summary>
    private const string UserAgent = "Hostpanel TheSSLStore plugin";

    /// <summary>The <c>ReplayToken</c> member of every request: free text the vendor echoes, which the plugin does not use.</summary>
    private const string ReplayToken = "hostpanel";

    /// <summary>The partner code, kept private so only the body builder reads it.</summary>
    private readonly string _partnerCode;

    /// <summary>The auth token, kept private so only the body builder reads it.</summary>
    private readonly string _authToken;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="baseAddress">The address of the API root of the environment.</param>
    /// <param name="partnerCode">The partner code.</param>
    /// <param name="authToken">The auth token.</param>
    private TheSslStoreEndpoint(Uri baseAddress, string partnerCode, string authToken)
    {
        BaseAddress = baseAddress;
        _partnerCode = partnerCode;
        _authToken = authToken;
    }

    /// <summary>Gets the address of the API root of the environment, ending at <c>/rest/</c>.</summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// Builds the endpoint of a saved server in an environment.
    /// </summary>
    /// <param name="server">The server record: its user name holds the partner code and its API token the auth token.</param>
    /// <param name="mode">The environment the setting chose.</param>
    /// <returns>The endpoint, or <see langword="null"/> when the partner code or the auth token is missing or holds a space or a control character.</returns>
    public static TheSslStoreEndpoint? TryCreate(PanelServerConnection server, TheSslStoreMode mode)
    {
        var partnerCode = server.Username;
        var authToken = server.ApiToken;
        if (!IsUsable(partnerCode) || !IsUsable(authToken) || !Enum.IsDefined(mode))
        {
            return null;
        }

        var address = new UriBuilder(Uri.UriSchemeHttps, TheSslStoreHosts.HostOf(mode), TheSslStoreHosts.Port, TheSslStoreHosts.BasePath).Uri;
        return new TheSslStoreEndpoint(address, partnerCode, authToken);
    }

    /// <summary>
    /// Builds the address of a call.
    /// </summary>
    /// <param name="path">The path below <c>/rest/</c>, such as <c>order/status/</c>.</param>
    /// <returns>The absolute address.</returns>
    public Uri Resolve(string path)
    {
        return new Uri(BaseAddress, path);
    }

    /// <summary>
    /// Builds the <c>AuthRequest</c> member of a request body.
    /// </summary>
    /// <returns>The member; it holds the secrets and is never logged.</returns>
    internal TheSslStoreAuthRequestWire Authentication()
    {
        return new TheSslStoreAuthRequestWire(_partnerCode, _authToken, ReplayToken, UserAgent);
    }

    /// <summary>
    /// Describes the endpoint without its credentials, so a log line or a failed assertion cannot leak them.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"TheSslStoreEndpoint {{ BaseAddress = {BaseAddress}, PartnerCode = ***, AuthToken = *** }}";
    }

    /// <summary>
    /// Tells whether a credential can be sent: present, and free of spaces and control characters.
    /// </summary>
    /// <param name="credential">The credential.</param>
    /// <returns><see langword="true"/> when it can be sent.</returns>
    private static bool IsUsable([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? credential)
    {
        return !string.IsNullOrEmpty(credential) && !credential.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
    }
}
