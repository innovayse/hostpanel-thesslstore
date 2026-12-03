using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests;

/// <summary>
/// The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.
/// </summary>
public sealed class PluginManifestTests
{
    /// <summary>
    /// Reads the manifest the way the SDK types describe it: camelCase names matched exactly, enum names in any case.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Tells whether the shipped manifest declares <see cref="PluginCapabilities.CertificateRevoke"/>.
    /// </summary>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool DeclaresRevoke()
    {
        return Load().Capabilities.Contains(PluginCapabilities.CertificateRevoke);
    }

    /// <summary>
    /// Loads the manifest as written in the repository.
    /// </summary>
    /// <returns>The manifest.</returns>
    /// <exception cref="InvalidOperationException">The text is not a manifest.</exception>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(RepositoryFiles.ReadManifestText(), Options)
            ?? throw new InvalidOperationException("plugin.json is empty.");
    }

    /// <summary>
    /// The manifest declares version 2, a provisioning plugin owned by Innovayse, and the id the provider names.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresAV2ProvisioningPlugin()
    {
        var manifest = Load();
        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Provisioning, manifest.Type);
        Assert.Equal(TheSslStoreProvisioningProvider.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The manifest promises the certificate and the certificate revoke capabilities only, and lists a well formed server
    /// module.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheCertificateCapabilitiesAndAServerModule()
    {
        var manifest = Load();
        Assert.Equal(new[] { PluginCapabilities.Certificate, PluginCapabilities.CertificateRevoke }, manifest.Capabilities.ToArray());
        Assert.Equal(new[] { "thesslstore" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>
    /// The entry point names the provider class, which implements the certificate contract and no panel contract.
    /// </summary>
    [Fact]
    public void Manifest_EntryPointIsTheCertificateProvider()
    {
        var type = typeof(TheSslStoreProvisioningProvider).Assembly.GetType(Load().EntryPoint);
        Assert.Equal(typeof(TheSslStoreProvisioningProvider), type);
        Assert.True(typeof(IProvisioningCertificatePlugin).IsAssignableFrom(type));
        Assert.True(typeof(IProvisioningPlugin).IsAssignableFrom(type));
        Assert.False(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>
    /// The provider has the one public constructor the host activates, taking the configuration, the transport and the
    /// plugin-wide store.
    /// </summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheConfigurationTheTransportAndTheStore()
    {
        var constructor = Assert.Single(typeof(TheSslStoreProvisioningProvider).GetConstructors());
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IConfiguration");
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IPluginStore");
    }

    /// <summary>
    /// The plugin declares the mode and the currency settings under the keys the code reads, with the safe defaults.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheSettingsTheCodeReads()
    {
        var settings = Load().GetSettings().ToDictionary(setting => setting.Key);
        Assert.Equal(2, settings.Count);
        Assert.Equal(PluginSettingType.Select, settings[TheSslStoreConfigKeys.Mode].Type);
        Assert.Equal(PluginSettingType.Text, settings[TheSslStoreConfigKeys.Currency].Type);
        Assert.Equal(TheSslStoreModes.Sandbox, settings[TheSslStoreConfigKeys.Mode].Default);
        Assert.Equal(TheSslStoreCurrencies.Default, settings[TheSslStoreConfigKeys.Currency].Default);
        Assert.Equal(
            new[] { TheSslStoreModes.Sandbox, TheSslStoreModes.Live },
            settings[TheSslStoreConfigKeys.Mode].Options.Select(option => option.Value).ToArray());
    }

    /// <summary>
    /// The manifest version equals the assembly version, so a release cannot ship a stale manifest.
    /// </summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(TheSslStoreProvisioningProvider).Assembly.GetName().Version;
        Assert.NotNull(assemblyVersion);
        Assert.Equal(Version.Parse(Load().Version), new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The plugin compiles against the SDK major the host requires.
    /// </summary>
    [Fact]
    public void Plugin_IsBuiltAgainstSdkThree()
    {
        var sdk = typeof(TheSslStoreProvisioningProvider).Assembly.GetReferencedAssemblies().Single(name => name.Name == "Hostpanel.Sdk");
        Assert.NotNull(sdk.Version);
        Assert.Equal(3, sdk.Version.Major);
    }

    /// <summary>
    /// The manifest the build copies beside the plugin is the one written in the repository.
    /// </summary>
    [Fact]
    public void Manifest_CopiedBesideTheAssembly_IsTheRepositoryManifest()
    {
        var copied = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"));
        Assert.Equal(RepositoryFiles.ReadManifestText(), copied);
    }
}
