// Añadido por ultraz el 2026-12-25: mini HUD de diagnóstico y teclas rápidas.
// Actualizado el 2026-12-28: fondo oscuro, color dinámico, esquina, modo compacto y sparkline.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using BepInEx.Configuration;
using UnityEngine;

namespace TormentedSouls;

internal enum HudCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight
}

/// <summary>
/// Superposición ligera (IMGUI) para inspeccionar FPS, frame time, RenderScale,
/// escala efectiva de UI y estado del preset / post-procesado.
/// </summary>
internal static class DiagnosticHud
{
    private const string Section = "Diagnostico";
    private const int GraphSamples = 60;
    private const float Margin = 14f;

    internal static ConfigEntry<bool> ShowHud;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> ReapplyKey;
    internal static ConfigEntry<HudCorner> Position;
    internal static ConfigEntry<bool> CompactMode;
    internal static ConfigEntry<int> FontSize;
    internal static ConfigEntry<float> Opacity;
    internal static ConfigEntry<bool> ShowFrameGraph;

    private static float _smoothedDelta = 1f / 30f;
    private static readonly float[] FrameHistory = new float[GraphSamples];
    private static int _historyIndex;

    private static Texture2D _pixelTex;
    private static GUIStyle _titleStyle;
    private static GUIStyle _labelStyle;
    private static GUIStyle _fpsStyle;
    private static int _cachedFontSize = -1;

    private static readonly Color GoodColor = new(0.29f, 0.87f, 0.50f, 1f);
    private static readonly Color WarnColor = new(0.98f, 0.80f, 0.08f, 1f);
    private static readonly Color BadColor = new(0.97f, 0.44f, 0.44f, 1f);
    private static readonly Color AccentColor = new(0.75f, 0.83f, 0.96f, 1f);
    private static readonly Color MutedColor = new(0.82f, 0.85f, 0.90f, 0.92f);

    internal static void Bind(ConfigFile config)
    {
        ShowHud = config.Bind(Section, "Show diagnostic HUD", false,
            new ConfigDescription(
                "Muestra un mini HUD con FPS, ms, resolución interna, escala de UI y preset activo.",
                null,
                new ConfigurationManagerAttributes { DispName = "Mostrar HUD", Order = 30 }));

        ToggleKey = config.Bind(Section, "HUD toggle key", KeyCode.F3,
            new ConfigDescription(
                "Tecla para mostrar u ocultar el mini HUD de diagnóstico.",
                null,
                new ConfigurationManagerAttributes { DispName = "Tecla del HUD", Order = 29 }));

        ReapplyKey = config.Bind(Section, "Reapply settings key", KeyCode.F8,
            new ConfigDescription(
                "Tecla para reaplicar al instante calidad, post-procesado y escala de UI.",
                null,
                new ConfigurationManagerAttributes { DispName = "Tecla reaplicar", Order = 28 }));

        Position = config.Bind(Section, "HUD position", HudCorner.TopLeft,
            new ConfigDescription(
                "Esquina de la pantalla donde se coloca el mini HUD.",
                null,
                new ConfigurationManagerAttributes { DispName = "Posición del HUD", Order = 27 }));

        CompactMode = config.Bind(Section, "HUD compact mode", false,
            new ConfigDescription(
                "Muestra una sola línea discreta (FPS, ms, escala y preset) en lugar de la tarjeta completa.",
                null,
                new ConfigurationManagerAttributes { DispName = "Modo compacto", Order = 26 }));

        FontSize = config.Bind(Section, "HUD font size", 12,
            new ConfigDescription(
                "Tamaño de letra del mini HUD.",
                new AcceptableValueRange<int>(10, 20),
                new ConfigurationManagerAttributes { DispName = "Tamaño de texto", Order = 25, IsAdvanced = true }));

        Opacity = config.Bind(Section, "HUD background opacity", 0.78f,
            new ConfigDescription(
                "Opacidad del fondo oscuro del mini HUD.",
                new AcceptableValueRange<float>(0.2f, 0.95f),
                new ConfigurationManagerAttributes { DispName = "Opacidad del fondo", Order = 24, ShowRangeAsPercent = true, IsAdvanced = true }));

        ShowFrameGraph = config.Bind(Section, "HUD frame time graph", true,
            new ConfigDescription(
                "Muestra un mini gráfico de barras con el tiempo de los últimos 60 frames (solo en modo completo).",
                null,
                new ConfigurationManagerAttributes { DispName = "Gráfico de frame time", Order = 23, IsAdvanced = true }));
    }

    internal static void Update()
    {
        var dt = Time.unscaledDeltaTime;
        if (dt > 0f && dt < 1f)
        {
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, dt, 0.1f);
            FrameHistory[_historyIndex] = dt * 1000f;
            _historyIndex = (_historyIndex + 1) % GraphSamples;
        }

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

        EnsureResources();

        var ms = _smoothedDelta * 1000f;
        var fps = _smoothedDelta > 0.0001f ? 1f / _smoothedDelta : 0f;
        var renderScale = PerformanceSettings.RenderScale != null ? PerformanceSettings.RenderScale.Value : 1f;
        var uiScale = Plugin.ConfigScale != null ? Plugin.ConfigScale.Value * PerformanceSettings.GetUiScaleMultiplier() : 1f;
        var autoUi = PerformanceSettings.ScaleUiWithRenderScale != null && PerformanceSettings.ScaleUiWithRenderScale.Value
            ? "ON"
            : "OFF";
        var adapt = PerformanceSettings.AdaptiveScale != null && PerformanceSettings.AdaptiveScale.Value ? "ON" : "OFF";
        var preset = PerformanceSettings.Preset != null ? PerformanceSettings.Preset.Value.ToString() : "-";
        var compact = CompactMode != null && CompactMode.Value;
        var showGraph = !compact && ShowFrameGraph != null && ShowFrameGraph.Value;
        var fontSize = FontSize != null ? FontSize.Value : 12;
        var alpha = Opacity != null ? Opacity.Value : 0.78f;

        var fpsColor = GetFpsColor(fps);
        _fpsStyle.normal.textColor = fpsColor;

        var lineH = fontSize + 5f;
        var padX = 10f;
        var padY = 7f;
        var graphH = showGraph ? 24f : 0f;
        var graphGap = showGraph ? 5f : 0f;

        var width = compact
            ? Mathf.Max(260f, fontSize * 25f)
            : Mathf.Max(255f, fontSize * 23f);
        var height = compact
            ? lineH + padY * 2f
            : (lineH * 5f) + graphGap + graphH + padY * 2f;

        var rect = ComputeRect(width, height);
        DrawPanel(rect, alpha);

        var inner = new Rect(rect.x + padX, rect.y + padY, rect.width - padX * 2f, rect.height - padY * 2f);
        if (compact)
        {
            GUI.Label(inner, $"{fps:0.0} FPS  ({ms:0.0} ms)  ·  {renderScale * 100f:0}%  ·  {preset}", _fpsStyle);
            return;
        }

        var y = inner.y;
        GUI.Label(new Rect(inner.x, y, inner.width, lineH), $"Tormented Souls OPT v{Plugin.PluginVersion}", _titleStyle);
        y += lineH;

        GUI.Label(new Rect(inner.x, y, inner.width, lineH), $"{fps:0.0} FPS  ·  {ms:0.0} ms", _fpsStyle);
        y += lineH;

        GUI.Label(new Rect(inner.x, y, inner.width, lineH), $"Res: {Screen.width}×{Screen.height}  ·  Scale {renderScale * 100f:0}%", _labelStyle);
        y += lineH;

        GUI.Label(new Rect(inner.x, y, inner.width, lineH), $"UI: {uiScale:0.000} (Auto: {autoUi})  ·  Adapt: {adapt}", _labelStyle);
        y += lineH;

        GUI.Label(new Rect(inner.x, y, inner.width, lineH), $"Preset: {preset}  ·  PP: {PostProcessingSettings.GetShortSummary()}", _labelStyle);
        y += lineH;

        if (showGraph)
        {
            DrawFrameGraph(new Rect(inner.x, y + graphGap, inner.width, graphH), GetTargetFps());
        }
    }

    private static Rect ComputeRect(float width, float height)
    {
        var corner = Position != null ? Position.Value : HudCorner.TopLeft;
        var x = corner is HudCorner.TopRight or HudCorner.BottomRight
            ? Screen.width - width - Margin
            : Margin;
        var y = corner is HudCorner.BottomLeft or HudCorner.BottomRight
            ? Screen.height - height - Margin
            : Margin;
        return new Rect(x, y, width, height);
    }

    private static void DrawPanel(Rect rect, float alpha)
    {
        var prev = GUI.color;

        // Fondo oscuro semitransparente
        GUI.color = new Color(0.05f, 0.06f, 0.09f, alpha);
        GUI.DrawTexture(rect, _pixelTex);

        // Borde sutil de 1 px
        GUI.color = new Color(0.65f, 0.74f, 0.88f, Mathf.Clamp01(alpha * 0.45f));
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), _pixelTex);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), _pixelTex);
        GUI.DrawTexture(new Rect(rect.x, rect.y, 1f, rect.height), _pixelTex);
        GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), _pixelTex);

        GUI.color = prev;
    }

    private static void DrawFrameGraph(Rect rect, float targetFps)
    {
        var prev = GUI.color;

        // Fondo del gráfico
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        GUI.DrawTexture(rect, _pixelTex);

        var targetMs = targetFps > 0f ? 1000f / targetFps : 16.67f;
        var maxMs = Mathf.Max(targetMs * 1.8f, 33.3f);
        var barW = rect.width / GraphSamples;

        // Línea de presupuesto objetivo
        var targetLineY = rect.yMax - Mathf.Clamp01(targetMs / maxMs) * rect.height;
        GUI.color = new Color(1f, 1f, 1f, 0.25f);
        GUI.DrawTexture(new Rect(rect.x, targetLineY, rect.width, 1f), _pixelTex);

        for (var i = 0; i < GraphSamples; i++)
        {
            var idx = (_historyIndex + i) % GraphSamples;
            var sampleMs = FrameHistory[idx];
            if (sampleMs <= 0f) continue;

            var h = Mathf.Clamp01(sampleMs / maxMs) * rect.height;
            if (sampleMs <= targetMs * 1.08f) GUI.color = new Color(GoodColor.r, GoodColor.g, GoodColor.b, 0.85f);
            else if (sampleMs <= targetMs * 1.35f) GUI.color = new Color(WarnColor.r, WarnColor.g, WarnColor.b, 0.85f);
            else GUI.color = new Color(BadColor.r, BadColor.g, BadColor.b, 0.90f);

            GUI.DrawTexture(new Rect(rect.x + i * barW, rect.yMax - h, Mathf.Max(1f, barW - 0.5f), h), _pixelTex);
        }

        GUI.color = prev;
    }

    private static float GetTargetFps()
    {
        if (PerformanceSettings.TargetFps != null && PerformanceSettings.TargetFps.Value > 0)
            return PerformanceSettings.TargetFps.Value;
        if (PerformanceSettings.VSync != null && PerformanceSettings.VSync.Value == 2)
            return 30f;
        if (PerformanceSettings.AdaptiveTargetFps != null && PerformanceSettings.AdaptiveScale != null && PerformanceSettings.AdaptiveScale.Value)
            return PerformanceSettings.AdaptiveTargetFps.Value;
        return 60f;
    }

    private static Color GetFpsColor(float fps)
    {
        var target = GetTargetFps();
        if (fps >= target * 0.95f) return GoodColor;
        if (fps >= target * 0.75f) return WarnColor;
        return BadColor;
    }

    private static void EnsureResources()
    {
        if (!_pixelTex)
        {
            _pixelTex = new Texture2D(1, 1);
            _pixelTex.hideFlags = HideFlags.HideAndDontSave;
            _pixelTex.SetPixel(0, 0, Color.white);
            _pixelTex.Apply();
        }

        var fontSize = FontSize != null ? FontSize.Value : 12;
        if (_labelStyle != null && _cachedFontSize == fontSize) return;
        _cachedFontSize = fontSize;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            wordWrap = false
        };
        _titleStyle.normal.textColor = AccentColor;

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Max(9, fontSize - 1),
            wordWrap = false
        };
        _labelStyle.normal.textColor = MutedColor;

        _fpsStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            wordWrap = false
        };
        _fpsStyle.normal.textColor = GoodColor;
    }
}
