param(
    [string]$SettingsPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'src/Presentation/Nop.Web/App_Data/appsettings.json'),
    [Parameter(Mandatory)][string]$BackupDirectory
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$contentDir = Join-Path $repoRoot 'src/Presentation/Nop.Web/Themes/DYSHOES/Content/legal'
$settings = Get-Content -LiteralPath $SettingsPath -Raw | ConvertFrom-Json
$builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.ConnectionString)
if ($builder.DataSource -notin @('localhost', '.', '(local)', '127.0.0.1')) { throw 'Bu içerik yükleyici yalnızca yerel SQL Server için hazırlanmıştır.' }
$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
$connection.Open()
$transaction = $connection.BeginTransaction()
try {
    function Invoke-LegalQuery([string]$Sql, [hashtable]$Parameters = @{}) {
        $command = $connection.CreateCommand()
        $command.Transaction = $transaction
        $command.CommandText = $Sql
        foreach ($key in $Parameters.Keys) {
            $value = $Parameters[$key]
            if ($value -is [int]) { [void]$command.Parameters.Add($key, [System.Data.SqlDbType]::Int); $command.Parameters[$key].Value = $value }
            else { [void]$command.Parameters.Add($key, [System.Data.SqlDbType]::NVarChar, -1); $command.Parameters[$key].Value = [string]$value }
        }
        $table = [System.Data.DataTable]::new()
        $adapter = [System.Data.SqlClient.SqlDataAdapter]::new($command)
        [void]$adapter.Fill($table)
        return ,$table
    }
    $topics = Invoke-LegalQuery "SELECT Id,SystemName,Title,Body,MetaTitle,MetaDescription,Published FROM Topic WITH (UPDLOCK) WHERE Title IN (N'Gizlilik Politikası',N'Çerez Politikası',N'Satış Sözleşmesi')"
    $ids = @{}
    foreach ($title in @('Gizlilik Politikası', 'Çerez Politikası', 'Satış Sözleşmesi')) {
        $matches = @($topics.Rows | Where-Object { $_.Title -eq $title })
        if ($matches.Count -ne 1) { throw "Tek bir sayfa bekleniyor: $title" }
        $ids[$title] = [int]$matches[0].Id
    }
    $privacyId = $ids['Gizlilik Politikası']; $cookieId = $ids['Çerez Politikası']; $saleId = $ids['Satış Sözleşmesi']
    $urlRows = Invoke-LegalQuery 'SELECT * FROM UrlRecord WHERE EntityName=N''Topic'' AND EntityId IN (@privacy,@cookie,@sale)' @{ '@privacy'=$privacyId; '@cookie'=$cookieId; '@sale'=$saleId }
    $localized = Invoke-LegalQuery 'SELECT * FROM LocalizedProperty WHERE LocaleKeyGroup=N''Topic'' AND EntityId IN (@privacy,@cookie,@sale)' @{ '@privacy'=$privacyId; '@cookie'=$cookieId; '@sale'=$saleId }
    if ($localized.Rows.Count -gt 0) { throw 'Yerelleştirilmiş içerik bulundu; üzerine yazmadan önce dil bazında değerlendirilmelidir.' }
    New-Item -ItemType Directory -Path $BackupDirectory -Force | Out-Null
    function Convert-LegalRows($Table) {
        @($Table.Rows | ForEach-Object {
            $record = [ordered]@{}
            foreach ($column in $Table.Columns) { $record[$column.ColumnName] = if ($_[$column.ColumnName] -is [DBNull]) { $null } else { $_[$column.ColumnName] } }
            [pscustomobject]$record
        })
    }
    $backupPath = Join-Path $BackupDirectory ('legal-topics-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff') + '.json')
    [ordered]@{ Database=$builder.InitialCatalog; Topics=@(Convert-LegalRows $topics); UrlRecords=@(Convert-LegalRows $urlRows) } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $backupPath -Encoding utf8

    foreach ($item in @(
        @{ Id=$cookieId; SystemName='CookiePolicy'; Title='Çerez Politikası'; File='cookies.html'; Description='Çerezler ve internet sitemizdeki kullanım amaçları hakkında bilgilendirme.' },
        @{ Id=$privacyId; SystemName='PrivacyInfo'; Title='Gizlilik Politikası'; File='privacy.html'; Description='Kişisel verilerinizin gizliliği ve korunmasına ilişkin bilgilendirme.' },
        @{ Id=$saleId; SystemName='ConditionsOfUse'; Title='Satış Sözleşmesi'; File='sales.html'; Description='Alışveriş, ödeme, teslimat ve iade süreçlerine ilişkin satış koşulları.' }
    )) {
        $body = [IO.File]::ReadAllText((Join-Path $contentDir $item.File))
        if (-not $body.Contains('DYSHOES-legal-layout')) { throw 'Beklenen içerik şablonu bulunamadı.' }
        [void](Invoke-LegalQuery 'UPDATE Topic SET SystemName=@system,Title=@title,Body=@body,MetaTitle=@title,MetaDescription=@description,Published=1 WHERE Id=@id' @{ '@id'=$item.Id; '@system'=$item.SystemName; '@title'=$item.Title; '@body'=$body; '@description'=$item.Description })
    }
    # Keep existing footer entity IDs; repair privacy aliases and give cookies their own URL.
    [void](Invoke-LegalQuery @'
IF EXISTS (SELECT 1 FROM UrlRecord WHERE Slug IN (N'privacy-notice',N'cerez-politikasi') AND (EntityName<>N'Topic' OR EntityId NOT IN (@privacy,@cookie)))
    THROW 51000, N'Politika URL adresi başka bir içerik tarafından kullanılıyor.', 1;
UPDATE UrlRecord SET EntityId=@privacy WHERE EntityName=N'Topic' AND EntityId IN (@privacy,@cookie) AND Slug IN (N'privacy-notice',N'privacy',N'privacyinfo');
UPDATE UrlRecord SET IsActive=0 WHERE EntityName=N'Topic' AND EntityId IN (@privacy,@cookie) AND LanguageId=0;
IF EXISTS (SELECT 1 FROM UrlRecord WHERE Slug=N'privacy-notice' AND LanguageId=0)
    UPDATE UrlRecord SET IsActive=1 WHERE Slug=N'privacy-notice' AND EntityName=N'Topic' AND EntityId=@privacy AND LanguageId=0;
ELSE INSERT INTO UrlRecord (EntityId,EntityName,Slug,IsActive,LanguageId) VALUES (@privacy,N'Topic',N'privacy-notice',1,0);
IF EXISTS (SELECT 1 FROM UrlRecord WHERE Slug=N'cerez-politikasi' AND LanguageId=0)
    UPDATE UrlRecord SET EntityId=@cookie,IsActive=1 WHERE Slug=N'cerez-politikasi' AND EntityName=N'Topic' AND LanguageId=0;
ELSE INSERT INTO UrlRecord (EntityId,EntityName,Slug,IsActive,LanguageId) VALUES (@cookie,N'Topic',N'cerez-politikasi',1,0);
'@ @{ '@privacy'=$privacyId; '@cookie'=$cookieId })
    $transaction.Commit()
    Write-Output "Üç içerik sayfası güncellendi. Yedek: $backupPath"
} catch {
    $transaction.Rollback()
    throw
} finally {
    $connection.Dispose()
}
