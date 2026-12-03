using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Application;

/// <summary>
/// Reissue, cancel, revoke and the connection test: each acts only on an order in the right status, and the connection
/// test turns every failure into an answer.
/// </summary>
public sealed class TheSslStoreLifecycleTests
{
    /// <summary>The path of the status of an order.</summary>
    private const string Status = "order/status/";

    /// <summary>The path of a reissue.</summary>
    private const string Reissue = "order/reissue/";

    /// <summary>The path of a revocation request.</summary>
    private const string Revoke = "order/certificaterevokerequest/";

    /// <summary>The path of a refund request.</summary>
    private const string RefundRequest = "order/refundrequest/";

    /// <summary>The path of a refund status.</summary>
    private const string RefundStatus = "order/refundstatus/";

    /// <summary>
    /// Builds a reissue of the sample order.
    /// </summary>
    /// <param name="commonName">The common name of the new CSR.</param>
    /// <returns>The context.</returns>
    private static CertificateReissueContext ReissueOf(string commonName = ProviderHarness.CommonName)
    {
        return new CertificateReissueContext(
            ProviderHarness.Server(),
            new PanelService(42, ProviderHarness.OrderId),
            ProviderHarness.Csr,
            commonName,
            ["example.test", "shop.example.test"],
            new CertificateDcvChoice(CertificateDcvMethod.Http, null));
    }

    /// <summary>
    /// A reissue of an issued order sends the new CSR and names to the order, and answers the order the vendor answered.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_IssuedOrder_SendsTheNewCsrAndAnswersTheOrder()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply(Reissue, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", authFileName: "reissue.txt", authFileContent: "reissue-content"));

        var result = await harness.Provider.ReissueAsync(ReissueOf(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(ProviderHarness.OrderId, result.Value?.ProvisioningRef);
        Assert.Equal(CertificateStatus.Validating, result.Value?.Status);
        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(Reissue)).Body);
        Assert.Equal(ProviderHarness.OrderId, body.RootElement.GetProperty("TheSSLStoreOrderID").GetString());
        Assert.Equal(ProviderHarness.Csr, body.RootElement.GetProperty("CSR").GetString());
        Assert.Equal(new string?[] { "example.test", "shop.example.test" }, body.RootElement.GetProperty("DNSNames").EnumerateArray().Select(name => name.GetString()).ToArray());
        Assert.False(body.RootElement.GetProperty("isWildCard").GetBoolean());
        Assert.True(body.RootElement.GetProperty("FileAuthDVIndicator").GetBoolean());
    }

    /// <summary>
    /// A reissue that the vendor answers under a new order id answers that id, and the plugin then knows it as its own.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_NewOrderId_AnswersAndRemembersTheNewId()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply(Reissue, TheSslStoreSamples.Order("770012", "Pending"))
            .Reply(Status, TheSslStoreSamples.Error());

        var result = await harness.Provider.ReissueAsync(ReissueOf("*.example.test"), CancellationToken.None);
        var status = await harness.Provider.GetStatusAsync(ProviderHarness.On("770012"), CancellationToken.None);

        Assert.Equal("770012", result.Value?.ProvisioningRef);
        Assert.Equal(PanelOperationOutcome.Refused, status.Outcome);
        Assert.Contains("\"isWildCard\":true", harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(Reissue)).Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A reissue of an order that is not issued is refused with NotIssuedYet and sends no reissue.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_PendingOrder_IsRefusedNotIssuedYet()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        var result = await harness.Provider.ReissueAsync(ReissueOf(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.NotIssuedYet, result.Reason);
        Assert.Equal(0, harness.Calls(Reissue));
    }

    /// <summary>
    /// A cancel of an issued certificate is refused, so the host decides whether to revoke; no refund is asked for.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_IssuedOrder_IsRefusedWithoutARefundRequest()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"));

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(0, harness.Calls(RefundRequest));
    }

    /// <summary>
    /// A cancel of an order the vendor already cancelled or refunded is already applied.
    /// </summary>
    /// <param name="word">The status word.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData("Cancelled")]
    [InlineData("Refunded")]
    [InlineData("Rejected")]
    public async Task Cancel_EndedOrder_IsAlreadyApplied(string word)
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, word));

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, harness.Calls(RefundRequest));
    }

    /// <summary>
    /// A refund the vendor approves at once is a cancel that succeeded, and the request carries the host's reason.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_RefundApproved_Succeeds()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply(RefundRequest, TheSslStoreSamples.Refund("R-2002", approved: true));

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(RefundRequest)).Body);
        Assert.Equal("service terminated", body.RootElement.GetProperty("RefundReason").GetString());
        Assert.Equal(ProviderHarness.OrderId, body.RootElement.GetProperty("TheSSLStoreOrderID").GetString());
    }

    /// <summary>
    /// A revoke of an order that is not issued is refused with NotIssuedYet and sends no revocation.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_PendingOrder_IsRefusedNotIssuedYet()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        var result = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.NotIssuedYet, result.Reason);
        Assert.Equal(0, harness.Calls(Revoke));
    }

    /// <summary>
    /// A revoke of a revoked certificate is already applied and sends nothing more.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_RevokedOrder_IsAlreadyApplied()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Revoked"));

        var result = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, harness.Calls(Revoke));
    }

    /// <summary>
    /// A revocation the vendor refuses is refused with Other, without the vendor's text.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_VendorRefusal_IsRefused()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply(Revoke, TheSslStoreSamples.Error());

        var result = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.DoesNotContain(TheSslStoreSamples.VendorSentence, harness.LoggedText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The refund mark is in the plugin store before the request leaves, so a lost answer leaves it behind.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_LostRefundAnswer_LeavesThePendingMark()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path(RefundRequest));

        await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None));

        Assert.Equal("pending", await harness.Store.GetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), CancellationToken.None));
    }

    /// <summary>
    /// A retry that finds a pending refund mark asks the refund status first and adopts the request the vendor holds, without
    /// sending a second refund request.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_PendingMarkAndVendorHoldsTheRefund_AdoptsItWithoutRequesting()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply(RefundStatus, TheSslStoreSamples.Refund("R-3003", approved: false));
        await harness.Store.SetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), "pending", CancellationToken.None);

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Equal(0, harness.Calls(RefundRequest));
        Assert.Equal("requested:R-3003", await harness.Store.GetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), CancellationToken.None));
    }

    /// <summary>
    /// A retry that finds a pending refund mark and a vendor that holds no refund request sends the request once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_PendingMarkAndNoRefundHeld_RequestsOnce()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply(RefundStatus, TheSslStoreSamples.Error())
            .Reply(RefundRequest, TheSslStoreSamples.Refund("R-4004", approved: false));
        await harness.Store.SetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), "pending", CancellationToken.None);

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Equal(1, harness.Calls(RefundStatus));
        Assert.Equal(1, harness.Calls(RefundRequest));
        Assert.Equal("requested:R-4004", await harness.Store.GetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), CancellationToken.None));
    }

    /// <summary>
    /// A refund request the vendor refuses clears the mark, so a later cancel may ask again.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Cancel_RefundRefused_ClearsTheMark()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply(RefundRequest, TheSslStoreSamples.Error());

        var result = await harness.Provider.CancelAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Null(await harness.Store.GetAsync(TheSslStoreStoreKeys.Refund(ProviderHarness.OrderId), CancellationToken.None));
        Assert.DoesNotContain(TheSslStoreSamples.VendorSentence, harness.LoggedText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The revocation mark is in the plugin store before the request leaves, so after a lost answer the retry reads the
    /// status word and answers pending without sending the revocation again.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_LostAnswer_RetryReconcilesWithoutResending()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"));
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path(Revoke));

        await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None));
        var retried = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);
        harness.Stub.Clear(HttpMethod.Post, ProviderHarness.Path(Status))
            .Reply(HttpMethod.Post, ProviderHarness.Path(Status), HttpStatusCode.OK, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Revoked"));
        var settled = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, retried.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, settled.Outcome);
        Assert.Equal(1, harness.Calls(Revoke));
    }

    /// <summary>
    /// A revocation the vendor refuses clears the mark, so a later revoke may ask again.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Revoke_VendorRefusal_ClearsTheMark()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply(Revoke, TheSslStoreSamples.Error())
            .Reply(Revoke, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"));

        var refused = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);
        var retried = await harness.Provider.RevokeAsync(ProviderHarness.Action(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, refused.Outcome);
        Assert.Equal(PanelOperationOutcome.Pending, retried.Outcome);
        Assert.Equal(2, harness.Calls(Revoke));
    }

    /// <summary>
    /// The connection test answers connected for an accepted product query.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_AcceptedQuery_IsConnected()
    {
        var harness = new ProviderHarness().Reply("product/query/", TheSslStoreSamples.DomainValidatedProducts());

        var result = await harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
    }

    /// <summary>
    /// The connection test answers authentication failed for a refused product query.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_RefusedQuery_IsAuthenticationFailed()
    {
        var harness = new ProviderHarness().Reply("product/query/", "[" + TheSslStoreSamples.Error() + "]");

        var result = await harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>
    /// The connection test answers unreachable when the vendor cannot be reached, and never throws.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_Unreachable_IsUnreachable()
    {
        var harness = new ProviderHarness();
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path("product/query/"));

        var result = await harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>
    /// A server record without a partner code or an auth token is not configured, and nothing is sent.
    /// </summary>
    /// <param name="partnerCode">The partner code of the record.</param>
    /// <param name="authToken">The auth token of the record.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData(null, ProviderHarness.AuthToken)]
    [InlineData(ProviderHarness.PartnerCode, null)]
    [InlineData(ProviderHarness.PartnerCode, "token with space")]
    public async Task TestConnection_MissingCredentials_IsNotConfigured(string? partnerCode, string? authToken)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.TestServerConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server(partnerCode, authToken)), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A currency setting that is not an ISO code lists the catalogue without costs rather than with a wrong currency.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ListProducts_InvalidCurrency_ListsWithoutCosts()
    {
        var harness = new ProviderHarness(new Dictionary<string, string?> { ["currency"] = "dollars" })
            .Reply("product/query/", TheSslStoreSamples.DomainValidatedProducts());

        var result = await harness.Provider.ListProductsAsync(new CertificateCatalogContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.All(result.Value ?? [], product => Assert.Null(product.Cost));
        Assert.All(result.Value ?? [], product => Assert.Null(product.Currency));
    }

    /// <summary>
    /// A configured currency is the currency of every cost.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ListProducts_ConfiguredCurrency_IsTheCurrencyOfEveryCost()
    {
        var harness = new ProviderHarness(new Dictionary<string, string?> { ["currency"] = "EUR" })
            .Reply("product/query/", TheSslStoreSamples.DomainValidatedProducts());

        var result = await harness.Provider.ListProductsAsync(new CertificateCatalogContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.All(result.Value ?? [], product => Assert.Equal("EUR", product.Currency));
    }

    /// <summary>
    /// A reissue whose CSR carries a private key is refused with CsrInvalid before any request leaves, so the key never reaches the vendor.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_CsrWithAPrivateKey_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();
        var context = ReissueOf() with { CsrPem = ProviderHarness.Csr + "\n" + TestCertificates.PrivateKeyPem() };

        var result = await harness.Provider.ReissueAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.CsrInvalid, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A reissue with DNS TXT validation, which the vendor's reissue request cannot ask for, is refused before any request leaves.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_DnsTxtValidation_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();
        var context = ReissueOf() with { Dcv = new CertificateDcvChoice(CertificateDcvMethod.DnsTxt, null) };

        var result = await harness.Provider.ReissueAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.DcvMethodNotAllowed, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A reissue with e-mail validation sends the approver chosen for the common name as the reissue e-mail.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reissue_EmailApproverPerName_SendsTheApproverOfTheCommonName()
    {
        const string approver = "hostmaster@www.example.test";
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active"))
            .Reply(Reissue, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var context = ReissueOf() with
        {
            Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, null)
            {
                ApproverEmails = new Dictionary<string, string> { [ProviderHarness.CommonName] = approver },
            },
        };

        await harness.Provider.ReissueAsync(context, CancellationToken.None);

        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(Reissue)).Body);
        Assert.Equal(approver, body.RootElement.GetProperty("ReissueEmail").GetString());
    }
}
