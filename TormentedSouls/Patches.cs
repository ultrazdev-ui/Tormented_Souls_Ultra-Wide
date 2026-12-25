// Modificado por ultraz el 2026-11-26: parche de CanvasScaler.OnEnable y resolución.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TormentedSouls;

[Harmony]
public static class Patches
{
    private const string Uw = "UW";

    /// <summary>
    /// El juego vuelve a poner su escala cada vez que activa un canvas (al entrar
    /// en una habitación, abrir el inventario, etc.). Reaplicamos la escala
    /// configurada en ese mismo momento, como hacía el plugin original.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CanvasScaler), nameof(CanvasScaler.OnEnable))]
    public static void CanvasScaler_OnEnable(ref CanvasScaler __instance)
    {
        if (!__instance) return;
        var referenceHeight = __instance.referenceResolution.y;
        if (Mathf.Approximately(referenceHeight, Plugin.UiReferenceResolutionHeight) ||
            Mathf.Approximately(referenceHeight, Plugin.DeathReferenceResolutionHeight))
        {
            Plugin.ApplyUiScaleToScaler(__instance, referenceHeight);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GraphicsBaseMenuController), nameof(GraphicsBaseMenuController.OnSResolutionPress))]
    public static void GraphicsBaseMenuController_OnSResolutionPress_Prefix(ref GraphicsBaseMenuController __instance,
        ref int pos)
    {
        if (__instance.sResolutionTextID.Contains(Uw)) return;
        __instance.sResolutionTextID.Add(Uw);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(MultilanguageUIManager), nameof(MultilanguageUIManager.GetText))]
    public static bool GetText(ref MultilanguageUIManager __instance, ref string id,
        ref Il2CppSystem.Collections.Generic.Dictionary<SceneDataSO.LanguagesEnum, string> __result)
    {
        if (!string.Equals(id, Uw, StringComparison.Ordinal)) return true;
        var dictionary = new Il2CppSystem.Collections.Generic.Dictionary<SceneDataSO.LanguagesEnum, string>();
        dictionary.Add(SceneDataSO.LanguagesEnum.EN, "Ultra Wide");
        dictionary.Add(SceneDataSO.LanguagesEnum.ES, "Ultra ancho");
        dictionary.Add(SceneDataSO.LanguagesEnum.GER, "Extra breit");
        dictionary.Add(SceneDataSO.LanguagesEnum.FR, "Ultra large");
        dictionary.Add(SceneDataSO.LanguagesEnum.RU, "Сверхширокий");
        dictionary.Add(SceneDataSO.LanguagesEnum.IT, "Ultra ampio");
        dictionary.Add(SceneDataSO.LanguagesEnum.POR, "Ultra amplo");
        dictionary.Add(SceneDataSO.LanguagesEnum.KR, "울트라와이드");
        dictionary.Add(SceneDataSO.LanguagesEnum.CH, "超广角");
        dictionary.Add(SceneDataSO.LanguagesEnum.JP, "超広角");
        dictionary.Add(SceneDataSO.LanguagesEnum.CHT, "超廣角");
        __result = dictionary;
        return false;
    }


    [HarmonyPrefix]
    [HarmonyPatch(typeof(GraphicsBaseMenuController), nameof(GraphicsBaseMenuController.OnSResolutionForceUpdate))]
    public static void GraphicsBaseMenuController_OnSResolutionForceUpdate(ref GraphicsBaseMenuController __instance)
    {
        if (__instance.sResolutionTextID.Contains(Uw)) return;
        __instance.sResolutionTextID.Add(Uw);
    }


    private static bool IterateResolutionInternal(QualitySettingsManager instance, int delta, ref int result)
    {
        var settingsData = PersistentData.GetSettingsData();
        if (settingsData == null) return true;

        instance.debugResolution =
            (int) Mathf.Repeat(settingsData.currentResolution + delta, 5f);
        instance.SetupResolution();
        settingsData.currentResolution = instance.debugResolution;
        result = instance.debugResolution;
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(QualitySettingsManager), nameof(QualitySettingsManager.IterateResolution), new Type[] { })]
    public static bool QualitySettingsManager_IterateResolution(ref QualitySettingsManager __instance, ref int __result)
    {
        return IterateResolutionInternal(__instance, 1, ref __result);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(QualitySettingsManager), nameof(QualitySettingsManager.IterateResolution), typeof(int))]
    public static bool QualitySettingsManager_IterateResolution_Int(ref QualitySettingsManager __instance, ref int pos,
        ref int __result)
    {
        return IterateResolutionInternal(__instance, pos, ref __result);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(QualitySettingsManager), nameof(QualitySettingsManager.SetupResolution))]
    public static bool QualitySettingsManager_SetupResolution(ref QualitySettingsManager __instance)
    {
        var resolutions = Screen.resolutions;
        var maxRefreshRate = resolutions != null && resolutions.Length > 0
            ? resolutions.Max(a => a.refreshRate)
            : Screen.currentResolution.refreshRate;
        int width;
        int height;
        switch (__instance.debugResolution)
        {
            case 4:
                width = Display.main.systemWidth;
                height = Display.main.systemHeight;
                break;
            case 3:
                width = 3840;
                height = 2160;
                break;
            case 2:
                width = 2560;
                height = 1440;
                break;
            case 1:
                width = 1920;
                height = 1080;
                break;
            default:
                width = 1280;
                height = 720;
                break;
        }

        PerformanceSettings.ApplyResolution(width, height, maxRefreshRate);
        return false;
    }
}