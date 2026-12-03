namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

/// <summary>
/// The paths of the calls, below <see cref="TheSslStoreHosts.BasePath"/>, each one as the vendor's own white label store
/// sends it (TheSSLStore-Reseller/TheSSLStore-White-Label, <c>RestAPIModels/Services/OrderService.cs</c>). Every call is a
/// <c>POST</c> with a JSON body. The paths that no vendor-owned source shows are in <see cref="TheSslStoreUnverifiedWire"/>.
/// </summary>
public static class TheSslStorePaths
{
    /// <summary>The product and price query.</summary>
    public const string ProductQuery = "product/query/";

    /// <summary>The status of one order.</summary>
    public const string OrderStatus = "order/status/";

    /// <summary>The download of an issued certificate, as separate files.</summary>
    public const string OrderDownload = "order/download/";

    /// <summary>The reissue of an order.</summary>
    public const string OrderReissue = "order/reissue/";

    /// <summary>The refund request of an order, which cancels it.</summary>
    public const string RefundRequest = "order/refundrequest/";

    /// <summary>The status of a refund request.</summary>
    public const string RefundStatus = "order/refundstatus/";
}
