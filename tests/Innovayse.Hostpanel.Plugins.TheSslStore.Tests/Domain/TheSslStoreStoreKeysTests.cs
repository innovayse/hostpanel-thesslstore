using System.Text.RegularExpressions;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Domain;

/// <summary>
/// The store keys: always valid for the plugin store whatever the reference holds, the same for the same value, different
/// for different values and kinds, and never the value itself.
/// </summary>
public sealed partial class TheSslStoreStoreKeysTests
{
    /// <summary>
    /// Every key is 1 to 200 letters, digits, dots, hyphens, underscores and colons, and does not hold the value.
    /// </summary>
    /// <param name="value">A reference or an order id.</param>
    [Theory]
    [InlineData("svc-1")]
    [InlineData("service reference with spaces / and slashes")]
    [InlineData("ünïcødé-ref")]
    public void Keys_AnyValue_AreValidStoreKeys(string value)
    {
        string[] keys = [TheSslStoreStoreKeys.Service(value), TheSslStoreStoreKeys.Order(value), TheSslStoreStoreKeys.Refund(value), TheSslStoreStoreKeys.Revoke(value)];

        Assert.All(keys, key => Assert.Matches(StoreKey(), key));
        Assert.All(keys, key => Assert.DoesNotContain(value, key, StringComparison.Ordinal));
        Assert.Equal(keys.Length, keys.Distinct().Count());
    }

    /// <summary>
    /// The same value gives the same key and another value another key.
    /// </summary>
    [Fact]
    public void Service_SameAndOtherValue_IsStableAndDistinct()
    {
        Assert.Equal(TheSslStoreStoreKeys.Service("svc-1"), TheSslStoreStoreKeys.Service("svc-1"));
        Assert.NotEqual(TheSslStoreStoreKeys.Service("svc-1"), TheSslStoreStoreKeys.Service("svc-2"));
    }

    /// <summary>The key pattern of the plugin store.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[A-Za-z0-9._:-]{1,200}$", RegexOptions.CultureInvariant)]
    private static partial Regex StoreKey();
}
