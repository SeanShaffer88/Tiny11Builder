using System.Text.Json;
using Tiny11Builder.Core;

const string Help = "Usage: Tiny11Builder.Cli recipe-info RECIPE.json";
if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(Help);
    return 0;
}
if (args is not ["recipe-info", var file] || file.StartsWith("--", StringComparison.Ordinal))
{
    Console.Error.WriteLine(Help);
    return 2;
}

try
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
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or ArgumentException or NotSupportedException)
{
    // The supplied recipe may contain private paths or unknown user-provided values.
    Console.Error.WriteLine("Could not read or validate the recipe. No image or system settings were changed.");
    return 1;
}
