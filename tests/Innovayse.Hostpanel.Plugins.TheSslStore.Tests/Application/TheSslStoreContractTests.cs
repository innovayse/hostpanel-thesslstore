using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Application;

/// <summary>
/// The promises of <see cref="IProvisioningCertificatePlugin"/> the compiler cannot see, checked with the SDK's own
/// <see cref="CertificateContract"/> against the stub partner API.
/// </summary>
public sealed class TheSslStoreContractTests
{
    /// <summary>The path of a new order.</summary>
    private const string NewOrder = "order/neworder/";

    /// <summary>The path of the status of an order.</summary>
    private const string Status = "order/status/";

    /// <summary>
    /// The catalogue of the three validation types is well formed, lists each code once with the level of the filter that
    /// listed it first, and carries the cost of the shortest term in the default currency.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task ListProducts_ThreeValidationTypes_IsWellFormed()
    {
        var harness = new ProviderHarness()
            .Reply("product/query/", TheSslStoreSamples.DomainValidatedProducts())
            .Reply("product/query/", TheSslStoreSamples.OrganizationValidatedProducts())
            .Reply("product/query/", TheSslStoreSamples.ExtendedValidationProducts());

        var products = await CertificateContract.AssertCatalogIsWellFormedAsync(harness.Provider, new CertificateCatalogContext(ProviderHarness.Server()));

        Assert.Equal(["sample-dv", "sample-dv-wildcard", "sample-dv-san", "sample-ov", "sample-ev"], products.Select(product => product.Id).ToArray());
        var single = products.Single(product => product.Id == "sample-dv");
        Assert.Equal(CertificateValidationLevel.Domain, single.ValidationLevel);
        Assert.Equal(CertificateCoverage.Single, single.Coverage);
        Assert.Equal(0, single.MaxSans);
        Assert.Equal([12, 24], single.TermsMonths.ToArray());
        Assert.Equal(12.50m, single.Cost);
        Assert.Equal("USD", single.Currency);
        Assert.Equal(CertificateCoverage.Wildcard, products.Single(product => product.Id == "sample-dv-wildcard").Coverage);
        Assert.Equal(CertificateCoverage.MultiDomain, products.Single(product => product.Id == "sample-dv-san").Coverage);
        Assert.Equal(CertificateValidationLevel.Organization, products.Single(product => product.Id == "sample-ov").ValidationLevel);
        Assert.Equal(CertificateValidationLevel.Extended, products.Single(product => product.Id == "sample-ev").ValidationLevel);
    }

    /// <summary>
    /// A repeated order with the same service reference buys once and answers the same order id every time.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Order_Repeated_IsIdempotent()
    {
        var harness = new ProviderHarness()
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference, ProviderHarness.ApproverEmail))
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference, ProviderHarness.ApproverEmail));

        var first = await CertificateContract.AssertOrderIsIdempotentAsync(harness.Provider, ProviderHarness.Order());

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(ProviderHarness.OrderId, first.Value?.ProvisioningRef);
        Assert.Equal(1, harness.Calls(NewOrder));
    }

    /// <summary>
    /// The order is found again by its service reference, which is what lets the host recover from a lost answer.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task FindOrder_AfterOrder_FindsTheSameOrder()
    {
        var harness = new ProviderHarness()
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference))
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference));

        await CertificateContract.AssertOrderIsFoundByServiceReferenceAsync(harness.Provider, ProviderHarness.Order());
    }

    /// <summary>
    /// A repeated renewal buys once, as a renewal of the previous order.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Renew_Repeated_IsIdempotentAndLinksThePreviousOrder()
    {
        var harness = new ProviderHarness()
            .Reply(NewOrder, TheSslStoreSamples.Order("770099", "Pending", "svc-renewal"))
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(Status, TheSslStoreSamples.Order("770099", "Pending", "svc-renewal"));
        var renewal = new CertificateRenewContext(ProviderHarness.Order(reference: "svc-renewal"), ProviderHarness.OrderId);

        var first = await CertificateContract.AssertRenewIsIdempotentAsync(harness.Provider, renewal);

        Assert.Equal("770099", first.Value?.ProvisioningRef);
        Assert.Equal(1, harness.Calls(NewOrder));
        var body = harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder)).Body;
        Assert.Contains("\"isRenewalOrder\":true", body, StringComparison.Ordinal);
        Assert.Contains("\"RelatedTheSSLStoreOrderID\":\"" + ProviderHarness.OrderId + "\"", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// An unknown service reference and an order the plugin never placed are not found by the find, the status, the
    /// download and the cancel, and nothing throws.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task UnknownOrder_EveryRead_IsNotFound()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error());

        await CertificateContract.AssertUnknownOrderIsNotFoundAsync(
            harness.Provider,
            ProviderHarness.Server(),
            "svc-never-ordered",
            new PanelService(42, "999999"));
    }

    /// <summary>
    /// A repeated cancel of an order that is not issued asks for the refund once and answers pending until it is decided.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Cancel_Repeated_AsksForTheRefundOnce()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply("order/refundrequest/", TheSslStoreSamples.Refund("R-1001", approved: false))
            .Reply("order/refundstatus/", TheSslStoreSamples.Refund("R-1001", approved: false));

        var first = await CertificateContract.AssertCancelIsIdempotentAsync(harness.Provider, ProviderHarness.Action());

        Assert.Equal(PanelOperationOutcome.Pending, first.Outcome);
        Assert.Equal(1, harness.Calls("order/refundrequest/"));
        Assert.Contains("\"RefundRequestID\":\"R-1001\"", harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("order/refundstatus/")).Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Revoke matches the manifest, which declares it: a repeated revoke of an issued certificate asks once and answers
    /// pending until the status says revoked.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Revoke_Repeated_MatchesTheManifestAndAsksOnce()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply("order/certificaterevokerequest/", TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"));
        var revokeDeclared = PluginManifestTests.DeclaresRevoke();

        await CertificateContract.AssertRevokeMatchesCapabilityAsync(harness.Provider, ProviderHarness.Action(), revokeDeclared);

        Assert.True(revokeDeclared);
        Assert.Equal(1, harness.Calls("order/certificaterevokerequest/"));
    }

    /// <summary>
    /// The download of an issued order answers the leaf, the intermediate as the chain without the root, the serial and the
    /// validity, and no private key even when a file holds one.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Download_IssuedOrder_IsWellFormedWithoutAPrivateKey()
    {
        var chain = TestCertificates.Create(ProviderHarness.Now);
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply("order/download/", TheSslStoreSamples.Download(chain.RootPem, chain.LeafPem + "\n" + TestCertificates.PrivateKeyPem(), chain.IntermediatePem));

        var certificate = await CertificateContract.AssertDownloadIsWellFormedAsync(harness.Provider, ProviderHarness.On());

        Assert.Equal(chain.LeafPem.Trim(), certificate.CertificatePem.Trim());
        Assert.Equal(chain.IntermediatePem.Trim(), certificate.ChainPem.Trim());
        Assert.Equal(chain.LeafSerial, certificate.SerialNumber);
        Assert.Equal(chain.NotBefore, certificate.NotBefore);
        Assert.Equal(chain.NotAfter, certificate.NotAfter);
    }

    /// <summary>
    /// The download of an order that is not issued is refused with NotIssuedYet and never asks for the files.
    /// </summary>
    /// <returns>A task that completes when the check passed.</returns>
    [Fact]
    public async Task Download_PendingOrder_IsRefusedNotIssuedYet()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        await CertificateContract.AssertDownloadBeforeIssueIsRefusedAsync(harness.Provider, ProviderHarness.On());

        Assert.Equal(0, harness.Calls("order/download/"));
    }

    /// <summary>
    /// The printed form of an order, a reissue and a renewal hides the CSR, the approver address and the organization
    /// contact.
    /// </summary>
    [Fact]
    public void Contexts_Printed_HidePersonalData()
    {
        CertificateContract.AssertContextsHidePersonalData(ProviderHarness.Order(organization: ProviderHarness.Organization()));
    }
}
