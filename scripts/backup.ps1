param (
    [string]$HostName = "localhost",
    [int]$Port = 5432,
    [string]$Database = "servedigital",
    [string]$User = "servedigital",
    [string]$BackupDir = "$PSScriptRoot\..\backups"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null
}

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$dumpFile = Join-Path $BackupDir "${Database}_${timestamp}.dump"

Write-Host "Backing up database '$Database' from $HostName`:$Port to '$dumpFile'..."

$pgDumpPath = "C:\Program Files\PostgreSQL\14\bin\pg_dump.exe"
if (-not (Test-Path $pgDumpPath)) {
    $pgDump = Get-Command "pg_dump.exe" -ErrorAction SilentlyContinue
    if ($pgDump) {
        $pgDumpPath = $pgDump.Source
    } else {
        throw "pg_dump.exe not found on system."
    }
}

if (-not $env:PGPASSWORD) {
    $env:PGPASSWORD = "Dev_P@ssw0rd!"
}

& $pgDumpPath -h $HostName -p $Port -U $User -F c -b -v -f $dumpFile $Database

if ($LASTEXITCODE -eq 0) {
    $size = (Get-Item $dumpFile).Length / 1KB
    Write-Host "Backup completed successfully: $dumpFile ($([math]::Round($size, 2)) KB)" -ForegroundColor Green
} else {
    throw "pg_dump failed with exit code $LASTEXITCODE"
}
