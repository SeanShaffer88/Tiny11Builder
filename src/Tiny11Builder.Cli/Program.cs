using System.Text.Json;
using Tiny11Builder.Core;

const string Help = "Usage: Tiny11Builder.Cli recipe-info|inspect|plan|build RECIPE.json";
if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(Help);
    return 0;
}
if (args is not [var command, var file] || file.StartsWith("--", StringComparison.Ordinal) ||
    command is not ("recipe-info" or "inspect" or "plan" or "build"))
{
    Console.Error.WriteLine(Help);
    return 2;
}

BuildRecipe LoadRecipe()
{
    var path = PathSafety.Full(Path.GetFullPath(file));
    if (new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network)
        throw new InvalidDataException("Choose a local recipe.");
    PathSafety.RejectReparsePoints(path);
    using var input = File.OpenRead(path);
    if (input.Length > 1_048_576)
        throw new InvalidDataException("The recipe is larger than 1 MiB.");
    var recipe = JsonSerializer.Deserialize<BuildRecipe>(input, JsonDefaults.Options)
        ?? throw new InvalidDataException("The recipe is empty.");
    recipe.ValidateOptions();
    return recipe;
}

object PlanJson(BuildPlan plan) => new
{
    mode = plan.Mode.ToString(),
    flavor = plan.Flavor.ToString(),
    removed = plan.Removed.Select(item => new { id = item.Id, title = item.Title, category = item.Category, kind = item.Kind.ToString() }),
    kept = plan.Kept.Select(item => new { id = item.Id, title = item.Title, category = item.Category, kind = item.Kind.ToString() }),
    expert_actions = plan.ExpertActions.Select(action => new { kind = action.Kind.ToString(), identity = action.Identity, mode = action.Mode.ToString() }),
    update_packages = plan.UpdatePackageNames,
    keeps_windows_update = plan.KeepsWindowsUpdate,
    keeps_defender = plan.KeepsDefender,
    keeps_recovery_image = plan.KeepsRecoveryImage,
    keeps_activation = plan.KeepsActivation,
    requires_pending_operations_check = plan.RequiresPendingOperationsCheck,
    has_irreversible_actions = plan.HasIrreversibleActions,
    may_affect_efi_binaries = plan.MayAffectEfiBinaries,
    warnings = plan.Warnings
};

try
{
    var recipe = LoadRecipe();
    switch (command)
    {
        case "recipe-info":
            // Compatible with the original command: read-only summary, no local paths.
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                schema_version = 1,
                mode = recipe.Mode?.ToString(),
                flavor = recipe.Flavor.ToString(),
                image_index = recipe.ImageIndex,
                compression = recipe.Compression.ToString(),
                selected_option_count = recipe.SelectedOptions.Length,
                expert_action_count = recipe.ExpertActions.Length,
                update_package_count = recipe.UpdatePackages.Length,
                has_source = !string.IsNullOrWhiteSpace(recipe.SourcePath),
                has_destination = !string.IsNullOrWhiteSpace(recipe.OutputPath),
                offline_only = true
            }));
            return 0;
        case "inspect":
        {
            // Headless inspection: recipe validation plus read-only existence checks.
            // It never elevates, downloads, mounts, or writes.
            var plan = BuildPlan.Create(recipe);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                schema_version = 1,
                plan = PlanJson(plan),
                image_index = recipe.ImageIndex,
                compression = recipe.Compression.ToString(),
                has_source = !string.IsNullOrWhiteSpace(recipe.SourcePath),
                source_exists = !string.IsNullOrWhiteSpace(recipe.SourcePath) &&
                    (File.Exists(recipe.SourcePath) || Directory.Exists(recipe.SourcePath)),
                has_destination = !string.IsNullOrWhiteSpace(recipe.OutputPath),
                update_packages_exist = recipe.UpdatePackages.Select(path => File.Exists(path)).ToArray(),
                offline_only = true
            }));
            return 0;
        }
        case "plan":
            // The same plan the GUI review screen renders. No local paths are printed.
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                schema_version = 1,
                plan = PlanJson(BuildPlan.Create(recipe)),
                offline_only = true
            }));
            return 0;
        case "build":
        {
            // Explicit local build: the same engine and report flow the GUI uses.
            // Progress goes to stderr so the result JSON stays parseable on stdout.
            if (!OperatingSystem.IsWindows())
            {
                Console.Error.WriteLine("Building an image requires Windows with DISM and oscdimg. No image or system settings were changed.");
                return 1;
            }
            using var cancellation = new CancellationTokenSource();
            Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };
            var engine = new BuildEngine(new ProcessRunner(), new MediaSourceFactory(),
                new OfflineRegistry(), new ImageOperations(), new BuildHost());
            var progress = new Progress<BuildProgress>(entry =>
                Console.Error.WriteLine($"[{entry.Stage}] {entry.Message}"));
            var result = await engine.BuildAsync(recipe, progress, cancellation.Token);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                schema_version = 1,
                iso_path = result.IsoPath,
                sha256 = result.Sha256,
                report_path = result.ReportPath,
                warnings = result.Warnings
            }));
            return 0;
        }
        default:
            Console.Error.WriteLine(Help);
            return 2;
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or ArgumentException or NotSupportedException)
{
    // The supplied recipe may contain private paths or unknown user-provided values.
    Console.Error.WriteLine(command == "build"
        ? "The build did not complete. No success is reported for incomplete output."
        : "Could not read or validate the recipe. No image or system settings were changed.");
    return 1;
}
