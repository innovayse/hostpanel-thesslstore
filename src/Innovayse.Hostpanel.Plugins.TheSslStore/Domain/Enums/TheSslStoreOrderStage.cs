namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

/// <summary>
/// How far the plugin got with placing the order of one service reference, as its plugin store records it. The values start
/// at 1; the store keeps them by name, so they are never renamed.
/// </summary>
public enum TheSslStoreOrderStage
{
    /// <summary>The order request is being sent, or was sent and its answer was lost: the vendor may or may not hold the order.</summary>
    Placing = 1,

    /// <summary>The vendor accepted the order and answered its id.</summary>
    Placed = 2,
}
