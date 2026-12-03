using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// The product type filter of the product query (<c>ProductType</c>, from the vendor's request model: 0 all, 1 DV, 2 EV,
/// 3 OV, 4 wildcard, 5 scan, 6 PCI, 7 SAN enabled, 8 code signing, 9 competitive upgrade). The plugin queries the three
/// validation types one by one, so the validation level of a product is the filter that listed it and is never guessed
/// from a name. Scan, PCI, code signing and competitive upgrade products are not TLS server certificates the host sells
/// and are never queried.
/// </summary>
public static class TheSslStoreProductTypes
{
    /// <summary>Domain validated products.</summary>
    public const int DomainValidated = 1;

    /// <summary>Extended validation products.</summary>
    public const int ExtendedValidation = 2;

    /// <summary>Organization validated products.</summary>
    public const int OrganizationValidated = 3;

    /// <summary>
    /// Gets the filters the catalogue is read with, in the order a product listed by two of them keeps the first.
    /// </summary>
    public static IReadOnlyList<int> Queried { get; } = [DomainValidated, OrganizationValidated, ExtendedValidation];

    /// <summary>
    /// Gives the validation level of a filter.
    /// </summary>
    /// <param name="productType">One of <see cref="Queried"/>.</param>
    /// <returns>The level.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The filter is not one the plugin queries.</exception>
    public static CertificateValidationLevel LevelOf(int productType)
    {
        return productType switch
        {
            DomainValidated => CertificateValidationLevel.Domain,
            OrganizationValidated => CertificateValidationLevel.Organization,
            ExtendedValidation => CertificateValidationLevel.Extended,
            _ => throw new ArgumentOutOfRangeException(nameof(productType), productType, "Not a queried product type."),
        };
    }
}
