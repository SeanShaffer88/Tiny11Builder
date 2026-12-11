using System.Xml.Linq;
using Xunit;

namespace Tiny11Builder.Core.Tests;

public sealed class DeploymentTests
{
    [Fact]
    public void Fork_packages_rewrite_license_notice_and_hash_without_a_Release_publisher()
    {
        string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Distribution", name));
        Assert.Contains("MIT License", Read("LICENSE"));
        Assert.Contains("does not relicense", Read("LICENSE"));
        Assert.Contains("original PowerShell", Read("NOTICE.md"));
        Assert.Contains("(Join-Path $root 'LICENSE')", Read("package.ps1"));
        Assert.Contains("(Join-Path $root 'NOTICE.md')", Read("package.ps1"));
        var workflow = Read("build.yml");
        Assert.Contains("artifacts\\release\\LICENSE", workflow);
        Assert.Contains("artifacts\\release\\NOTICE.md", workflow);
        Assert.Contains("*.sha256", workflow);
        Assert.Contains("contents: read", workflow);
        Assert.DoesNotContain("contents: write", workflow);
        Assert.DoesNotContain("gh release", workflow);
        Assert.DoesNotContain("action-gh-release", workflow);
    }

    [Fact]
    public void Application_always_requests_administrator_approval_without_UI_access()
    {
        var manifest = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Deployment", "app.manifest"));
        XNamespace ns = "urn:schemas-microsoft-com:asm.v3";
        var level = Assert.Single(manifest.Descendants(ns + "requestedExecutionLevel"));
        Assert.Equal("requireAdministrator", level.Attribute("level")?.Value);
        Assert.Equal("false", level.Attribute("uiAccess")?.Value);
    }
}
