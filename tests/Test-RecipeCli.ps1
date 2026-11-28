$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/Tiny11Builder.Cli.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$dll = Join-Path $PSScriptRoot '../src/Tiny11Builder.Cli/bin/Release/net8.0/Tiny11Builder.Cli.dll'
$recipe = Join-Path ([IO.Path]::GetTempPath()) ("tiny11-recipe-test-" + [guid]::NewGuid() + ".json")
try {
    $sample = '{"SchemaVersion":1,"Mode":"Custom","SourcePath":"private-source.iso","OutputPath":"private-output.iso"}'
    [IO.File]::WriteAllText($recipe, $sample)
    $out = dotnet $dll recipe-info $recipe
    if ($LASTEXITCODE -ne 0) { throw 'Recipe inspection did not succeed.' }
    $summary = $out | ConvertFrom-Json
    if (-not $summary.offline_only -or $summary.mode -ne 'Custom' -or
        -not $summary.has_source -or -not $summary.has_destination -or
        $out -match 'private-' -or [IO.File]::ReadAllText($recipe) -ne $sample) {
        throw 'Recipe summary leaked a path or changed the input.'
    }
    [IO.File]::WriteAllText($recipe, '{malformed')
    $out = dotnet $dll recipe-info $recipe
    if ($LASTEXITCODE -ne 1 -or $out -or [IO.File]::ReadAllText($recipe) -ne '{malformed') {
        throw 'Malformed input was not rejected safely.'
    }
    Write-Output 'PASS read-only recipe summary and malformed input'
}
finally {
    if (Test-Path -LiteralPath $recipe -PathType Leaf) { Remove-Item -LiteralPath $recipe }
}
