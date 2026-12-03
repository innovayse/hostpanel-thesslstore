using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Application;

/// <summary>
/// Placing an order and reading its status: where the credentials travel, how a refusal and a lost answer are handled so a
/// certificate is never bought twice, and how the validation steps are shown.
/// </summary>
public sealed class TheSslStoreOrderTests
{
    /// <summary>The path of a new order.</summary>
    private const string NewOrder = "order/neworder/";

    /// <summary>The path of the status of an order.</summary>
    private const string Status = "order/status/";

    /// <summary>
    /// An order goes to the sandbox host whatever the server record names, carries the credentials only in the
    /// <c>AuthRequest</c> member of the body, and sends the service reference as the <c>CustomOrderID</c>.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_Default_SendsCredentialsOnlyInTheBodyToTheSandbox()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        var result = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(2, harness.Stub.Requests.Count);
        Assert.Equal(new Uri("https://sandbox-api.thesslstore.com/rest/order/status/"), harness.Stub.Requests[0].Address);
        var request = harness.Stub.Requests[1];
        Assert.Equal(new Uri("https://sandbox-api.thesslstore.com/rest/order/neworder/"), request.Address);
        Assert.DoesNotContain("Authorization", request.Headers.Keys);
        Assert.DoesNotContain(ProviderHarness.AuthToken, request.Address.ToString(), StringComparison.Ordinal);
        using var body = JsonDocument.Parse(request.Body);
        var auth = body.RootElement.GetProperty("AuthRequest");
        Assert.Equal(ProviderHarness.PartnerCode, auth.GetProperty("PartnerCode").GetString());
        Assert.Equal(ProviderHarness.AuthToken, auth.GetProperty("AuthToken").GetString());
        Assert.Equal(ProviderHarness.ServiceReference, body.RootElement.GetProperty("CustomOrderID").GetString());
        Assert.Equal("sample-dv", body.RootElement.GetProperty("ProductCode").GetString());
        Assert.Equal(12, body.RootElement.GetProperty("ValidityPeriod").GetInt32());
        Assert.Equal(ProviderHarness.ApproverEmail, body.RootElement.GetProperty("ApproverEmail").GetString());
        Assert.False(body.RootElement.GetProperty("FileAuthDVIndicator").GetBoolean());
    }

    /// <summary>
    /// The live mode sends to the live host, and an HTTP validation order asks for file validation without an approver.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_LiveModeWithHttpValidation_GoesToTheLiveHost()
    {
        var harness = new ProviderHarness(new Dictionary<string, string?> { ["mode"] = "live" })
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        await harness.Provider.OrderAsync(ProviderHarness.Order(CertificateDcvMethod.Http), CancellationToken.None);

        var request = harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder));
        Assert.Equal("api.thesslstore.com", request.Address.Host);
        using var body = JsonDocument.Parse(request.Body);
        Assert.True(body.RootElement.GetProperty("FileAuthDVIndicator").GetBoolean());
        Assert.False(body.RootElement.TryGetProperty("ApproverEmail", out _));
    }

    /// <summary>
    /// A mode setting that is neither word sends nothing and refuses with AccessDenied.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_UnknownMode_SendsNothing()
    {
        var harness = new ProviderHarness(new Dictionary<string, string?> { ["mode"] = "production" });

        var result = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A refusal of the vendor answers Other without the vendor's text, and frees the reference so a later attempt orders.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_VendorRefusal_IsRefusedAndTheReferenceIsFreed()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(NewOrder, TheSslStoreSamples.Error())
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        var refused = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);
        var retried = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, refused.Outcome);
        Assert.Equal(PanelRefusalReason.Other, refused.Reason);
        Assert.Equal(PanelOperationOutcome.Succeeded, retried.Outcome);
        Assert.Equal(2, harness.Calls(NewOrder));
        Assert.DoesNotContain(TheSslStoreSamples.VendorSentence, harness.LoggedText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// When the answer of an order is lost and the vendor answers no order under the reference, the retry answers pending
    /// and never sends the order a second time.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_LostAnswerAndNoOrderFound_NeverOrdersTwice()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error());
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path(NewOrder));

        var lost = await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None));
        var retried = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);
        var found = await harness.Provider.FindOrderAsync(new CertificateFindContext(ProviderHarness.Server(), ProviderHarness.ServiceReference), CancellationToken.None);

        Assert.DoesNotContain("example.test", lost.Message, StringComparison.Ordinal);
        Assert.Equal(PanelOperationOutcome.Pending, retried.Outcome);
        Assert.Null(retried.Value);
        Assert.Equal(PanelOperationOutcome.NotFound, found.Outcome);
        Assert.Equal(1, harness.Calls(NewOrder));
        using var lookup = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(Status)).Body);
        Assert.Equal(ProviderHarness.ServiceReference, lookup.RootElement.GetProperty("CustomOrderID").GetString());
    }

    /// <summary>
    /// When the answer of an order is lost and the vendor holds the order under the reference, the retry answers it as
    /// already applied, and later repeats need no lookup.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_LostAnswerAndOrderFound_AnswersTheEarlierOrder()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference));
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path(NewOrder));

        await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None));
        var retried = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retried.Outcome);
        Assert.Equal(ProviderHarness.OrderId, retried.Value?.ProvisioningRef);
        Assert.Equal(1, harness.Calls(NewOrder));
    }

    /// <summary>
    /// When the plugin store has lost the record of an earlier order, the vendor's order under the same CustomOrderID is
    /// adopted as already applied and remembered, and no new order is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_StoreLostTheRecordAndVendorHoldsTheOrder_AdoptsItWithoutOrdering()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", ProviderHarness.ServiceReference));

        var result = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);
        var repeated = await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(ProviderHarness.OrderId, result.Value?.ProvisioningRef);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeated.Outcome);
        Assert.Equal(0, harness.Calls(NewOrder));
        using var lookup = JsonDocument.Parse(harness.Stub.Requests[0].Body);
        Assert.Equal(ProviderHarness.ServiceReference, lookup.RootElement.GetProperty("CustomOrderID").GetString());
        Assert.NotNull(await harness.Store.GetAsync(TheSslStoreStoreKeys.Service(ProviderHarness.ServiceReference), CancellationToken.None));
    }

    /// <summary>
    /// When the lookup by CustomOrderID ends with an unknown outcome, the error is thrown and no order is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_LookupBeforeOrderingFails_IsThrownWithoutOrdering()
    {
        var harness = new ProviderHarness();
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path(Status), HttpStatusCode.BadGateway, "bad gateway");

        await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None));

        Assert.Equal(0, harness.Calls(NewOrder));
        Assert.Null(await harness.Store.GetAsync(TheSslStoreStoreKeys.Service(ProviderHarness.ServiceReference), CancellationToken.None));
    }

    /// <summary>
    /// The CustomOrderID is the host's service reference itself, so every attempt of one host order looks up and sends the
    /// same reference.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_CustomOrderId_IsTheServiceReferenceOnLookupAndOrder()
    {
        var harness = new ProviderHarness()
            .Reply(Status, TheSslStoreSamples.Error())
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));

        await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        Assert.All(harness.Stub.Requests, request =>
        {
            using var body = JsonDocument.Parse(request.Body);
            Assert.Equal(ProviderHarness.ServiceReference, body.RootElement.GetProperty("CustomOrderID").GetString());
        });
    }

    /// <summary>
    /// A server error of the vendor is thrown, so the host keeps the service pending and never sees it issued.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_ServerError_IsThrown()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error());
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path(NewOrder), HttpStatusCode.InternalServerError, TheSslStoreSamples.VendorSentence);

        var error = await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None));

        Assert.DoesNotContain(TheSslStoreSamples.VendorSentence, error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A CSR that carries a private key is refused before anything is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_CsrWithAPrivateKey_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.OrderAsync(ProviderHarness.Order(csr: ProviderHarness.Csr + "\n" + TestCertificates.PrivateKeyPem()), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.CsrInvalid, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// E-mail validation without an approver address is refused before anything is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_EmailWithoutApprover_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();
        var order = ProviderHarness.Order() with { Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, null) };

        var result = await harness.Provider.OrderAsync(order, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.DcvMethodNotAllowed, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A pending order with e-mail validation shows one pending step with the approver address.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_PendingEmailValidation_ShowsTheApproverStep()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", approverEmail: ProviderHarness.ApproverEmail));

        var result = await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);

        Assert.Equal(CertificateStatus.Validating, result.Value?.Status);
        var step = Assert.Single(result.Value?.ValidationSteps ?? []);
        Assert.Equal(CertificateDcvMethod.Email, step.Method);
        Assert.Equal(ProviderHarness.ApproverEmail, step.ApproverEmail);
        Assert.Equal(CertificateValidationStepStatus.Pending, step.Status);
    }

    /// <summary>
    /// A pending order with HTTP validation shows one step per name, with the file address and content.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_PendingHttpValidation_ShowsTheFileOfEveryName()
    {
        var harness = new ProviderHarness().Reply(
            Status,
            TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending", authFileName: "sample.txt", authFileContent: "sample-token-content", dnsNames: "example.test"));

        var result = await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);

        var steps = result.Value?.ValidationSteps ?? [];
        Assert.Equal(2, steps.Count);
        Assert.All(steps, step => Assert.Equal(CertificateDcvMethod.Http, step.Method));
        Assert.Equal("http://www.example.test/.well-known/pki-validation/sample.txt", steps[0].HttpUrl);
        Assert.Equal("http://example.test/.well-known/pki-validation/sample.txt", steps[1].HttpUrl);
        Assert.All(steps, step => Assert.Equal("sample-token-content", step.HttpContent));
    }

    /// <summary>
    /// An issued order reads as issued with its steps passed.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_ActiveOrder_IsIssued()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Active", approverEmail: ProviderHarness.ApproverEmail));

        var result = await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);

        Assert.Equal(CertificateStatus.Issued, result.Value?.Status);
        Assert.All(result.Value?.ValidationSteps ?? [], step => Assert.Equal(CertificateValidationStepStatus.Passed, step.Status));
    }

    /// <summary>
    /// A status word the plugin does not know reads as pending, never as issued.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_UnknownWord_IsPendingNeverIssued()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Enrolled"));

        var result = await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);

        Assert.Equal(CertificateStatus.Pending, result.Value?.Status);
    }

    /// <summary>
    /// A vendor that cannot be reached is thrown, never reported as a status.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_Unreachable_IsThrown()
    {
        var harness = new ProviderHarness();
        harness.Stub.Drop(HttpMethod.Post, ProviderHarness.Path(Status));

        await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None));
    }

    /// <summary>
    /// A refusal for an order the plugin placed is a refusal, not a missing order.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task GetStatus_RefusalForAPlacedOrder_IsRefused()
    {
        var harness = new ProviderHarness()
            .Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"))
            .Reply(Status, TheSslStoreSamples.Error());
        await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);

        var result = await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
    }

    /// <summary>
    /// Neither the partner code, the auth token, the CSR nor the approver address reaches a log line, and an exception names
    /// none of them.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_AnyOutcome_LogsNoSecretAndNoPersonalData()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Error());
        await harness.Provider.OrderAsync(ProviderHarness.Order(), CancellationToken.None);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path(Status), HttpStatusCode.BadGateway, "bad gateway");
        // The stub answers queued replies in order and repeats only the last one: read the vendor error first so the next call meets the 502.
        await harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None);
        var error = await Assert.ThrowsAsync<TheSslStoreApiException>(() => harness.Provider.GetStatusAsync(ProviderHarness.On(), CancellationToken.None));

        var written = harness.LoggedText() + "\n" + error.Message;
        Assert.DoesNotContain(ProviderHarness.PartnerCode, written, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.AuthToken, written, StringComparison.Ordinal);
        Assert.DoesNotContain("MIICsampleCsrBody", written, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.ApproverEmail, written, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.ServiceReference, written, StringComparison.Ordinal);
    }

    /// <summary>
    /// An organization order with the given and the family name sends them as the first and the last name of the contacts,
    /// whatever the one contact name holds.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_GivenAndFamilyName_AreSentAsTheContactNames()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var organization = ProviderHarness.Organization() with { GivenName = " Anna Maria ", FamilyName = "van Sample" };

        await harness.Provider.OrderAsync(ProviderHarness.Order(organization: organization), CancellationToken.None);

        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder)).Body);
        foreach (var member in new[] { "AdminContact", "TechnicalContact" })
        {
            var contact = body.RootElement.GetProperty(member);
            Assert.Equal("Anna Maria", contact.GetProperty("FirstName").GetString());
            Assert.Equal("van Sample", contact.GetProperty("LastName").GetString());
        }
    }

    /// <summary>
    /// Without both the given and the family name, the one contact name is split at its first space.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_OnlyGivenName_SplitsTheContactName()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var organization = ProviderHarness.Organization() with { GivenName = "Anna" };

        await harness.Provider.OrderAsync(ProviderHarness.Order(organization: organization), CancellationToken.None);

        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder)).Body);
        var contact = body.RootElement.GetProperty("AdminContact");
        Assert.Equal("Sam", contact.GetProperty("FirstName").GetString());
        Assert.Equal("Sample", contact.GetProperty("LastName").GetString());
    }

    /// <summary>
    /// The division of an organization is never sent: the vendor's request models have no such member, and the Baseline
    /// Requirements forbid the OU attribute in publicly-trusted TLS certificates (Ballot SC47).
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_OrganizationDivision_IsNotSent()
    {
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var organization = ProviderHarness.Organization() with { OrganizationDivision = "Platform Engineering" };

        await harness.Provider.OrderAsync(ProviderHarness.Order(organization: organization), CancellationToken.None);

        var sent = harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder)).Body;
        using var body = JsonDocument.Parse(sent);
        Assert.False(body.RootElement.GetProperty("OrganisationInfo").TryGetProperty("Division", out _));
        Assert.DoesNotContain("Platform Engineering", sent, StringComparison.Ordinal);
    }

    /// <summary>
    /// DNS TXT validation, which no vendor source shows a request can ask for, is refused before anything is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_DnsTxtValidation_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.OrderAsync(ProviderHarness.Order(CertificateDcvMethod.DnsTxt), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.DcvMethodNotAllowed, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// The vendor takes one approver per order, so e-mail validation with an approver per name sends the approver chosen for
    /// the common name and no other.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_ApproverPerName_SendsTheApproverOfTheCommonName()
    {
        const string commonNameApprover = "hostmaster@www.example.test";
        const string sanApprover = "webmaster@example.test";
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var order = ProviderHarness.Order() with
        {
            Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, ProviderHarness.ApproverEmail)
            {
                ApproverEmails = new Dictionary<string, string>
                {
                    [ProviderHarness.CommonName] = commonNameApprover,
                    ["example.test"] = sanApprover,
                },
            },
        };

        await harness.Provider.OrderAsync(order, CancellationToken.None);

        var request = harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder));
        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(commonNameApprover, body.RootElement.GetProperty("ApproverEmail").GetString());
        Assert.DoesNotContain(sanApprover, request.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// An approver chosen only for the common name, with the order wide address left empty, is enough: the order is sent with
    /// that approver instead of being refused.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_ApproverOnlyForTheCommonName_IsSentNotRefused()
    {
        const string commonNameApprover = "hostmaster@www.example.test";
        var harness = new ProviderHarness().Reply(Status, TheSslStoreSamples.Error()).Reply(NewOrder, TheSslStoreSamples.Order(ProviderHarness.OrderId, "Pending"));
        var order = ProviderHarness.Order() with
        {
            Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, null)
            {
                ApproverEmails = new Dictionary<string, string> { [ProviderHarness.CommonName.ToUpperInvariant()] = commonNameApprover },
            },
        };

        var result = await harness.Provider.OrderAsync(order, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        using var body = JsonDocument.Parse(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path(NewOrder)).Body);
        Assert.Equal(commonNameApprover, body.RootElement.GetProperty("ApproverEmail").GetString());
    }

    /// <summary>
    /// Approvers listed only for other names do not satisfy e-mail validation of the common name: the order is refused before
    /// anything is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Order_ApproverOnlyForAnotherName_IsRefusedWithoutSending()
    {
        var harness = new ProviderHarness();
        var order = ProviderHarness.Order() with
        {
            Dcv = new CertificateDcvChoice(CertificateDcvMethod.Email, null)
            {
                ApproverEmails = new Dictionary<string, string> { ["other.example.test"] = "webmaster@other.example.test" },
            },
        };

        var result = await harness.Provider.OrderAsync(order, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.DcvMethodNotAllowed, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }
}
