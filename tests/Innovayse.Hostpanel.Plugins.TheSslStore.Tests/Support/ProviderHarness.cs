using System.Net;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: the stub partner API
/// behind a fake transport, an in-memory plugin store, a recording logger and a clock the test controls. It is the one place
/// a provider is built in the tests, and it also builds the contexts the tests send.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>The partner code of the saved server; synthetic, and a secret the plugin must not leak.</summary>
    public const string PartnerCode = "partner-sample-0917";

    /// <summary>The auth token of the saved server; synthetic, and a secret the plugin must not leak.</summary>
    public const string AuthToken = "token-sample-5c2e81";

    /// <summary>The host name the server record holds; the plugin must never send anything to it.</summary>
    public const string RecordHost = "ignored.example.test";

    /// <summary>The host's service reference of the sample order.</summary>
    public const string ServiceReference = "svc-7f3a-0001";

    /// <summary>The vendor's order id the sample order gets.</summary>
    public const string OrderId = "770011";

    /// <summary>The common name of the sample order.</summary>
    public const string CommonName = "www.example.test";

    /// <summary>The approver address of the sample order; synthetic personal data.</summary>
    public const string ApproverEmail = "admin@example.test";

    /// <summary>A synthetic CSR; the plugin never parses it, and must never log it.</summary>
    public const string Csr = "-----BEGIN CERTIFICATE REQUEST-----\nMIICsampleCsrBodyThatIsNotARealRequest0123456789\n-----END CERTIFICATE REQUEST-----";

    /// <summary>The path prefix of every call.</summary>
    public const string Rest = "/rest/";

    /// <summary>The moment the clock starts at.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Initializes the harness with no plugin settings, which is the sandbox and USD.
    /// </summary>
    public ProviderHarness()
        : this(new Dictionary<string, string?>())
    {
    }

    /// <summary>
    /// Initializes the harness.
    /// </summary>
    /// <param name="settings">The plugin settings by key, as the operator saved them.</param>
    public ProviderHarness(IReadOnlyDictionary<string, string?> settings)
    {
        Stub = new StubHttpServer();
        Transport = new FakePanelTransport(Stub);
        Log = new RecordingLogger<TheSslStoreProvisioningProvider>();
        Clock = new FakeTimeProvider(Now);
        Store = new InMemoryPluginStore();
        var configuration = settings.ToDictionary(
            pair => "integration:" + TheSslStoreProvisioningProvider.PluginId + ":" + pair.Key,
            pair => pair.Value);
        Provider = new TheSslStoreProvisioningProvider(
            new ConfigurationBuilder().AddInMemoryCollection(configuration).Build(),
            Log,
            Transport,
            Store,
            Clock);
    }

    /// <summary>Gets the stub partner API.</summary>
    public StubHttpServer Stub { get; }

    /// <summary>Gets the fake transport.</summary>
    public FakePanelTransport Transport { get; }

    /// <summary>Gets the logger the provider writes to.</summary>
    public RecordingLogger<TheSslStoreProvisioningProvider> Log { get; }

    /// <summary>Gets the clock.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>Gets the plugin store.</summary>
    public InMemoryPluginStore Store { get; }

    /// <summary>Gets the provider under test.</summary>
    public TheSslStoreProvisioningProvider Provider { get; }

    /// <summary>
    /// Builds the saved server record: the partner code as the user name and the auth token as the API token.
    /// </summary>
    /// <param name="partnerCode">The partner code to use.</param>
    /// <param name="authToken">The auth token to use.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? partnerCode = PartnerCode, string? authToken = AuthToken)
    {
        return new PanelServerConnection(5, "thesslstore-one", RecordHost, null, 8443, false, partnerCode, null, authToken);
    }

    /// <summary>
    /// Builds an order.
    /// </summary>
    /// <param name="method">The validation method.</param>
    /// <param name="reference">The service reference.</param>
    /// <param name="csr">The CSR.</param>
    /// <param name="organization">The organization, or <see langword="null"/> for a domain validated order.</param>
    /// <returns>The context.</returns>
    public static CertificateOrderContext Order(
        CertificateDcvMethod method = CertificateDcvMethod.Email,
        string reference = ServiceReference,
        string csr = Csr,
        CertificateOrganizationContact? organization = null)
    {
        return new CertificateOrderContext(
            Server(),
            new PanelService(42, null),
            reference,
            new PanelClientRef("client-1", "owner@example.test", "Sample Client"),
            "sample-dv",
            12,
            csr,
            CommonName,
            ["example.test"],
            new CertificateDcvChoice(method, method == CertificateDcvMethod.Email ? ApproverEmail : null),
            organization);
    }

    /// <summary>
    /// Builds a sample organization with personal data in every masked member.
    /// </summary>
    /// <returns>The organization.</returns>
    public static CertificateOrganizationContact Organization()
    {
        return new CertificateOrganizationContact(
            "Sample Org Ltd",
            "1 Sample Street",
            "Sample City",
            null,
            "SC-1001",
            "AM",
            "+374-10-000001",
            "Sam Sample",
            "sam@example.test",
            "+374-10-000002");
    }

    /// <summary>
    /// Builds the context of an operation on an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id the host keeps.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(string orderId = OrderId)
    {
        return new PanelAccountContext(Server(), new PanelService(42, orderId));
    }

    /// <summary>
    /// Builds the context of a cancel or a revoke.
    /// </summary>
    /// <param name="orderId">The vendor's order id the host keeps.</param>
    /// <returns>The context.</returns>
    public static CertificateActionContext Action(string orderId = OrderId)
    {
        return new CertificateActionContext(Server(), new PanelService(42, orderId), "service terminated");
    }

    /// <summary>
    /// Builds the full path of a call.
    /// </summary>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <returns>The path.</returns>
    public static string Path(string path)
    {
        return Rest + path;
    }

    /// <summary>
    /// Queues one reply for a call.
    /// </summary>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <param name="body">The body, answered with HTTP 200.</param>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness Reply(string path, string body)
    {
        Stub.Reply(HttpMethod.Post, Path(path), HttpStatusCode.OK, body);
        return this;
    }

    /// <summary>
    /// Counts the calls to a path.
    /// </summary>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <returns>The number of calls.</returns>
    public int Calls(string path)
    {
        return Stub.Count(HttpMethod.Post, Path(path));
    }

    /// <summary>
    /// Gathers everything the plugin wrote that someone else could read: every log line.
    /// </summary>
    /// <returns>The text of every log line.</returns>
    public string LoggedText()
    {
        return string.Join("\n", Log.Lines);
    }
}
