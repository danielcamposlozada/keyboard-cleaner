# Prueba de humo en Windows (la corre .github/workflows/windows.yml):
#  1. exporta las capturas dibujadas por la app (ventana y cortina a 1920x1080)
#  2. abre la ventana y la cortina en modo demostración y saca capturas de pantalla
#  3. bloqueo real: Ctrl + U (enviado por software) desbloquea y el temporizador también
#  4. la app sigue viva en la bandeja y se cierra limpia con --salir
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$log = Join-Path $Out 'registro.log'
$env:KEYSPA_LOG = $log

function Shot([string]$name) {
    [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point 2, 2   # sin «hover» en la captura
    Start-Sleep -Milliseconds 300
    $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
    $bmp.Save((Join-Path $Out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "captura: $name"
}
function Run([string[]]$a) { Start-Process $Exe -ArgumentList $a -PassThru }
function Expect([string]$text, [int]$seconds = 10) {
    $until = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $until) {
        if ((Test-Path $log) -and (Select-String -Path $log -SimpleMatch $text -Quiet)) { Write-Host "ok: $text"; return }
        Start-Sleep -Milliseconds 250
    }
    if (Test-Path $log) { Get-Content $log | Write-Host }
    throw "No apareció '$text' en el registro"
}

Write-Host "Pantalla: $([System.Windows.Forms.SystemInformation]::VirtualScreen)"

# 1. capturas dibujadas por la propia app
$p = Start-Process $Exe -ArgumentList '--exportar-capturas', (Join-Path $Out 'export') -PassThru -Wait
if ($p.ExitCode -ne 0) { throw "La exportación terminó con código $($p.ExitCode)" }

# 2. modo demostración (sin bloquear nada)
foreach ($tema in 'claro', 'oscuro') {
    $p = Run @('--demo-ventana', '--tema', $tema)
    Start-Sleep -Seconds 4
    if ($p.HasExited) { throw "La ventana de demostración se cerró sola (código $($p.ExitCode))" }
    Shot "ci-ventana-$tema"
    Stop-Process -Id $p.Id -Force
}
foreach ($modo in @(@('--demo-cortina', '--segundos', '118'), @('--demo-cortina', '--todo', '--segundos', '118'))) {
    $p = Run $modo
    Start-Sleep -Seconds 4
    if ($p.HasExited) { throw "La cortina de demostración se cerró sola (código $($p.ExitCode))" }
    Shot ("ci-cortina" + $(if ($modo -contains '--todo') { '-mouse' } else { '' }))
    Stop-Process -Id $p.Id -Force
}

# El ajuste «Apariencia» guardado (sin --tema) también cambia los colores.
$cfg = Join-Path $env:APPDATA 'KeySpa'
New-Item -ItemType Directory -Force $cfg | Out-Null
Set-Content -Path (Join-Path $cfg 'ajustes.json') -Value '{ "tema": "oscuro" }' -Encoding utf8
$p = Run @('--demo-ventana')
Start-Sleep -Seconds 4
if ($p.HasExited) { throw "La ventana de demostración se cerró sola (código $($p.ExitCode))" }
Shot 'ci-ventana-ajuste-oscuro'
Stop-Process -Id $p.Id -Force
$p = Run @('--demo-menu')
Start-Sleep -Seconds 4
Shot 'ci-menu-oscuro'
Stop-Process -Id $p.Id -Force
Remove-Item (Join-Path $cfg 'ajustes.json') -Force

$p = Run @('--demo-menu')
Start-Sleep -Seconds 4
Shot 'ci-menu'
Stop-Process -Id $p.Id -Force

# 3. bloqueo real con los ganchos de teclado y mouse
$app = Run @('--oculto')
Start-Sleep -Seconds 3
if ($app.HasExited) { throw "KeySpa se cerró al arrancar (código $($app.ExitCode))" }
Write-Host 'ok: sigue abierto en la bandeja'

Start-Process $Exe -ArgumentList '--teclado', '--segundos', '60' -Wait     # segunda instancia: pasa la orden y sale
Expect 'bloqueado teclado 60'
Start-Sleep -Seconds 2
Shot 'ci-bloqueo-real'
[System.Windows.Forms.SendKeys]::SendWait('^u')
Expect 'desbloqueado ctrl-u'

Start-Process $Exe -ArgumentList '--todo', '--segundos', '3' -Wait
Expect 'bloqueado todo 3'
Expect 'desbloqueado temporizador' 10

# 4. sigue vivo y se cierra limpio
if ($app.HasExited) { throw 'KeySpa se cerró durante la prueba' }
Start-Process $Exe -ArgumentList '--salir' -Wait
if (-not $app.WaitForExit(10000)) { throw 'KeySpa no se cerró con --salir' }
Write-Host "ok: cerrado con código $($app.ExitCode)"
if ($app.ExitCode -ne 0) { throw "Código de salida $($app.ExitCode)" }
Get-Content $log | Write-Host
