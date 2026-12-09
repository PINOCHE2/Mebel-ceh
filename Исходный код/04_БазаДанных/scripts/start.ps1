$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host 'Docker не найден. Установи Docker Desktop и перезапусти терминал.' -ForegroundColor Red
    exit 1
}

Write-Host 'Запуск PostgreSQL в Docker...' -ForegroundColor Cyan
docker compose up -d --build

$healthy = $false
for ($i = 1; $i -le 40; $i++) {
    Start-Sleep -Seconds 2
    $status = (docker inspect --format '{{.State.Health.Status}}' mebel_db 2>$null)
    if ($status -eq 'healthy') { $healthy = $true; break }
    Write-Host ("  ожидание БД... {0}/40 ({1})" -f $i, $status)
}

if (-not $healthy) {
    Write-Host 'БД не стала healthy. Смотри логи: docker compose logs db' -ForegroundColor Yellow
    exit 1
}

Write-Host ''
Write-Host 'Готово. PostgreSQL запущен.' -ForegroundColor Green
Write-Host '  Host:     localhost'
Write-Host '  Port:     5432'
Write-Host '  Database: mebel'
Write-Host '  User:     mebel'
Write-Host '  Password: mebel_dev_2026'
Write-Host ''
Write-Host 'Веб-клиент Adminer: http://localhost:8080' -ForegroundColor Green
Write-Host '  System: PostgreSQL, Server: db, Username: mebel, Password: mebel_dev_2026, Database: mebel'
