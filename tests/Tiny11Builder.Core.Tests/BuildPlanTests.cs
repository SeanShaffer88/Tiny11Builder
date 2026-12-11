using Xunit;

namespace Tiny11Builder.Core.Tests;

/// <summary>
/// The shared plan behind the GUI review screen and the CLI plan/inspect commands,
/// plus the code-level proof that the standard (Tiny11) path keeps Windows Update,
/// Defender, the recovery image, and normal activation.
/// </summary>
public sealed class BuildPlanTests
{
    private static BuildRecipe RecipeFor(BuildMode mode) => new()
    {
        Mode = mode,
        Flavor = mode == BuildMode.Tiny11Core ? BuildFlavor.Core : BuildFlavor.Regular,
        CoreAcknowledged = mode == BuildMode.Tiny11Core,
        SelectedOptions = CleanupCatalog.ForMode(mode)
    };

    [Fact]
    public void Standard_plan_keeps_update_defender_recovery_and_activation()
    {
        var plan = BuildPlan.Create(RecipeFor(BuildMode.Tiny11));
        Assert.True(plan.KeepsWindowsUpdate);
        Assert.True(plan.KeepsDefender);
        Assert.True(plan.KeepsRecoveryImage);
        Assert.True(plan.KeepsActivation);
        Assert.False(plan.HasExpertActions);
    }

    [Fact]
    public void Core_plan_reports_update_defender_and_recovery_as_removed()
    {
        var plan = BuildPlan.Create(RecipeFor(BuildMode.Tiny11Core));
        Assert.False(plan.KeepsWindowsUpdate);
        Assert.False(plan.KeepsDefender);
        Assert.False(plan.KeepsRecoveryImage);
        // Even Core writes no product key and no activation policy.
        Assert.True(plan.KeepsActivation);
    }

    [Fact]
    public void Plan_partitions_the_catalog_exactly_once()
    {
        var plan = BuildPlan.Create(RecipeFor(BuildMode.Tiny11));
        var removed = plan.Removed.Select(item => item.Id).ToArray();
        var kept = plan.Kept.Select(item => item.Id).ToArray();
        Assert.Equal(CleanupCatalog.ForMode(BuildMode.Tiny11).OrderBy(id => id), removed.OrderBy(id => id));
        Assert.Empty(removed.Intersect(kept));
        Assert.Equal(CleanupCatalog.Options.Count, removed.Length + kept.Length);
        // Groups the standard preset does not select stay in the kept list by name.
        Assert.Contains(plan.Kept, item => item.Id == "language-extras");
        Assert.Contains(plan.Kept, item => item.Id == "remove-wow64");
        Assert.Contains(plan.Removed, item => item.Id == "edge-files");
    }

    [Fact]
    public void No_catalog_policy_disables_update_defender_or_activation()
    {
        // OfflineRegistry.Apply adds the disabling values only in its Flavor == Core
        // branch. This guards the other half of that proof: no selectable cleanup
        // policy may smuggle the same values into a serviceable build.
        string[] forbidden = ["NoAutoUpdate", "DisableWindowsUpdateAccess", "DisableAntiSpyware", "DisableRealtimeMonitoring"];
        foreach (var option in CleanupCatalog.Options)
            foreach (var value in PolicyCatalog.ForOption(option.Id))
                Assert.DoesNotContain(value.Name, forbidden);
    }

    [Fact]
    public void The_standard_answer_file_inserts_no_product_key()
    {
        var image = new WindowsImage(1, "Windows 11 Pro", "", "x64", new Version(10, 0, 22631), "Pro", "Client", 1);
        var xml = UnattendBuilder.Create(image, RecipeFor(BuildMode.Tiny11));
        Assert.DoesNotContain("ProductKey", xml);
    }

    [Fact]
    public void Plan_rejects_an_invalid_recipe_instead_of_describing_it()
    {
        var recipe = RecipeFor(BuildMode.Tiny11) with { SelectedOptions = ["not-a-real-option"] };
        Assert.Throws<InvalidDataException>(() => BuildPlan.Create(recipe));
    }

    [Fact]
    public void Plan_lists_update_packages_in_recipe_order_by_name_only()
    {
        var recipe = new BuildRecipe
        {
            Mode = BuildMode.Custom,
            UpdatePackages = [Path.GetFullPath("second.msu"), Path.GetFullPath("first.cab")]
        };
        var plan = BuildPlan.Create(recipe);
        Assert.Equal(["second.msu", "first.cab"], plan.UpdatePackageNames);
    }
}
