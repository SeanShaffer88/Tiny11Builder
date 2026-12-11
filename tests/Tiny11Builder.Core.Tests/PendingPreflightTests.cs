using System.Runtime.Versioning;
using Xunit;

namespace Tiny11Builder.Core.Tests;

[SupportedOSPlatform("windows")]
public sealed class PendingPreflightTests
{
    [WindowsTheory]
    [InlineData("/Get-Packages", "Package Identity : Pending-Package\nState : Install Pending\n")]
    [InlineData("/Get-Features", "Feature Name : NetFx3\nState : Enable Pending\n")]
    [InlineData("/Get-Packages", "Unreadable listing")]
    public async Task Serviceable_preflight_skips_cleanup_before_DISM_cleanup_is_called(string query, string listing)
    {
        using var fixture = new BuildFixture();
        var engine = new BuildEngine(new CommandResultRunner(fixture.Runner, args =>
            args.Contains(query) ? new ProcessResult(0, listing) : null), new FakeMediaFactory(),
            fixture.Registry, fixture.Operations, new FakeHost());
        var result = await engine.BuildAsync(fixture.Recipe, null, CancellationToken.None);
        Assert.DoesNotContain(fixture.Runner.Calls, args => args.Contains("/StartComponentCleanup"));
        Assert.Contains(result.Warnings, warning => warning.Contains("cleanup was skipped"));
    }

    [WindowsTheory]
    [InlineData("/Get-Packages", "Package Identity : Pending-Package\nState : Install Pending\n")]
    [InlineData("/Get-Features", "Feature Name : NetFx3\nState : Enable Pending\n")]
    [InlineData("/Get-Packages", "Unreadable listing")]
    public async Task Core_preflight_refuses_before_ResetBase_or_payload_trimming(string query, string listing)
    {
        using var fixture = new BuildFixture();
        var engine = new BuildEngine(new CommandResultRunner(fixture.Runner, args =>
            args.Contains(query) ? new ProcessResult(0, listing) : null), new FakeMediaFactory(),
            fixture.Registry, fixture.Operations, new FakeHost());
        await Assert.ThrowsAsync<BuildFailureException>(() => engine.BuildAsync(
            fixture.Recipe with { Flavor = BuildFlavor.Core, CoreAcknowledged = true }, null, CancellationToken.None));
        Assert.DoesNotContain(fixture.Runner.Calls, args => args.Contains("/ResetBase") || args.Contains("/StartComponentCleanup"));
        Assert.DoesNotContain("TrimCore", fixture.Events);
    }

    [WindowsTheory]
    [InlineData("pending.xml")]
    [InlineData("reboot.xml")]
    public async Task Preflight_retains_pending_marker_and_never_cleans_superseded_components(string marker)
    {
        using var fixture = new BuildFixture();
        string? markerPath = null;
        fixture.Runner.OnCommand = args =>
        {
            if (!args.Contains("/Mount-Image")) return;
            var mount = args.Single(arg => arg.StartsWith("/MountDir:"))["/MountDir:".Length..];
            var directory = Path.Combine(mount, "Windows", "WinSxS");
            Directory.CreateDirectory(directory);
            markerPath = Path.Combine(directory, marker);
            File.WriteAllText(markerPath, "<pending/>");
        };
        var result = await fixture.Engine.BuildAsync(fixture.Recipe with { KeepWorkingFiles = true }, null, CancellationToken.None);
        Assert.DoesNotContain(fixture.Runner.Calls, args => args.Contains("/StartComponentCleanup"));
        Assert.Contains(result.Warnings, warning => warning.Contains(marker));
        Assert.NotNull(markerPath);
        Assert.Equal("<pending/>", File.ReadAllText(markerPath));
    }

    [WindowsFact]
    public void Nested_EFI_binary_retains_its_whole_payload_without_modification()
    {
        using var fixture = new BuildFixture();
        var mount = NativeTests.CreateOwnedMount(fixture.Root);
        var payload = Path.Combine(mount, "Windows", "Media", "nested");
        Directory.CreateDirectory(payload);
        var efi = Path.Combine(payload, "bootmgfw.efi");
        File.WriteAllBytes(efi, [1, 2, 3, 4]);
        var warnings = new List<string>();
        new ImageOperations().ApplyNativeActions(mount,
            [new(ImageItemKind.FilePayload, @"Windows\Media", ExpertActionMode.Remove)], warnings.Add);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(efi));
        Assert.Contains(warnings, warning => warning.Contains("Secure Boot"));
    }
}
