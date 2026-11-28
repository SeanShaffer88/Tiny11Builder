$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/Tiny11Builder.Cli.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$dll = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/bin/Release/net8.0/Tiny11Builder.Cli.dll'
$recipe = Join-Path ([IO.Path]::GetTempPath()) ("tiny11-recipe-test-" + [guid]::NewGuid() + ".json")

function Read-RecipeSummary {
    $start = [Diagnostics.ProcessStartInfo]::new('dotnet')
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($arg in @($dll, 'recipe-info', $recipe)) { $start.ArgumentList.Add($arg) }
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
    [IO.File]::WriteAllText($recipe, '{malformed')
    $bad = Read-RecipeSummary
    if ($bad.Exit -ne 1 -or $bad.Output -or -not $bad.Error -or [IO.File]::ReadAllText($recipe) -ne '{malformed') {
        throw 'Malformed input was not rejected safely.'
    }
    Write-Output 'PASS read-only recipe summary and malformed input'
}
finally {
    if (Test-Path -LiteralPath $recipe -PathType Leaf) { Remove-Item -LiteralPath $recipe }
}
