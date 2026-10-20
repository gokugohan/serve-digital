$ErrorActionPreference = "Stop"

Write-Host "================================================="
Write-Host "  SERVE Digital - Build and Test Pipeline"
Write-Host "================================================="
Write-Host ""

$repoRoot = (Resolve-Path "$PSScriptRoot\..").Path
Set-Location $repoRoot

Write-Host "[1/3] Building .NET 10 solution..."
dotnet build ServeDigital.slnx
if ($LASTEXITCODE -ne 0) {
    throw "Backend build failed."
}
Write-Host "  Backend build succeeded."

Write-Host "[2/3] Running automated tests..."
dotnet test ServeDigital.slnx --no-build --verbosity normal
if ($LASTEXITCODE -ne 0) {
    throw "Automated tests failed."
}
Write-Host "  Automated tests passed."

Write-Host "[3/3] Building Next.js frontend..."
Push-Location "$repoRoot\frontend\serve-digital-web"
try {
    npm run build
    if ($LASTEXITCODE -ne 0) {
        throw "Frontend build failed."
    }
}
finally {
    Pop-Location
}
Write-Host "  Frontend build succeeded."

Write-Host "================================================="
Write-Host "  All builds and tests completed successfully!   "
Write-Host "================================================="
