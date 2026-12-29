# Tormented Souls Ultra-Wide — edición OPT

![Game Logo](header.jpg)

**Versión 0.3.1 — versión modificada.** Publicada el 28 de diciembre de 2026.

> Este repositorio es una **modificación** de [p1xel8ted/UltrawideFixes](https://github.com/p1xel8ted/UltrawideFixes) (release `TormentedSouls`, v0.1.5). No es el proyecto original. Conserva la licencia **GPL-3.0** del upstream y añade un grupo de opciones de optimización y una corrección de escala de UI.

## Funciones del original (mantenidas)

- Añade la opción «Ultra Wide» al menú de resolución del juego, en todos los idiomas.
- Elimina el pillarboxing y las barras negras de las cinemáticas.
- Escalado de UI con ajuste manual desde ConfigurationManager (`F1`).
- UI centrada en 16:9.

## Cambios de esta edición

- **Opciones de optimización** (sección `Optimización`): selector de **Preset** (`Personalizado`, `Calidad`, `Equilibrado`, `Rendimiento`, `UltraBajo`), límite de FPS, VSync, render scale, escala automática de UI con `Render scale`, escalado adaptativo, sombras (calidad, distancia, resolución, cascadas), AA, texturas, luces por píxel, LOD (`lodBias`, `maximumLODLevel`, `Shader.globalMaximumLOD`), filtrado anisotrópico, partículas (`softParticles`, `particleRaycastBudget`) y reflejos en tiempo real.
- **Post-Processing** (sección `Post-Processing`): toggles independientes para `Ambient Occlusion`, `Depth of Field`, `Motion Blur`, `Bloom` y `Chromatic Aberration` respetando el estado original de cada sala.
- **Mini HUD de diagnóstico** (sección `Diagnostico`): `F3` muestra/oculta un panel oscuro con FPS (color dinámico), ms, resolución interna, `RenderScale`, `Scale` de UI, preset activo, efectos de post-procesado y mini gráfico de frame time; admite esquina configurable, modo compacto, tamaño y opacidad. `F8` reaplica calidad, post-procesado y UI al instante.
- **Menú `F1` mejorado**: nombres legibles en español (`DispName`), porcentajes en escalas (`ShowRangeAsPercent`), etiquetas de texto en `VSync`/sombras/anisotrópico (manteniendo compatibilidad con los números en el `.cfg`) y orden estricto sin empates.
- **Escalado adaptativo corregido**: ahora también puede volver a subir la resolución cuando el juego mantiene el límite de FPS (`Target FPS = 30` o `VSync = 2`), valida `MinScale <= MaxScale`, permite registrar cambios en el log y evita excepciones si `GetText`/`Screen.resolutions` llegan vacíos o nulos.
- **Escala de UI estable**: se restaura el parche de `CanvasScaler.OnEnable` (perdido en la copia de trabajo), se usa siempre el valor configurado en `Scale` al cambiar de habitación y se reaplica cada 5 s como red de seguridad (antes 2 s, para reducir escaneos en IL2CPP). La referencia de 1080 usa `Scale × 2`.
- **Compatibilidad BepInEx 6**: `BasePlugin` con `Load()`, delegate de `sceneLoaded`, `Dictionary` de IL2CPP y referencias limpias a los ensamblados interop reales del juego.

> Nota: se conserva el `PluginGuid` original (`p1xel8ted.tormentedsouls.ultrawide`) para mantener compatibilidad con el archivo `.cfg` existente. **No instales ambos DLL a la vez.**

Detalles, perfiles recomendados y solución de problemas: [GUIA_OPTIMIZACION.md](GUIA_OPTIMIZACION.md).

## Requisitos

- Tormented Souls (Steam/Epic, build IL2CPP) con el **BepInEx 6 del release original** instalado.
- .NET SDK 6 para compilar.

## Instalación desde el código fuente

El DLL compilado **no está incluido** en el repositorio: se genera a partir del código y de los ensamblados interop que BepInEx crea en tu propia instalación.

1. Instala el release original `01.TormentedSouls_v0.1.5_SteamEpic.Il2CPP.zip` en la carpeta del juego (trae BepInEx 6).
2. Arranca el juego una vez y ciérralo para que genere `BepInEx\interop\*.dll`.
3. Clona este repo y ejecuta desde su raíz:

   ```powershell
   .\compilar.ps1
   ```

El script detecta la ruta del juego (`E:\SteamLibrary\...` o `C:\Program Files (x86)\Steam\...`, o puedes indicarla con `.\compilar.ps1 -GamePath "D:\Juegos\Tormented Souls"`), copia `interop`, `unity-libs` y `core` a `libs\`, compila `TormentedSouls.sln` con .NET 6, deja el DLL en `build\Release\TormentedSouls.dll` y lo instala en `BepInEx\plugins\TormentedSouls.dll` haciendo backup del anterior como `.dll.bak`.

Para arrancar con el perfil recomendado, copia `p1xel8ted.tormentedsouls.ultrawide.cfg.example` a `BepInEx\config\p1xel8ted.tormentedsouls.ultrawide.cfg`.

## Licencia y créditos

Código original © 2023-2026 p1xel8ted, distribuido bajo [GNU GPL v3](LICENSE). Esta edición es un trabajo derivado y se publica bajo la misma licencia, con aviso de modificación según la sección 5(a) de la GPL. El autor original no respalda ni financia esta versión.

Proyecto original: https://github.com/p1xel8ted/UltrawideFixes
