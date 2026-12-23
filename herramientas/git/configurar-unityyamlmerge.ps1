# Configura UnityYAMLMerge (Smart Merge de Unity) para este repositorio (#64 · B24).
# Uso, desde la raíz del repositorio en PowerShell:
#   powershell -ExecutionPolicy Bypass -File herramientas/git/configurar-unityyamlmerge.ps1
#   powershell -ExecutionPolicy Bypass -File herramientas/git/configurar-unityyamlmerge.ps1 -RutaUnity "D:\Unity\6000.3.18f1"
#
# El error "no encuentra mergespecfile.txt" aparece cuando git llama a una copia del .exe fuera de
# su carpeta, o a una ruta con barras invertidas que git no interpreta bien. Este script usa el
# .exe dentro de la instalación de Unity y una ruta con barras normales.
param(
    [string]$RutaUnity = "",
    [string]$Version = "6000.3.18f1"
)
$ErrorActionPreference = "Stop"

$candidatas = @()
if ($RutaUnity) { $candidatas += $RutaUnity }
$candidatas += "$env:ProgramFiles\Unity\Hub\Editor\$Version"
$candidatas += "$env:ProgramFiles\Unity $Version"
$hub = Join-Path $env:APPDATA "UnityHub\secondaryInstallPath.json"
if (Test-Path $hub) {
    $extra = (Get-Content $hub -Raw).Trim().Trim('"')
    if ($extra) { $candidatas += (Join-Path $extra $Version) }
}

$exe = $null
foreach ($c in $candidatas) {
    $p = Join-Path $c "Editor\Data\Tools\UnityYAMLMerge.exe"
    if (Test-Path $p) { $exe = (Resolve-Path $p).Path; break }
}
if (-not $exe) {
    Write-Error "No se encontró UnityYAMLMerge.exe de Unity $Version. Pasa la carpeta de Unity con -RutaUnity."
}
$spec = Join-Path (Split-Path $exe) "mergespecfile.txt"
if (-not (Test-Path $spec)) {
    Write-Error "Falta $spec junto a UnityYAMLMerge.exe. Reinstala el editor desde Unity Hub."
}

$ruta = $exe -replace '\\', '/'
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'$ruta' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
# PowerShell 5.1 quita las comillas al pasar argumentos a git: se escapan con \" para que lleguen.
$cmd = "'$ruta' merge -p ""`$BASE"" ""`$REMOTE"" ""`$LOCAL"" ""`$MERGED"""
git config mergetool.unityyamlmerge.cmd ($cmd -replace '"', '\"')
git config mergetool.unityyamlmerge.trustExitCode false

Write-Host "Listo. UnityYAMLMerge configurado para este repositorio:"
Write-Host "  $exe"
Write-Host "Las escenas, prefabs y assets (.gitattributes: merge=unityyamlmerge) se fusionan con Smart Merge."
Write-Host "Si queda un conflicto, se resuelve con:  git mergetool --tool=unityyamlmerge"
