param(
    [string]$ServerInstance = "localhost",
    [string]$DatabaseName = "Dyshose",
    [string]$OutputPath = "$env:USERPROFILE\Desktop\Dyshose_SQL2019_OneFile_NoTran.sql"
)

$ErrorActionPreference = "Stop"

function Load-SmoAssembly {
    $assemblyNames = @(
        "Microsoft.SqlServer.Smo",
        "Microsoft.SqlServer.SmoExtended",
        "Microsoft.SqlServer.ConnectionInfo",
        "Microsoft.SqlServer.SqlEnum"
    )

    foreach ($assemblyName in $assemblyNames) {
        try {
            Add-Type -AssemblyName $assemblyName -ErrorAction Stop
        }
        catch {
            $null = [System.Reflection.Assembly]::LoadWithPartialName($assemblyName)
        }
    }
}

function New-SqlConnection {
    param(
        [string]$Server,
        [string]$Database
    )

    $connectionString = "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
    $connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
    $connection.Open()
    return $connection
}

function Invoke-Scalar {
    param(
        [System.Data.SqlClient.SqlConnection]$Connection,
        [string]$CommandText
    )

    $command = $Connection.CreateCommand()
    $command.CommandText = $CommandText
    return $command.ExecuteScalar()
}

function Invoke-Query {
    param(
        [System.Data.SqlClient.SqlConnection]$Connection,
        [string]$CommandText
    )

    $command = $Connection.CreateCommand()
    $command.CommandText = $CommandText
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    $table = New-Object System.Data.DataTable
    $null = $adapter.Fill($table)
    return $table
}

function Convert-BytesToHex {
    param([byte[]]$Bytes)

    if ($null -eq $Bytes -or $Bytes.Length -eq 0) {
        return "0x"
    }

    $builder = New-Object System.Text.StringBuilder ("0x")
    foreach ($b in $Bytes) {
        [void]$builder.Append($b.ToString("X2"))
    }
    return $builder.ToString()
}

function Format-SqlValue {
    param(
        $Value,
        [string]$DataType
    )

    if ($null -eq $Value -or $Value -is [System.DBNull]) {
        return "NULL"
    }

    switch ($DataType.ToLowerInvariant()) {
        "bit" { return ($(if ([bool]$Value) { "1" } else { "0" })) }
        "tinyint" { return [string]$Value }
        "smallint" { return [string]$Value }
        "int" { return [string]$Value }
        "bigint" { return [string]$Value }
        "decimal" { return ([System.Convert]::ToDecimal($Value)).ToString([System.Globalization.CultureInfo]::InvariantCulture) }
        "numeric" { return ([System.Convert]::ToDecimal($Value)).ToString([System.Globalization.CultureInfo]::InvariantCulture) }
        "money" { return ([System.Convert]::ToDecimal($Value)).ToString([System.Globalization.CultureInfo]::InvariantCulture) }
        "smallmoney" { return ([System.Convert]::ToDecimal($Value)).ToString([System.Globalization.CultureInfo]::InvariantCulture) }
        "float" { return ([System.Convert]::ToDouble($Value)).ToString("R", [System.Globalization.CultureInfo]::InvariantCulture) }
        "real" { return ([System.Convert]::ToSingle($Value)).ToString("R", [System.Globalization.CultureInfo]::InvariantCulture) }
        "uniqueidentifier" { return "'" + $Value.ToString().Replace("'", "''") + "'" }
        "date" { return "'" + ([datetime]$Value).ToString("yyyy-MM-dd", [System.Globalization.CultureInfo]::InvariantCulture) + "'" }
        "datetime" { return "'" + ([datetime]$Value).ToString("yyyy-MM-ddTHH:mm:ss.fff", [System.Globalization.CultureInfo]::InvariantCulture) + "'" }
        "datetime2" { return "'" + ([datetime]$Value).ToString("yyyy-MM-ddTHH:mm:ss.fffffff", [System.Globalization.CultureInfo]::InvariantCulture) + "'" }
        "smalldatetime" { return "'" + ([datetime]$Value).ToString("yyyy-MM-ddTHH:mm:ss", [System.Globalization.CultureInfo]::InvariantCulture) + "'" }
        "datetimeoffset" { return "'" + ([datetimeoffset]$Value).ToString("yyyy-MM-ddTHH:mm:ss.fffffffzzz", [System.Globalization.CultureInfo]::InvariantCulture) + "'" }
        "time" { return "'" + ([timespan]$Value).ToString() + "'" }
        "binary" { return Convert-BytesToHex -Bytes ([byte[]]$Value) }
        "varbinary" { return Convert-BytesToHex -Bytes ([byte[]]$Value) }
        "image" { return Convert-BytesToHex -Bytes ([byte[]]$Value) }
        "rowversion" { return Convert-BytesToHex -Bytes ([byte[]]$Value) }
        "timestamp" { return Convert-BytesToHex -Bytes ([byte[]]$Value) }
        "xml" { return "N'" + $Value.ToString().Replace("'", "''") + "'" }
        default {
            if ($Value -is [byte[]]) {
                return Convert-BytesToHex -Bytes $Value
            }

            return "N'" + $Value.ToString().Replace("'", "''") + "'"
        }
    }
}

function Write-ScriptLines {
    param(
        [System.IO.StreamWriter]$Writer,
        [System.Collections.IEnumerable]$Lines
    )

    foreach ($line in $Lines) {
        if ($null -ne $line) {
            $Writer.WriteLine($line)
        }
    }
}

Load-SmoAssembly

$server = New-Object Microsoft.SqlServer.Management.Smo.Server $ServerInstance
$database = $server.Databases[$DatabaseName]
if ($null -eq $database) {
    throw "Database '$DatabaseName' was not found on server '$ServerInstance'."
}

$sqlConnection = New-SqlConnection -Server $ServerInstance -Database $DatabaseName
$parentDir = Split-Path -Parent $OutputPath
if (-not [string]::IsNullOrWhiteSpace($parentDir) -and -not (Test-Path $parentDir)) {
    New-Item -Path $parentDir -ItemType Directory | Out-Null
}

$utf8NoBom = New-Object System.Text.UTF8Encoding $false
$writer = New-Object System.IO.StreamWriter($OutputPath, $false, $utf8NoBom)

try {
    $writer.NewLine = "`r`n"
    $writer.WriteLine("-- Dyshose full database export with schema and data")
    $writer.WriteLine("-- Generated on $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")")
    $writer.WriteLine("SET ANSI_NULLS ON;")
    $writer.WriteLine("SET QUOTED_IDENTIFIER ON;")
    $writer.WriteLine("SET NOCOUNT ON;")
    $writer.WriteLine("SET XACT_ABORT OFF;")
    $writer.WriteLine("SET IMPLICIT_TRANSACTIONS OFF;")
    $writer.WriteLine("GO")
    $writer.WriteLine("")
    $writer.WriteLine("IF DB_ID(N'$DatabaseName') IS NULL")
    $writer.WriteLine("    CREATE DATABASE [$DatabaseName];")
    $writer.WriteLine("GO")
    $writer.WriteLine("USE [$DatabaseName];")
    $writer.WriteLine("GO")
    $writer.WriteLine("")

    $schemaOptions = New-Object Microsoft.SqlServer.Management.Smo.ScriptingOptions
    $schemaOptions.ScriptDrops = $false
    $schemaOptions.WithDependencies = $false
    $schemaOptions.Indexes = $true
    $schemaOptions.DriAll = $false
    $schemaOptions.DriDefaults = $true
    $schemaOptions.DriPrimaryKey = $true
    $schemaOptions.DriUniqueKeys = $true
    $schemaOptions.DriChecks = $true
    $schemaOptions.Triggers = $false
    $schemaOptions.FullTextIndexes = $true
    $schemaOptions.SchemaQualify = $true
    $schemaOptions.SchemaQualifyForeignKeysReferences = $true
    $schemaOptions.IncludeHeaders = $true
    $schemaOptions.NoCollation = $false
    $schemaOptions.ToFileOnly = $false
    $schemaOptions.TargetServerVersion = [Microsoft.SqlServer.Management.Smo.SqlServerVersion]::Version150

    $foreignKeyOptions = New-Object Microsoft.SqlServer.Management.Smo.ScriptingOptions
    $foreignKeyOptions.DriForeignKeys = $true
    $foreignKeyOptions.SchemaQualify = $true
    $foreignKeyOptions.SchemaQualifyForeignKeysReferences = $true
    $foreignKeyOptions.IncludeHeaders = $true
    $foreignKeyOptions.TargetServerVersion = [Microsoft.SqlServer.Management.Smo.SqlServerVersion]::Version150

    $triggerOptions = New-Object Microsoft.SqlServer.Management.Smo.ScriptingOptions
    $triggerOptions.Triggers = $true
    $triggerOptions.IncludeHeaders = $true
    $triggerOptions.SchemaQualify = $true
    $triggerOptions.TargetServerVersion = [Microsoft.SqlServer.Management.Smo.SqlServerVersion]::Version150

    foreach ($table in ($database.Tables | Where-Object { -not $_.IsSystemObject } | Sort-Object Schema, Name)) {
        $tableScript = $table.Script($schemaOptions)
        Write-ScriptLines -Writer $writer -Lines $tableScript
        $writer.WriteLine("GO")
        $writer.WriteLine("")
    }

    $otherObjects = @()
    $otherObjects += $database.UserDefinedDataTypes | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.UserDefinedTableTypes | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.UserDefinedFunctions | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.StoredProcedures | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.Views | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.Sequences | Where-Object { -not $_.IsSystemObject }
    $otherObjects += $database.Synonyms | Where-Object { -not $_.IsSystemObject }

    foreach ($obj in ($otherObjects | Sort-Object Urn)) {
        $script = $obj.Script($schemaOptions)
        Write-ScriptLines -Writer $writer -Lines $script
        $writer.WriteLine("GO")
        $writer.WriteLine("")
    }

    $writer.WriteLine("-- Disable constraints and triggers before data load")
    foreach ($table in ($database.Tables | Where-Object { -not $_.IsSystemObject } | Sort-Object Schema, Name)) {
        $schemaName = $table.Schema.Replace("]", "]]")
        $tableName = $table.Name.Replace("]", "]]")
        $writer.WriteLine("ALTER TABLE [$schemaName].[$tableName] NOCHECK CONSTRAINT ALL;")
        $writer.WriteLine("GO")
        $writer.WriteLine("DISABLE TRIGGER ALL ON [$schemaName].[$tableName];")
        $writer.WriteLine("GO")
    }
    $writer.WriteLine("")

    $userTablesQuery = @"
SELECT
    s.name AS SchemaName,
    t.name AS TableName
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name;
"@

    $userTables = New-Object System.Collections.Generic.List[object]
    $userTablesCommand = $sqlConnection.CreateCommand()
    $userTablesCommand.CommandText = $userTablesQuery
    $userTablesReader = $userTablesCommand.ExecuteReader()
    try {
        while ($userTablesReader.Read()) {
            $userTables.Add([pscustomobject]@{
                    SchemaName = [string]$userTablesReader["SchemaName"]
                    TableName = [string]$userTablesReader["TableName"]
                })
        }
    }
    finally {
        $userTablesReader.Close()
    }

    $columnMetadataQuery = @"
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS DataType,
    c.column_id AS ColumnId,
    c.is_identity AS IsIdentity,
    c.is_computed AS IsComputed
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, c.column_id;
"@

    $columnsByTable = @{}
    $columnCommand = $sqlConnection.CreateCommand()
    $columnCommand.CommandText = $columnMetadataQuery
    $columnReader = $columnCommand.ExecuteReader()
    try {
        while ($columnReader.Read()) {
            $schemaName = [string]$columnReader["SchemaName"]
            $tableName = [string]$columnReader["TableName"]
            $key = "$schemaName.$tableName"
            if (-not $columnsByTable.ContainsKey($key)) {
                $columnsByTable[$key] = New-Object System.Collections.Generic.List[object]
            }
            $columnsByTable[$key].Add([pscustomobject]@{
                    ColumnName = [string]$columnReader["ColumnName"]
                    DataType = [string]$columnReader["DataType"]
                    ColumnId = [int]$columnReader["ColumnId"]
                    IsIdentity = [bool]$columnReader["IsIdentity"]
                    IsComputed = [bool]$columnReader["IsComputed"]
                })
        }
    }
    finally {
        $columnReader.Close()
    }

    foreach ($tableRow in $userTables) {
        $schemaName = [string]$tableRow.SchemaName
        $tableName = [string]$tableRow.TableName
        $key = "$schemaName.$tableName"
        $columnInfo = @($columnsByTable[$key] | Where-Object { -not $_.IsComputed } | Sort-Object ColumnId)
        if ($columnInfo.Count -eq 0) {
            continue
        }

        $escapedSchemaName = $schemaName.Replace("]", "]]")
        $escapedTableName = $tableName.Replace("]", "]]")
        $qualifiedTable = "[$escapedSchemaName].[$escapedTableName]"
        $selectColumns = ($columnInfo | ForEach-Object { "[" + $_.ColumnName.Replace("]", "]]") + "]" }) -join ", "
        $insertColumns = $selectColumns
        $hasIdentity = ($columnInfo | Where-Object IsIdentity).Count -gt 0

        $writer.WriteLine("-- Data for $qualifiedTable")
        if ($hasIdentity) {
            $writer.WriteLine("SET IDENTITY_INSERT $qualifiedTable ON;")
            $writer.WriteLine("GO")
        }

        $dataCommand = $sqlConnection.CreateCommand()
        $dataCommand.CommandTimeout = 0
        $dataCommand.CommandText = "SELECT $selectColumns FROM $qualifiedTable"
        $dataReader = $dataCommand.ExecuteReader()
        try {
            while ($dataReader.Read()) {
                $values = New-Object System.Collections.Generic.List[string]
                foreach ($column in $columnInfo) {
                    $rawValue = $dataReader[$column.ColumnName]
                    $values.Add((Format-SqlValue -Value $rawValue -DataType $column.DataType))
                }
                $writer.WriteLine("INSERT INTO $qualifiedTable ($insertColumns) VALUES (" + ($values -join ", ") + ");")
            }
        }
        finally {
            $dataReader.Close()
        }

        if ($hasIdentity) {
            $writer.WriteLine("GO")
            $writer.WriteLine("SET IDENTITY_INSERT $qualifiedTable OFF;")
        }
        $writer.WriteLine("GO")
        $writer.WriteLine("")
    }

    $foreignKeys = $database.Tables |
        Where-Object { -not $_.IsSystemObject } |
        ForEach-Object { $_.ForeignKeys } |
        Where-Object { $_ -ne $null }
    foreach ($foreignKey in ($foreignKeys | Sort-Object Urn)) {
        $script = $foreignKey.Script($foreignKeyOptions)
        Write-ScriptLines -Writer $writer -Lines $script
        $writer.WriteLine("GO")
        $writer.WriteLine("")
    }

    foreach ($table in ($database.Tables | Where-Object { -not $_.IsSystemObject } | Sort-Object Schema, Name)) {
        foreach ($trigger in ($table.Triggers | Where-Object { -not $_.IsSystemObject } | Sort-Object Name)) {
            $script = $trigger.Script($triggerOptions)
            Write-ScriptLines -Writer $writer -Lines $script
            $writer.WriteLine("GO")
            $writer.WriteLine("")
        }
    }

    $writer.WriteLine("-- Re-enable constraints and triggers after data load")
    foreach ($table in ($database.Tables | Where-Object { -not $_.IsSystemObject } | Sort-Object Schema, Name)) {
        $schemaName = $table.Schema.Replace("]", "]]")
        $tableName = $table.Name.Replace("]", "]]")
        $writer.WriteLine("ENABLE TRIGGER ALL ON [$schemaName].[$tableName];")
        $writer.WriteLine("GO")
        $writer.WriteLine("ALTER TABLE [$schemaName].[$tableName] WITH CHECK CHECK CONSTRAINT ALL;")
        $writer.WriteLine("GO")
    }
}
finally {
    $writer.Dispose()
    $sqlConnection.Dispose()
}

Write-Host "Created $OutputPath"
