$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

$backupDir = Join-Path (Get-Location) 'backups'
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
$file = Join-Path $backupDir ("mebel_{0:yyyyMMdd_HHmmss}.sql" -f (Get-Date))

$dump = docker compose exec -T db pg_dump -U mebel -d mebel --clean --if-exists
[System.IO.File]::WriteAllText($file, ($dump -join "`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Бэкап сохранён: $file" -ForegroundColor Green
