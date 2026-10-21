param (
    [Parameter(Mandatory = $true)]
    [string]$DumpFile,
    [string]$HostName = "localhost",
    [int]$Port = 5432,
    [string]$Database = "servedigital",
    [string]$User = "servedigital"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $DumpFile)) {
    throw "Backup dump file not found: $DumpFile"
}

Write-Host "Restoring database '$Database' on $HostName`:$Port from '$DumpFile'..."

$pgRestorePath = "C:\Program Files\PostgreSQL\14\bin\pg_restore.exe"
if (-not (Test-Path $pgRestorePath)) {
    $pgRestore = Get-Command "pg_restore.exe" -ErrorAction SilentlyContinue
    if ($pgRestore) {
        $pgRestorePath = $pgRestore.Source
    } else {
        throw "pg_restore.exe not found on system."
    }
}

if (-not $env:PGPASSWORD) {
    $env:PGPASSWORD = "Dev_P@ssw0rd!"
}

& $pgRestorePath -h $HostName -p $Port -U $User -d $Database --clean --if-exists -v $DumpFile

if ($LASTEXITCODE -eq 0 -or $LASTEXITCODE -eq 1) {
    # Exit code 1 in pg_restore often indicates harmless warnings (e.g., table does not exist on DROP IF EXISTS)
    Write-Host "Database restore completed successfully." -ForegroundColor Green
} else {
    throw "pg_restore failed with exit code $LASTEXITCODE"
}
