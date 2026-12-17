[CmdletBinding()]
param(
    [switch] $Check,
    [string] $ApiAssembly
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$apiDirectory = Join-Path $repository 'Backend/PRLab.API'
$clientDirectory = Join-Path $repository 'Shared/PRLab.ApiClient/Generated'
$staging = Join-Path $apiDirectory "obj/client-generation/$([Guid]::NewGuid().ToString('N'))"
$utf8 = [Text.UTF8Encoding]::new($false)

if ($ApiAssembly) {
    $ApiAssembly = (Resolve-Path -LiteralPath $ApiAssembly).Path
}

Push-Location -LiteralPath $apiDirectory
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'NSwag tool restore failed.' }

    if (!$ApiAssembly) {
        dotnet build PRLab.API.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false -p:GenerateApiClient=false
        if ($LASTEXITCODE -ne 0) { throw 'API build failed.' }
        $ApiAssembly = Join-Path $apiDirectory 'bin/Release/net9.0/PRLab.API.dll'
    }

    dotnet $ApiAssembly --export-openapi $staging
    if ($LASTEXITCODE -ne 0) { throw 'OpenAPI export failed.' }

    foreach ($surface in 'Management', 'Consumer') {
        $inputFile = Join-Path $staging "$($surface.ToLowerInvariant()).json"
        $outputFile = Join-Path $staging "$surface.g.cs"
        dotnet tool run nswag run "ClientGeneration/$surface.nswag" "/variables:Input=$inputFile,Output=$outputFile"
        if ($LASTEXITCODE -ne 0) { throw "NSwag generation failed for $surface." }

        $source = [IO.File]::ReadAllText($outputFile).Replace("`r`n", "`n")
        $source = $source -replace '(?m)[ \t]+$', ''
        [IO.File]::WriteAllText($outputFile, $source.TrimEnd() + "`n", $utf8)
    }

    foreach ($surface in 'Management', 'Consumer') {
        $outputFile = Join-Path $staging "$surface.g.cs"
        $target = Join-Path $clientDirectory "$surface.g.cs"
        $matches = (Test-Path -LiteralPath $target) -and
            (Get-FileHash -LiteralPath $target).Hash -eq (Get-FileHash -LiteralPath $outputFile).Hash
        if ($matches) {
            continue
        }

        if ($Check) {
            throw "Generated $surface client differs from the checked-in source."
        }

        [IO.File]::Move($outputFile, $target, $true)
    }
}
finally {
    Pop-Location
    if (Test-Path -LiteralPath $staging) {
        $resolvedStaging = (Get-Item -LiteralPath $staging).FullName
        $expectedParent = (Get-Item -LiteralPath (Join-Path $apiDirectory 'obj/client-generation')).FullName
        if ((Split-Path -Parent $resolvedStaging) -eq $expectedParent -and
            !(Get-Item -LiteralPath $resolvedStaging).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
            Remove-Item -LiteralPath $resolvedStaging -Recurse
        }
    }
}
