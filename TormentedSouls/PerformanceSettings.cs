// Añadido por ultraz el 2026-11-26: opciones de optimización.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using BepInEx.Configuration;
using UnityEngine;

namespace TormentedSouls;

/// <summary>
/// Opciones de rendimiento del plugin. Todas se pueden cambiar en caliente desde
/// ConfigurationManager (F1 por defecto en BepInEx). El objetivo es sostener 30
/// fps en equipos modestos sin perder la salida ultra ancha.
/// </summary>
internal static class PerformanceSettings
{
    private const string Section = "Optimización";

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
    internal static ConfigEntry<int> Shadows;
    internal static ConfigEntry<float> ShadowDistance;
    internal static ConfigEntry<int> AntiAliasing;
    internal static ConfigEntry<int> TextureQuality;
    internal static ConfigEntry<int> PixelLights;
    internal static ConfigEntry<float> LodBias;
    internal static ConfigEntry<int> AnisoFiltering;
    internal static ConfigEntry<bool> SoftParticles;

    private static int _baseWidth;
    private static int _baseHeight;
    private static int _refreshRate;
    private static float _sampleTime;
    private static int _sampleFrames;
    private static int _stableSamples;
    private static float _qualityTimer;
    private static bool _settingScale;

    internal static void Bind(ConfigFile config)
    {
        TargetFps = config.Bind(Section, "Target FPS", 30,
            new ConfigDescription(
                "Límite de fotogramas del juego. -1 = sin límite. 30 deja una fuente limpia para EscalaPy.",
                new AcceptableValueRange<int>(-1, 144),
                new ConfigurationManagerAttributes { Order = 20 }));

        VSync = config.Bind(Section, "VSync", 0,
            new ConfigDescription(
                "0 = desactivado (recomendado con EscalaPy), 1 = cada refresco, 2 = cada dos refrescos (30 fps en panel de 60 Hz). " +
                "Con VSync activo Unity ignora Target FPS.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes { Order = 19 }));

        RenderScale = config.Bind(Section, "Render scale", 0.75f,
            new ConfigDescription(
                "Resolución interna como fracción de la resolución elegida en el menú. 1,0 = nativo; 0,75 en 1366x768 da 1024x576.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { Order = 18 }));

        ScaledWindowed = config.Bind(Section, "Scaled resolution uses windowed mode", true,
            new ConfigDescription(
                "Si el render scale es menor que 1, usa ventana en lugar de pantalla completa. " +
                "Necesario para capturar el juego con EscalaPy y escalarlo a pantalla completa.",
                null,
                new ConfigurationManagerAttributes { Order = 17 }));

        ScaleUiWithRenderScale = config.Bind(Section, "Scale UI with render scale", false,
            new ConfigDescription(
                "Si está activo, multiplica Scale por Render scale automáticamente. " +
                "Útil con escalado adaptativo para que la interfaz no se desajuste.",
                null,
                new ConfigurationManagerAttributes { Order = 17 }));

        AdaptiveScale = config.Bind(Section, "Adaptive render scale", false,
            new ConfigDescription(
                "Ajusta Render scale automáticamente para mantener los fps objetivo. Baja el scale cuando hay tirones y lo sube cuando sobra margen.",
                null,
                new ConfigurationManagerAttributes { Order = 16 }));

        AdaptiveTargetFps = config.Bind(Section, "Adaptive target FPS", 30,
            new ConfigDescription(
                "Fps que intenta mantener el escalado adaptativo (se recomienda 30 en esta GPU).",
                new AcceptableValueRange<int>(20, 60),
                new ConfigurationManagerAttributes { Order = 15 }));

        AdaptiveInterval = config.Bind(Section, "Adaptive sample seconds", 3,
            new ConfigDescription(
                "Segundos medidos antes de cada ajuste. Intervalos cortos pueden oscilar; 3 s es estable.",
                new AcceptableValueRange<int>(1, 10),
                new ConfigurationManagerAttributes { Order = 14 }));

        MinScale = config.Bind(Section, "Adaptive minimum scale", 0.5f,
            new ConfigDescription(
                "Suelo del escalado adaptativo. Por debajo de 0,5 la imagen se degrada demasiado.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { Order = 13 }));

        MaxScale = config.Bind(Section, "Adaptive maximum scale", 1f,
            new ConfigDescription(
                "Techo del escalado adaptativo. 1,0 = resolución nativa.",
                new AcceptableValueRange<float>(0.5f, 1f),
                new ConfigurationManagerAttributes { Order = 12 }));

        Shadows = config.Bind(Section, "Shadows", 0,
            new ConfigDescription(
                "0 = desactivadas, 1 = duras, 2 = suaves. Las sombras son el mayor coste de esta GPU.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes { Order = 11 }));

        ShadowDistance = config.Bind(Section, "Shadow distance", 0f,
            new ConfigDescription(
                "Distancia máxima de sombras en metros. Solo tiene efecto si Shadows no es 0.",
                new AcceptableValueRange<float>(0f, 150f),
                new ConfigurationManagerAttributes { Order = 10 }));

        AntiAliasing = config.Bind(Section, "Anti-aliasing", 0,
            new ConfigDescription(
                "0 = desactivado, 2/4/8 = MSAA. Con render scale y EscalaPy, RCAS ya suaviza la imagen.",
                new AcceptableValueList<int>(0, 2, 4, 8),
                new ConfigurationManagerAttributes { Order = 9 }));

        TextureQuality = config.Bind(Section, "Texture quality", 1,
            new ConfigDescription(
                "0 = completa, 1 = mitad, 2 = cuarto, 3 = octavo. Reduce memoria y muestreo de texturas.",
                new AcceptableValueRange<int>(0, 3),
                new ConfigurationManagerAttributes { Order = 8 }));

        PixelLights = config.Bind(Section, "Pixel lights", 2,
            new ConfigDescription(
                "Luces por píxel permitidas. Menos luces = menos coste en la GPU integrada.",
                new AcceptableValueRange<int>(0, 8),
                new ConfigurationManagerAttributes { Order = 7 }));

        LodBias = config.Bind(Section, "LOD bias", 0.7f,
            new ConfigDescription(
                "Valores menores cambian a modelos simples antes. 1,0 = valor del juego.",
                new AcceptableValueRange<float>(0.1f, 4f),
                new ConfigurationManagerAttributes { Order = 6 }));

        AnisoFiltering = config.Bind(Section, "Anisotropic filtering", 0,
            new ConfigDescription(
                "0 = desactivado, 1 = según textura, 2 = forzado. Desactivado ahorra muestreo.",
                new AcceptableValueList<int>(0, 1, 2),
                new ConfigurationManagerAttributes { Order = 5 }));

        SoftParticles = config.Bind(Section, "Soft particles", false,
            new ConfigDescription(
                "Desactivar reduce el coste de partículas y transparencias.",
                null,
                new ConfigurationManagerAttributes { Order = 4 }));

        RenderScale.SettingChanged += (_, _) =>
        {
            if (!_settingScale && _baseWidth > 0) ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
            if (ScaleUiWithRenderScale != null && ScaleUiWithRenderScale.Value) Plugin.ApplyUiScale();
        };
        ScaledWindowed.SettingChanged += (_, _) =>
        {
            if (_baseWidth > 0) ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
        };
        ScaleUiWithRenderScale.SettingChanged += (_, _) => Plugin.ApplyUiScale();

        TargetFps.SettingChanged += (_, _) => ApplyQuality();
        VSync.SettingChanged += (_, _) => ApplyQuality();
        Shadows.SettingChanged += (_, _) => ApplyQuality();
        ShadowDistance.SettingChanged += (_, _) => ApplyQuality();
        AntiAliasing.SettingChanged += (_, _) => ApplyQuality();
        TextureQuality.SettingChanged += (_, _) => ApplyQuality();
        PixelLights.SettingChanged += (_, _) => ApplyQuality();
        LodBias.SettingChanged += (_, _) => ApplyQuality();
        AnisoFiltering.SettingChanged += (_, _) => ApplyQuality();
        SoftParticles.SettingChanged += (_, _) => ApplyQuality();

        ApplyQuality();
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
            SetScale(scale - 0.05f);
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
                    SetScale(scale + 0.05f);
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
            SetScale(scale + 0.05f);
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
        if (QualitySettings.antiAliasing != AntiAliasing.Value)
            QualitySettings.antiAliasing = AntiAliasing.Value;
        if (QualitySettings.masterTextureLimit != TextureQuality.Value)
            QualitySettings.masterTextureLimit = TextureQuality.Value;
        if (QualitySettings.pixelLightCount != PixelLights.Value)
            QualitySettings.pixelLightCount = PixelLights.Value;
        if (!Mathf.Approximately(QualitySettings.lodBias, LodBias.Value))
            QualitySettings.lodBias = LodBias.Value;
        if ((int)QualitySettings.anisotropicFiltering != AnisoFiltering.Value)
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)AnisoFiltering.Value;
        if (QualitySettings.softParticles != SoftParticles.Value)
            QualitySettings.softParticles = SoftParticles.Value;
    }

    private static void SetScale(float value)
    {
        var minScale = Mathf.Min(MinScale.Value, MaxScale.Value);
        var maxScale = Mathf.Max(MinScale.Value, MaxScale.Value);
        value = Mathf.Clamp(value, minScale, maxScale);
        if (Mathf.Approximately(RenderScale.Value, value)) return;

        _settingScale = true;
        try
        {
            RenderScale.Value = value;
        }
        finally
        {
            _settingScale = false;
        }

        ApplyResolution(_baseWidth, _baseHeight, _refreshRate);
        if (ScaleUiWithRenderScale != null && ScaleUiWithRenderScale.Value)
            Plugin.ApplyUiScale();
    }
}
