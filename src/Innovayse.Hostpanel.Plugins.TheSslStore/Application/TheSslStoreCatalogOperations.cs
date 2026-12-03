using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// Lists the products the partner account can order and tests the connection. The catalogue is read once per validation
/// type, so the level of each product comes from the filter that listed it.
/// </summary>
internal sealed class TheSslStoreCatalogOperations
{
    /// <summary>
    /// Structured logger; it receives no credential and none of the vendor's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public TheSslStoreCatalogOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Lists the products.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="currencySetting">The saved currency setting, or <see langword="null"/> when none is saved.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The products, or <c>Refused</c> with <see cref="PanelRefusalReason.AccessDenied"/> when the API refused a query.</returns>
    public async Task<ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>> ListAsync(
        ITheSslStoreApi api,
        string? currencySetting,
        CancellationToken ct)
    {
        var currency = TheSslStoreCurrencies.Parse(currencySetting);
        if (currency is null)
        {
            _logger.LogWarning("The TheSSLStore currency setting is not an ISO 4217 code; the catalogue is listed without costs.");
        }

        var products = new List<TheSslStoreProduct>();
        foreach (var productType in TheSslStoreProductTypes.Queried)
        {
            var query = await api.QueryProductsAsync(productType, ct);
            if (query.Value is not { } listed)
            {
                _logger.LogWarning("TheSSLStore refused the product query of type {ProductType}.", productType);
                return ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
            }

            products.AddRange(listed);
        }

        return ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>.Done(TheSslStoreCatalog.Build(products, currency));
    }

    /// <summary>
    /// Tests the connection with a product query, the cheapest call that needs valid credentials.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Connected, authentication failed for a refused query, or unreachable for an answer that leaves the outcome unknown.</returns>
    public async Task<PanelConnectionTestResult> TestAsync(ITheSslStoreApi api, CancellationToken ct)
    {
        try
        {
            var query = await api.QueryProductsAsync(TheSslStoreProductTypes.DomainValidated, ct);
            return query.IsRefused
                ? PanelConnectionTestResult.Failed(PanelConnectionOutcome.AuthenticationFailed)
                : PanelConnectionTestResult.Connected(null, null);
        }
        catch (TheSslStoreApiException exception)
        {
            _logger.LogWarning("TheSSLStore connection test failed: {Kind}.", exception.Kind);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
