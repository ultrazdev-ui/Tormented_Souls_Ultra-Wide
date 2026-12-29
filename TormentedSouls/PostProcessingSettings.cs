// Añadido por ultraz el 2026-12-25: control de efectos de post-procesado.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace TormentedSouls;

/// <summary>
/// Permite desactivar efectos costosos de Unity Post-Processing Stack v2 en caliente.
/// Guarda el estado original diseñado por el juego para restaurarlo correctamente
/// cuando el usuario vuelve a activar un efecto.
/// </summary>
internal static class PostProcessingSettings
{
    private const string Section = "Post-Processing";

    internal static ConfigEntry<bool> AmbientOcclusion;
    internal static ConfigEntry<bool> DepthOfField;
    internal static ConfigEntry<bool> MotionBlur;
    internal static ConfigEntry<bool> Bloom;
    internal static ConfigEntry<bool> ChromaticAberration;

    private static readonly Dictionary<int, bool> OriginalActiveState = new();

    internal static void Bind(ConfigFile config)
    {
        AmbientOcclusion = config.Bind(Section, "Ambient Occlusion", true,
            new ConfigDescription(
                "Oclusión ambiental (SSAO). Desactivarla suele ser una de las mayores ganancias en GPUs modestas.",
                null,
                new ConfigurationManagerAttributes { DispName = "Oclusión ambiental (AO)", Order = 50 }));

        DepthOfField = config.Bind(Section, "Depth of Field", true,
            new ConfigDescription(
                "Profundidad de campo (desenfoque).",
                null,
                new ConfigurationManagerAttributes { DispName = "Profundidad de campo (DoF)", Order = 49 }));

        MotionBlur = config.Bind(Section, "Motion Blur", true,
            new ConfigDescription(
                "Desenfoque de movimiento.",
                null,
                new ConfigurationManagerAttributes { DispName = "Desenfoque de movimiento", Order = 48 }));

        Bloom = config.Bind(Section, "Bloom", true,
            new ConfigDescription(
                "Resplandor en luces brillantes. Desactivarlo ahorra varias pasadas de GPU.",
                null,
                new ConfigurationManagerAttributes { DispName = "Resplandor (Bloom)", Order = 47 }));

        ChromaticAberration = config.Bind(Section, "Chromatic Aberration", true,
            new ConfigDescription(
                "Aberración cromática en los bordes.",
                null,
                new ConfigurationManagerAttributes { DispName = "Aberración cromática", Order = 46 }));

        AmbientOcclusion.SettingChanged += (_, _) => OnUserChanged();
        DepthOfField.SettingChanged += (_, _) => OnUserChanged();
        MotionBlur.SettingChanged += (_, _) => OnUserChanged();
        Bloom.SettingChanged += (_, _) => OnUserChanged();
        ChromaticAberration.SettingChanged += (_, _) => OnUserChanged();
    }

    private static void OnUserChanged()
    {
        PerformanceSettings.MarkCustomPresetIfManual();
        Apply();
    }

    internal static void ApplyPresetValues(bool ao, bool dof, bool motionBlur, bool bloom, bool chromaticAberration)
    {
        if (AmbientOcclusion == null) return;
        AmbientOcclusion.Value = ao;
        DepthOfField.Value = dof;
        MotionBlur.Value = motionBlur;
        Bloom.Value = bloom;
        ChromaticAberration.Value = chromaticAberration;
        Apply();
    }

    internal static string GetShortSummary()
    {
        if (AmbientOcclusion == null) return "-";
        var on = new List<string>(5);
        if (AmbientOcclusion.Value) on.Add("AO");
        if (DepthOfField.Value) on.Add("DoF");
        if (MotionBlur.Value) on.Add("MB");
        if (Bloom.Value) on.Add("Bloom");
        if (ChromaticAberration.Value) on.Add("CA");
        return on.Count > 0 ? string.Join("/", on) : "OFF";
    }

    internal static void Apply()
    {
        if (AmbientOcclusion == null) return;

        var volumes = Resources.FindObjectsOfTypeAll<PostProcessVolume>();
        if (volumes == null) return;

        foreach (var volume in volumes)
        {
            if (!volume) continue;
            var profile = volume.sharedProfile;
            if (!profile) continue;
            var settings = profile.settings;
            if (settings == null) continue;

            for (var i = 0; i < settings.Count; i++)
            {
                var setting = settings[i];
                if (!setting) continue;

                var id = setting.GetInstanceID();
                if (!OriginalActiveState.TryGetValue(id, out var originalActive))
                {
                    originalActive = setting.active;
                    OriginalActiveState[id] = originalActive;
                }

                bool? desired = null;
                if (setting.TryCast<AmbientOcclusion>() != null) desired = AmbientOcclusion.Value;
                else if (setting.TryCast<DepthOfField>() != null) desired = DepthOfField.Value;
                else if (setting.TryCast<MotionBlur>() != null) desired = MotionBlur.Value;
                else if (setting.TryCast<Bloom>() != null) desired = Bloom.Value;
                else if (setting.TryCast<ChromaticAberration>() != null) desired = ChromaticAberration.Value;

                if (desired.HasValue)
                {
                    var targetActive = desired.Value && originalActive;
                    if (setting.active != targetActive)
                        setting.active = targetActive;
                }
            }
        }
    }
}
