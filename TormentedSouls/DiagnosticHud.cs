// Añadido por ultraz el 2026-12-25: mini HUD de diagnóstico y teclas rápidas.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using BepInEx.Configuration;
using UnityEngine;

namespace TormentedSouls;

/// <summary>
/// Superposición ligera (IMGUI) para inspeccionar FPS, frame time, RenderScale,
/// escala efectiva de UI y estado del preset / post-procesado.
/// </summary>
internal static class DiagnosticHud
{
    private const string Section = "Diagnostico";

    internal static ConfigEntry<bool> ShowHud;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> ReapplyKey;

    private static float _smoothedDelta = 1f / 30f;
    private static GUIStyle _boxStyle;
    private static GUIStyle _labelStyle;

    internal static void Bind(ConfigFile config)
    {
        ShowHud = config.Bind(Section, "Show diagnostic HUD", false,
            new ConfigDescription(
                "Muestra un mini HUD con FPS, ms, resolución interna, escala de UI y preset activo.",
                null,
                new ConfigurationManagerAttributes { Order = 30 }));

        ToggleKey = config.Bind(Section, "HUD toggle key", KeyCode.F3,
            new ConfigDescription(
                "Tecla para mostrar u ocultar el mini HUD de diagnóstico.",
                null,
                new ConfigurationManagerAttributes { Order = 29 }));

        ReapplyKey = config.Bind(Section, "Reapply settings key", KeyCode.F8,
            new ConfigDescription(
                "Tecla para reaplicar al instante calidad, post-procesado y escala de UI.",
                null,
                new ConfigurationManagerAttributes { Order = 28 }));
    }

    internal static void Update()
    {
        var dt = Time.unscaledDeltaTime;
        if (dt > 0f && dt < 1f)
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, dt, 0.1f);

        if (ToggleKey != null && ToggleKey.Value != KeyCode.None && Input.GetKeyDown(ToggleKey.Value))
        {
            ShowHud.Value = !ShowHud.Value;
        }

        if (ReapplyKey != null && ReapplyKey.Value != KeyCode.None && Input.GetKeyDown(ReapplyKey.Value))
        {
            PerformanceSettings.ApplyQuality();
            PostProcessingSettings.Apply();
            Plugin.ApplyUiScale();
            Plugin.PluginLog?.LogInfo("Ajustes de calidad, post-procesado y UI reaplicados manualmente.");
        }
    }

    internal static void Draw()
    {
        if (ShowHud == null || !ShowHud.Value) return;

        EnsureStyles();

        var ms = _smoothedDelta * 1000f;
        var fps = _smoothedDelta > 0.0001f ? 1f / _smoothedDelta : 0f;
        var renderScale = PerformanceSettings.RenderScale != null ? PerformanceSettings.RenderScale.Value : 1f;
        var uiScale = Plugin.ConfigScale != null ? Plugin.ConfigScale.Value * PerformanceSettings.GetUiScaleMultiplier() : 1f;
        var autoUi = PerformanceSettings.ScaleUiWithRenderScale != null && PerformanceSettings.ScaleUiWithRenderScale.Value
            ? "ON"
            : "OFF";
        var adapt = PerformanceSettings.AdaptiveScale != null && PerformanceSettings.AdaptiveScale.Value ? "ON" : "OFF";
        var preset = PerformanceSettings.Preset != null ? PerformanceSettings.Preset.Value.ToString() : "-";

        var rect = new Rect(12f, 12f, 290f, 108f);
        GUILayout.BeginArea(rect, _boxStyle);
        GUILayout.Label($"Tormented Souls OPT v{Plugin.PluginVersion}", _labelStyle);
        GUILayout.Label($"FPS: {fps:0.0}  ({ms:0.0} ms)", _labelStyle);
        GUILayout.Label($"Res: {Screen.width}x{Screen.height}  (Scale: {renderScale:0.00})", _labelStyle);
        GUILayout.Label($"UI: {uiScale:0.000} (Auto: {autoUi})  Adapt: {adapt}", _labelStyle);
        GUILayout.Label($"Preset: {preset}  |  PP: {PostProcessingSettings.GetShortSummary()}", _labelStyle);
        GUILayout.EndArea();
    }

    private static void EnsureStyles()
    {
        if (_boxStyle != null && _labelStyle != null) return;

        _boxStyle = new GUIStyle(GUI.skin.box);
        _boxStyle.padding = new RectOffset(8, 8, 6, 6);

        _labelStyle = new GUIStyle(GUI.skin.label);
        _labelStyle.fontSize = 12;
        _labelStyle.normal.textColor = Color.white;
        _labelStyle.wordWrap = false;
    }
}
