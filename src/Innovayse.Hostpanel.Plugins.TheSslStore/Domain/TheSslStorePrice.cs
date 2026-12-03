namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>One price row of a product (<c>PricingInfo</c>), as the product query answers it.</summary>
/// <param name="Months">The term, in months (<c>NumberOfMonths</c>).</param>
/// <param name="Price">The partner's price of the term, in the currency of the catalogue setting (<c>Price</c>).</param>
public sealed record TheSslStorePrice(int Months, decimal Price);
