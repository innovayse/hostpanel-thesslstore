using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Turns the products of the product query into the host's catalogue: each product code once, its validation level from
/// the filter that listed it, its coverage from the wildcard and SAN flags, its terms from the price rows, and the price of
/// its shortest term as the cost in the configured currency. A product without a code, a name or a term the host can sell
/// is left out rather than listed half known.
/// </summary>
public static class TheSslStoreCatalog
{
    /// <summary>
    /// Builds the catalogue.
    /// </summary>
    /// <param name="products">The products of every queried filter, in the order of <see cref="TheSslStoreProductTypes.Queried"/>.</param>
    /// <param name="currency">The ISO 4217 code of the prices, or <see langword="null"/> when the setting is not valid; the products then carry no cost.</param>
    /// <returns>The catalogue, each code once.</returns>
    public static IReadOnlyList<CertificateProduct> Build(IEnumerable<TheSslStoreProduct> products, string? currency)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var catalogue = new List<CertificateProduct>();
        foreach (var product in products)
        {
            var code = product.Code.Trim();
            var name = product.Name.Trim();
            var terms = product.Prices.Select(price => price.Months).Where(months => months > 0).Distinct().Order().ToList();
            if (code.Length == 0 || name.Length == 0 || terms.Count == 0 || !seen.Add(code))
            {
                continue;
            }

            catalogue.Add(ToProduct(product, code, name, terms, currency));
        }

        return catalogue;
    }

    /// <summary>
    /// Builds one product of the catalogue.
    /// </summary>
    /// <param name="product">The product as the query answered it.</param>
    /// <param name="code">The trimmed code.</param>
    /// <param name="name">The trimmed name.</param>
    /// <param name="terms">The sellable terms in months, ascending, each once; not empty.</param>
    /// <param name="currency">The currency of the prices, or <see langword="null"/> for no cost.</param>
    /// <returns>The product.</returns>
    private static CertificateProduct ToProduct(TheSslStoreProduct product, string code, string name, List<int> terms, string? currency)
    {
        var coverage = product.IsWildcard
            ? CertificateCoverage.Wildcard
            : product.IsSanEnabled ? CertificateCoverage.MultiDomain : CertificateCoverage.Single;
        var maxSans = product.IsSanEnabled ? TheSslStoreUnverifiedRules.SanEnabledMaxSans : 0;
        var shortest = terms[0];
        var cost = product.Prices.Where(price => price.Months == shortest && price.Price >= 0).Select(price => (decimal?)price.Price).Min();
        var priced = cost is not null && currency is not null;
        return new CertificateProduct(code, name, TheSslStoreProductTypes.LevelOf(product.ProductType), coverage, maxSans, terms)
        {
            Cost = priced ? cost : null,
            Currency = priced ? currency : null,
        };
    }
}
