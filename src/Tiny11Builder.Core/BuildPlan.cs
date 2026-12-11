namespace Tiny11Builder.Core;

/// <summary>One cleanup group in a <see cref="BuildPlan"/>, with the exact catalog title the review screens show.</summary>
public sealed record BuildPlanItem(string Id, string Title, string Category, OptionKind Kind);

/// <summary>
/// The single shared description of what a recipe will remove and what it will keep.
/// The GUI review screen and the headless CLI commands both render this plan, so a plan
/// shown before a build cannot diverge between hosts. Creating a plan only reads the
/// recipe and the static catalogs: it never elevates, downloads, mounts, or writes.
/// </summary>
public sealed record BuildPlan(
    BuildMode Mode,
    BuildFlavor Flavor,
    IReadOnlyList<BuildPlanItem> Removed,
    IReadOnlyList<BuildPlanItem> Kept,
    IReadOnlyList<ExpertAction> ExpertActions,
    IReadOnlyList<string> UpdatePackageNames,
    bool KeepsWindowsUpdate,
    bool KeepsDefender,
    bool KeepsRecoveryImage,
    bool KeepsActivation)
{
    /// <summary>
    /// True when individual expert actions were requested. The keep guarantees describe the
    /// preset/catalog part of the recipe; expert actions are listed separately and can
    /// remove protected or boot-critical items, so they can override a guarantee.
    /// </summary>
    public bool HasExpertActions => ExpertActions.Count > 0;

    public bool RequiresPendingOperationsCheck { get; init; }
    public bool HasIrreversibleActions { get; init; }
    public bool MayAffectEfiBinaries { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];

    public static bool RequiresCoreAcknowledgement(BuildRecipe recipe) =>
        recipe.Flavor == BuildFlavor.Core || recipe.SelectedOptions.Any(NativePayloadOptions.IsSelected) ||
        recipe.ExpertActions.Any(action => action.Mode == ExpertActionMode.Remove &&
            action.Kind is ImageItemKind.ComponentPayload or ImageItemKind.FilePayload);

    public const string SecureBootWarning = "Secure Boot: selected payload removals may contain EFI or boot binaries. " +
        "EFI and boot binaries are protected and will be retained; modifying them can invalidate Secure Boot signatures.";

    // Recipe paths are Windows paths even when a plan is rendered by a test on another
    // host, so split on both separators instead of the host's Path rules.
    private static string FileName(string path) => path.Split('/', '\\')[^1];

    public static BuildPlan Create(BuildRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        recipe.ValidateOptions();
        var selected = recipe.SelectedOptions.ToHashSet(StringComparer.Ordinal);
        var removed = new List<BuildPlanItem>();
        var kept = new List<BuildPlanItem>();
        foreach (var option in CleanupCatalog.Options)
            (selected.Contains(option.Id) ? removed : kept).Add(
                new BuildPlanItem(option.Id, option.Title, option.Category, option.Kind));
        // The keep guarantees follow the engine, not the mode label:
        // - Windows Update and Defender are disabled only in OfflineRegistry.Apply,
        //   inside the Flavor == Core branch (services set to Start=4 plus the
        //   NoAutoUpdate / DisableWindowsUpdateAccess / DisableAntiSpyware policies).
        //   No catalog policy writes any of those values for any option.
        // - The recovery image (winre.wim) is deleted only by ImageOperations.TrimCore,
        //   which the engine runs only for Flavor == Core.
        // - No code path writes a product key or an activation policy. The answer file
        //   only asks Windows Setup to show its own product-key page for the legacy
        //   installer, so normal activation is unchanged in every mode.
        var core = recipe.Flavor == BuildFlavor.Core;
        return new BuildPlan(
            CleanupCatalog.ModeForRecipe(recipe),
            recipe.Flavor,
            removed,
            kept,
            recipe.ExpertActions,
            recipe.UpdatePackages.Select(FileName).ToArray(),
            KeepsWindowsUpdate: !core,
            KeepsDefender: !core,
            KeepsRecoveryImage: !core,
            KeepsActivation: true)
        {
            RequiresPendingOperationsCheck = core || selected.Contains("cleanup") || SetupInstaller.RequiresLegacy(recipe),
            HasIrreversibleActions = RequiresCoreAcknowledgement(recipe),
            MayAffectEfiBinaries = RequiresCoreAcknowledgement(recipe),
            Warnings = RequiresCoreAcknowledgement(recipe) ? [SecureBootWarning] : []
        };
    }
}
