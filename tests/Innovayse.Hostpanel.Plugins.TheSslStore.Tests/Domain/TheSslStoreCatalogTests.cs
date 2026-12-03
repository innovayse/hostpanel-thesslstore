using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Domain;

/// <summary>
/// The catalogue: products without a code, a name or a sellable term are left out, each code is listed once, and the cost
/// is the cheapest price of the shortest term in the configured currency.
/// </summary>
public sealed class TheSslStoreCatalogTests
{
    /// <summary>
    /// A product without a code, a name or a positive term is left out, and a code listed twice is kept once.
    /// </summary>
    [Fact]
    public void Build_IncompleteAndRepeatedProducts_AreLeftOut()
    {
        TheSslStorePrice[] year = [new(12, 10m)];
        TheSslStoreProduct[] products =
        [
            new("", "No code", 1, false, false, year),
            new("no-name", " ", 1, false, false, year),
            new("no-term", "No term", 1, false, false, [new(0, 10m)]),
            new("kept", "Kept", 1, false, false, year),
            new("kept", "Kept again", 3, false, false, year),
        ];

        var catalogue = TheSslStoreCatalog.Build(products, "USD");

        var product = Assert.Single(catalogue);
        Assert.Equal("kept", product.Id);
        Assert.Equal(CertificateValidationLevel.Domain, product.ValidationLevel);
    }

    /// <summary>
    /// The terms are sorted and listed once, the cost is the lowest price of the shortest term, and a SAN product gets the
    /// assumed SAN maximum.
    /// </summary>
    [Fact]
    public void Build_SeveralPriceRows_TakesTheShortestTermsLowestPrice()
    {
        TheSslStoreProduct[] products =
        [
            new("san", "SAN", 1, false, true, [new(24, 40m), new(12, 25m), new(12, 22m)]),
        ];

        var product = Assert.Single(TheSslStoreCatalog.Build(products, "GBP"));

        Assert.Equal([12, 24], product.TermsMonths.ToArray());
        Assert.Equal(22m, product.Cost);
        Assert.Equal("GBP", product.Currency);
        Assert.Equal(CertificateCoverage.MultiDomain, product.Coverage);
        Assert.Equal(TheSslStoreUnverifiedRules.SanEnabledMaxSans, product.MaxSans);
    }

    /// <summary>
    /// Without a valid currency no product carries a cost.
    /// </summary>
    [Fact]
    public void Build_NoCurrency_HasNoCost()
    {
        var product = Assert.Single(TheSslStoreCatalog.Build([new("dv", "DV", 1, false, false, [new(12, 9m)])], null));

        Assert.Null(product.Cost);
        Assert.Null(product.Currency);
    }
}
