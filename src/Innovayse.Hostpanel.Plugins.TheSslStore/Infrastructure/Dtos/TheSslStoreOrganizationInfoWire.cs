using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The organization of an organization or extended validation order (the vendor's <c>OrganizationInfo</c> model). It carries
/// no division: the vendor's request models do not have one, and the CA/Browser Forum Baseline Requirements forbid the OU
/// subject attribute in publicly-trusted TLS certificates (Ballot SC47).
/// </summary>
internal sealed class TheSslStoreOrganizationInfoWire
{
    /// <summary>Gets the registered name.</summary>
    [JsonPropertyName("OrganizationName")]
    public string? OrganizationName { get; init; }

    /// <summary>Gets the address.</summary>
    [JsonPropertyName("OrganizationAddress")]
    public TheSslStoreOrganizationAddressWire? OrganizationAddress { get; init; }
}
