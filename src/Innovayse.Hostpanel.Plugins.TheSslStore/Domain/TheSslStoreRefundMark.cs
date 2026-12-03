namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// What the plugin store records about the refund request of one order. The mark is written before the request is sent, so
/// a crash between the request and its answer leaves a mark that is not <see cref="IsConfirmed"/>: the vendor may or may not
/// hold the request, and the plugin asks the refund status before it sends anything again.
/// </summary>
/// <param name="IsConfirmed">Whether the vendor answered the request; <see langword="false"/> while its outcome is unknown.</param>
/// <param name="RefundRequestId">The vendor's request id, or <see langword="null"/> when it answered none or has not answered.</param>
public sealed record TheSslStoreRefundMark(bool IsConfirmed, string? RefundRequestId);
