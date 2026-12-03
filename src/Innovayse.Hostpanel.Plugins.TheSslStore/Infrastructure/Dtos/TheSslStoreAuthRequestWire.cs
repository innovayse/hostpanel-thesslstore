using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The <c>AuthRequest</c> member of every request body (the vendor's <c>AuthRequest</c> model): the partner code and the auth
/// token, the only place the plugin puts them. It is a class and not a record, so no generated <c>ToString</c> can print
/// them; <see cref="ToString"/> masks both.
/// </summary>
internal sealed class TheSslStoreAuthRequestWire
{
    /// <summary>
    /// Initializes the member.
    /// </summary>
    /// <param name="partnerCode">The partner code; secret.</param>
    /// <param name="authToken">The auth token; secret.</param>
    /// <param name="replayToken">The free text the vendor echoes back.</param>
    /// <param name="userAgent">The name of the caller, for the vendor's logs.</param>
    public TheSslStoreAuthRequestWire(string partnerCode, string authToken, string replayToken, string userAgent)
    {
        PartnerCode = partnerCode;
        AuthToken = authToken;
        ReplayToken = replayToken;
        UserAgent = userAgent;
    }

    /// <summary>Gets the partner code; secret.</summary>
    [JsonPropertyName("PartnerCode")]
    public string PartnerCode { get; }

    /// <summary>Gets the auth token; secret.</summary>
    [JsonPropertyName("AuthToken")]
    public string AuthToken { get; }

    /// <summary>Gets the free text the vendor echoes back.</summary>
    [JsonPropertyName("ReplayToken")]
    public string ReplayToken { get; }

    /// <summary>Gets the name of the caller.</summary>
    [JsonPropertyName("UserAgent")]
    public string UserAgent { get; }

    /// <summary>
    /// Describes the member without its secrets.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "TheSslStoreAuthRequestWire { PartnerCode = ***, AuthToken = *** }";
    }
}
