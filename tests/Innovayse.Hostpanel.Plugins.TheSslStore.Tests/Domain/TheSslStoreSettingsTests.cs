using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Domain;

/// <summary>
/// The two settings: the mode defaults to the sandbox and takes two exact words, and the currency defaults to USD and takes
/// three upper case letters.
/// </summary>
public sealed class TheSslStoreSettingsTests
{
    /// <summary>
    /// An empty mode is the sandbox, and the two words read as their modes.
    /// </summary>
    /// <param name="setting">The saved text.</param>
    /// <param name="expected">The mode.</param>
    [Theory]
    [InlineData(null, TheSslStoreMode.Sandbox)]
    [InlineData("", TheSslStoreMode.Sandbox)]
    [InlineData("sandbox", TheSslStoreMode.Sandbox)]
    [InlineData(" live ", TheSslStoreMode.Live)]
    public void Modes_KnownSetting_ReadsTheMode(string? setting, TheSslStoreMode expected)
    {
        Assert.Equal(expected, TheSslStoreModes.Parse(setting));
    }

    /// <summary>
    /// Any other mode text is not a mode, so nothing is sent.
    /// </summary>
    /// <param name="setting">The saved text.</param>
    [Theory]
    [InlineData("Live")]
    [InlineData("production")]
    [InlineData("2")]
    public void Modes_OtherSetting_IsNull(string setting)
    {
        Assert.Null(TheSslStoreModes.Parse(setting));
    }

    /// <summary>
    /// An empty currency is USD and an ISO code is kept.
    /// </summary>
    /// <param name="setting">The saved text.</param>
    /// <param name="expected">The code.</param>
    [Theory]
    [InlineData(null, "USD")]
    [InlineData(" ", "USD")]
    [InlineData("EUR", "EUR")]
    public void Currencies_ValidSetting_ReadsTheCode(string? setting, string expected)
    {
        Assert.Equal(expected, TheSslStoreCurrencies.Parse(setting));
    }

    /// <summary>
    /// A currency that is not three upper case letters is not a currency.
    /// </summary>
    /// <param name="setting">The saved text.</param>
    [Theory]
    [InlineData("usd")]
    [InlineData("EURO")]
    [InlineData("$")]
    public void Currencies_InvalidSetting_IsNull(string setting)
    {
        Assert.Null(TheSslStoreCurrencies.Parse(setting));
    }
}
