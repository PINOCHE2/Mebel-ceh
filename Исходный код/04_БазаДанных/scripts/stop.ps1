$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
docker compose stop
Write-Host 'PostgreSQL остановлен (данные сохранены в томе mebel_pgdata).' -ForegroundColor Green
