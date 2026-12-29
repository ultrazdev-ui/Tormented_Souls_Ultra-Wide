// Añadido por ultraz el 2026-11-26: opciones de optimización.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using BepInEx.Configuration;
using UnityEngine;

namespace TormentedSouls;

internal enum PerformancePreset
{
    Personalizado,
    Calidad,
    Equilibrado,
    Rendimiento,
    UltraBajo
}

/// <summary>
/// Opciones de rendimiento del plugin. Todas se pueden cambiar en caliente desde
/// ConfigurationManager (F1 por defecto en BepInEx). El objetivo es sostener 30
/// fps en equipos modestos sin perder la salida ultra ancha.
/// </summary>
internal static class PerformanceSettings
{
    private const string Section = "Optimización";

    internal static ConfigEntry<PerformancePreset> Preset;
    internal static ConfigEntry<int> TargetFps;
    internal static ConfigEntry<int> VSync;
    internal static ConfigEntry<float> RenderScale;
    internal static ConfigEntry<bool> ScaledWindowed;
    internal static ConfigEntry<bool> ScaleUiWithRenderScale;
    internal static ConfigEntry<bool> AdaptiveScale;
    internal static ConfigEntry<int> AdaptiveTargetFps;
    internal static ConfigEntry<int> AdaptiveInterval;
    internal static ConfigEntry<float> MinScale;
    internal static ConfigEntry<float> MaxScale;
    internal static ConfigEntry<bool> LogAdaptiveChanges;
    internal static ConfigEntry<int> Shadows;
    internal static ConfigEntry<float> ShadowDistance;
    internal static ConfigEntry<int> ShadowResolution;
    internal static ConfigEntry<int> ShadowCascades;
    internal static ConfigEntry<int> AntiAliasing;
    internal static ConfigEntry<int> TextureQuality;
    internal static ConfigEntry<int> PixelLights;
    internal static ConfigEntry<float> LodBias;
    internal static ConfigEntry<int> MaxLodLevel;
    internal static ConfigEntry<int> ShaderMaxLod;
    internal static ConfigEntry<int> AnisoFiltering;
    internal static ConfigEntry<bool> SoftParticles;
    internal static ConfigEntry<int> ParticleRaycastBudget;
    internal static ConfigEntry<bool> RealtimeReflectionProbes;

    private static int _baseWidth;
    private static int _baseHeight;
    private static int _refreshRate;
    private static float _sampleTime;
    private static int _sampleFrames;
    private static int _stableSamples;
    private static float _qualityTimer;
    private static bool _settingScale;
    private static bool _applyingPreset;

    internal static void Bind(ConfigFile config)
    {
        Preset = config.Bind(Section, "Preset", PerformancePreset.Personalizado,
            new ConfigDescription(
                "Perfil rápido de optimización. Al cambiar un ajuste manualmente vuelve a Personalizado.",
                null,
                new ConfigurationManagerAttributes { DispName = "Perfil rápido (Preset)", Order = 100 }));

        TargetFps = config.Bind(Section, "Target FPS", 30,
            new ConfigDescription(
                "Límite de fotogramas del juego. -1 = sin límite. 30 deja una fuente limpia para EscalaPy.",
                new AcceptableValueRange<int>(-1, 144),
                new ConfigurationManagerAttributes { DispName = "FPS objetivo", Order = 99 }));

        VSync = config.Bind(Section, "VSync", 0,
            new ConfigDescription(
                "0 = desactivado (recomendado con EscalaPy), 1 = cada refresco, 2 = cada dos refrescos (30 fps en panel de 60 Hz). " +
                "Con VSync activo Unity ignora Target FPS.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes
                {
                    DispName = "VSync",
                    Order = 98,
                    ObjToStr = v => v switch
                    {
                        0 => "Desactivado",
                        1 => "Cada refresco",
                        2 => "Mitad (cada 2)",
                        _ => v?.ToString() ?? "0"
                    },
                    StrToObj = s => s switch
                    {
                        "Desactivado" => 0,
                        "Cada refresco" => 1,
                        "Mitad (cada 2)" => 2,
                        _ => int.TryParse(s, out var i) ? i : 0
                    }
                }));

        RenderScale = config.Bind(Section, "Render scale", 0.75f,
            new ConfigDescription(
                "Resolución interna como porcentaje de la resolución elegida en el menú. 100% = nativo; 75% en 1366x768 da 1024x576.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { DispName = "Escala de render", Order = 97, ShowRangeAsPercent = true }));

        ScaledWindowed = config.Bind(Section, "Scaled resolution uses windowed mode", true,
            new ConfigDescription(
                "Si el render scale es menor que 100%, usa ventana en lugar de pantalla completa. " +
                "Necesario para capturar el juego con EscalaPy y escalarlo a pantalla completa.",
                null,
                new ConfigurationManagerAttributes { DispName = "Ventana si escala < 100%", Order = 96 }));

        ScaleUiWithRenderScale = config.Bind(Section, "Scale UI with render scale", false,
            new ConfigDescription(
                "Si está activo, multiplica Scale por Render scale automáticamente. " +
                "Útil con escalado adaptativo para que la interfaz no se desajuste.",
                null,
                new ConfigurationManagerAttributes { DispName = "Ajustar UI con Render scale", Order = 95 }));

        AdaptiveScale = config.Bind(Section, "Adaptive render scale", false,
            new ConfigDescription(
                "Ajusta Render scale automáticamente para mantener los fps objetivo. Baja el scale cuando hay tirones y lo sube cuando sobra margen.",
                null,
                new ConfigurationManagerAttributes { DispName = "Escalado adaptativo", Order = 94 }));

        AdaptiveTargetFps = config.Bind(Section, "Adaptive target FPS", 30,
            new ConfigDescription(
                "Fps que intenta mantener el escalado adaptativo (se recomienda 30 en esta GPU).",
                new AcceptableValueRange<int>(20, 60),
                new ConfigurationManagerAttributes { DispName = "FPS objetivo (adaptativo)", Order = 93 }));

        AdaptiveInterval = config.Bind(Section, "Adaptive sample seconds", 3,
            new ConfigDescription(
                "Segundos medidos antes de cada ajuste. Intervalos cortos pueden oscilar; 3 s es estable.",
                new AcceptableValueRange<int>(1, 10),
                new ConfigurationManagerAttributes { DispName = "Intervalo de muestreo (s)", Order = 92, IsAdvanced = true }));

        MinScale = config.Bind(Section, "Adaptive minimum scale", 0.5f,
            new ConfigDescription(
                "Suelo del escalado adaptativo. Por debajo de 50% la imagen se degrada demasiado.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { DispName = "Escala mínima", Order = 91, ShowRangeAsPercent = true }));

        MaxScale = config.Bind(Section, "Adaptive maximum scale", 1f,
            new ConfigDescription(
                "Techo del escalado adaptativo. 100% = resolución nativa.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { DispName = "Escala máxima", Order = 90, ShowRangeAsPercent = true }));

        LogAdaptiveChanges = config.Bind(Section, "Log adaptive changes", false,
            new ConfigDescription(
                "Registra en BepInEx/LogOutput.log cada vez que el escalado adaptativo sube o baja un paso.",
                null,
                new ConfigurationManagerAttributes { DispName = "Log de cambios adaptativos", Order = 89, IsAdvanced = true }));

        Shadows = config.Bind(Section, "Shadows", 0,
            new ConfigDescription(
                "0 = desactivadas, 1 = duras, 2 = suaves. Las sombras son el mayor coste de esta GPU.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes
                {
                    DispName = "Sombras",
                    Order = 88,
                    ObjToStr = v => v switch
                    {
                        0 => "Desactivadas",
                        1 => "Duras",
                        2 => "Suaves",
                        _ => v?.ToString() ?? "0"
                    },
                    StrToObj = s => s switch
                    {
                        "Desactivadas" => 0,
                        "Duras" => 1,
                        "Suaves" => 2,
                        _ => int.TryParse(s, out var i) ? i : 0
                    }
                }));

        ShadowDistance = config.Bind(Section, "Shadow distance", 0f,
            new ConfigDescription(
                "Distancia máxima de sombras en metros. Solo tiene efecto si Shadows no es 0.",
                new AcceptableValueRange<float>(0f, 150f),
                new ConfigurationManagerAttributes { DispName = "Distancia de sombras (m)", Order = 87 }));

        ShadowResolution = config.Bind(Section, "Shadow resolution", 0,
            new ConfigDescription(
                "0 = baja, 1 = media, 2 = alta, 3 = muy alta. Solo aplica si Shadows no es 0.",
                new AcceptableValueList<int>(0, 1, 2, 3),
                new ConfigurationManagerAttributes
                {
                    DispName = "Resolución de sombras",
                    Order = 86,
                    IsAdvanced = true,
                    ObjToStr = v => v switch
                    {
                        0 => "Baja",
                        1 => "Media",
                        2 => "Alta",
                        3 => "Muy alta",
                        _ => v?.ToString() ?? "0"
                    },
                    StrToObj = s => s switch
                    {
                        "Baja" => 0,
                        "Media" => 1,
                        "Alta" => 2,
                        "Muy alta" => 3,
                        _ => int.TryParse(s, out var i) ? i : 0
                    }
                }));

        ShadowCascades = config.Bind(Section, "Shadow cascades", 0,
            new ConfigDescription(
                "Cascadas de sombra (0, 2 o 4). Menos cascadas = menos pasadas de sombra.",
                new AcceptableValueList<int>(0, 2, 4),
                new ConfigurationManagerAttributes { DispName = "Cascadas de sombra", Order = 85, IsAdvanced = true }));

        AntiAliasing = config.Bind(Section, "Anti-aliasing", 0,
            new ConfigDescription(
                "0 = desactivado, 2/4/8 = MSAA. Con render scale y EscalaPy, RCAS ya suaviza la imagen.",
                new AcceptableValueList<int>(0, 2, 4, 8),
                new ConfigurationManagerAttributes { DispName = "Anti-aliasing (MSAA)", Order = 84 }));

        TextureQuality = config.Bind(Section, "Texture quality", 1,
            new ConfigDescription(
                "0 = completa, 1 = mitad, 2 = cuarto, 3 = octavo. Reduce memoria y muestreo de texturas.",
                new AcceptableValueRange<int>(0, 3),
                new ConfigurationManagerAttributes { DispName = "Calidad de texturas", Order = 83 }));

        PixelLights = config.Bind(Section, "Pixel lights", 2,
            new ConfigDescription(
                "Luces por píxel permitidas. Menos luces = menos coste en la GPU integrada.",
                new AcceptableValueRange<int>(0, 8),
                new ConfigurationManagerAttributes { DispName = "Luces por píxel", Order = 82 }));

        LodBias = config.Bind(Section, "LOD bias", 0.7f,
            new ConfigDescription(
                "Valores menores cambian a modelos simples antes. 1,0 = valor del juego.",
                new AcceptableValueRange<float>(0.1f, 4f),
                new ConfigurationManagerAttributes { DispName = "LOD bias", Order = 81 }));

        MaxLodLevel = config.Bind(Section, "Maximum LOD level", 0,
            new ConfigDescription(
                "Fuerza a Unity a ignorar los niveles de detalle más altos (0 = normal, 1-3 = más simple).",
                new AcceptableValueRange<int>(0, 3),
                new ConfigurationManagerAttributes { DispName = "Nivel máximo de LOD", Order = 80, IsAdvanced = true }));

        ShaderMaxLod = config.Bind(Section, "Shader global max LOD", 600,
            new ConfigDescription(
                "Límite global de complejidad de shaders (100 = muy simple, 600 = completo).",
                new AcceptableValueRange<int>(100, 600),
                new ConfigurationManagerAttributes { DispName = "Shader max LOD", Order = 79, IsAdvanced = true }));

        AnisoFiltering = config.Bind(Section, "Anisotropic filtering", 0,
            new ConfigDescription(
                "0 = desactivado, 1 = según textura, 2 = forzado. Desactivado ahorra muestreo.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes
                {
                    DispName = "Filtrado anisotrópico",
                    Order = 78,
                    ObjToStr = v => v switch
                    {
                        0 => "Desactivado",
                        1 => "Según textura",
                        2 => "Forzado",
                        _ => v?.ToString() ?? "0"
                    },
                    StrToObj = s => s switch
                    {
                        "Desactivado" => 0,
                        "Según textura" => 1,
                        "Forzado" => 2,
                        _ => int.TryParse(s, out var i) ? i : 0
                    }
                }));

        SoftParticles = config.Bind(Section, "Soft particles", false,
            new ConfigDescription(
                "Desactivar reduce el coste de partículas y transparencias.",
                null,
                new ConfigurationManagerAttributes { DispName = "Partículas suaves", Order = 77 }));

        ParticleRaycastBudget = config.Bind(Section, "Particle raycast budget", 64,
            new ConfigDescription(
                "Presupuesto de colisiones de partículas (4-4096).",
                new AcceptableValueRange<int>(4, 4096),
                new ConfigurationManagerAttributes { DispName = "Presupuesto partículas", Order = 76, IsAdvanced = true }));

        RealtimeReflectionProbes = config.Bind(Section, "Realtime reflection probes", false,
            new ConfigDescription(
                "Activa/desactiva reflejos en tiempo real. Desactivarlo ahorra GPU en salas con espejos o brillos.",
                null,
                new ConfigurationManagerAttributes { DispName = "Reflejos en tiempo real", Order = 75 }));

        Preset.SettingChanged += (_, _) =>
        {
            if (!_applyingPreset && Preset.Value != PerformancePreset.Personalizado)
                ApplyPreset(Preset.Value);
        };

        RenderScale.SettingChanged += (_, _) =>
        {
            if (!_applyingPreset && !_settingScale)
            {
                MarkCustomPresetIfManual();
                if (_baseWidth > 0) ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
            }
            if (!_applyingPreset && ScaleUiWithRenderScale != null && ScaleUiWithRenderScale.Value)
                Plugin.ApplyUiScale();
        };
        ScaledWindowed.SettingChanged += (_, _) =>
        {
            if (_applyingPreset) return;
            MarkCustomPresetIfManual();
            if (_baseWidth > 0) ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
        };
        ScaleUiWithRenderScale.SettingChanged += (_, _) =>
        {
            if (!_applyingPreset) Plugin.ApplyUiScale();
        };

        TargetFps.SettingChanged += (_, _) => OnQualitySettingChanged();
        VSync.SettingChanged += (_, _) => OnQualitySettingChanged();
        Shadows.SettingChanged += (_, _) => OnQualitySettingChanged();
        ShadowDistance.SettingChanged += (_, _) => OnQualitySettingChanged();
        ShadowResolution.SettingChanged += (_, _) => OnQualitySettingChanged();
        ShadowCascades.SettingChanged += (_, _) => OnQualitySettingChanged();
        AntiAliasing.SettingChanged += (_, _) => OnQualitySettingChanged();
        TextureQuality.SettingChanged += (_, _) => OnQualitySettingChanged();
        PixelLights.SettingChanged += (_, _) => OnQualitySettingChanged();
        LodBias.SettingChanged += (_, _) => OnQualitySettingChanged();
        MaxLodLevel.SettingChanged += (_, _) => OnQualitySettingChanged();
        ShaderMaxLod.SettingChanged += (_, _) => OnQualitySettingChanged();
        AnisoFiltering.SettingChanged += (_, _) => OnQualitySettingChanged();
        SoftParticles.SettingChanged += (_, _) => OnQualitySettingChanged();
        ParticleRaycastBudget.SettingChanged += (_, _) => OnQualitySettingChanged();
        RealtimeReflectionProbes.SettingChanged += (_, _) => OnQualitySettingChanged();

        ApplyQuality();
    }

    private static void OnQualitySettingChanged()
    {
        if (_applyingPreset) return;
        MarkCustomPresetIfManual();
        ApplyQuality();
    }

    internal static void MarkCustomPresetIfManual()
    {
        if (_applyingPreset || Preset == null || Preset.Value == PerformancePreset.Personalizado) return;
        _applyingPreset = true;
        try
        {
            Preset.Value = PerformancePreset.Personalizado;
        }
        finally
        {
            _applyingPreset = false;
        }
    }

    internal static void ApplyPreset(PerformancePreset preset)
    {
        if (preset == PerformancePreset.Personalizado || TargetFps == null) return;

        _applyingPreset = true;
        try
        {
            switch (preset)
            {
                case PerformancePreset.Calidad:
                    TargetFps.Value = -1;
                    VSync.Value = 1;
                    RenderScale.Value = 1f;
                    AdaptiveScale.Value = false;
                    Shadows.Value = 2;
                    ShadowDistance.Value = 50f;
                    ShadowResolution.Value = 2;
                    ShadowCascades.Value = 4;
                    AntiAliasing.Value = 2;
                    TextureQuality.Value = 0;
                    PixelLights.Value = 4;
                    LodBias.Value = 1.2f;
                    MaxLodLevel.Value = 0;
                    ShaderMaxLod.Value = 600;
                    AnisoFiltering.Value = 2;
                    SoftParticles.Value = true;
                    ParticleRaycastBudget.Value = 1024;
                    RealtimeReflectionProbes.Value = true;
                    PostProcessingSettings.ApplyPresetValues(true, true, true, true, true);
                    break;

                case PerformancePreset.Equilibrado:
                    TargetFps.Value = 30;
                    VSync.Value = 0;
                    RenderScale.Value = 0.85f;
                    AdaptiveScale.Value = true;
                    Shadows.Value = 1;
                    ShadowDistance.Value = 25f;
                    ShadowResolution.Value = 1;
                    ShadowCascades.Value = 2;
                    AntiAliasing.Value = 0;
                    TextureQuality.Value = 0;
                    PixelLights.Value = 2;
                    LodBias.Value = 0.9f;
                    MaxLodLevel.Value = 0;
                    ShaderMaxLod.Value = 600;
                    AnisoFiltering.Value = 1;
                    SoftParticles.Value = false;
                    ParticleRaycastBudget.Value = 256;
                    RealtimeReflectionProbes.Value = false;
                    PostProcessingSettings.ApplyPresetValues(false, true, false, true, true);
                    break;

                case PerformancePreset.Rendimiento:
                    TargetFps.Value = 30;
                    VSync.Value = 0;
                    RenderScale.Value = 0.75f;
                    AdaptiveScale.Value = true;
                    Shadows.Value = 0;
                    ShadowDistance.Value = 0f;
                    ShadowResolution.Value = 0;
                    ShadowCascades.Value = 0;
                    AntiAliasing.Value = 0;
                    TextureQuality.Value = 1;
                    PixelLights.Value = 2;
                    LodBias.Value = 0.7f;
                    MaxLodLevel.Value = 0;
                    ShaderMaxLod.Value = 600;
                    AnisoFiltering.Value = 0;
                    SoftParticles.Value = false;
                    ParticleRaycastBudget.Value = 64;
                    RealtimeReflectionProbes.Value = false;
                    PostProcessingSettings.ApplyPresetValues(false, false, false, true, false);
                    break;

                case PerformancePreset.UltraBajo:
                    TargetFps.Value = 30;
                    VSync.Value = 0;
                    RenderScale.Value = 0.6f;
                    AdaptiveScale.Value = true;
                    Shadows.Value = 0;
                    ShadowDistance.Value = 0f;
                    ShadowResolution.Value = 0;
                    ShadowCascades.Value = 0;
                    AntiAliasing.Value = 0;
                    TextureQuality.Value = 2;
                    PixelLights.Value = 1;
                    LodBias.Value = 0.5f;
                    MaxLodLevel.Value = 1;
                    ShaderMaxLod.Value = 300;
                    AnisoFiltering.Value = 0;
                    SoftParticles.Value = false;
                    ParticleRaycastBudget.Value = 16;
                    RealtimeReflectionProbes.Value = false;
                    PostProcessingSettings.ApplyPresetValues(false, false, false, false, false);
                    break;
            }
        }
        finally
        {
            _applyingPreset = false;
        }

        if (_baseWidth > 0) ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
        else ApplyQuality();
        Plugin.ApplyUiScale();
        Plugin.PluginLog?.LogInfo($"Preset aplicado: {preset}");
    }

    /// <summary>
    /// Multiplicador adicional para la escala de la UI cuando se habilita
    /// <see cref="ScaleUiWithRenderScale"/>.
    /// </summary>
    internal static float GetUiScaleMultiplier()
    {
        if (ScaleUiWithRenderScale != null && ScaleUiWithRenderScale.Value && RenderScale != null)
            return RenderScale.Value;
        return 1f;
    }

    /// <summary>
    /// Aplica la resolución elegida en el menú con el render scale configurado.
    /// Lo llama el parche de QualitySettingsManager.SetupResolution.
    /// </summary>
    internal static void ApplyResolution(int width, int height, int refreshRate)
    {
        _baseWidth = width;
        _baseHeight = height;
        _refreshRate = refreshRate;

        var scale = RenderScale != null ? RenderScale.Value : 1f;
        var scaledWidth = Mathf.Max(320, Mathf.RoundToInt(width * scale / 2f) * 2);
        var scaledHeight = Mathf.Max(200, Mathf.RoundToInt(height * scale / 2f) * 2);
        var windowed = scale < 0.999f && ScaledWindowed != null && ScaledWindowed.Value;

        Screen.SetResolution(scaledWidth, scaledHeight, !windowed, refreshRate);
        ApplyQuality();
    }

    /// <summary>
    /// Vuelve a aplicar los ajustes cada pocos segundos: el juego puede
    /// sobrescribir QualitySettings al cambiar de escena o de calidad.
    /// </summary>
    internal static void Tick()
    {
        var delta = Time.unscaledDeltaTime;

        _qualityTimer += delta;
        if (_qualityTimer >= 2f)
        {
            _qualityTimer = 0f;
            ApplyQuality();
        }

        if (AdaptiveScale == null || !AdaptiveScale.Value || _baseWidth <= 0)
        {
            _sampleTime = 0f;
            _sampleFrames = 0;
            _stableSamples = 0;
            return;
        }

        // Descarta cargas y cambios de escena: no son representativos del ritmo.
        if (delta <= 0f || delta > 0.25f) return;

        var interval = Mathf.Max(1, AdaptiveInterval.Value);
        _sampleTime += delta;
        _sampleFrames++;
        if (_sampleTime < interval) return;

        var fps = _sampleFrames / _sampleTime;
        _sampleTime = 0f;
        _sampleFrames = 0;

        var scale = RenderScale.Value;
        var minScale = Mathf.Min(MinScale.Value, MaxScale.Value);
        var maxScale = Mathf.Max(MinScale.Value, MaxScale.Value);
        var target = AdaptiveTargetFps.Value;

        if (fps < target * 0.92f && scale > minScale + 0.001f)
        {
            _stableSamples = 0;
            SetScale(scale - 0.05f, fps);
            return;
        }

        if (scale >= maxScale - 0.001f)
        {
            _stableSamples = 0;
            return;
        }

        // Con límite de FPS o VSync=2, los FPS nunca superan target * 1.15f.
        // En ese caso, tras dos muestras estables cerca del tope intentamos subir la escala.
        var isCappedAtOrBelowTarget = (TargetFps.Value > 0 && TargetFps.Value <= target) || VSync.Value == 2;
        if (isCappedAtOrBelowTarget)
        {
            if (fps >= target * 0.97f)
            {
                _stableSamples++;
                if (_stableSamples >= 2)
                {
                    _stableSamples = 0;
                    SetScale(scale + 0.05f, fps);
                }
            }
            else
            {
                _stableSamples = 0;
            }
        }
        else if (fps > target * 1.10f)
        {
            _stableSamples = 0;
            SetScale(scale + 0.05f, fps);
        }
    }

    internal static void ApplyQuality()
    {
        if (TargetFps == null) return;

        if (Application.targetFrameRate != TargetFps.Value)
            Application.targetFrameRate = TargetFps.Value;
        if (QualitySettings.vSyncCount != VSync.Value)
            QualitySettings.vSyncCount = VSync.Value;
        if ((int)QualitySettings.shadows != Shadows.Value)
            QualitySettings.shadows = (ShadowQuality)Shadows.Value;
        if (!Mathf.Approximately(QualitySettings.shadowDistance, ShadowDistance.Value))
            QualitySettings.shadowDistance = ShadowDistance.Value;
        if ((int)QualitySettings.shadowResolution != ShadowResolution.Value)
            QualitySettings.shadowResolution = (UnityEngine.ShadowResolution)ShadowResolution.Value;
        if (QualitySettings.shadowCascades != ShadowCascades.Value)
            QualitySettings.shadowCascades = ShadowCascades.Value;
        if (QualitySettings.antiAliasing != AntiAliasing.Value)
            QualitySettings.antiAliasing = AntiAliasing.Value;
        if (QualitySettings.masterTextureLimit != TextureQuality.Value)
            QualitySettings.masterTextureLimit = TextureQuality.Value;
        if (QualitySettings.pixelLightCount != PixelLights.Value)
            QualitySettings.pixelLightCount = PixelLights.Value;
        if (!Mathf.Approximately(QualitySettings.lodBias, LodBias.Value))
            QualitySettings.lodBias = LodBias.Value;
        if (QualitySettings.maximumLODLevel != MaxLodLevel.Value)
            QualitySettings.maximumLODLevel = MaxLodLevel.Value;
        if (Shader.globalMaximumLOD != ShaderMaxLod.Value)
            Shader.globalMaximumLOD = ShaderMaxLod.Value;
        if ((int)QualitySettings.anisotropicFiltering != AnisoFiltering.Value)
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)AnisoFiltering.Value;
        if (QualitySettings.softParticles != SoftParticles.Value)
            QualitySettings.softParticles = SoftParticles.Value;
        if (QualitySettings.particleRaycastBudget != ParticleRaycastBudget.Value)
            QualitySettings.particleRaycastBudget = ParticleRaycastBudget.Value;
        if (QualitySettings.realtimeReflectionProbes != RealtimeReflectionProbes.Value)
            QualitySettings.realtimeReflectionProbes = RealtimeReflectionProbes.Value;
    }

    private static void SetScale(float value, float measuredFps)
    {
        var minScale = Mathf.Min(MinScale.Value, MaxScale.Value);
        var maxScale = Mathf.Max(MinScale.Value, MaxScale.Value);
        value = Mathf.Clamp(value, minScale, maxScale);
        var previous = RenderScale.Value;
        if (Mathf.Approximately(previous, value)) return;

        _settingScale = true;
        try
        {
            RenderScale.Value = value;
        }
        finally
        {
            _settingScale = false;
        }

        if (LogAdaptiveChanges != null && LogAdaptiveChanges.Value)
            Plugin.PluginLog?.LogInfo($"[Adaptativo] FPS={measuredFps:0.0} -> RenderScale {previous:0.00} => {value:0.00}");

        ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
        if (ScaleUiWithRenderScale != null && ScaleUiWithRenderScale.Value)
            Plugin.ApplyUiScale();
    }
}
