param(
    [Parameter(Mandatory = $true)]
    [string]$File
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not (Test-Path $File)) { throw "Файл не найден: $File" }

Write-Host "Восстановление из $File ..." -ForegroundColor Cyan
cmd /c "type `"$File`" | docker compose exec -T db psql -U mebel -d mebel -v ON_ERROR_STOP=1"
if ($LASTEXITCODE -ne 0) { throw "Ошибка восстановления (код $LASTEXITCODE)" }
Write-Host 'Готово.' -ForegroundColor Green
