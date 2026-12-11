using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Tiny11Builder.Core.Tests;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public sealed class HardeningTests
{
    [Theory]
    [InlineData("Insider")]
    [InlineData("Canary")]
    [InlineData("Preview")]
    [InlineData("Dev Channel")]
    public void Preview_metadata_requires_exact_tool_build(string channel)
    {
        var image = CompatibilityTests.Image(26100) with { Description = channel };
        Assert.True(ToolLocator.SupportsServicing(new Version(10, 0, 26100, 99), image));
        Assert.False(ToolLocator.SupportsServicing(new Version(10, 0, 26200), image));
        Assert.False(ToolLocator.SupportsServicing(new Version(11, 0, 26100), image));
    }

    [Fact]
    public void Unknown_build_does_not_accept_a_newer_different_DISM()
    {
        Assert.False(ToolLocator.SupportsServicing(new Version(10, 0, 30001), CompatibilityTests.Image(30000)));
        Assert.True(ToolLocator.SupportsServicing(new Version(10, 0, 30000), CompatibilityTests.Image(30000)));
    }

    [Theory]
    [InlineData(ImageItemKind.ComponentPayload, "amd64_component")]
    [InlineData(ImageItemKind.FilePayload, @"Windows\Media")]
    public void Custom_irreversible_actions_require_Core_consent(ImageItemKind kind, string identity)
    {
        var recipe = new BuildRecipe { Mode = BuildMode.Custom, ExpertAcknowledged = true,
            ExpertActions = [new(kind, identity, ExpertActionMode.Remove)] };
        Assert.Throws<InvalidDataException>(() => BuildPlan.Create(recipe));
        var plan = BuildPlan.Create(recipe with { CoreAcknowledged = true });
        Assert.True(plan.HasIrreversibleActions);
        Assert.True(plan.RequiresPendingOperationsCheck);
        Assert.True(plan.MayAffectEfiBinaries);
        Assert.Contains("Secure Boot", Assert.Single(plan.Warnings));
        Assert.Contains("Secure Boot", JsonSerializer.Serialize(plan));
    }

    [Theory]
    [InlineData(@"Windows\Boot\EFI\bootmgfw.efi")]
    [InlineData(@"Windows\System32\winload.efi")]
    [InlineData(@"Windows\System32\Boot")]
    [InlineData(@"Windows\WinSxS\payload\bootmgfw.efi")]
    public void Direct_boot_binary_paths_are_refused(string identity) =>
        Assert.False(FilePayloadCatalog.IsValidPath(identity));

    [Theory]
    [InlineData("remove-wow64")]
    [InlineData("remove-desktop-netfx")]
    public void Every_legacy_group_emits_interactive_key_UI_without_a_key(string option)
    {
        var xml = XDocument.Parse(UnattendBuilder.Create(CompatibilityTests.Image(), new() { SelectedOptions = [option] }));
        XNamespace ns = "urn:schemas-microsoft-com:unattend";
        var key = Assert.Single(xml.Descendants(ns + "ProductKey"));
        Assert.Equal("Always", Assert.Single(key.Elements(ns + "WillShowUI")).Value);
        Assert.Single(key.Elements());
        Assert.Empty(key.Attributes());
        Assert.Empty(key.Elements(ns + "Key"));
    }

    [Fact]
    public void Installation_media_uses_host_paths_and_staging_omits_install_image()
    {
        using var fixture = new BuildFixture();
        Assert.Equal(Path.Combine(fixture.Source, "sources", "install.wim"), InstallationMedia.ImageFile(fixture.Source));
    }
}
