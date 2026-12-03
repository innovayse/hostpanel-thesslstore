using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>What the plugin store records for one service reference: how far the order got, and the vendor's order id once known.</summary>
/// <param name="Stage">How far the order got.</param>
/// <param name="OrderId">The vendor's order id; set exactly when <paramref name="Stage"/> is <see cref="TheSslStoreOrderStage.Placed"/>.</param>
public sealed record TheSslStoreOrderEntry(TheSslStoreOrderStage Stage, string? OrderId);
