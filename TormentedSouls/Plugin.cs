// Modificado por ultraz el 2026-11-26: escala de UI estable y detalles de BepInEx 6.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace TormentedSouls;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BasePlugin
{
    private const string PluginGuid = "p1xel8ted.tormentedsouls.ultrawide";
    private const string PluginName = "Tormented Souls Ultra-Wide";
    internal const string PluginVersion = "0.3.1";
    private const string LogosInit = "LogosInit";
    private const string MenuInit = "MenuInit";
    private const string Background = "Background";
    internal const int UiReferenceResolutionHeight = 2160;
    internal const int DeathReferenceResolutionHeight = 1080;

    internal static ManualLogSource PluginLog { get; private set; }
    internal static ConfigEntry<float> ConfigScale { get; private set; }
    private static GameObject CinematicBlackBarsTop { get; set; }
    private static GameObject CinematicBlackBarsBottom { get; set; }

    /// <summary>
    /// Valor inicial de la escala de UI. El usuario puede ajustarlo en la config
    /// (o desde ConfigurationManager) y ese valor se respeta siempre.
    /// </summary>
    private static float GetDefaultScale()
    {
        return Display.main.systemHeight / (float) UiReferenceResolutionHeight;
    }

    public override void Load()
    {
        PluginLog = base.Log;
        ConfigScale = Config.Bind("General", "Scale", GetDefaultScale(),
            new ConfigDescription("Escala de la interfaz del juego. Ajústala si cambias la resolución.",
                new AcceptableValueRange<float>(0.1f, 2f),
                new ConfigurationManagerAttributes { DispName = "Escala de UI", Order = 10 }));
        ConfigScale.SettingChanged += (_, _) => ApplyUiScale();

        PerformanceSettings.Bind(Config);
        PostProcessingSettings.Bind(Config);
        DiagnosticHud.Bind(Config);
        AddComponent<PerformanceDriver>();
        SceneManager.sceneLoaded += (UnityEngine.Events.UnityAction<Scene, LoadSceneMode>) OnSceneLoaded;
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), PluginGuid);
        base.Log.LogInfo($"Plugin {PluginGuid} v{PluginVersion} is loaded!");
    }

    /// <summary>
    /// Reaplica la escala elegida por el usuario a todos los CanvasScaler que
    /// ahora mismo existen. Se vuelve a buscar la lista cada vez para no
    /// acumular referencias de canvas destruidos al cambiar de habitación.
    /// </summary>
    internal static void ApplyUiScale()
    {
        var canvasScalers = Resources.FindObjectsOfTypeAll<CanvasScaler>();
        foreach (var scaler in canvasScalers)
        {
            var referenceHeight = scaler.referenceResolution.y;
            if (Mathf.Approximately(referenceHeight, UiReferenceResolutionHeight) ||
                Mathf.Approximately(referenceHeight, DeathReferenceResolutionHeight))
            {
                ApplyUiScaleToScaler(scaler, referenceHeight);
            }
        }
    }

    /// <summary>
    /// Aplica la escala a un CanvasScaler concreto. Lo llama también el parche
    /// de CanvasScaler.OnEnable cuando el juego activa un canvas nuevo.
    /// </summary>
    internal static void ApplyUiScaleToScaler(CanvasScaler scaler, float referenceHeight)
    {
        if (!scaler) return;
        if (scaler.name.IndexOf("sinai", System.StringComparison.OrdinalIgnoreCase) >= 0) return;

        // La pantalla de muerte usa una referencia de 1080 en vez de 2160.
        var baseScale = ConfigScale.Value * PerformanceSettings.GetUiScaleMultiplier();
        var factor = Mathf.Approximately(referenceHeight, DeathReferenceResolutionHeight)
            ? baseScale * (UiReferenceResolutionHeight / (float) DeathReferenceResolutionHeight)
            : baseScale;

        if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize)
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.Shrink)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
        if (!Mathf.Approximately(scaler.scaleFactor, factor))
            scaler.scaleFactor = factor;
    }

    private static void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        // El juego puede restaurar sus propios QualitySettings al cargar una escena.
        PerformanceSettings.ApplyQuality();
        PostProcessingSettings.Apply();

        // Mantener la escala de UI elegida por el usuario, nunca recalcularla aquí.
        ApplyUiScale();

        var videoPlayers = Resources.FindObjectsOfTypeAll<VideoPlayer>();
        foreach (var vp in videoPlayers)
        {
            vp.aspectRatio = VideoAspectRatio.FitVertically;
        }

        if (!CinematicBlackBarsTop)
            CinematicBlackBarsTop = GameObject.Find("[LoadingCurtainsManager]/Canvas/CinematicBlackBars/TopBar");
        if (CinematicBlackBarsTop)
        {
            CinematicBlackBarsTop.gameObject.SetActive(false);
        }

        if (!CinematicBlackBarsBottom)
            CinematicBlackBarsBottom = GameObject.Find("[LoadingCurtainsManager]/Canvas/CinematicBlackBars/BottomBar");
        if (CinematicBlackBarsBottom)
        {
            CinematicBlackBarsBottom.gameObject.SetActive(false);
        }

        var backgrounds = Resources.FindObjectsOfTypeAll<Image>();
        foreach (var background in backgrounds)
        {
            if (background.name.Equals(Background) && Mathf.Approximately(background.color.a, 0.949f) &&
                background.color is {r: 0, g: 0, b: 0})
            {
                background.transform.localScale = new Vector3(10, 1, 1);
            }
        }

        if (arg0.name.Equals(LogosInit))
        {
            SceneManager.LoadScene(MenuInit);
        }
    }
}
