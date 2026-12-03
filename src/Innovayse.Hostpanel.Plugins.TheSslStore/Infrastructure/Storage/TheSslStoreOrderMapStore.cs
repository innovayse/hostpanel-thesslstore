using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Storage;

/// <summary>
/// Keeps what the plugin remembers about its orders in the host's plugin-wide store, under the keys of
/// <see cref="TheSslStoreStoreKeys"/>. The entry of a service reference is the word <c>Placing</c>, or <c>Placed:</c>
/// followed by the vendor's order id; the stage is written by its name, never by its number.
/// </summary>
internal sealed class TheSslStoreOrderMapStore : ITheSslStoreOrderMap
{
    /// <summary>The separator between the stage and the order id of an entry.</summary>
    private const char EntrySeparator = ':';

    /// <summary>The value of a mark that only needs to be present.</summary>
    private const string MarkValue = "1";

    /// <summary>The prefix of a refund record, followed by the vendor's request id when it answered one.</summary>
    private const string RefundPrefix = "requested:";

    /// <summary>The value of a refund mark written before the request is sent, while its outcome is unknown.</summary>
    private const string RefundPendingValue = "pending";

    /// <summary>The plugin-wide store the host provides, scoped to this plugin alone.</summary>
    private readonly IPluginStore _store;

    /// <summary>
    /// Initializes the store.
    /// </summary>
    /// <param name="store">The plugin-wide store the host provides.</param>
    public TheSslStoreOrderMapStore(IPluginStore store)
    {
        _store = store;
    }

    /// <inheritdoc/>
    public async Task<TheSslStoreOrderEntry?> FindAsync(string serviceReference, CancellationToken ct)
    {
        var value = await _store.GetAsync(TheSslStoreStoreKeys.Service(serviceReference), ct);
        if (value is null)
        {
            return null;
        }

        var separator = value.IndexOf(EntrySeparator);
        var stageText = separator < 0 ? value : value[..separator];
        var orderId = separator < 0 ? null : value[(separator + 1)..];
        return stageText switch
        {
            nameof(TheSslStoreOrderStage.Placed) when !string.IsNullOrEmpty(orderId) => new TheSslStoreOrderEntry(TheSslStoreOrderStage.Placed, orderId),

            // Anything else, including a value this version cannot read, is treated as an order that may exist: never buy again.
            _ => new TheSslStoreOrderEntry(TheSslStoreOrderStage.Placing, null),
        };
    }

    /// <inheritdoc/>
    public Task MarkPlacingAsync(string serviceReference, CancellationToken ct)
    {
        return _store.SetAsync(TheSslStoreStoreKeys.Service(serviceReference), nameof(TheSslStoreOrderStage.Placing), ct);
    }

    /// <inheritdoc/>
    public async Task MarkPlacedAsync(string serviceReference, string orderId, CancellationToken ct)
    {
        // The order mark is written first, so an order id the entry names is always one the plugin knows it placed.
        await RememberOrderAsync(orderId, ct);
        await _store.SetAsync(TheSslStoreStoreKeys.Service(serviceReference), nameof(TheSslStoreOrderStage.Placed) + EntrySeparator + orderId, ct);
    }

    /// <inheritdoc/>
    public async Task ForgetAsync(string serviceReference, CancellationToken ct)
    {
        _ = await _store.RemoveAsync(TheSslStoreStoreKeys.Service(serviceReference), ct);
    }

    /// <inheritdoc/>
    public Task RememberOrderAsync(string orderId, CancellationToken ct)
    {
        return _store.SetAsync(TheSslStoreStoreKeys.Order(orderId), MarkValue, ct);
    }

    /// <inheritdoc/>
    public async Task<bool> IsKnownOrderAsync(string orderId, CancellationToken ct)
    {
        return await _store.GetAsync(TheSslStoreStoreKeys.Order(orderId), ct) is not null;
    }

    /// <inheritdoc/>
    public async Task<TheSslStoreRefundMark?> FindRefundAsync(string orderId, CancellationToken ct)
    {
        var value = await _store.GetAsync(TheSslStoreStoreKeys.Refund(orderId), ct);
        return value switch
        {
            null => null,
            RefundPendingValue => new TheSslStoreRefundMark(false, null),
            _ when value.StartsWith(RefundPrefix, StringComparison.Ordinal) && value.Length > RefundPrefix.Length
                => new TheSslStoreRefundMark(true, value[RefundPrefix.Length..]),

            // A record without a request id, or one that lost its prefix, still says a refund was asked for, so it never
            // leads to a second request.
            _ => new TheSslStoreRefundMark(true, null),
        };
    }

    /// <inheritdoc/>
    public Task MarkRefundPendingAsync(string orderId, CancellationToken ct)
    {
        return _store.SetAsync(TheSslStoreStoreKeys.Refund(orderId), RefundPendingValue, ct);
    }

    /// <inheritdoc/>
    public Task SaveRefundAsync(string orderId, string? refundRequestId, CancellationToken ct)
    {
        // The prefix keeps the value from ever being empty when the vendor answered no request id.
        return _store.SetAsync(TheSslStoreStoreKeys.Refund(orderId), RefundPrefix + refundRequestId, ct);
    }

    /// <inheritdoc/>
    public async Task ForgetRefundAsync(string orderId, CancellationToken ct)
    {
        _ = await _store.RemoveAsync(TheSslStoreStoreKeys.Refund(orderId), ct);
    }

    /// <inheritdoc/>
    public async Task<bool> IsRevokeRequestedAsync(string orderId, CancellationToken ct)
    {
        return await _store.GetAsync(TheSslStoreStoreKeys.Revoke(orderId), ct) is not null;
    }

    /// <inheritdoc/>
    public Task SaveRevokeAsync(string orderId, CancellationToken ct)
    {
        return _store.SetAsync(TheSslStoreStoreKeys.Revoke(orderId), MarkValue, ct);
    }

    /// <inheritdoc/>
    public async Task ForgetRevokeAsync(string orderId, CancellationToken ct)
    {
        _ = await _store.RemoveAsync(TheSslStoreStoreKeys.Revoke(orderId), ct);
    }
}
