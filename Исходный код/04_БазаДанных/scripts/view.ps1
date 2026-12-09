# ============================================================
#  Открывает веб-интерфейс pgweb для просмотра БД «Мебельный цех»
#  Схемы, таблицы, поля, индексы и SQL-запросы — в браузере.
# ============================================================
$ErrorActionPreference = 'Stop'

$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$pgweb = Join-Path $root 'tools\pgweb\pgweb.exe'
$port = 8081

if (-not (Test-Path $pgweb)) {
    Write-Host 'pgweb не найден. Ожидался файл:' -ForegroundColor Red
    Write-Host "  $pgweb"
    Write-Host 'Скачайте pgweb_windows_amd64.zip с https://github.com/sosedoff/pgweb/releases'
    Write-Host 'и распакуйте pgweb.exe в tools\pgweb\.'
    exit 1
}

# Куда подключаться: сначала портативный PostgreSQL (55432), иначе Docker (5432).
$url = 'postgres://postgres@localhost:55432/mebel?sslmode=disable'
try {
    $tcp = New-Object System.Net.Sockets.TcpClient
    $tcp.Connect('localhost', 55432)
    $tcp.Close()
} catch {
    $url = 'postgres://mebel:mebel_dev_2026@localhost:5432/mebel?sslmode=disable'
}

$listening = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
if (-not $listening) {
    Write-Host 'Запуск pgweb...' -ForegroundColor Cyan
    Start-Process -FilePath $pgweb -WindowStyle Hidden -ArgumentList @(
        '--url', $url,
        '--listen', "$port",
        '--skip-open'
    )
    Start-Sleep -Seconds 2
}

Write-Host "Открываю http://localhost:$port" -ForegroundColor Green
Start-Process "http://localhost:$port"
