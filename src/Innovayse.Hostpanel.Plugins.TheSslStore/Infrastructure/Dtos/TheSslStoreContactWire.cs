using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// A contact of an order (the vendor's <c>Contact</c> model). Personal data.
/// </summary>
internal sealed class TheSslStoreContactWire
{
    /// <summary>Gets the first name.</summary>
    [JsonPropertyName("FirstName")]
    public string? FirstName { get; init; }

    /// <summary>Gets the last name.</summary>
    [JsonPropertyName("LastName")]
    public string? LastName { get; init; }

    /// <summary>Gets the phone number.</summary>
    [JsonPropertyName("Phone")]
    public string? Phone { get; init; }

    /// <summary>Gets the e-mail address.</summary>
    [JsonPropertyName("Email")]
    public string? Email { get; init; }

    /// <summary>Gets the organization name.</summary>
    [JsonPropertyName("OrganizationName")]
    public string? OrganizationName { get; init; }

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
}
