param(
    [string]$SettingsPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'src/Presentation/Nop.Web/App_Data/appsettings.json'),
    [Parameter(Mandatory)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$bodyPath = Join-Path $repoRoot 'src/Presentation/Nop.Web/Themes/DYSHOES/Content/about/about.html'
$settings = Get-Content -LiteralPath $SettingsPath -Raw | ConvertFrom-Json
$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.ConnectionString)
if ($builder.DataSource -notin @('localhost', '.', '(local)', '127.0.0.1')) {
    throw 'Bu sayfa yükleyici yalnızca yerel SQL Server için hazırlanmıştır.'
}

$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
$connection.Open()
$transaction = $connection.BeginTransaction()
try {
    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = "SELECT * FROM Topic WITH (UPDLOCK) WHERE SystemName=N'AboutUs' AND Title=N'Hakkımızda'"
    $table = [System.Data.DataTable]::new()
    [void]([System.Data.SqlClient.SqlDataAdapter]::new($command).Fill($table))
    if ($table.Rows.Count -ne 1) { throw 'Yerel veritabanında tek bir Hakkımızda konusu bulunamadı.' }
    $topicId = [int]$table.Rows[0].Id

    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = "SELECT COUNT(*) FROM LocalizedProperty WHERE LocaleKeyGroup=N'Topic' AND EntityId=@id"
    [void]$command.Parameters.Add('@id', [System.Data.SqlDbType]::Int)
    $command.Parameters['@id'].Value = $topicId
    if ([int]$command.ExecuteScalar() -gt 0) { throw 'Hakkımızda sayfasında çevrilmiş içerik var; üzerine yazılmadı.' }

    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = "SELECT * FROM UrlRecord WHERE EntityName=N'Topic' AND EntityId=@id"
    [void]$command.Parameters.Add('@id', [System.Data.SqlDbType]::Int)
    $command.Parameters['@id'].Value = $topicId
    $urlTable = [System.Data.DataTable]::new()
    [void]([System.Data.SqlClient.SqlDataAdapter]::new($command).Fill($urlTable))

    function Convert-TableRows($DataTable) {
        @($DataTable.Rows | ForEach-Object {
            $record = [ordered]@{}
            foreach ($column in $DataTable.Columns) {
                $record[$column.ColumnName] = if ($_[$column.ColumnName] -is [DBNull]) { $null } else { $_[$column.ColumnName] }
            }
            [pscustomobject]$record
        })
    }

    New-Item -ItemType Directory -Path $BackupDirectory -Force | Out-Null
    $backupPath = Join-Path $BackupDirectory ('about-topic-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff') + '.json')
    [ordered]@{ Database=$builder.InitialCatalog; Topics=@(Convert-TableRows $table); UrlRecords=@(Convert-TableRows $urlTable) } |
        ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $backupPath -Encoding utf8

    $body = [IO.File]::ReadAllText($bodyPath)
    if (-not $body.Contains('DYSHOES-about-page')) { throw 'Hakkımızda sayfa içeriği bulunamadı.' }
    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = 'UPDATE Topic SET Body=@body,MetaTitle=@title,MetaDescription=@description,Published=1 WHERE Id=@id'
    [void]$command.Parameters.Add('@body', [System.Data.SqlDbType]::NVarChar, -1)
    [void]$command.Parameters.Add('@title', [System.Data.SqlDbType]::NVarChar, 400)
    [void]$command.Parameters.Add('@description', [System.Data.SqlDbType]::NVarChar, 4000)
    [void]$command.Parameters.Add('@id', [System.Data.SqlDbType]::Int)
    $command.Parameters['@body'].Value = $body
    $command.Parameters['@title'].Value = 'Hakkımızda | Elile Shoes'
    $command.Parameters['@description'].Value = '2001 yılından bu yana kuşaktan kuşağa aktarılan Elile Shoes ayakkabı üretim hikâyesi.'
    $command.Parameters['@id'].Value = $topicId
    if ($command.ExecuteNonQuery() -ne 1) { throw 'Hakkımızda kaydı güncellenemedi.' }

    $transaction.Commit()
    Write-Output "Hakkımızda sayfası PDF tasarımına göre güncellendi. Yedek: $backupPath"
}
catch {
    $transaction.Rollback()
    throw
}
finally {
    $connection.Dispose()
}
