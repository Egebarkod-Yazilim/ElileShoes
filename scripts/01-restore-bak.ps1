<#
.SYNOPSIS
  Restores a SQL Server .bak into the DYSHOES database.

.EXAMPLE
  .\scripts\01-restore-bak.ps1 -BakPath "C:\path\to\your.bak"

.EXAMPLE
  .\scripts\01-restore-bak.ps1 -BakPath ".\database\backups\store.bak" -DatabaseName "Dyshose" -ServerInstance "localhost"
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$BakPath,

    [string]$DatabaseName = "Dyshose",
    [string]$ServerInstance = "localhost"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $BakPath)) {
    throw "Backup file not found: $BakPath"
}

$BakFullPath = (Resolve-Path -LiteralPath $BakPath).Path

Write-Host "Listing logical files in backup..."
$fileList = sqlcmd -S $ServerInstance -E -Q "RESTORE FILELISTONLY FROM DISK = N'$BakFullPath'" -h -1 -W
Write-Host $fileList

# Default SQL Server data path (Developer/Express)
$dataRow = sqlcmd -S $ServerInstance -E -h -1 -W -Q "SET NOCOUNT ON; SELECT TOP 1 CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000));"
$logRow = sqlcmd -S $ServerInstance -E -h -1 -W -Q "SET NOCOUNT ON; SELECT TOP 1 CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000));"
$dataPath = ($dataRow | Where-Object { $_ -and $_.Trim() -ne "" } | Select-Object -First 1).Trim()
$logPath = ($logRow | Where-Object { $_ -and $_.Trim() -ne "" } | Select-Object -First 1).Trim()

if ([string]::IsNullOrWhiteSpace($dataPath)) { throw "Could not resolve SQL data path." }
if ([string]::IsNullOrWhiteSpace($logPath)) { $logPath = $dataPath }

$mdf = Join-Path $dataPath "$DatabaseName.mdf"
$ldf = Join-Path $logPath "$DatabaseName`_log.ldf"

# Read logical names
$logical = sqlcmd -S $ServerInstance -E -s "|" -W -h -1 -Q "SET NOCOUNT ON; RESTORE FILELISTONLY FROM DISK = N'$BakFullPath';"
$lines = $logical | Where-Object { $_ -and $_.Trim() -ne "" -and $_ -notmatch "^-+" }
$dataLogical = ($lines[0] -split "\|")[0].Trim()
$logLogical = ($lines[1] -split "\|")[0].Trim()

Write-Host "Data logical: $dataLogical -> $mdf"
Write-Host "Log logical:  $logLogical -> $ldf"

$restoreSql = @"
IF DB_ID(N'$DatabaseName') IS NOT NULL
BEGIN
    ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END

RESTORE DATABASE [$DatabaseName]
FROM DISK = N'$BakFullPath'
WITH REPLACE,
     MOVE N'$dataLogical' TO N'$mdf',
     MOVE N'$logLogical' TO N'$ldf';

ALTER DATABASE [$DatabaseName] SET MULTI_USER;
"@

Write-Host "Restoring into [$DatabaseName] on $ServerInstance ..."
sqlcmd -S $ServerInstance -E -Q $restoreSql
if ($LASTEXITCODE -ne 0) { throw "Restore failed." }

Write-Host "Checking nopCommerce tables..."
sqlcmd -S $ServerInstance -E -d $DatabaseName -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'dbo.Product', N'U') IS NULL THEN 'MISSING Product table - this may not be a nopCommerce DB' ELSE 'OK: Product table found' END AS CheckResult;" -W

Write-Host "Done. Next: .\scripts\02-write-appsettings.ps1 -DatabaseName `"$DatabaseName`""

