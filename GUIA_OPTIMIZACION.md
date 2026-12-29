# Guía de optimización — Tormented Souls Ultra-Wide (edición OPT)

Esta copia del plugin de ultra ancho añade un grupo **Optimización** accesible desde ConfigurationManager (tecla `F1` con BepInEx). Está pensado para el equipo en el que se probó EscalaPy: **AMD Radeon R7 200 Series**, pantalla principal **1366×768 @ 60 Hz** e Intel HD 4600 como adaptador secundario.

## Objetivo: 30 fps estables

La estrategia es reducir el trabajo de la GPU dentro del juego y dejar que EscalaPy haga el escalado y la generación de cuadros:

```
Juego a 1024×576, 30 fps, sombras desactivadas
        └─> EscalaPy captura la ventana (WGC)
                └─> FSR 1.0 + nitidez RCAS → 1366×768
                        └─> generación de cuadros → salida a 60 Hz
```

Así la GPU vieja solo renderiza 1024×576 (el 56 % de los píxeles de 1366×768), mientras el overlay se encarga de la presentación. Esto es lo que ya se medía en EscalaPy: 1024×576 es exactamente 1366×768 × 0,75.

## Opciones añadidas

| Opción | Valor por defecto | Qué hace |
|---|---|---|
| Preset | `Personalizado` | Perfil rápido (`Calidad`, `Equilibrado`, `Rendimiento`, `UltraBajo`). Vuelve a `Personalizado` al tocar un ajuste manual. |
| Target FPS | `30` | `Application.targetFrameRate`. `-1` = sin límite. Con VSync activo Unity lo ignora. |
| VSync | `0` | `0` desactivado, `1` cada refresco, `2` cada dos refrescos (30 fps parejos en panel de 60 Hz). |
| Render scale | `0,75` | Resolución interna respecto a la elegida en el menú. 1366×768 × 0,75 = 1024×576. |
| Scaled resolution uses windowed mode | `true` | Con scale < 1 abre ventana, necesaria para capturar con EscalaPy. Si `false`, cambia la resolución del monitor en pantalla completa. |
| Scale UI with render scale | `false` | Multiplica `Scale` por `Render scale` automáticamente; útil si activas el escalado adaptativo. |
| Adaptive render scale | `false` | Sube/baja Render scale cada pocos segundos para mantener los fps objetivo. |
| Adaptive target FPS | `30` | Objetivo del escalado adaptativo. |
| Adaptive sample seconds | `3` | Ventana de medición antes de cada ajuste. |
| Adaptive minimum / maximum scale | `0,5` / `1,0` | Límites entre los que se mueve el adaptativo (pasos de 0,05). |
| Shadows | `0` | `0` desactivadas, `1` duras, `2` suaves. Lo que más ahorra en esta GPU. |
| Shadow distance | `0` | Metro máximo de sombras; solo si Shadows ≠ 0. |
| Anti-aliasing | `0` | MSAA 0/2/4/8. Con FSR + RCAS no hace falta. |
| Texture quality | `1` | 0 completa, 1 mitad, 2 cuarto, 3 octavo. |
| Pixel lights | `2` | Luces por píxel. Bajar a 1 o 0 reduce coste. |
| LOD bias | `0,7` | Modelos simples antes. 1,0 = valor original. |
| Anisotropic filtering | `0` | 0 desactivado, 1 según textura, 2 forzado. |
| Soft particles | `false` | Desactívalo para ahorrar en transparencias y partículas. |
| Shadow resolution / cascades | `0` / `0` | Ajustes avanzados de sombras (si `Shadows ≠ 0`). |
| Maximum LOD level / Shader max LOD | `0` / `600` | Ajustes avanzados de geometría y complejidad de shaders. |
| Particle raycast budget | `64` | Presupuesto de colisiones de partículas (4–4096). |
| Realtime reflection probes | `false` | Desactiva reflejos en tiempo real en salas con espejos/brillos. |
| Log adaptive changes | `false` | Registra cada cambio del escalado adaptativo en `BepInEx/LogOutput.log`. |

## Post-Processing (sección `[Post-Processing]`)

Toggles en caliente para los efectos de Unity Post-Processing Stack v2: `Ambient Occlusion`, `Depth of Field`, `Motion Blur`, `Bloom` y `Chromatic Aberration`. El plugin guarda el estado original diseñado por el juego en cada sala, así que volver a activar un efecto restaura su comportamiento original.

## Mini HUD y teclas rápidas (sección `[Diagnostico]`)

- **`F3`** (configurable en `HUD toggle key`): muestra u oculta un mini HUD con fondo oscuro, color dinámico de FPS, frame time (`ms`), resolución interna, `RenderScale`, `Scale` efectiva de UI, preset activo, resumen de post-processing y mini gráfico de 60 frames. Permite elegir esquina (`HUD position`), modo compacto (`HUD compact mode`), tamaño de texto y opacidad.
- **`F8`** (configurable en `Reapply settings key`): reaplica al instante calidad, post-procesado y escala de UI.

Los cambios se aplican en caliente. Además, el plugin vuelve a aplicar los ajustes cada 2 segundos y al cargar cada escena, porque el juego puede restaurar sus propios `QualitySettings`.

## Escala de la UI al cambiar de habitación

La opción **Scale** (sección `[General]`) es la escala definitiva de la interfaz. El plugin la respeta siempre:

- La aplica al cargar escena **usando el valor configurado**, no recalculándolo.
- Restauró el parche de `CanvasScaler.OnEnable` del plugin original, así que cada vez que el juego activa un canvas (nueva habitación, inventario, diálogos…) se reaplica tu escala antes de que se vea.
- La reaplica cada 5 segundos como red de seguridad (antes 2 s, para reducir escaneos en IL2CPP) y también al cambiar `Scale` en ConfigurationManager.
- La lista de canvas se vuelve a buscar en cada aplicación: no se acumulan referencias de canvas destruidos.
- Los canvas con `2160` de referencia usan `Scale`; los de `1080` (pantalla de muerte) usan `Scale × 2` para mantener el mismo tamaño aparente.

Si usas render scale reducido, baja `Scale` en la misma proporción para que la UI quepa en la resolución interna. En tu configuración actual, `Scale = 0,1857` con `Render scale ≈ 0,52` es coherente; antes se sobrescribía con `0,3555` al cambiar de sala, que era el desajuste que veías.

## Perfiles recomendados

### A) 30 fps + EscalaPy (recomendado en este equipo)

| Opción | Valor |
|---|---|
| Scale (UI) | `0,2667` (576/2160; ajústalo proporcionalmente si cambias Render scale) |
| Target FPS | `30` |
| VSync | `0` |
| Render scale | `0,75` |
| Scaled resolution uses windowed mode | `true` |
| Adaptive render scale | `true` |
| Shadows / Shadow distance | `0` / `0` |
| Anti-aliasing | `0` |
| Texture quality | `1` |
| Pixel lights | `2` |
| LOD bias | `0,7` |

En EscalaPy: fuente **Ventana (WGC)**, escalado **FSR 1.0**, nitidez ~75, generación de cuadros **Calidad**, VSync activado en el overlay y límite de salida a 60. No actives VSync dentro del juego en este perfil.

### B) 30 fps jugando directamente (sin overlay)

Igual que el perfil A, pero:

- **VSync = 2** en un panel de 60 Hz: Unity presenta cada dos vblanks y da 30 fps con ritmo parejo.
- **Target FPS = -1** (con VSync = 2 el límite lo marca el monitor, no `targetFrameRate`).
- **Scaled resolution uses windowed mode = false** si prefieres pantalla completa; el juego pedirá 1024×576 a pantalla completa y Windows lo estirará.

### C) Máxima fluidez con margen (si el adaptativo no basta)

Baja **Render scale** a `0,625` (1366×768 → 854×480), **Pixel lights** a `1`, **Texture quality** a `2`, **Adaptive minimum scale** a `0,5`. Mantén Target FPS en 30.

### D) Más calidad (si sobra rendimiento)

**Render scale = 1,0**, **Texture quality = 0**, **Shadows = 1**, **Shadow distance = 40**, **Anti-aliasing = 2**, **Adaptive render scale = false**. La imagen ya no se escala, pero la GPU tendrá que renderizar el doble de píxeles que en el perfil A.

## Cómo funciona el escalado adaptativo

Cada `Adaptive sample seconds` se calculan los fps con `Time.unscaledDeltaTime`, descartando saltos mayores de 0,25 s (cargas y cambios de escena). Si los fps bajan del 92 % del objetivo, `Render scale` baja 0,05. Para volver a subir 0,05:

- **Sin límite de FPS** (o si `Adaptive target FPS < Target FPS`): cuando los fps superan el 110 % del objetivo.
- **Con límite de FPS o `VSync = 2`**: cuando se encadenan 2 muestras consecutivas en el 97 % o más del objetivo (como el límite impide superar el 100 %, no exige margen extra).

Nunca se sale de `[min(MinScale, MaxScale), max(MinScale, MaxScale)]`.

Es una media, no un limitador duro: sirve para que el juego no se quede por debajo de 30 de forma sostenida. Si quieres 30 **exactos** y parejos, usa el perfil B (VSync = 2).

## Verificación

- El HUD de EscalaPy (`Ctrl+Alt+H`) debe mostrar **fuente ≈ 30**, **procesados ≈ 30** y **salida ≈ 60**. Si "fuente" baja de 28, baja Render scale o activa el adaptativo.
- El registro del plugin indica la versión cargada (`0.3.1`). Los ajustes se guardan en `BepInEx/config/p1xel8ted.tormentedsouls.ultrawide.cfg`. También hay un archivo de ejemplo `p1xel8ted.tormentedsouls.ultrawide.cfg.example` en la raíz de esta carpeta: cópialo con ese nombre exacto en `BepInEx/config/` para arrancar directamente con el perfil A.

## Compilación

> Nota: este fork conserva el `PluginGuid` original (`p1xel8ted.tormentedsouls.ultrawide`) para reutilizar su `.cfg`. No dejes ambos DLL instalados en `BepInEx\plugins\` al mismo tiempo.

El juego es **IL2CPP** (`GameAssembly.dll`, sin carpeta `Managed`) y usa **BepInEx 6**. El release original del mod (`01.TormentedSouls_v0.1.5_SteamEpic.Il2CPP.zip`) ya incluye ese BepInEx; está instalado en la carpeta del juego (`E:\SteamLibrary\steamapps\common\Tormented Souls\` o `C:\Program Files (x86)\Steam\steamapps\common\Tormented Souls\`; `compilar.ps1` detecta cuál existe). Para repetirlo desde cero:

1. Extrae ese release en la raíz del juego.
2. Arranca el juego una vez y ciérralo. BepInEx genera `BepInEx\interop\*.dll`.
3. Desde esta carpeta ejecuta:

   ```powershell
   .\compilar.ps1
   ```

   El script copia `BepInEx\interop\*.dll`, `BepInEx\unity-libs\*.dll` y `BepInEx\core\*.dll` a `OPTItormentedsouls\libs\`, compila `TormentedSouls.sln` con **.NET 6** y deja el DLL en `build\Release\TormentedSouls.dll`. Después lo instala como `BepInEx\plugins\TormentedSouls.dll` y guarda el anterior como `.dll.bak`.

O manualmente:

```powershell
$game = 'C:\Program Files (x86)\Steam\steamapps\common\Tormented Souls'
New-Item -ItemType Directory -Force libs
Copy-Item "$game\BepInEx\interop\*.dll" libs
Copy-Item "$game\BepInEx\unity-libs\*.dll" libs
Copy-Item "$game\BepInEx\interop\UnityEngine.CoreModule.dll" libs -Force
Copy-Item "$game\BepInEx\core\*.dll" libs
dotnet build TormentedSouls.sln -c Release
Copy-Item build\Release\TormentedSouls.dll "$game\BepInEx\plugins\TormentedSouls.dll" -Force
```

Se corrigieron estos problemas de la copia original: `NuGet.Config` lleno de bytes nulos, `OutputPath` apuntando a una unidad `F:` inexistente, referencias NuGet de BepInEx 5 (el juego usa BepInEx 6), `BaseUnityPlugin` → `BasePlugin` con `Load()`, el delegate de `sceneLoaded`, el `Dictionary` de IL2CPP y el `CoreModule` interop necesario para `AddComponent`. La compilación final termina con **0 errores y 0 advertencias** y el plugin cargado se identifica como `0.2.1` en `BepInEx\LogOutput.log`. La v0.2.1 además restaura el parche de `CanvasScaler.OnEnable` y hace que la escala de UI use siempre el valor de la configuración.
