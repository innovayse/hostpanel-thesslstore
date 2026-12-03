namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>One product of the product query, with the filter that listed it.</summary>
/// <param name="Code">The vendor's product code (<c>ProductCode</c>), the id the host binds a catalogue product to.</param>
/// <param name="Name">The display name (<c>ProductName</c>).</param>
/// <param name="ProductType">The filter of <see cref="TheSslStoreProductTypes"/> that listed the product.</param>
/// <param name="IsWildcard">Whether the product is a wildcard certificate (<c>isWlidcard</c>, spelled so by the API).</param>
/// <param name="IsSanEnabled">Whether the product takes subject alternative names (<c>IsSanEnable</c>).</param>
/// <param name="Prices">The price rows; empty when the API answered none.</param>
public sealed record TheSslStoreProduct(
    string Code,
    string Name,
    int ProductType,
    bool IsWildcard,
    bool IsSanEnabled,
    IReadOnlyList<TheSslStorePrice> Prices);
