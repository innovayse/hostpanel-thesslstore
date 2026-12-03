using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// Reads an order by the vendor's id and decides what a refusal means. The API answers an order it does not hold with the
/// same <c>isError</c> refusal as any other problem and gives no code, so the plugin tells the two apart by what it knows:
/// a refusal for an order id the plugin placed (or a reissue answered) is a refusal, and one for an id it never placed is an
/// order the account does not hold.
/// </summary>
internal static class TheSslStoreOrderReads
{
    /// <summary>
    /// Reads an order.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="orderId">The vendor's order id, as the host keeps it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> with the order, <c>NotFound</c> for an id the plugin never placed and the API refused, or
    /// <c>Refused</c> with <see cref="PanelRefusalReason.Other"/> for an id the plugin placed and the API refused.
    /// </returns>
    public static async Task<ValueResult<TheSslStoreOrder, PanelRefusalReason>> ReadAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        string orderId,
        CancellationToken ct)
    {
        var read = await api.GetOrderAsync(orderId, ct);
        if (read.Value is { } order)
        {
            return ValueResult<TheSslStoreOrder, PanelRefusalReason>.Done(order);
        }

        return await map.IsKnownOrderAsync(orderId, ct)
            ? ValueResult<TheSslStoreOrder, PanelRefusalReason>.Refused(PanelRefusalReason.Other)
            : ValueResult<TheSslStoreOrder, PanelRefusalReason>.NotFound();
    }

    /// <summary>
    /// Reads the order reference the host keeps for a service.
    /// </summary>
    /// <param name="provisioningRef">The reference, as the host sent it.</param>
    /// <returns>The trimmed vendor order id, or <see langword="null"/> when the host sent none.</returns>
    public static string? OrderIdOf(string? provisioningRef)
    {
        var orderId = provisioningRef?.Trim();
        return string.IsNullOrEmpty(orderId) ? null : orderId;
    }
}
