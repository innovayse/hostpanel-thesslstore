using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// Places, renews, finds and reads orders. An order is keyed by the host's service reference: it is sent as the order's
/// <c>CustomOrderID</c>, and the plugin store records it before the order is sent and maps it to the vendor's order id once
/// the vendor answers. A repeat of an order that was placed answers <see cref="PanelOperationOutcome.AlreadyApplied"/> with the
/// same id. When the store holds nothing under the reference (a first order, or a store that lost its record), the vendor is
/// asked for an order under the <c>CustomOrderID</c> first and an order it holds is adopted, never bought again. A repeat
/// whose earlier answer was lost first asks the vendor for the order by its <c>CustomOrderID</c>; when the
/// vendor does not answer one, the plugin cannot know whether the earlier request bought a certificate, so it answers
/// <see cref="PanelOperationOutcome.Pending"/> and never orders again on its own.
/// </summary>
internal sealed class TheSslStoreOrderOperations
{
    /// <summary>
    /// Structured logger; it receives the host's service id and never a CSR, a name, an address or the vendor's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public TheSslStoreOrderOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Places an order, or answers the one an earlier call placed under the same service reference.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The order.</param>
    /// <param name="renewalOf">The vendor's id of the order a renewal renews, or <see langword="null"/> for a first order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>Pending</c> while the outcome of an earlier attempt is unknown, or a refusal.</returns>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> OrderAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateOrderContext context,
        string? renewalOf,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(context.ServiceReference) || string.IsNullOrWhiteSpace(context.ProductId) || context.TermMonths <= 0)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.ProductUnknown);
        }

        if (TheSslStoreRequestChecks.Check(context.CsrPem, context.CommonName, context.Dcv) is { } refusal)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(refusal);
        }

        var entry = await map.FindAsync(context.ServiceReference, ct);
        if (entry is { Stage: TheSslStoreOrderStage.Placed, OrderId: { } placedId })
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.AlreadyDone(await StateOfAsync(api, placedId, ct));
        }

        if (entry is { Stage: TheSslStoreOrderStage.Placing })
        {
            return await RecoverAsync(api, map, context, ct);
        }

        // The store holds nothing under the reference, which is also what a lost or reset store looks like. The vendor is the
        // record of what was bought, so it is asked for an order under the reference before a new one is sent.
        if (await AdoptAsync(api, map, context.ServiceReference, ct) is { } adopted)
        {
            _logger.LogInformation("TheSSLStore already holds the order of service {ServiceId}; it is adopted, not sent again.", context.Service.ServiceId);
            return ValueResult<CertificateOrderState, PanelRefusalReason>.AlreadyDone(adopted);
        }

        // The entry is written before the request leaves, so a retry after a lost answer finds it and never orders again.
        await map.MarkPlacingAsync(context.ServiceReference, ct);
        var placed = await api.PlaceOrderAsync(context, renewalOf, ct);
        if (placed.Value is not { } order)
        {
            // A refusal is the vendor's final answer that nothing was bought, so the reference is free for a later attempt.
            await map.ForgetAsync(context.ServiceReference, ct);
            _logger.LogWarning("TheSSLStore refused the order of service {ServiceId}.", context.Service.ServiceId);
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        if (TheSslStoreOrderReads.OrderIdOf(order.OrderId) is not { } orderId)
        {
            _logger.LogInformation("TheSSLStore accepted the order of service {ServiceId} without an order id yet.", context.Service.ServiceId);
            return Pending();
        }

        await map.MarkPlacedAsync(context.ServiceReference, orderId, ct);
        return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(TheSslStoreOrderStates.Build(orderId, order));
    }

    /// <summary>
    /// Finds the order placed under a service reference.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The account and the reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or <c>NotFound</c> when no order is known under the reference.</returns>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> FindAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateFindContext context,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(context.ServiceReference))
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        var entry = await map.FindAsync(context.ServiceReference, ct);
        if (entry is { Stage: TheSslStoreOrderStage.Placed, OrderId: { } placedId })
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(await StateOfAsync(api, placedId, ct));
        }

        if (entry is not { Stage: TheSslStoreOrderStage.Placing })
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        return await AdoptAsync(api, map, context.ServiceReference, ct) is { } adopted
            ? ValueResult<CertificateOrderState, PanelRefusalReason>.Done(adopted)
            : ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
    }

    /// <summary>
    /// Reads where an order stands.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="service">The service; its provisioning reference is the vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The state, <c>NotFound</c> or a refusal.</returns>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> GetStatusAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        PanelService service,
        CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(service.ProvisioningRef) is not { } orderId)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        var read = await TheSslStoreOrderReads.ReadAsync(api, map, orderId, ct);
        return read.Value is { } order
            ? ValueResult<CertificateOrderState, PanelRefusalReason>.Done(TheSslStoreOrderStates.Build(orderId, order))
            : new ValueResult<CertificateOrderState, PanelRefusalReason>(read.Outcome, null, read.Reason);
    }

    /// <summary>
    /// Builds the answer of an order the vendor accepted and finishes later.
    /// </summary>
    /// <returns>A <see cref="PanelOperationOutcome.Pending"/> result without a value.</returns>
    private static ValueResult<CertificateOrderState, PanelRefusalReason> Pending()
    {
        return new ValueResult<CertificateOrderState, PanelRefusalReason>(PanelOperationOutcome.Pending, null, null);
    }

    /// <summary>
    /// Reads the state of an order the plugin placed. A refusal of the read does not unmake the order, so the answer is then
    /// the order waiting, under the same id.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The state.</returns>
    private static async Task<CertificateOrderState> StateOfAsync(ITheSslStoreApi api, string orderId, CancellationToken ct)
    {
        var read = await api.GetOrderAsync(orderId, ct);
        return read.Value is { } order ? TheSslStoreOrderStates.Build(orderId, order) : TheSslStoreOrderStates.Waiting(orderId);
    }

    /// <summary>
    /// Asks the vendor for the order it holds under a service reference, its <c>CustomOrderID</c>, and records it as the
    /// plugin's own when there is one. A call whose outcome is unknown throws, so nothing is ordered after it.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="serviceReference">The host's service reference, sent as <c>CustomOrderID</c>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The state of the order the vendor holds, or <see langword="null"/> when it holds none under the reference.</returns>
    private static async Task<CertificateOrderState?> AdoptAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        string serviceReference,
        CancellationToken ct)
    {
        var found = await api.FindOrderAsync(serviceReference, ct);
        if (found.Value is not { } order || TheSslStoreOrderReads.OrderIdOf(order.OrderId) is not { } orderId)
        {
            return null;
        }

        await map.MarkPlacedAsync(serviceReference, orderId, ct);
        return TheSslStoreOrderStates.Build(orderId, order);
    }

    /// <summary>
    /// Settles a service reference whose order was sent and whose answer was lost: the order the vendor holds under the
    /// reference when it answers one, otherwise <c>Pending</c>, because ordering again could buy twice.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order the earlier attempt placed, or <c>Pending</c>.</returns>
    private async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> RecoverAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateOrderContext context,
        CancellationToken ct)
    {
        if (await AdoptAsync(api, map, context.ServiceReference, ct) is { } adopted)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.AlreadyDone(adopted);
        }

        _logger.LogWarning(
            "TheSSLStore holds no order under the reference of service {ServiceId} although an earlier attempt sent one; the order is not sent again. Check the partner account.",
            context.Service.ServiceId);
        return Pending();
    }
}
