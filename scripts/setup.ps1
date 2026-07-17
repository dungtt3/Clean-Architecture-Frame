# One-shot environment setup:
#   docker compose up -> create DB -> EF migrations -> enable CDC -> register Debezium connector.
# Run from the repository root:  .\scripts\setup.ps1
$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot

Write-Host "==> Starting containers (sqlserver, mongo, redis, kafka, debezium connect, clickhouse)..." -ForegroundColor Cyan
docker compose -f docker/docker-compose.yml up -d
if ($LASTEXITCODE -ne 0) { throw "docker compose up failed" }

Write-Host "==> Waiting for SQL Server to become healthy..." -ForegroundColor Cyan
$deadline = (Get-Date).AddMinutes(3)
while ($true) {
    docker exec banking-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P Your_password123 -C -Q "SELECT 1" -b *> $null
    if ($LASTEXITCODE -eq 0) { break }
    if ((Get-Date) -gt $deadline) { throw "SQL Server did not become ready in time." }
    Start-Sleep -Seconds 5
}
Write-Host "    SQL Server is up." -ForegroundColor Green

Write-Host "==> Creating BankingDb if missing..." -ForegroundColor Cyan
docker exec banking-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P Your_password123 -C -b `
    -Q "IF DB_ID('BankingDb') IS NULL CREATE DATABASE BankingDb"
if ($LASTEXITCODE -ne 0) { throw "Failed to create BankingDb" }

Write-Host "==> Applying EF Core migrations..." -ForegroundColor Cyan
dotnet tool restore
dotnet ef database update --project src/Banking.Infrastructure --startup-project src/Banking.WebApi
if ($LASTEXITCODE -ne 0) { throw "EF migration failed" }

Write-Host "==> Enabling CDC on BankingDb (Accounts, Transactions)..." -ForegroundColor Cyan
docker exec banking-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P Your_password123 -C -b `
    -i /scripts/init-cdc.sql
if ($LASTEXITCODE -ne 0) { throw "Enabling CDC failed" }

Write-Host "==> Waiting for Kafka Connect REST API..." -ForegroundColor Cyan
$deadline = (Get-Date).AddMinutes(3)
while ($true) {
    try {
        Invoke-RestMethod -Uri "http://localhost:8083/" -TimeoutSec 5 | Out-Null
        break
    } catch {
        if ((Get-Date) -gt $deadline) { throw "Kafka Connect did not become ready in time." }
        Start-Sleep -Seconds 5
    }
}
Write-Host "    Kafka Connect is up." -ForegroundColor Green

Write-Host "==> Registering the Debezium SQL Server connector..." -ForegroundColor Cyan
$connectorJson = Get-Content docker/debezium/register-connector.json -Raw
$connector = $connectorJson | ConvertFrom-Json
$existing = $null
try { $existing = Invoke-RestMethod -Uri "http://localhost:8083/connectors/$($connector.name)" } catch {}
if ($null -eq $existing) {
    Invoke-RestMethod -Method Post -Uri "http://localhost:8083/connectors" `
        -ContentType "application/json" -Body $connectorJson | Out-Null
    Write-Host "    Connector created." -ForegroundColor Green
} else {
    $configBody = $connector.config | ConvertTo-Json
    Invoke-RestMethod -Method Put -Uri "http://localhost:8083/connectors/$($connector.name)/config" `
        -ContentType "application/json" -Body $configBody | Out-Null
    Write-Host "    Connector already existed - config updated." -ForegroundColor Green
}

Start-Sleep -Seconds 5
$status = Invoke-RestMethod -Uri "http://localhost:8083/connectors/$($connector.name)/status"
Write-Host "==> Connector state: $($status.connector.state); tasks: $(($status.tasks | ForEach-Object { $_.state }) -join ', ')" -ForegroundColor Cyan

Write-Host ""
Write-Host "Setup complete. Next steps:" -ForegroundColor Green
Write-Host "  1. dotnet run --project src/Banking.WebApi    (API + Swagger at http://localhost:5124/swagger)"
Write-Host "  2. dotnet run --project src/Banking.Web       (MVC GUI at http://localhost:5016)"
