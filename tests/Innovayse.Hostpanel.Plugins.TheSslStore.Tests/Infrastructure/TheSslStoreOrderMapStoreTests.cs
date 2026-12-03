using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Storage;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Infrastructure;

/// <summary>
/// The order map in the plugin store: the stages round trip, a value it cannot read counts as an order that may exist, and
/// refund and revocation records are remembered.
/// </summary>
public sealed class TheSslStoreOrderMapStoreTests
{
    /// <summary>
    /// A reference goes from unknown to placing to placed with its order id, and the placed id is a known order.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Entry_PlacingThenPlaced_RoundTrips()
    {
        var map = new TheSslStoreOrderMapStore(new InMemoryPluginStore());

        Assert.Null(await map.FindAsync("svc-1", CancellationToken.None));
        await map.MarkPlacingAsync("svc-1", CancellationToken.None);
        Assert.Equal(new TheSslStoreOrderEntry(TheSslStoreOrderStage.Placing, null), await map.FindAsync("svc-1", CancellationToken.None));
        await map.MarkPlacedAsync("svc-1", "770011", CancellationToken.None);

        Assert.Equal(new TheSslStoreOrderEntry(TheSslStoreOrderStage.Placed, "770011"), await map.FindAsync("svc-1", CancellationToken.None));
        Assert.True(await map.IsKnownOrderAsync("770011", CancellationToken.None));
        Assert.False(await map.IsKnownOrderAsync("770012", CancellationToken.None));
    }

    /// <summary>
    /// A value the map cannot read is treated as placing, so an order is never bought again because of it.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Entry_UnreadableValue_IsPlacing()
    {
        var store = new InMemoryPluginStore();
        await store.SetAsync(TheSslStoreStoreKeys.Service("svc-1"), "Placed:", CancellationToken.None);
        var map = new TheSslStoreOrderMapStore(store);

        Assert.Equal(TheSslStoreOrderStage.Placing, (await map.FindAsync("svc-1", CancellationToken.None))?.Stage);
    }

    /// <summary>
    /// A forgotten reference is unknown again.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Forget_PlacingReference_IsUnknown()
    {
        var map = new TheSslStoreOrderMapStore(new InMemoryPluginStore());
        await map.MarkPlacingAsync("svc-1", CancellationToken.None);

        await map.ForgetAsync("svc-1", CancellationToken.None);

        Assert.Null(await map.FindAsync("svc-1", CancellationToken.None));
    }

    /// <summary>
    /// A refund request is remembered with its id, or without one when the vendor answered none, and a revocation
    /// request is remembered.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Requests_Saved_AreRemembered()
    {
        var map = new TheSslStoreOrderMapStore(new InMemoryPluginStore());

        Assert.Null(await map.FindRefundAsync("1", CancellationToken.None));
        await map.SaveRefundAsync("1", "R-1", CancellationToken.None);
        await map.SaveRefundAsync("2", null, CancellationToken.None);
        Assert.False(await map.IsRevokeRequestedAsync("1", CancellationToken.None));
        await map.SaveRevokeAsync("1", CancellationToken.None);

        Assert.Equal(new TheSslStoreRefundMark(true, "R-1"), await map.FindRefundAsync("1", CancellationToken.None));
        Assert.Equal(new TheSslStoreRefundMark(true, null), await map.FindRefundAsync("2", CancellationToken.None));
        Assert.True(await map.IsRevokeRequestedAsync("1", CancellationToken.None));
    }

    /// <summary>
    /// A refund mark written before the request is unconfirmed, and a refused refund or revocation is forgotten.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Marks_PendingThenForgotten_AreReadAndRemoved()
    {
        var map = new TheSslStoreOrderMapStore(new InMemoryPluginStore());

        await map.MarkRefundPendingAsync("1", CancellationToken.None);
        await map.SaveRevokeAsync("1", CancellationToken.None);
        Assert.Equal(new TheSslStoreRefundMark(false, null), await map.FindRefundAsync("1", CancellationToken.None));

        await map.ForgetRefundAsync("1", CancellationToken.None);
        await map.ForgetRevokeAsync("1", CancellationToken.None);

        Assert.Null(await map.FindRefundAsync("1", CancellationToken.None));
        Assert.False(await map.IsRevokeRequestedAsync("1", CancellationToken.None));
    }
}
