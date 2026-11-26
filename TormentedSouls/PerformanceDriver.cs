// Añadido por ultraz el 2026-11-26: componente de tick y reaplicación de UI.
// Basado en p1xel8ted/UltrawideFixes, licencia GPL-3.0. Ver LICENSE y README.md.

using UnityEngine;

namespace TormentedSouls;

/// <summary>
/// Componente inyectado en Unity para ejecutar el escalado adaptativo y una
/// reaplicación de seguridad de la UI. BepInEx 6 registra el tipo automáticamente
/// al añadirlo con AddComponent.
/// </summary>
internal sealed class PerformanceDriver : MonoBehaviour
{
    private float _uiTimer;

    private void Update()
    {
        PerformanceSettings.Tick();

        // Red de seguridad: algunos canvas se reactivan sin disparar sceneLoaded.
        // ApplyUiScaleToScaler solo escribe cuando el valor cambia, así que es barato.
        _uiTimer += Time.unscaledDeltaTime;
        if (_uiTimer < 2f) return;
        _uiTimer = 0f;
        Plugin.ApplyUiScale();
    }
}
