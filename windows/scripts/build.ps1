# Compila KeySpa para Windows y arma lo que se publica en cada versión:
#   dist/KeySpa-<versión>-windows-x64.zip    (portátil: un solo .exe)
#   dist/KeySpa-<versión>-windows-arm64.zip  (portátil, Windows en ARM)
#   dist/KeySpa-<versión>-setup.exe          (instalador por usuario, sin admin)
# Requiere el SDK de .NET 8 e Inno Setup 6 (choco install innosetup).
param([switch]$SinInstalador)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path "$PSScriptRoot/../.."
$version = (Get-Content "$root/VERSION" -Raw).Trim()
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

foreach ($rid in 'win-x64', 'win-arm64') {
    $out = Join-Path $dist $rid
    dotnet publish "$root/windows/KeySpa/KeySpa.csproj" -c Release -r $rid -o $out --nologo
    if ($LASTEXITCODE) { throw "dotnet publish $rid falló" }
    $pkg = Join-Path $dist "pkg-$rid"
    Remove-Item -Recurse -Force $pkg -ErrorAction SilentlyContinue
    New-Item -ItemType Directory $pkg | Out-Null
    Copy-Item "$out/KeySpa.exe" $pkg
    Copy-Item "$root/LICENSE" "$pkg/LICENSE.txt"
    Copy-Item "$root/windows/KeySpa/Fonts/OFL-*.txt" $pkg
    $arch = $rid.Substring(4)
    $zip = Join-Path $dist "KeySpa-$version-windows-$arch.zip"
    Remove-Item $zip -ErrorAction SilentlyContinue
    Compress-Archive -Path "$pkg/*" -DestinationPath $zip
    Write-Host "Listo: $zip"
}

if (-not $SinInstalador) {
    $iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) { throw 'No se encontró Inno Setup 6 (ISCC.exe).' }
    & $iscc "/DMyAppVersion=$version" "/DRoot=$root" "$root/windows/installer/KeySpa.iss"
    if ($LASTEXITCODE) { throw 'Inno Setup falló' }
    Write-Host "Listo: $dist/KeySpa-$version-setup.exe"
}
