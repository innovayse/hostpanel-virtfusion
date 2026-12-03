using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests;

/// <summary>
/// The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.
/// </summary>
public sealed class PluginManifestTests
{
    /// <summary>
    /// Reads the manifest the way the SDK types describe it: camelCase names matched exactly, numbers read from numbers
    /// only, enum names in any case.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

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
        Assert.Equal(VirtFusionProvisioningProvider.PluginId, manifest.Id);
        Assert.Equal("virtfusion", manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The manifest promises the virtual server, listing, location, console and power off capabilities, and lists a well formed
    /// server module, as the host requires.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheVirtualServerCapabilitiesAndAServerModule()
    {
        var manifest = Load();

        Assert.Equal(
            new[]
            {
                PluginCapabilities.VirtualServer,
                PluginCapabilities.VirtualServerList,
                PluginCapabilities.VirtualServerLocations,
                PluginCapabilities.VirtualServerConsole,
                PluginCapabilities.VirtualServerPowerOff,
            },
            manifest.Capabilities.ToArray());
        Assert.True(typeof(IVirtualServerPowerOffPlugin).IsAssignableFrom(typeof(VirtFusionProvisioningProvider)));
        Assert.Equal(new[] { "virtfusion" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>
    /// The capabilities the plugin does not implement are not declared: snapshots, backups and the firewall.
    /// </summary>
    [Fact]
    public void Manifest_DoesNotDeclareSnapshotsBackupsOrTheFirewall()
    {
        var capabilities = Load().Capabilities.ToArray();

        Assert.DoesNotContain(PluginCapabilities.VirtualServerSnapshots, capabilities);
        Assert.DoesNotContain(PluginCapabilities.VirtualServerBackups, capabilities);
        Assert.DoesNotContain(PluginCapabilities.VirtualServerFirewall, capabilities);
        Assert.False(typeof(IVirtualServerSnapshotPlugin).IsAssignableFrom(typeof(VirtFusionProvisioningProvider)));
        Assert.False(typeof(IVirtualServerBackupPlugin).IsAssignableFrom(typeof(VirtFusionProvisioningProvider)));
        Assert.False(typeof(IVirtualServerFirewallPlugin).IsAssignableFrom(typeof(VirtFusionProvisioningProvider)));
    }

    /// <summary>
    /// The plugin needs a host that knows the 3.19.0 contract (the location catalogue), which is what the manifest asks for.
    /// </summary>
    [Fact]
    public void Manifest_AsksForAHostThatKnowsSdk319()
    {
        Assert.Equal("0.12.0", Load().MinHostVersion);
    }

    /// <summary>
    /// The entry point names the provider class, which implements exactly the interfaces the capabilities promise and no
    /// panel contract.
    /// </summary>
    [Fact]
    public void Manifest_EntryPointIsTheVirtualServerProvider()
    {
        var type = typeof(VirtFusionProvisioningProvider).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(VirtFusionProvisioningProvider), type);
        Assert.True(typeof(IVirtualServerPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IVirtualServerListPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IVirtualServerLocationPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IProvisioningPlugin).IsAssignableFrom(type));
        Assert.False(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>
    /// The provider has the one public constructor the host activates, and it takes the configuration and the transport
    /// the host always hands over.
    /// </summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheConfigurationAndTheTransport()
    {
        var constructor = Assert.Single(typeof(VirtFusionProvisioningProvider).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IConfiguration");
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
    }

    /// <summary>
    /// The plugin declares two optional settings under the keys the code reads, and no secret: the token lives in the
    /// server record, which the host stores encrypted.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheSettingsTheCodeReads()
    {
        var settings = Load().GetSettings();

        Assert.Equal(
            new[] { VirtFusionConfigKeys.HypervisorGroup, VirtFusionConfigKeys.Ipv4Addresses },
            settings.Select(setting => setting.Key).ToArray());
        Assert.All(settings, setting => Assert.False(setting.Required));
        Assert.DoesNotContain(settings, setting => setting.Type == PluginSettingType.Secret);
        Assert.Equal(PluginSettingType.Number, settings[1].Type);
    }

    /// <summary>
    /// The manifest version equals the assembly version, so a release cannot ship a stale manifest.
    /// </summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(VirtFusionProvisioningProvider).Assembly.GetName().Version;

        Assert.NotNull(assemblyVersion);
        Assert.Equal(
            Version.Parse(Load().Version),
            new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The plugin compiles against the SDK major the host requires.
    /// </summary>
    [Fact]
    public void Plugin_IsBuiltAgainstSdkThree()
    {
        var sdk = typeof(VirtFusionProvisioningProvider).Assembly
            .GetReferencedAssemblies()
            .Single(name => name.Name == "Hostpanel.Sdk");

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
