param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$DotnetArguments = @('--info')
)

$ErrorActionPreference = 'Stop'
$installedCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$sdkCandidates = @(
    (Join-Path $env:USERPROFILE '.dotnet/dotnet.exe'),
    $installedCommand.Source
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique

$dotnetExecutable = $null
foreach ($candidate in $sdkCandidates) {
    if ((& $candidate --list-sdks) -match '^10\.0\.') {
        $dotnetExecutable = $candidate
        break
    }
}

if (-not $dotnetExecutable) {
    throw '.NET 10 SDK bulunamadı. global.json ile uyumlu .NET 10 SDK kurun.'
}

$originalPath = $env:PATH
$originalDotnetRoot = $env:DOTNET_ROOT
try {
    $env:DOTNET_ROOT = Split-Path -Parent $dotnetExecutable
    $env:PATH = "$env:DOTNET_ROOT;$originalPath"
    & $dotnetExecutable @DotnetArguments
    $commandExitCode = $LASTEXITCODE
}
finally {
    $env:PATH = $originalPath
    $env:DOTNET_ROOT = $originalDotnetRoot
}

exit $commandExitCode
