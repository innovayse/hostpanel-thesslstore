using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The address of an organization (the vendor's <c>OrganizationAddress</c> model). Personal data.
/// </summary>
internal sealed class TheSslStoreOrganizationAddressWire
{
    /// <summary>Gets the street address.</summary>
    [JsonPropertyName("AddressLine1")]
    public string? AddressLine1 { get; init; }

    /// <summary>Gets the city.</summary>
    [JsonPropertyName("City")]
    public string? City { get; init; }

    /// <summary>Gets the state or region.</summary>
    [JsonPropertyName("Region")]
    public string? Region { get; init; }

    /// <summary>Gets the postal code.</summary>
    [JsonPropertyName("PostalCode")]
    public string? PostalCode { get; init; }

    /// <summary>Gets the ISO 3166-1 alpha-2 country code.</summary>
    [JsonPropertyName("Country")]
    public string? Country { get; init; }

    /// <summary>Gets the organization's phone number.</summary>
    [JsonPropertyName("Phone")]
    public string? Phone { get; init; }
}
