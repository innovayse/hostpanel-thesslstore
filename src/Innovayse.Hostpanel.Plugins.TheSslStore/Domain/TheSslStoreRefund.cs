namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>A refund request of an order, as the refund request and refund status calls answer it.</summary>
/// <param name="RefundRequestId">The vendor's id of the request (<c>RefundRequestID</c>), or <see langword="null"/> when the answer has none.</param>
/// <param name="IsApproved">Whether the vendor approved the refund (<c>isRefundApproved</c>).</param>
public sealed record TheSslStoreRefund(string? RefundRequestId, bool IsApproved);
