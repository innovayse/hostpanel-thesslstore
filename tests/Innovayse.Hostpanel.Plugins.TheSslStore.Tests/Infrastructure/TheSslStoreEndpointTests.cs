using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Infrastructure;

/// <summary>
/// The endpoint: the fixed host of each environment whatever the record names, the credentials taken from the record's
/// user name and API token, and never printed.
/// </summary>
public sealed class TheSslStoreEndpointTests
{
    /// <summary>
    /// Each mode has its fixed HTTPS address below <c>/rest/</c>, and the host, port and SSL setting of the record are not
    /// used.
    /// </summary>
    /// <param name="mode">The environment.</param>
    /// <param name="expected">The address of the API root.</param>
    [Theory]
    [InlineData(TheSslStoreMode.Sandbox, "https://sandbox-api.thesslstore.com/rest/")]
    [InlineData(TheSslStoreMode.Live, "https://api.thesslstore.com/rest/")]
    public void TryCreate_AnyRecordHost_UsesTheFixedHost(TheSslStoreMode mode, string expected)
    {
        var endpoint = TheSslStoreEndpoint.TryCreate(ProviderHarness.Server(), mode);

        Assert.NotNull(endpoint);
        Assert.Equal(new Uri(expected), endpoint.BaseAddress);
        Assert.Equal(new Uri(expected + "order/status/"), endpoint.Resolve("order/status/"));
    }

    /// <summary>
    /// A record without a partner code or an auth token, or with one that holds a space or a control character, gets no
    /// endpoint.
    /// </summary>
    /// <param name="partnerCode">The partner code of the record.</param>
    /// <param name="authToken">The auth token of the record.</param>
    [Theory]
    [InlineData(null, "token")]
    [InlineData("", "token")]
    [InlineData("partner", null)]
    [InlineData("partner", "to ken")]
    [InlineData("part\nner", "token")]
    public void TryCreate_UnusableCredentials_IsNull(string? partnerCode, string? authToken)
    {
        Assert.Null(TheSslStoreEndpoint.TryCreate(ProviderHarness.Server(partnerCode, authToken), TheSslStoreMode.Sandbox));
    }

    /// <summary>
    /// The printed endpoint and the printed credentials member hide both credentials.
    /// </summary>
    [Fact]
    public void ToString_Endpoint_HidesTheCredentials()
    {
        var endpoint = TheSslStoreEndpoint.TryCreate(ProviderHarness.Server(), TheSslStoreMode.Sandbox);

        Assert.NotNull(endpoint);
        var printed = endpoint + " " + endpoint.Authentication();
        Assert.DoesNotContain(ProviderHarness.PartnerCode, printed, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.AuthToken, printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// The credentials member carries the record's user name as the partner code and its API token as the auth token.
    /// </summary>
    [Fact]
    public void Authentication_Record_CarriesThePartnerCodeAndTheToken()
    {
        var server = new PanelServerConnection(1, "one", "x.example.test", null, null, true, "partner-1", "hash-not-used", "token-1");

        var auth = TheSslStoreEndpoint.TryCreate(server, TheSslStoreMode.Sandbox)?.Authentication();

        Assert.Equal("partner-1", auth?.PartnerCode);
        Assert.Equal("token-1", auth?.AuthToken);
    }
}
