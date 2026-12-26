param([string]$Unity)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $Unity) {
    $hub = Join-Path $env:ProgramFiles 'Unity\Hub\Editor'
    $Unity = Get-ChildItem "$hub\6000.3.*\Editor\Unity.exe" -File -ErrorAction SilentlyContinue |
        Sort-Object { [int]($_.Directory.Parent.Name.Split('.')[2].Split('f')[0]) } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Unity -or -not (Test-Path -LiteralPath $Unity)) { throw 'Falta Unity 6.3. Indica su ruta con -Unity.' }
$log = Join-Path $root 'Compilacion.log'
$exe = Join-Path $root 'Builds\Windows\OperacionSilencio.exe'
$flags = "-batchmode -quit -projectPath `"$root`" -buildTarget Win64 -executeMethod Silencio.Editor.WindowsBuild.Build -logFile `"$log`""
$proc = Start-Process -FilePath $Unity -ArgumentList $flags -Wait -PassThru
if ($proc.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $exe)) {
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 45 }
    throw "No se pudo compilar. Comprueba la licencia, el soporte Windows y el registro: $log"
}
Write-Host "Juego: $exe"
