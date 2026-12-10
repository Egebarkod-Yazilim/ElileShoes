<#
.SYNOPSIS
  Writes App_Data/appsettings.json so nopCommerce uses the restored SQL Server database.

.EXAMPLE
  .\scripts\02-write-appsettings.ps1

.EXAMPLE
  .\scripts\02-write-appsettings.ps1 -DatabaseName "Dyshose" -ServerInstance "localhost"
#>
param(
    [string]$DatabaseName = "Dyshose",
    [string]$ServerInstance = "localhost",
    [switch]$UseSqlAuth,
    [string]$User = "sa",
    [string]$Password = ""
)

$ErrorActionPreference = "Stop"

$appData = Join-Path $PSScriptRoot "..\src\Presentation\Nop.Web\App_Data" | Resolve-Path
$target = Join-Path $appData "appsettings.json"

if ($UseSqlAuth) {
    if ([string]::IsNullOrWhiteSpace($Password)) {
        throw "Password is required when -UseSqlAuth is set."
    }
    $cs = "Data Source=$ServerInstance;Initial Catalog=$DatabaseName;User ID=$User;Password=$Password;Persist Security Info=False;TrustServerCertificate=True;Encrypt=False"
}
else {
    $cs = "Data Source=$ServerInstance;Initial Catalog=$DatabaseName;Integrated Security=True;Persist Security Info=False;TrustServerCertificate=True;Encrypt=False"
}

# Minimal nopCommerce 4.90 appsettings (connection is enough to skip Install wizard)
$json = @{
    ConnectionStrings = @{
        ConnectionString   = $cs
        DataProvider       = "sqlserver"
        SQLCommandTimeout  = $null
        WithNoLock         = $false
        Collation          = ""
        CharacterSet       = ""
    }
} | ConvertTo-Json -Depth 5

# ConvertTo-Json may reorder; write explicitly for readability
$content = @"
{
  "ConnectionStrings": {
    "ConnectionString": "$cs",
    "DataProvider": "sqlserver",
    "SQLCommandTimeout": null,
    "WithNoLock": false,
    "Collation": "",
    "CharacterSet": ""
  }
}
"@

Set-Content -LiteralPath $target -Value $content -Encoding UTF8
Write-Host "Wrote: $target"
Write-Host "Testing SQL connection..."
sqlcmd -S $ServerInstance -E -d $DatabaseName -Q "SELECT DB_NAME() AS Db, COUNT(*) AS ProductCount FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Product';" -W
Write-Host "Next: run Nop.Web (dotnet run --project src\Presentation\Nop.Web\Nop.Web.csproj)"

