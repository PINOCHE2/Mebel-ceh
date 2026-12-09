param(
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not $Force) {
    $answer = Read-Host 'Это удалит ВСЕ данные БД и заново выполнит init/*.sql. Продолжить? (y/n)'
    if ($answer -notin @('y', 'Y', 'да', 'д')) {
        Write-Host 'Отменено.'
        exit 0
    }
}

Write-Host 'Удаление контейнеров и тома с данными...' -ForegroundColor Yellow
docker compose down -v
Write-Host 'Повторная инициализация...' -ForegroundColor Cyan
docker compose up -d --build

for ($i = 1; $i -le 40; $i++) {
    Start-Sleep -Seconds 2
    $status = (docker inspect --format '{{.State.Health.Status}}' mebel_db 2>$null)
    if ($status -eq 'healthy') {
        Write-Host 'БД пересоздана и готова.' -ForegroundColor Green
        exit 0
    }
}

Write-Host 'БД не стала healthy. Смотри логи: docker compose logs db' -ForegroundColor Yellow
exit 1
