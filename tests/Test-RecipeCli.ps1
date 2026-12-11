$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/Tiny11Builder.Cli.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$dll = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/bin/Release/net8.0/Tiny11Builder.Cli.dll'
$recipe = Join-Path ([IO.Path]::GetTempPath()) ("tiny11-recipe-test-" + [guid]::NewGuid() + ".json")

function Read-RecipeSummary { param([string]$Command = 'recipe-info')
    $start = [Diagnostics.ProcessStartInfo]::new('dotnet')
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($arg in @($dll, $Command, $recipe)) { $start.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit(15000)) {
            $process.Kill()
            throw 'Recipe inspection did not exit.'
        }
        [pscustomobject]@{ Exit = $process.ExitCode; Output = $stdout.Result; Error = $stderr.Result }
    }
    finally { $process.Dispose() }
}

try {
    $sample = '{"SchemaVersion":1,"Mode":"Custom","SourcePath":"private-source.iso","OutputPath":"private-output.iso"}'
    [IO.File]::WriteAllText($recipe, $sample)
    $good = Read-RecipeSummary
    if ($good.Exit -ne 0 -or $good.Error) { throw 'Recipe inspection did not succeed.' }
    $summary = $good.Output | ConvertFrom-Json
    if (-not $summary.offline_only -or $summary.mode -ne 'Custom' -or
        -not $summary.has_source -or -not $summary.has_destination -or
        $good.Output -match 'private-' -or [IO.File]::ReadAllText($recipe) -ne $sample) {
        throw 'Recipe summary leaked a path or changed the input.'
    }
    $planned = Read-RecipeSummary 'plan'
    if ($planned.Exit -ne 0 -or $planned.Error) { throw 'Plan did not succeed.' }
    $plan = ($planned.Output | ConvertFrom-Json).plan
    if ($plan.mode -ne 'Custom' -or $null -eq $plan.keeps_windows_update -or
        $null -eq $plan.keeps_activation -or $planned.Output -match 'private-' -or
        [IO.File]::ReadAllText($recipe) -ne $sample) { throw 'Plan leaked a path or changed the input.' }
    $inspected = Read-RecipeSummary 'inspect'
    if ($inspected.Exit -ne 0 -or $inspected.Error) { throw 'Inspection did not succeed.' }
    $inspect = $inspected.Output | ConvertFrom-Json
    if (-not $inspect.offline_only -or $inspect.source_exists -or
        [IO.File]::ReadAllText($recipe) -ne $sample) { throw 'Inspection changed the input.' }
    if ($plan.has_irreversible_actions -or $plan.may_affect_efi_binaries -or $plan.warnings.Count) {
        throw 'Empty Custom plan incorrectly reports irreversible or EFI changes.'
    }
    [IO.File]::WriteAllText($recipe, '{"SchemaVersion":1,"Mode":"Custom","Flavor":"Core","CoreAcknowledged":true}')
    foreach ($command in @('plan', 'inspect')) {
        $core = Read-RecipeSummary $command
        if ($core.Exit -ne 0 -or $core.Error) { throw "Core $command failed." }
        $corePlan = ($core.Output | ConvertFrom-Json).plan
        if (-not $corePlan.has_irreversible_actions -or -not $corePlan.requires_pending_operations_check -or
            -not $corePlan.may_affect_efi_binaries -or ($corePlan.warnings -join ' ') -notmatch 'Secure Boot') {
            throw "Core $command omitted shared safety warnings."
        }
    }
    [IO.File]::WriteAllText($recipe, '{"SchemaVersion":1,"Flavor":"Core"}')
    if ((Read-RecipeSummary 'plan').Exit -ne 1) { throw 'Unacknowledged Core plan was accepted.' }
    [IO.File]::WriteAllText($recipe, '{malformed')
    $bad = Read-RecipeSummary
    if ($bad.Exit -ne 1 -or $bad.Output -or -not $bad.Error -or [IO.File]::ReadAllText($recipe) -ne '{malformed') {
        throw 'Malformed input was not rejected safely.'
    }
    Write-Output 'PASS read-only recipe summary, plan, inspection and malformed input'
}
finally {
    if (Test-Path -LiteralPath $recipe -PathType Leaf) { Remove-Item -LiteralPath $recipe }
}
