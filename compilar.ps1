# Compila el plugin Tormented Souls Ultra-Wide (edición OPT).
# Requisito: BepInEx 6 IL2CPP (release del mod) instalado y ejecutado una vez,
# para que existan los ensamblados de interop en BepInEx\interop.
param(
    [string]$GamePath = ''
)
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
# Usa -GamePath si se indica; si no, busca en rutas habituales de Steam.
$candidates = @(
    'E:\SteamLibrary\steamapps\common\Tormented Souls',
    'C:\Program Files (x86)\Steam\steamapps\common\Tormented Souls'
)
if ($GamePath) {
    $game = $GamePath
} else {
    $game = $candidates | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'BepInEx\interop') } | Select-Object -First 1
    if (-not $game) { $game = $candidates[0] }
}
Write-Host "Juego detectado: $game"
$interop = Join-Path $game 'BepInEx\interop'
$libs = Join-Path $root 'libs'
$solution = Join-Path $root 'TormentedSouls.sln'

if (-not (Test-Path -LiteralPath $interop)) {
    throw "No existe $interop. Instala el BepInEx 6 IL2CPP del release del mod y arranca el juego una vez para generar los interop."
}

New-Item -ItemType Directory -Path $libs -Force | Out-Null
Copy-Item -Path (Join-Path $interop '*.dll') -Destination $libs -Force
$unityLibs = Join-Path $game 'BepInEx\unity-libs'
if (Test-Path -LiteralPath $unityLibs) {
    Copy-Item -Path (Join-Path $unityLibs '*.dll') -Destination $libs -Force
}
# El CoreModule interop define MonoBehaviour sobre Il2CppObjectBase (necesario para AddComponent).
Copy-Item -LiteralPath (Join-Path $interop 'UnityEngine.CoreModule.dll') -Destination $libs -Force
$core = Join-Path $game 'BepInEx\core'
Copy-Item -Path (Join-Path $core '*.dll') -Destination $libs -Force
Write-Host "Interop, unity-libs y BepInEx core copiados a $libs"

dotnet build $solution -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "La compilacion fallo (codigo $LASTEXITCODE)." }

$built = Join-Path $root 'build\Release\TormentedSouls.dll'
$plugins = Join-Path $game 'BepInEx\plugins\TormentedSouls.dll'
if (Test-Path -LiteralPath $plugins) {
    $backup = "$plugins.bak"
    if (-not (Test-Path -LiteralPath $backup)) {
        Copy-Item -LiteralPath $plugins -Destination $backup -Force
        Write-Host "Copia de seguridad: $backup"
    }
}
Copy-Item -LiteralPath $built -Destination $plugins -Force
Write-Host "Instalado en $plugins"
