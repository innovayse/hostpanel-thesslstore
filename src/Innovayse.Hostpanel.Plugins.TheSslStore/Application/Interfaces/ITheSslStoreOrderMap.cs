using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;

/// <summary>
/// What the plugin remembers in the host's plugin store: the service reference of each order and the vendor's order id it
/// maps to, written before the order is placed and completed once the vendor answers, so a retry after a lost answer never
/// buys twice; the order ids the plugin placed; and the cancellations and revocations it already asked for, so a repeat does
/// not ask again.
/// </summary>
public interface ITheSslStoreOrderMap
{
    /// <summary>
    /// Reads the entry of a service reference.
    /// </summary>
    /// <param name="serviceReference">The host's service reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The entry, or <see langword="null"/> when no order was started under the reference.</returns>
    Task<TheSslStoreOrderEntry?> FindAsync(string serviceReference, CancellationToken ct);

    /// <summary>
    /// Records that an order is about to be sent under a service reference.
    /// </summary>
    /// <param name="serviceReference">The host's service reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the entry is saved.</returns>
    Task MarkPlacingAsync(string serviceReference, CancellationToken ct);

    /// <summary>
    /// Records the vendor's order id of a service reference, and that the plugin placed that order.
    /// </summary>
    /// <param name="serviceReference">The host's service reference.</param>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the entry is saved.</returns>
    Task MarkPlacedAsync(string serviceReference, string orderId, CancellationToken ct);

    /// <summary>
    /// Forgets a service reference whose order the vendor refused, so nothing was bought.
    /// </summary>
    /// <param name="serviceReference">The host's service reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the entry is removed.</returns>
    Task ForgetAsync(string serviceReference, CancellationToken ct);

    /// <summary>
    /// Records that the plugin holds an order id, for an id a reissue answered.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the mark is saved.</returns>
    Task RememberOrderAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Tells whether the plugin placed an order id.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when the plugin placed it or a reissue answered it.</returns>
    Task<bool> IsKnownOrderAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Reads the refund request the plugin made, or is making, for an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="null"/> when none was started, otherwise the mark.</returns>
    Task<TheSslStoreRefundMark?> FindRefundAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Records that a refund request is about to be sent, before it leaves.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the mark is saved.</returns>
    Task MarkRefundPendingAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Records a refund request the vendor answered.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="refundRequestId">The vendor's request id, or <see langword="null"/> when it answered none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the record is saved.</returns>
    Task SaveRefundAsync(string orderId, string? refundRequestId, CancellationToken ct);

    /// <summary>
    /// Forgets a refund request the vendor refused, so nothing was requested.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the mark is removed.</returns>
    Task ForgetRefundAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Tells whether the plugin asked for the revocation of an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    Task<bool> IsRevokeRequestedAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Records a revocation request before it is sent, so a crash before its answer never leads to a second request.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the record is saved.</returns>
    Task SaveRevokeAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Forgets a revocation request the vendor refused, so nothing was requested.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the record is removed.</returns>
    Task ForgetRevokeAsync(string orderId, CancellationToken ct);
}
