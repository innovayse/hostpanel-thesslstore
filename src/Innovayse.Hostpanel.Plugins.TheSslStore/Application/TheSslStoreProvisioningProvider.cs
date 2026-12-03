using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// TheSSLStore as a Hostpanel certificate plugin (<see cref="IProvisioningCertificatePlugin"/>). One instance serves every
/// partner account: each call carries its server record, whose user name is the partner code and whose API token is the
/// auth token, and both travel only in the <c>AuthRequest</c> member of the JSON body. The calls go to the fixed host of
/// the environment the <c>mode</c> setting chooses, sandbox by default, and never to the host name of the server record.
/// The provisioning reference of a certificate is the vendor's order id.
/// </summary>
/// <remarks>
/// An order is keyed by the host's service reference: it is sent as the order's <c>CustomOrderID</c>, and the plugin store
/// records it before the order is sent and maps it to the order id once the vendor answers, so a retry never buys twice. A
/// refusal of the partner API carries no code the plugin could map, so it is answered with
/// <see cref="PanelRefusalReason.Other"/>, except where the plugin refuses before sending (a CSR with a private key, e-mail
/// validation without an approver). An answer that leaves the outcome unknown is thrown, and an order is never reported
/// issued unless its status word says so. The vendor's sentences are never read, returned or logged.
/// </remarks>
public sealed class TheSslStoreProvisioningProvider : ProvisioningProviderBase, IProvisioningCertificatePlugin
{
    /// <summary>
    /// The plugin id as declared in plugin.json.
    /// </summary>
    public const string PluginId = "thesslstore";

    /// <summary>
    /// The host's transport, the only way the plugin reaches the partner API.
    /// </summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The clock the deadline of a call is measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// What the plugin remembers about its orders, in the host's plugin-wide store.
    /// </summary>
    private readonly ITheSslStoreOrderMap _map;

    /// <summary>
    /// The catalogue and the connection test.
    /// </summary>
    private readonly TheSslStoreCatalogOperations _catalog;

    /// <summary>
    /// Order, renew, find and status.
    /// </summary>
    private readonly TheSslStoreOrderOperations _orders;

    /// <summary>
    /// Download and reissue.
    /// </summary>
    private readonly TheSslStoreCertificateOperations _certificates;

    /// <summary>
    /// Cancel and revoke.
    /// </summary>
    private readonly TheSslStoreTerminationOperations _termination;

    /// <summary>
    /// Initializes the provider; called by the plugin activator through its one public constructor.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin; it holds the settings and no server data.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every request is sent on.</param>
    /// <param name="store">The host's plugin-wide store, where the order mapping is kept.</param>
    public TheSslStoreProvisioningProvider(
        IConfiguration configuration,
        ILogger<TheSslStoreProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store)
        : this(configuration, logger, transport, store, TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the provider with a clock the test controls. Internal, so the activator never sees it.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport.</param>
    /// <param name="store">The host's plugin-wide store.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    internal TheSslStoreProvisioningProvider(
        IConfiguration configuration,
        ILogger<TheSslStoreProvisioningProvider> logger,
        IPanelTransport transport,
        IPluginStore store,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _time = time;
        _map = new TheSslStoreOrderMapStore(store);
        _catalog = new TheSslStoreCatalogOperations(logger);
        _orders = new TheSslStoreOrderOperations(logger);
        _certificates = new TheSslStoreCertificateOperations(logger);
        _termination = new TheSslStoreTerminationOperations(logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<CertificateProduct>, PanelRefusalReason>> ListProductsAsync(
        CertificateCatalogContext context,
        CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<IReadOnlyList<CertificateProduct>>(), api => _catalog.ListAsync(api, GetConfig(TheSslStoreConfigKeys.Currency), ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> OrderAsync(CertificateOrderContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.OrderAsync(api, _map, context, null, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> FindOrderAsync(CertificateFindContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.FindAsync(api, _map, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> GetStatusAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _orders.GetStatusAsync(api, _map, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IssuedCertificate, PanelRefusalReason>> DownloadAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<IssuedCertificate>(), api => _certificates.DownloadAsync(api, _map, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> ReissueAsync(CertificateReissueContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, Denied<CertificateOrderState>(), api => _certificates.ReissueAsync(api, _map, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<CertificateOrderState, PanelRefusalReason>> RenewAsync(CertificateRenewContext context, CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(context.PreviousProvisioningRef) is not { } previous)
        {
            return Task.FromResult(ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound());
        }

        return OnAccountAsync(context.Order.Server, Denied<CertificateOrderState>(), api => _orders.OrderAsync(api, _map, context.Order, previous, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> CancelAsync(CertificateActionContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _termination.CancelAsync(api, _map, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> RevokeAsync(CertificateActionContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, DeniedAction(), api => _termination.RevokeAsync(api, _map, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestServerConnectionAsync(PanelTestConnectionContext context, CancellationToken ct)
    {
        return OnAccountAsync(context.Server, PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured), api => _catalog.TestAsync(api, ct));
    }

    /// <summary>
    /// Builds the answer of an operation that returns no value when the saved server or the settings cannot be used.
    /// </summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static PanelActionResult DeniedAction()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the answer of an operation that returns a value when the saved server or the settings cannot be used.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static ValueResult<T, PanelRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Runs an operation against the partner account a saved server holds the credentials of.
    /// </summary>
    /// <typeparam name="TResult">The kind of answer the operation gives.</typeparam>
    /// <param name="server">The server record the host saved.</param>
    /// <param name="unusable">The answer when the record or the mode setting cannot be used; nothing is sent then.</param>
    /// <param name="run">The operation.</param>
    /// <returns>The answer of the operation, or <paramref name="unusable"/>.</returns>
    private Task<TResult> OnAccountAsync<TResult>(PanelServerConnection server, TResult unusable, Func<ITheSslStoreApi, Task<TResult>> run)
    {
        var mode = TheSslStoreModes.Parse(GetConfig(TheSslStoreConfigKeys.Mode));
        var endpoint = mode is { } chosen ? TheSslStoreEndpoint.TryCreate(server, chosen) : null;
        if (endpoint is null)
        {
            Logger.LogWarning("TheSSLStore server {ServerId} has no usable partner code, auth token or mode setting; nothing was sent.", server.ServerId);
            return Task.FromResult(unusable);
        }

        return run(new TheSslStoreApiClient(_transport.CreateClient(), endpoint, _time, Logger, TheSslStoreLimits.Default));
    }
}
